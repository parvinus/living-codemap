using System.Text.Json;
using LivingCodemap.Access.Contract;
using LivingCodemap.Infrastructure.Definitions;

namespace LivingCodemap.Access.Service;

public sealed class CodeMapStoreFactory() : ICodeMapStoreFactory
{
    public ICodeMapStore Create(CodeMapStoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Provider);
        ArgumentException.ThrowIfNullOrWhiteSpace(options.Location);

        return options.Provider.ToLowerInvariant() switch
        {
            LivingCodemapConstants.FileStoreProvider => new FileCodeMapStore(options.Location),
            LivingCodemapConstants.PostgresStoreProvider => new PostgresCodeMapStore(options.Location),
            _ => throw new ArgumentException($"Unsupported codemap provider: {options.Provider}", nameof(options))
        };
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

    public async Task<CodeMapSnapshotDto> LoadAsync(CancellationToken cancellationToken)
    {
        var fullOutputPath = Path.GetFullPath(outputPath);
        if (!File.Exists(fullOutputPath))
        {
            throw new FileNotFoundException(LivingCodemapConstants.StoreNotFoundMessage, fullOutputPath);
        }

        await using var stream = File.OpenRead(fullOutputPath);
        return await JsonSerializer.DeserializeAsync<CodeMapSnapshotDto>(
            stream,
            SerializerOptions,
            cancellationToken)
            ?? throw new InvalidDataException("The codemap file does not contain a valid snapshot.");
    }

    public async Task<IReadOnlyList<CodeMapSearchHitDto>> SearchAsync(
        IReadOnlyList<float> embedding,
        int limit,
        CancellationToken cancellationToken)
    {
        var snapshot = await LoadAsync(cancellationToken);
        var relationsBySymbol = CreateRelationLookup(snapshot);

        return snapshot.Symbols
            .Select(symbol => new CodeMapSearchHitDto(
                symbol,
                CalculateCosineSimilarity(embedding, symbol.Embedding),
                relationsBySymbol.GetValueOrDefault(symbol.Id) ?? []))
            .OrderByDescending(hit => hit.Similarity)
            .ThenBy(hit => hit.Symbol.FullyQualifiedName, StringComparer.Ordinal)
            .Take(limit)
            .ToArray();
    }

    private static Dictionary<string, IReadOnlyList<CodeSymbolRelationDto>> CreateRelationLookup(
        CodeMapSnapshotDto snapshot)
    {
        var symbolsById = snapshot.Symbols.ToDictionary(symbol => symbol.Id, StringComparer.Ordinal);
        var relations = new Dictionary<string, List<CodeSymbolRelationDto>>(StringComparer.Ordinal);

        foreach (var edge in snapshot.Edges)
        {
            AddRelation(edge.SourceSymbolId, edge.TargetSymbolId, edge.Kind, symbolsById, relations);
            AddRelation(edge.TargetSymbolId, edge.SourceSymbolId, edge.Kind, symbolsById, relations);
        }

        return relations.ToDictionary(
            pair => pair.Key,
            pair => (IReadOnlyList<CodeSymbolRelationDto>)pair.Value,
            StringComparer.Ordinal);
    }

    private static void AddRelation(
        string ownerId,
        string relatedId,
        string kind,
        IReadOnlyDictionary<string, CodeSymbolDto> symbolsById,
        IDictionary<string, List<CodeSymbolRelationDto>> relations)
    {
        if (!symbolsById.TryGetValue(relatedId, out var relatedSymbol))
        {
            return;
        }

        if (!relations.TryGetValue(ownerId, out var symbolRelations))
        {
            symbolRelations = [];
            relations.Add(ownerId, symbolRelations);
        }

        symbolRelations.Add(new CodeSymbolRelationDto(kind, relatedId, relatedSymbol.FullyQualifiedName));
    }

    private static double CalculateCosineSimilarity(
        IReadOnlyList<float> left,
        IReadOnlyList<float> right)
    {
        if (left.Count != right.Count)
        {
            throw new InvalidDataException("The query and symbol embeddings have different dimensions.");
        }

        double dotProduct = 0;
        double leftMagnitude = 0;
        double rightMagnitude = 0;
        for (var index = 0; index < left.Count; index++)
        {
            dotProduct += left[index] * right[index];
            leftMagnitude += left[index] * left[index];
            rightMagnitude += right[index] * right[index];
        }

        var denominator = Math.Sqrt(leftMagnitude) * Math.Sqrt(rightMagnitude);
        return denominator <= double.Epsilon ? 0 : dotProduct / denominator;
    }
}
