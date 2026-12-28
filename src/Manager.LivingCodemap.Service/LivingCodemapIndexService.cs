using System.Security.Cryptography;
using LivingCodemap.Access.Contract;
using LivingCodemap.Infrastructure.Analyzers;
using LivingCodemap.Manager.Contract;

namespace LivingCodemap.Manager.Service;

public sealed class LivingCodemapIndexService(
    ISolutionSymbolIndexer symbolIndexer,
    ICodeMapStoreFactory storeFactory) : ILivingCodemapIndexService
{
    public async Task<IndexProjectResult> IndexAsync(
        IndexProjectRequest request,
        CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(request);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.SolutionPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.OutputPath);
        ArgumentException.ThrowIfNullOrWhiteSpace(request.Configuration);

        var fullSolutionPath = Path.GetFullPath(request.SolutionPath);
        var analyzedSymbols = await symbolIndexer.IndexAsync(
            fullSolutionPath,
            request.Configuration,
            cancellationToken);

        var indexedAtUtc = DateTimeOffset.UtcNow;
        var documents = await CreateDocumentsAsync(analyzedSymbols, indexedAtUtc, cancellationToken);
        var symbols = analyzedSymbols
            .Select(symbol => new CodeSymbolDto(
                symbol.ProjectName,
                symbol.Name,
                symbol.FullyQualifiedName,
                symbol.Kind,
                symbol.FilePath,
                symbol.StartLine,
                symbol.EndLine,
                symbol.Signature,
                symbol.Documentation))
            .ToArray();

        var snapshot = new CodeMapSnapshotDto(
            SchemaVersion: 1,
            IndexedAtUtc: indexedAtUtc,
            SolutionPath: fullSolutionPath,
            Documents: documents,
            Symbols: symbols);

        var store = storeFactory.Create(request.OutputPath);
        await store.SaveAsync(snapshot, cancellationToken);

        return new IndexProjectResult(request.OutputPath, symbols.Length, documents.Count);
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
