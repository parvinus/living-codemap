# Local storage

Living Codemap supports two local stores.

## File store

The file store writes one JSON snapshot. It is the default and does not require Docker.

```powershell
dotnet run --project src\Client.LivingCodemap.Cli\Client.LivingCodemap.Cli.csproj -- index --solution LivingCodemap.slnx
```

## PostgreSQL with pgvector

Precondition: Docker Desktop is installed and running.

1. Copy `.env.example` to `.env`.
2. Replace the example password with a local password.
3. Start the database:

```powershell
docker compose up -d database
```

4. Set the local connection string for the current PowerShell process:

```powershell
$env:LIVING_CODEMAP_CONNECTION_STRING = "Host=localhost;Port=55432;Database=livingcodemap;Username=livingcodemap;Password=<local-password>"
```

5. Index a solution:

```powershell
dotnet run --project src\Client.LivingCodemap.Cli\Client.LivingCodemap.Cli.csproj -- index --solution LivingCodemap.slnx --provider postgres
```

6. Query the codemap:

```powershell
dotnet run --project src\Client.LivingCodemap.Cli\Client.LivingCodemap.Cli.csproj -- query --provider postgres --text "find vector similarity search"
```

The database port binds to `127.0.0.1` only. Living Codemap rejects PostgreSQL connection strings that name a non-local host.

To stop the database, run:

```powershell
docker compose down
```

To remove local database contents, stop the database and delete `data\postgres`.
