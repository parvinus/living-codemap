# Living Codemap

Living Codemap is a local code-reuse map for AI coding agents.

It indexes a C# solution and records symbols, file hashes, call relationships, inheritance relationships, tags, and local search vectors. It does not send source code or code metadata to a remote service.

## Features

- Roslyn-based C# symbol extraction.
- Stable symbol identifiers and source locations.
- Calls, references, creation, inheritance, implementation, and override relationships.
- Deterministic local feature-hash embeddings. No model download or remote embedding API is required.
- A project-local JSON store for a zero-service workflow.
- PostgreSQL with pgvector for HNSW vector retrieval.
- A Docker Compose database that binds to localhost only.
- Query recommendations: `ReuseExact`, `ExtendExisting`, or `WriteNew`.
- A freshness command that reports stale and missing source files.
- JSON query output for agent integration.

## Build

```powershell
dotnet build LivingCodemap.slnx -c Release
```

## Index to a local file

```powershell
dotnet run --project src\Client.LivingCodemap.Cli\Client.LivingCodemap.Cli.csproj -- index --solution LivingCodemap.slnx
```

The command writes `.living-codemap\codemap.json` beside the solution. Use `--output` to select another path.

## Query

```powershell
dotnet run --project src\Client.LivingCodemap.Cli\Client.LivingCodemap.Cli.csproj -- query --text "find vector similarity search"
```

Add `--json` to return structured output for an agent.

## Check freshness

```powershell
dotnet run --project src\Client.LivingCodemap.Cli\Client.LivingCodemap.Cli.csproj -- status
```

## Install as a local .NET tool

```powershell
dotnet pack LivingCodemap.slnx -c Release -o artifacts\packages
dotnet tool install --global LivingCodemap.Tool --add-source artifacts\packages --version 0.1.0-alpha.1
living-codemap help
```

## PostgreSQL and pgvector

See [local storage](docs/local-storage.md) for Docker startup, connection, indexing, query, and removal steps.

## Privacy boundary

- Living Codemap stores code metadata on the local machine.
- The Docker port binds to `127.0.0.1`.
- The PostgreSQL provider rejects non-local hosts.
- The embedding generator runs locally.
- The default workflow does not include telemetry or remote synchronization.

## Publish packages

Living Codemap supports NuGet.org trusted publishing and a local API-key fallback.

For trusted publishing, create a NuGet.org policy with these values:

- Repository owner: `parvinus`
- Repository: `living-codemap`
- Workflow file: `publish-nuget.yml`
- Environment: leave empty

Then run the **Publish NuGet packages** workflow and enter the NuGet.org profile name and version.

For local publishing, set `NUGET_API_KEY` in the current PowerShell process and run:

```powershell
.\.scripts\publish-nuget.ps1
```

The script requires a clean working tree. It packs and publishes packages in dependency order. It does not store credentials.

## License

Living Codemap uses Apache License 2.0 with the Commons Clause condition. The license permits use and modification, but it does not permit selling Living Codemap itself or a substantially similar standalone re-release.

This is source-available licensing, not OSI-approved open-source licensing. Review the license with qualified legal counsel before the first public release.
