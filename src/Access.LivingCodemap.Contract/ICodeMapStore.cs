namespace LivingCodemap.Access.Contract;

public interface ICodeMapStore
{
    Task SaveAsync(CodeMapSnapshotDto snapshot, CancellationToken cancellationToken);

    Task<CodeMapSnapshotDto> LoadAsync(CancellationToken cancellationToken);

    Task<IReadOnlyList<CodeMapSearchHitDto>> SearchAsync(
        IReadOnlyList<float> embedding,
        int limit,
        CancellationToken cancellationToken);
}

public interface ICodeMapStoreFactory
{
    ICodeMapStore Create(CodeMapStoreOptions options);
}
