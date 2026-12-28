namespace LivingCodemap.Engine.Analysis.Contract;

public interface ISolutionAnalyzer
{
    Task<SolutionAnalysisResult> AnalyzeAsync(
        string solutionPath,
        string configuration,
        CancellationToken cancellationToken);
}
