# Source layout

The implementation will be split into independent packages:

- `CodeMap` — package contracts and commands.
- `CodeMap.Analyzers.CSharp` — Roslyn analysis.
- `CodeMap.Storage` — local vector storage contracts and implementation.
- `CodeMap.Service` — local query and reuse ranking.
- `CodeMap.Container` — Docker packaging and local startup.
- `CodeMap.ProjectAdapter` — project-specific rules.
