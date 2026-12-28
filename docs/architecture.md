# Living Codemap architecture

Living Codemap uses Volatility-Based Decomposition.

## Components

- `Client.LivingCodemap.Cli` parses commands and displays results.
- `Manager.LivingCodemap.Contract` defines index, query, and status requests and results.
- `Manager.LivingCodemap.Service` coordinates analysis, embeddings, storage, and freshness checks.
- `Engine.LivingCodemap.Analysis.Contract` defines source-analysis and embedding contracts.
- `Engine.LivingCodemap.Analysis.Service` contains the Roslyn analyzer and local embedding generator.
- `Access.LivingCodemap.Contract` defines storage DTOs and operations.
- `Access.LivingCodemap.Service` contains the JSON and PostgreSQL storage implementations.
- `Infrastructure.LivingCodemap.Definitions` contains shared command, schema, tag, and SQL definitions.
- `Infrastructure.LivingCodemap.Hosting` composes the Manager, Analysis Engine, and Access implementations.

The Client calls the Manager contract and uses Infrastructure hosting for composition. The Manager calls the Analysis Engine and Access component. Storage implementations do not perform source analysis or recommendation logic.

## Index flow

1. The CLI selects a solution and local store.
2. The Analysis Engine extracts symbols and relationships with Roslyn.
3. The local embedding generator creates a 384-dimension normalized vector for each symbol.
4. The Manager calculates source-file hashes and creates a snapshot.
5. The Access component writes the snapshot to JSON or PostgreSQL with pgvector.

## Query flow

1. The local embedding generator converts the query text to a vector.
2. The Access component ranks symbols by cosine similarity.
3. The Access component returns related symbols from the stored graph.
4. The Manager returns `ReuseExact`, `ExtendExisting`, or `WriteNew` with ranked evidence.

## Local boundary

The PostgreSQL service binds to localhost. The Access component rejects a connection string with a non-local host. Embeddings run in process. The default workflow does not require network access after dependencies and the Docker image are available locally.
