using System.Security.Cryptography;
using LivingCodemap.Access.Contract;
using LivingCodemap.Engine.Analysis.Contract;
using LivingCodemap.Infrastructure.Definitions;
using LivingCodemap.Manager.Contract;

namespace LivingCodemap.Manager.Service;

public sealed class LivingCodemapService(
    ISolutionAnalyzer solutionAnalyzer,
    ITextEmbeddingGenerator embeddingGenerator,
    ICodeMapStoreFactory storeFactory) : ILivingCodemapService
{
    public async Task<IndexProjectResult> IndexAsync(
        IndexProjectRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SolutionPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Configuration);
        ValidateStore(request.Store);

        var fullSolutionPath = Path.GetFullPath(request.SolutionPath);
        var analysis = await solutionAnalyzer.AnalyzeAsync(
            fullSolutionPath,
            request.Configuration,
            cancellationToken);

        var indexedAtUtc = DateTimeOffset.UtcNow;
        var documents = await CreateDocumentsAsync(analysis.Symbols, indexedAtUtc, cancellationToken);
        var symbols = analysis.Symbols
            .Select(symbol => new CodeSymbolDto(
                symbol.Id,
                symbol.ProjectName,
                symbol.Name,
                symbol.FullyQualifiedName,
                symbol.Kind,
                symbol.Accessibility,
                symbol.FilePath,
                symbol.StartLine,
                symbol.EndLine,
                symbol.Signature,
                symbol.Documentation,
                embeddingGenerator.Generate(CreateEmbeddingText(symbol)),
                symbol.Tags))
            .ToArray();
        var edges = analysis.Edges
            .Select(edge => new CodeSymbolEdgeDto(
                edge.SourceSymbolId,
                edge.TargetSymbolId,
                edge.Kind))
            .ToArray();

        var snapshot = new CodeMapSnapshotDto(
            LivingCodemapConstants.SchemaVersion,
            indexedAtUtc,
            fullSolutionPath,
            documents,
            symbols,
            edges);

        var store = storeFactory.Create(request.Store);
        await store.SaveAsync(snapshot, cancellationToken);

        return new IndexProjectResult(
            request.Store.Location,
            request.Store.Provider,
            symbols.Length,
            documents.Count,
            edges.Length);
    }

    public async Task<QueryCodeMapResult> QueryAsync(
        QueryCodeMapRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Text);
        ValidateStore(request.Store);
        if (request.Limit is < LivingCodemapConstants.MinimumQueryLimit or > LivingCodemapConstants.MaximumQueryLimit)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                $"The query limit must be between {LivingCodemapConstants.MinimumQueryLimit} and {LivingCodemapConstants.MaximumQueryLimit}.");
        }

        var embedding = embeddingGenerator.Generate(request.Text);
        var store = storeFactory.Create(request.Store);
        var hits = await store.SearchAsync(embedding, request.Limit, cancellationToken);
        var candidates = hits
            .Select(hit => new QueryCodeMapCandidate(
                hit.Symbol.Id,
                hit.Symbol.FullyQualifiedName,
                hit.Symbol.Kind,
                hit.Symbol.FilePath,
                hit.Symbol.StartLine,
                hit.Symbol.EndLine,
                hit.Similarity,
                hit.Symbol.Tags,
                hit.Relations))
            .ToArray();

        return new QueryCodeMapResult(GetRecommendation(candidates), candidates);
    }

    public async Task<CodeMapStatusResult> GetStatusAsync(
        CodeMapStatusRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ValidateStore(request.Store);

        var store = storeFactory.Create(request.Store);
        var snapshot = await store.LoadAsync(cancellationToken);
        var staleDocumentCount = 0;
        var missingDocumentCount = 0;
        foreach (var document in snapshot.Documents)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!File.Exists(document.FilePath))
            {
                missingDocumentCount++;
                continue;
            }

            await using var stream = File.OpenRead(document.FilePath);
            var currentHash = Convert.ToHexString(await SHA256.HashDataAsync(stream, cancellationToken));
            if (!string.Equals(currentHash, document.Sha256, StringComparison.Ordinal))
            {
                staleDocumentCount++;
            }
        }

        return new CodeMapStatusResult(
            snapshot.SolutionPath,
            snapshot.IndexedAtUtc,
            snapshot.Symbols.Count,
            snapshot.Edges.Count,
            snapshot.Documents.Count,
            staleDocumentCount,
            missingDocumentCount);
    }

    private static string CreateEmbeddingText(AnalyzedSymbol symbol)
    {
        return string.Join(
            Environment.NewLine,
            symbol.FullyQualifiedName,
            symbol.Signature,
            symbol.Documentation,
            string.Join(' ', symbol.Tags));
    }

    private static string GetRecommendation(IReadOnlyList<QueryCodeMapCandidate> candidates)
    {
        if (candidates.Count == 0 || candidates[0].Similarity < LivingCodemapConstants.ExtendExistingThreshold)
        {
            return LivingCodemapConstants.WriteNewRecommendation;
        }

        return candidates[0].Similarity >= LivingCodemapConstants.ReuseExactThreshold
            ? LivingCodemapConstants.ReuseExactRecommendation
            : LivingCodemapConstants.ExtendExistingRecommendation;
    }

    private static void ValidateStore(CodeMapStoreOptions store)
    {
        ArgumentNullException.ThrowIfNull(store);
        ArgumentException.ThrowIfNullOrWhiteSpace(store.Provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(store.Location);
    }

    private static async Task<IReadOnlyList<CodeMapDocumentDto>> CreateDocumentsAsync(
        IReadOnlyList<AnalyzedSymbol> symbols,
        DateTimeOffset indexedAtUtc,
        CancellationToken cancellationToken)
    {
        var documents = new List<CodeMapDocumentDto>();
        foreach (var filePath in symbols.Select(symbol => symbol.FilePath).Distinct(StringComparer.OrdinalIgnoreCase))
        {
            cancellationToken.ThrowIfCancellationRequested();
            await using var stream = File.OpenRead(filePath);
            var hash = await SHA256.HashDataAsync(stream, cancellationToken);
            documents.Add(new CodeMapDocumentDto(filePath, Convert.ToHexString(hash), indexedAtUtc));
        }

        return documents;
    }
}
