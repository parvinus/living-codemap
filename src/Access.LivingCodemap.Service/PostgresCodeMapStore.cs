using System.Globalization;
using LivingCodemap.Access.Contract;
using LivingCodemap.Infrastructure.Definitions;
using Npgsql;
using Pgvector;
using Pgvector.Npgsql;

namespace LivingCodemap.Access.Service;

internal sealed class PostgresCodeMapStore(string connectionString) : ICodeMapStore
{
    public async Task SaveAsync(CodeMapSnapshotDto snapshot, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(snapshot);

        await using var dataSource = CreateDataSource();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(cancellationToken);

        await ExecuteNonQueryAsync(
            CodeMapSqlDefinitions.ClearSnapshot,
            connection,
            transaction,
            cancellationToken);
        await InsertMetadataAsync(snapshot, connection, transaction, cancellationToken);

        foreach (var document in snapshot.Documents)
        {
            await using var command = new NpgsqlCommand(
                CodeMapSqlDefinitions.InsertDocument,
                connection,
                transaction);
            command.Parameters.AddWithValue("file_path", document.FilePath);
            command.Parameters.AddWithValue("sha256", document.Sha256);
            command.Parameters.AddWithValue("indexed_at_utc", document.IndexedAtUtc);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        foreach (var symbol in snapshot.Symbols)
        {
            await using var command = new NpgsqlCommand(
                CodeMapSqlDefinitions.InsertSymbol,
                connection,
                transaction);
            command.Parameters.AddWithValue("id", symbol.Id);
            command.Parameters.AddWithValue("project_name", symbol.ProjectName);
            command.Parameters.AddWithValue("name", symbol.Name);
            command.Parameters.AddWithValue("fully_qualified_name", symbol.FullyQualifiedName);
            command.Parameters.AddWithValue("kind", symbol.Kind);
            command.Parameters.AddWithValue("accessibility", symbol.Accessibility);
            command.Parameters.AddWithValue("file_path", symbol.FilePath);
            command.Parameters.AddWithValue("start_line", symbol.StartLine);
            command.Parameters.AddWithValue("end_line", symbol.EndLine);
            command.Parameters.AddWithValue("signature", symbol.Signature);
            command.Parameters.AddWithValue("documentation", symbol.Documentation);
            command.Parameters.AddWithValue("embedding", new Vector(symbol.Embedding.ToArray()));
            await command.ExecuteNonQueryAsync(cancellationToken);

            foreach (var tag in symbol.Tags)
            {
                await using var tagCommand = new NpgsqlCommand(
                    CodeMapSqlDefinitions.InsertTag,
                    connection,
                    transaction);
                tagCommand.Parameters.AddWithValue("symbol_id", symbol.Id);
                tagCommand.Parameters.AddWithValue("tag", tag);
                await tagCommand.ExecuteNonQueryAsync(cancellationToken);
            }
        }

        foreach (var edge in snapshot.Edges)
        {
            await using var command = new NpgsqlCommand(
                CodeMapSqlDefinitions.InsertEdge,
                connection,
                transaction);
            command.Parameters.AddWithValue("source_symbol_id", edge.SourceSymbolId);
            command.Parameters.AddWithValue("target_symbol_id", edge.TargetSymbolId);
            command.Parameters.AddWithValue("kind", edge.Kind);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<CodeMapSnapshotDto> LoadAsync(CancellationToken cancellationToken)
    {
        await using var dataSource = CreateDataSource();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        var metadata = await LoadMetadataAsync(connection, cancellationToken);
        if (!metadata.TryGetValue(LivingCodemapConstants.SchemaVersionMetadataKey, out var schemaVersionText))
        {
            throw new InvalidOperationException(LivingCodemapConstants.StoreNotFoundMessage);
        }

        var documents = await LoadDocumentsAsync(connection, cancellationToken);
        var symbols = await LoadSymbolsAsync(connection, cancellationToken);
        var edges = await LoadEdgesAsync(connection, cancellationToken);

        return new CodeMapSnapshotDto(
            int.Parse(schemaVersionText, CultureInfo.InvariantCulture),
            DateTimeOffset.Parse(
                metadata[LivingCodemapConstants.IndexedAtMetadataKey],
                CultureInfo.InvariantCulture,
                DateTimeStyles.RoundtripKind),
            metadata[LivingCodemapConstants.SolutionPathMetadataKey],
            documents,
            symbols,
            edges);
    }

    public async Task<IReadOnlyList<CodeMapSearchHitDto>> SearchAsync(
        IReadOnlyList<float> embedding,
        int limit,
        CancellationToken cancellationToken)
    {
        await using var dataSource = CreateDataSource();
        await using var connection = await dataSource.OpenConnectionAsync(cancellationToken);
        await EnsureSchemaAsync(connection, cancellationToken);

        var hits = new List<CodeMapSearchHitDto>();
        await using var command = new NpgsqlCommand(CodeMapSqlDefinitions.SearchSymbols, connection);
        command.Parameters.AddWithValue("embedding", new Vector(embedding.ToArray()));
        command.Parameters.AddWithValue("limit", limit);

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            var symbol = new CodeSymbolDto(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetInt32(7),
                reader.GetInt32(8),
                reader.GetString(9),
                reader.GetString(10),
                [],
                reader.GetFieldValue<string[]>(12));
            hits.Add(new CodeMapSearchHitDto(symbol, reader.GetDouble(11), []));
        }

        await reader.CloseAsync();
        var hydratedHits = new List<CodeMapSearchHitDto>(hits.Count);
        foreach (var hit in hits)
        {
            var relations = await LoadRelationsAsync(connection, hit.Symbol.Id, cancellationToken);
            hydratedHits.Add(hit with { Relations = relations });
        }

        return hydratedHits;
    }

    private NpgsqlDataSource CreateDataSource()
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        var connectionBuilder = new NpgsqlConnectionStringBuilder(connectionString);
        EnsureLocalHost(connectionBuilder.Host);

        var dataSourceBuilder = new NpgsqlDataSourceBuilder(connectionBuilder.ConnectionString);
        dataSourceBuilder.UseVector();
        return dataSourceBuilder.Build();
    }

    private static void EnsureLocalHost(string? host)
    {
        var hosts = string.IsNullOrWhiteSpace(host)
            ? ["localhost"]
            : host.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (hosts.Any(candidate => candidate is not ("localhost" or "127.0.0.1" or "::1")))
        {
            throw new InvalidOperationException(LivingCodemapConstants.LocalPostgresRequiredMessage);
        }
    }

    private static async Task EnsureSchemaAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        await ExecuteNonQueryAsync(
            CodeMapSqlDefinitions.EnsureSchema,
            connection,
            transaction: null,
            cancellationToken);
    }

    private static async Task ExecuteNonQueryAsync(
        string sql,
        NpgsqlConnection connection,
        NpgsqlTransaction? transaction,
        CancellationToken cancellationToken)
    {
        await using var command = new NpgsqlCommand(sql, connection, transaction);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task InsertMetadataAsync(
        CodeMapSnapshotDto snapshot,
        NpgsqlConnection connection,
        NpgsqlTransaction transaction,
        CancellationToken cancellationToken)
    {
        var metadata = new Dictionary<string, string>(StringComparer.Ordinal)
        {
            [LivingCodemapConstants.SchemaVersionMetadataKey] = snapshot.SchemaVersion.ToString(CultureInfo.InvariantCulture),
            [LivingCodemapConstants.IndexedAtMetadataKey] = snapshot.IndexedAtUtc.ToString("O", CultureInfo.InvariantCulture),
            [LivingCodemapConstants.SolutionPathMetadataKey] = snapshot.SolutionPath
        };

        foreach (var pair in metadata)
        {
            await using var command = new NpgsqlCommand(
                CodeMapSqlDefinitions.InsertMetadata,
                connection,
                transaction);
            command.Parameters.AddWithValue("key", pair.Key);
            command.Parameters.AddWithValue("value", pair.Value);
            await command.ExecuteNonQueryAsync(cancellationToken);
        }
    }

    private static async Task<Dictionary<string, string>> LoadMetadataAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        var metadata = new Dictionary<string, string>(StringComparer.Ordinal);
        await using var command = new NpgsqlCommand(CodeMapSqlDefinitions.SelectMetadata, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            metadata.Add(reader.GetString(0), reader.GetString(1));
        }

        return metadata;
    }

    private static async Task<IReadOnlyList<CodeMapDocumentDto>> LoadDocumentsAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        var documents = new List<CodeMapDocumentDto>();
        await using var command = new NpgsqlCommand(CodeMapSqlDefinitions.SelectDocuments, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            documents.Add(new CodeMapDocumentDto(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetFieldValue<DateTimeOffset>(2)));
        }

        return documents;
    }

    private static async Task<IReadOnlyList<CodeSymbolDto>> LoadSymbolsAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        var symbols = new List<CodeSymbolDto>();
        await using var command = new NpgsqlCommand(CodeMapSqlDefinitions.SelectSymbols, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            symbols.Add(new CodeSymbolDto(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2),
                reader.GetString(3),
                reader.GetString(4),
                reader.GetString(5),
                reader.GetString(6),
                reader.GetInt32(7),
                reader.GetInt32(8),
                reader.GetString(9),
                reader.GetString(10),
                reader.GetFieldValue<Vector>(11).ToArray(),
                reader.GetFieldValue<string[]>(12)));
        }

        return symbols;
    }

    private static async Task<IReadOnlyList<CodeSymbolEdgeDto>> LoadEdgesAsync(
        NpgsqlConnection connection,
        CancellationToken cancellationToken)
    {
        var edges = new List<CodeSymbolEdgeDto>();
        await using var command = new NpgsqlCommand(CodeMapSqlDefinitions.SelectEdges, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            edges.Add(new CodeSymbolEdgeDto(reader.GetString(0), reader.GetString(1), reader.GetString(2)));
        }

        return edges;
    }

    private static async Task<IReadOnlyList<CodeSymbolRelationDto>> LoadRelationsAsync(
        NpgsqlConnection connection,
        string symbolId,
        CancellationToken cancellationToken)
    {
        var relations = new List<CodeSymbolRelationDto>();
        await using var command = new NpgsqlCommand(CodeMapSqlDefinitions.SelectRelations, connection);
        command.Parameters.AddWithValue("symbol_id", symbolId);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            relations.Add(new CodeSymbolRelationDto(
                reader.GetString(0),
                reader.GetString(1),
                reader.GetString(2)));
        }

        return relations;
    }
}
