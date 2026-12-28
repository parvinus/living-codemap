# Source layout

- `Client.LivingCodemap.Cli` — command-line entry point and .NET tool package.
- `Manager.LivingCodemap.Contract` — index, query, and status contracts.
- `Manager.LivingCodemap.Service` — request orchestration and reuse recommendations.
- `Engine.LivingCodemap.Analysis.Contract` — analysis and embedding contracts.
- `Engine.LivingCodemap.Analysis.Service` — Roslyn analysis and local embeddings.
- `Access.LivingCodemap.Contract` — storage contracts and DTOs.
- `Access.LivingCodemap.Service` — JSON and pgvector storage.
- `Infrastructure.LivingCodemap.Definitions` — shared constants and SQL definitions.
- `Infrastructure.LivingCodemap.Hosting` — dependency composition for client entry points.
