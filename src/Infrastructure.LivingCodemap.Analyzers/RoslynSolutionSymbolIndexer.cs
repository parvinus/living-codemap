using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.MSBuild;
using LivingCodemap.Infrastructure.Definitions;

namespace LivingCodemap.Infrastructure.Analyzers;

public sealed class RoslynSolutionSymbolIndexer() : ISolutionSymbolIndexer
{
    public async Task<IReadOnlyList<AnalyzedSymbol>> IndexAsync(
        string solutionPath,
        string configuration,
        CancellationToken cancellationToken)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(solutionPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(configuration);

        var fullSolutionPath = Path.GetFullPath(solutionPath);
        if (!File.Exists(fullSolutionPath))
        {
            throw new FileNotFoundException("The solution file was not found.", fullSolutionPath);
        }

        if (!MSBuildLocator.IsRegistered)
        {
            MSBuildLocator.RegisterDefaults();
        }

        using var workspace = MSBuildWorkspace.Create(new Dictionary<string, string>
        {
            ["Configuration"] = configuration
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

        var symbols = new Dictionary<string, AnalyzedSymbol>(StringComparer.Ordinal);
        foreach (var project in solution.Projects)
        {
            cancellationToken.ThrowIfCancellationRequested();

            foreach (var document in project.Documents)
            {
                cancellationToken.ThrowIfCancellationRequested();

                if (string.IsNullOrWhiteSpace(document.FilePath) || !File.Exists(document.FilePath))
                {
                    continue;
                }

                var syntaxRoot = await document.GetSyntaxRootAsync(cancellationToken);
                var semanticModel = await document.GetSemanticModelAsync(cancellationToken);
                if (syntaxRoot is null || semanticModel is null)
                {
                    continue;
                }

                foreach (var node in syntaxRoot.DescendantNodesAndSelf())
                {
                    cancellationToken.ThrowIfCancellationRequested();

                    var symbol = semanticModel.GetDeclaredSymbol(node, cancellationToken);
                    if (!ShouldIndex(symbol))
                    {
                        continue;
                    }

                    var lineSpan = syntaxRoot.SyntaxTree.GetLineSpan(node.Span);
                    var analyzedSymbol = new AnalyzedSymbol(
                        project.Name,
                        symbol!.Name,
                        symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),
                        symbol.Kind.ToString(),
                        document.FilePath,
                        lineSpan.StartLinePosition.Line + 1,
                        lineSpan.EndLinePosition.Line + 1,
                        symbol.ToDisplayString(SymbolDisplayFormat.CSharpErrorMessageFormat),
                        symbol.GetDocumentationCommentXml() ?? string.Empty);

                    var key = string.Join("|", analyzedSymbol.FullyQualifiedName, analyzedSymbol.FilePath, analyzedSymbol.StartLine);
                    symbols.TryAdd(key, analyzedSymbol);
                }
            }
        }

        return symbols.Values.ToArray();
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
}
