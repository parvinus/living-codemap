namespace LivingCodemap.Access.Contract;

public interface ICodeMapStore
{
    Task SaveAsync(CodeMapSnapshotDto snapshot, CancellationToken cancellationToken);
}

public interface ICodeMapStoreFactory
{
    ICodeMapStore Create(string outputPath);
}
