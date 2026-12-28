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
