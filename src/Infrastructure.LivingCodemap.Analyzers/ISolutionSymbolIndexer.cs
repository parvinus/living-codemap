namespace LivingCodemap.Infrastructure.Analyzers;

public interface ISolutionSymbolIndexer
{
    Task<IReadOnlyList<AnalyzedSymbol>> IndexAsync(
        string solutionPath,
        string configuration,
        CancellationToken cancellationToken);
}
