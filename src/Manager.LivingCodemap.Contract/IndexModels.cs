using LivingCodemap.Access.Contract;

namespace LivingCodemap.Manager.Contract;

public sealed record IndexProjectRequest(
    string SolutionPath,
    CodeMapStoreOptions Store,
    string Configuration);

public sealed record IndexProjectResult(
    string StoreLocation,
    string StoreProvider,
    int SymbolCount,
    int DocumentCount,
    int EdgeCount);

public sealed record QueryCodeMapRequest(
    string Text,
    CodeMapStoreOptions Store,
    int Limit);

public sealed record QueryCodeMapCandidate(
    string SymbolId,
    string FullyQualifiedName,
    string Kind,
    string FilePath,
    int StartLine,
    int EndLine,
    double Similarity,
    IReadOnlyList<string> Tags,
    IReadOnlyList<CodeSymbolRelationDto> Relations);

public sealed record QueryCodeMapResult(
    string Recommendation,
    IReadOnlyList<QueryCodeMapCandidate> Candidates);

public sealed record CodeMapStatusRequest(
    CodeMapStoreOptions Store);

public sealed record CodeMapStatusResult(
    string SolutionPath,
    DateTimeOffset IndexedAtUtc,
    int SymbolCount,
    int EdgeCount,
    int DocumentCount,
    int StaleDocumentCount,
    int MissingDocumentCount);

public interface ILivingCodemapService
{
    Task<IndexProjectResult> IndexAsync(
        IndexProjectRequest request,
        CancellationToken cancellationToken);

    Task<QueryCodeMapResult> QueryAsync(
        QueryCodeMapRequest request,
        CancellationToken cancellationToken);

    Task<CodeMapStatusResult> GetStatusAsync(
        CodeMapStatusRequest request,
        CancellationToken cancellationToken);
}
