using System.Text.Json;
using LivingCodemap.Access.Contract;
using LivingCodemap.Infrastructure.Definitions;

namespace LivingCodemap.Access.Service;

public sealed class FileCodeMapStoreFactory() : ICodeMapStoreFactory
{
    public ICodeMapStore Create(string outputPath)
    {
        return new FileCodeMapStore(outputPath);
    }
}

internal sealed class FileCodeMapStore(string outputPath) : ICodeMapStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true
    };

    public async Task SaveAsync(CodeMapSnapshotDto snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentException.ThrowIfNullOrWhiteSpace(outputPath);

        var fullOutputPath = Path.GetFullPath(outputPath);
        var outputDirectory = Path.GetDirectoryName(fullOutputPath);
        if (string.IsNullOrWhiteSpace(outputDirectory))
        {
            throw new InvalidOperationException("The codemap output directory could not be resolved.");
        }

        Directory.CreateDirectory(outputDirectory);
        var temporaryPath = fullOutputPath + LivingCodemapConstants.TemporaryFileSuffix;

        await using (var stream = File.Create(temporaryPath))
        {
            await JsonSerializer.SerializeAsync(stream, snapshot, SerializerOptions, cancellationToken);
        }

        File.Move(temporaryPath, fullOutputPath, true);
    }
}
