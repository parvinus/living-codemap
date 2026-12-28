using System.Security.Cryptography;
using System.Text;
using LivingCodemap.Engine.Analysis.Contract;
using LivingCodemap.Infrastructure.Definitions;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.MSBuild;

namespace LivingCodemap.Engine.Analysis.Service;

public sealed class RoslynSolutionAnalyzer() : ISolutionAnalyzer
{
    private static readonly SymbolDisplayFormat DisplayFormat = SymbolDisplayFormat.CSharpErrorMessageFormat;

    public async Task<SolutionAnalysisResult> AnalyzeAsync(
        string solutionPath,
        string configuration,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(solutionPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(configuration);

        var fullSolutionPath = Path.GetFullPath(solutionPath);
        if (!File.Exists(fullSolutionPath))
        {
            throw new FileNotFoundException(LivingCodemapConstants.SolutionNotFoundMessage, fullSolutionPath);
        }

        if (!MSBuildLocator.IsRegistered)
        {
            MSBuildLocator.RegisterDefaults();
        }

        using var workspace = MSBuildWorkspace.Create(new Dictionary<string, string>
        {
            [LivingCodemapConstants.BuildConfigurationProperty] = configuration
        });

        var failures = new List<string>();
        workspace.RegisterWorkspaceFailedHandler(eventArgs =>
        {
            if (eventArgs.Diagnostic.Kind == WorkspaceDiagnosticKind.Failure)
            {
                failures.Add(eventArgs.Diagnostic.Message);
            }
        });

        var solution = await workspace.OpenSolutionAsync(fullSolutionPath, cancellationToken: cancellationToken);
        if (failures.Count > 0)
        {
            throw new InvalidOperationException(string.Join(Environment.NewLine, failures));
        }

        var contexts = await LoadDocumentsAsync(solution, cancellationToken);
        var symbolsByIdentity = CollectSymbols(contexts, cancellationToken);
        var edges = CollectEdges(contexts, symbolsByIdentity, cancellationToken);

        return new SolutionAnalysisResult(
            symbolsByIdentity.Values
                .Select(entry => entry.Analyzed)
                .OrderBy(symbol => symbol.FullyQualifiedName, StringComparer.Ordinal)
                .ToArray(),
            edges
                .OrderBy(edge => edge.SourceSymbolId, StringComparer.Ordinal)
                .ThenBy(edge => edge.TargetSymbolId, StringComparer.Ordinal)
                .ThenBy(edge => edge.Kind, StringComparer.Ordinal)
                .ToArray());
    }

    private static async Task<IReadOnlyList<DocumentAnalysisContext>> LoadDocumentsAsync(
        Solution solution,
        CancellationToken cancellationToken)
    {
        var contexts = new List<DocumentAnalysisContext>();
        foreach (var project in solution.Projects)
        {
            foreach (var document in project.Documents)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(document.FilePath) || !File.Exists(document.FilePath))
                {
                    continue;
                }

                var syntaxRoot = await document.GetSyntaxRootAsync(cancellationToken);
                var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
                if (syntaxRoot is not null && semanticModel is not null)
                {
                    contexts.Add(new DocumentAnalysisContext(project.Name, document.FilePath, syntaxRoot, semanticModel));
                }
            }
        }

        return contexts;
    }

    private static Dictionary<string, DeclaredSymbolEntry> CollectSymbols(
        IReadOnlyList<DocumentAnalysisContext> contexts,
        CancellationToken cancellationToken)
    {
        var symbols = new Dictionary<string, DeclaredSymbolEntry>(StringComparer.Ordinal);
        foreach (var context in contexts)
        {
            foreach (var node in context.SyntaxRoot.DescendantNodesAndSelf())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var symbol = context.SemanticModel.GetDeclaredSymbol(node, cancellationToken);
                if (!ShouldIndex(symbol))
                {
                    continue;
                }

                var canonicalSymbol = NormalizeSymbol(symbol!);
                var identity = GetIdentity(canonicalSymbol);
                if (symbols.ContainsKey(identity))
                {
                    continue;
                }

                var location = canonicalSymbol.Locations.FirstOrDefault(candidate =>
                    candidate.IsInSource && candidate.SourceTree == context.SyntaxRoot.SyntaxTree);
                var lineSpan = location?.GetLineSpan()
                    ?? context.SyntaxRoot.SyntaxTree.GetLineSpan(node.Span);
                var tags = new[]
                {
                    LivingCodemapConstants.KindTagPrefix + canonicalSymbol.Kind.ToString().ToLowerInvariant(),
                    LivingCodemapConstants.AccessibilityTagPrefix + canonicalSymbol.DeclaredAccessibility.ToString().ToLowerInvariant(),
                    LivingCodemapConstants.ProjectTagPrefix + context.ProjectName.ToLowerInvariant()
                };
                var analyzed = new AnalyzedSymbol(
                    CreateStableId(identity),
                    context.ProjectName,
                    canonicalSymbol.Name,
                    canonicalSymbol.ToDisplayString(DisplayFormat),
                    canonicalSymbol.Kind.ToString(),
                    canonicalSymbol.DeclaredAccessibility.ToString(),
                    Path.GetFullPath(context.FilePath),
                    lineSpan.StartLinePosition.Line + 1,
                    lineSpan.EndLinePosition.Line + 1,
                    canonicalSymbol.ToDisplayString(DisplayFormat),
                    canonicalSymbol.GetDocumentationCommentXml() ?? string.Empty,
                    tags);

                symbols.Add(identity, new DeclaredSymbolEntry(canonicalSymbol, analyzed));
            }
        }

        return symbols;
    }

    private static HashSet<AnalyzedSymbolEdge> CollectEdges(
        IReadOnlyList<DocumentAnalysisContext> contexts,
        IReadOnlyDictionary<string, DeclaredSymbolEntry> symbolsByIdentity,
        CancellationToken cancellationToken)
    {
        var edges = new HashSet<AnalyzedSymbolEdge>();

        foreach (var entry in symbolsByIdentity.Values)
        {
            AddTypeEdges(entry, symbolsByIdentity, edges);
            AddOverrideEdges(entry, symbolsByIdentity, edges);
        }

        foreach (var context in contexts)
        {
            foreach (var node in context.SyntaxRoot.DescendantNodes())
            {
                cancellationToken.ThrowIfCancellationRequested();
                var edgeKind = node switch
                {
                    InvocationExpressionSyntax => LivingCodemapConstants.CallsEdgeKind,
                    ObjectCreationExpressionSyntax => LivingCodemapConstants.CreatesEdgeKind,
                    MemberAccessExpressionSyntax => LivingCodemapConstants.ReferencesEdgeKind,
                    _ => null
                };
                if (edgeKind is null)
                {
                    continue;
                }

                var source = context.SemanticModel.GetEnclosingSymbol(node.SpanStart, cancellationToken);
                var targetInfo = context.SemanticModel.GetSymbolInfo(node, cancellationToken);
                var target = targetInfo.Symbol ?? targetInfo.CandidateSymbols.FirstOrDefault();
                AddEdge(source, target, edgeKind, symbolsByIdentity, edges);
            }
        }

        return edges;
    }

    private static void AddTypeEdges(
        DeclaredSymbolEntry entry,
        IReadOnlyDictionary<string, DeclaredSymbolEntry> symbolsByIdentity,
        ISet<AnalyzedSymbolEdge> edges)
    {
        if (entry.Symbol is not INamedTypeSymbol namedType)
        {
            return;
        }

        AddEdge(namedType, namedType.BaseType, LivingCodemapConstants.InheritsEdgeKind, symbolsByIdentity, edges);
        foreach (var interfaceType in namedType.Interfaces)
        {
            AddEdge(namedType, interfaceType, LivingCodemapConstants.ImplementsEdgeKind, symbolsByIdentity, edges);
        }
    }

    private static void AddOverrideEdges(
        DeclaredSymbolEntry entry,
        IReadOnlyDictionary<string, DeclaredSymbolEntry> symbolsByIdentity,
        ISet<AnalyzedSymbolEdge> edges)
    {
        switch (entry.Symbol)
        {
            case IMethodSymbol method:
                AddEdge(method, method.OverriddenMethod, LivingCodemapConstants.OverridesEdgeKind, symbolsByIdentity, edges);
                foreach (var implementedMethod in method.ExplicitInterfaceImplementations)
                {
                    AddEdge(method, implementedMethod, LivingCodemapConstants.ImplementsEdgeKind, symbolsByIdentity, edges);
                }
                break;
            case IPropertySymbol property:
                AddEdge(property, property.OverriddenProperty, LivingCodemapConstants.OverridesEdgeKind, symbolsByIdentity, edges);
                foreach (var implementedProperty in property.ExplicitInterfaceImplementations)
                {
                    AddEdge(property, implementedProperty, LivingCodemapConstants.ImplementsEdgeKind, symbolsByIdentity, edges);
                }
                break;
        }
    }

    private static void AddEdge(
        ISymbol? source,
        ISymbol? target,
        string edgeKind,
        IReadOnlyDictionary<string, DeclaredSymbolEntry> symbolsByIdentity,
        ISet<AnalyzedSymbolEdge> edges)
    {
        if (source is null || target is null)
        {
            return;
        }

        var normalizedSource = NormalizeSymbol(source);
        var normalizedTarget = NormalizeSymbol(target);
        if (!symbolsByIdentity.TryGetValue(GetIdentity(normalizedSource), out var sourceEntry) ||
            !symbolsByIdentity.TryGetValue(GetIdentity(normalizedTarget), out var targetEntry) ||
            string.Equals(sourceEntry.Analyzed.Id, targetEntry.Analyzed.Id, StringComparison.Ordinal))
        {
            return;
        }

        edges.Add(new AnalyzedSymbolEdge(sourceEntry.Analyzed.Id, targetEntry.Analyzed.Id, edgeKind));
    }

    private static ISymbol NormalizeSymbol(ISymbol symbol)
    {
        var associated = symbol is IMethodSymbol { AssociatedSymbol: not null } method
            ? method.AssociatedSymbol
            : symbol;
        return associated.OriginalDefinition;
    }

    private static string GetIdentity(ISymbol symbol)
    {
        var assemblyName = symbol.ContainingAssembly?.Identity.Name ?? LivingCodemapConstants.UnknownAssemblyName;
        return string.Join(
            LivingCodemapConstants.SymbolIdentitySeparator,
            assemblyName,
            symbol.Kind,
            symbol.ToDisplayString(DisplayFormat));
    }

    private static string CreateStableId(string identity)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes(identity));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static bool ShouldIndex(ISymbol? symbol)
    {
        if (symbol is not (INamedTypeSymbol or IMethodSymbol or IPropertySymbol or IFieldSymbol))
        {
            return false;
        }

        return symbol.DeclaredAccessibility is
            Accessibility.Public or
            Accessibility.Internal or
            Accessibility.Protected or
            Accessibility.ProtectedAndInternal or
            Accessibility.ProtectedOrInternal;
    }

    private sealed record DocumentAnalysisContext(
        string ProjectName,
        string FilePath,
        SyntaxNode SyntaxRoot,
        SemanticModel SemanticModel);

    private sealed record DeclaredSymbolEntry(
        ISymbol Symbol,
        AnalyzedSymbol Analyzed);
}
