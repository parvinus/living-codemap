namespace LivingCodemap.Manager.Contract;

public sealed record IndexProjectRequest(
    string SolutionPath,
    string OutputPath,
    string Configuration);

public sealed record IndexProjectResult(
    string OutputPath,
    int SymbolCount,
    int DocumentCount);

public interface ILivingCodemapIndexService
{
    Task<IndexProjectResult> IndexAsync(
        IndexProjectRequest request,
        CancellationToken cancellationToken);
}
