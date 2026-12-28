namespace LivingCodemap.Engine.Analysis.Contract;

public sealed record AnalyzedSymbol(
    string Id,
    string ProjectName,
    string Name,
    string FullyQualifiedName,
    string Kind,
    string Accessibility,
    string FilePath,
    int StartLine,
    int EndLine,
    string Signature,
    string Documentation,
    IReadOnlyList<string> Tags);

public sealed record AnalyzedSymbolEdge(
    string SourceSymbolId,
    string TargetSymbolId,
    string Kind);

public sealed record SolutionAnalysisResult(
    IReadOnlyList<AnalyzedSymbol> Symbols,
    IReadOnlyList<AnalyzedSymbolEdge> Edges);
