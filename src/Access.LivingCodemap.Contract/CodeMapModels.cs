namespace LivingCodemap.Access.Contract;

public sealed record CodeSymbolDto(
    string ProjectName,
    string Name,
    string FullyQualifiedName,
    string Kind,
    string FilePath,
    int StartLine,
    int EndLine,
    string Signature,
    string Documentation);

public sealed record CodeMapDocumentDto(
    string FilePath,
    string Sha256,
    DateTimeOffset IndexedAtUtc);

public sealed record CodeMapSnapshotDto(
    int SchemaVersion,
    DateTimeOffset IndexedAtUtc,
    string SolutionPath,
    IReadOnlyList<CodeMapDocumentDto> Documents,
    IReadOnlyList<CodeSymbolDto> Symbols);
