namespace LivingCodemap.Access.Contract;

public sealed record CodeSymbolDto(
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
    IReadOnlyList<float> Embedding,
    IReadOnlyList<string> Tags);

public sealed record CodeSymbolEdgeDto(
    string SourceSymbolId,
    string TargetSymbolId,
    string Kind);

public sealed record CodeMapDocumentDto(
    string FilePath,
    string Sha256,
    DateTimeOffset IndexedAtUtc);

public sealed record CodeMapSnapshotDto(
    int SchemaVersion,
    DateTimeOffset IndexedAtUtc,
    string SolutionPath,
    IReadOnlyList<CodeMapDocumentDto> Documents,
    IReadOnlyList<CodeSymbolDto> Symbols,
    IReadOnlyList<CodeSymbolEdgeDto> Edges);

public sealed record CodeSymbolRelationDto(
    string Kind,
    string SymbolId,
    string FullyQualifiedName);

public sealed record CodeMapSearchHitDto(
    CodeSymbolDto Symbol,
    double Similarity,
    IReadOnlyList<CodeSymbolRelationDto> Relations);

public sealed record CodeMapStoreOptions(
    string Provider,
    string Location);
