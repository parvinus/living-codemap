namespace LivingCodemap.Infrastructure.Definitions;

public static class CodeMapSqlDefinitions
{
    public const string EnsureSchema = """
        CREATE EXTENSION IF NOT EXISTS vector;

        CREATE TABLE IF NOT EXISTS codemap_metadata (
            key text PRIMARY KEY,
            value text NOT NULL
        );

        CREATE TABLE IF NOT EXISTS codemap_documents (
            file_path text PRIMARY KEY,
            sha256 text NOT NULL,
            indexed_at_utc timestamptz NOT NULL
        );

        CREATE TABLE IF NOT EXISTS code_symbols (
            id text PRIMARY KEY,
            project_name text NOT NULL,
            name text NOT NULL,
            fully_qualified_name text NOT NULL,
            kind text NOT NULL,
            accessibility text NOT NULL,
            file_path text NOT NULL,
            start_line integer NOT NULL,
            end_line integer NOT NULL,
            signature text NOT NULL,
            documentation text NOT NULL,
            embedding vector(384) NOT NULL
        );

        CREATE TABLE IF NOT EXISTS code_symbol_edges (
            source_symbol_id text NOT NULL REFERENCES code_symbols(id) ON DELETE CASCADE,
            target_symbol_id text NOT NULL REFERENCES code_symbols(id) ON DELETE CASCADE,
            kind text NOT NULL,
            PRIMARY KEY (source_symbol_id, target_symbol_id, kind)
        );

        CREATE TABLE IF NOT EXISTS code_symbol_tags (
            symbol_id text NOT NULL REFERENCES code_symbols(id) ON DELETE CASCADE,
            tag text NOT NULL,
            PRIMARY KEY (symbol_id, tag)
        );

        CREATE INDEX IF NOT EXISTS ix_code_symbols_embedding_hnsw
            ON code_symbols USING hnsw (embedding vector_cosine_ops);
        """;

    public const string ClearSnapshot = """
        DELETE FROM code_symbol_edges;
        DELETE FROM code_symbol_tags;
        DELETE FROM code_symbols;
        DELETE FROM codemap_documents;
        DELETE FROM codemap_metadata;
        """;

    public const string InsertMetadata = """
        INSERT INTO codemap_metadata (key, value) VALUES (@key, @value);
        """;

    public const string InsertDocument = """
        INSERT INTO codemap_documents (file_path, sha256, indexed_at_utc)
        VALUES (@file_path, @sha256, @indexed_at_utc);
        """;

    public const string InsertSymbol = """
        INSERT INTO code_symbols (
            id, project_name, name, fully_qualified_name, kind, accessibility,
            file_path, start_line, end_line, signature, documentation, embedding)
        VALUES (
            @id, @project_name, @name, @fully_qualified_name, @kind, @accessibility,
            @file_path, @start_line, @end_line, @signature, @documentation, @embedding);
        """;

    public const string InsertEdge = """
        INSERT INTO code_symbol_edges (source_symbol_id, target_symbol_id, kind)
        VALUES (@source_symbol_id, @target_symbol_id, @kind)
        ON CONFLICT DO NOTHING;
        """;

    public const string InsertTag = """
        INSERT INTO code_symbol_tags (symbol_id, tag)
        VALUES (@symbol_id, @tag)
        ON CONFLICT DO NOTHING;
        """;

    public const string SearchSymbols = """
        SELECT
            symbol.id,
            symbol.project_name,
            symbol.name,
            symbol.fully_qualified_name,
            symbol.kind,
            symbol.accessibility,
            symbol.file_path,
            symbol.start_line,
            symbol.end_line,
            symbol.signature,
            symbol.documentation,
            1 - (symbol.embedding <=> @embedding) AS score,
            COALESCE(array_agg(tag.tag) FILTER (WHERE tag.tag IS NOT NULL), ARRAY[]::text[]) AS tags
        FROM code_symbols AS symbol
        LEFT JOIN code_symbol_tags AS tag ON tag.symbol_id = symbol.id
        GROUP BY symbol.id
        ORDER BY symbol.embedding <=> @embedding
        LIMIT @limit;
        """;

    public const string SelectRelations = """
        SELECT edge.kind, related.id, related.fully_qualified_name
        FROM code_symbol_edges AS edge
        JOIN code_symbols AS related
          ON related.id = CASE
              WHEN edge.source_symbol_id = @symbol_id THEN edge.target_symbol_id
              ELSE edge.source_symbol_id
          END
        WHERE edge.source_symbol_id = @symbol_id OR edge.target_symbol_id = @symbol_id
        ORDER BY edge.kind, related.fully_qualified_name;
        """;

    public const string SelectMetadata = "SELECT key, value FROM codemap_metadata;";

    public const string SelectDocuments = """
        SELECT file_path, sha256, indexed_at_utc
        FROM codemap_documents
        ORDER BY file_path;
        """;

    public const string SelectSymbols = """
        SELECT
            symbol.id, symbol.project_name, symbol.name, symbol.fully_qualified_name,
            symbol.kind, symbol.accessibility, symbol.file_path, symbol.start_line,
            symbol.end_line, symbol.signature, symbol.documentation, symbol.embedding,
            COALESCE(array_agg(tag.tag) FILTER (WHERE tag.tag IS NOT NULL), ARRAY[]::text[]) AS tags
        FROM code_symbols AS symbol
        LEFT JOIN code_symbol_tags AS tag ON tag.symbol_id = symbol.id
        GROUP BY symbol.id
        ORDER BY symbol.id;
        """;

    public const string SelectEdges = """
        SELECT source_symbol_id, target_symbol_id, kind
        FROM code_symbol_edges
        ORDER BY source_symbol_id, target_symbol_id, kind;
        """;
}
