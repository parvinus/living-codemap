# Contributing

## Preconditions

- Install the .NET SDK selected by `global.json`.
- Install Docker Desktop to validate PostgreSQL and pgvector changes.
- Read the license files before submitting a contribution.

## Build

```powershell
dotnet build LivingCodemap.slnx -c Release
```

## Package

```powershell
dotnet pack LivingCodemap.slnx -c Release -o artifacts\packages
```

## Local validation

1. Index the solution with the file store.
2. Query the index.
3. Run the freshness command.
4. Validate `docker compose config`.
5. If Docker is running, validate the PostgreSQL workflow in `docs/local-storage.md`.

Keep changes inside the correct VBD component. Do not add remote code storage, telemetry, or remote embeddings to the default workflow.
