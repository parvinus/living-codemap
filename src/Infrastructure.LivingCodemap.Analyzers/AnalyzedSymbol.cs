namespace LivingCodemap.Infrastructure.Analyzers;

public sealed record AnalyzedSymbol(
    string ProjectName,
    string Name,
    string FullyQualifiedName,
    string Kind,
    string FilePath,
    int StartLine,
    int EndLine,
    string Signature,
    string Documentation);
