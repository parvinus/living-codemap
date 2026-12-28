# Release policy

Living Codemap uses semantic versions. Prerelease versions use the `-alpha`, `-beta`, or `-rc` suffix.

A release requires:

- A successful Release build with zero warnings and errors.
- Successful package creation.
- Successful clean .NET tool installation.
- Successful file-store index, query, and freshness validation.
- Successful Docker Compose validation.
- Successful PostgreSQL and pgvector validation when Docker is available.
- Updated user documentation and release notes.
- A completed license review before the first public package release.
- NuGet.org trusted publishing policy activation or a scoped NuGet API key.

Do not publish a package from an uncommitted working tree.

## Recommended: trusted publishing

Create a NuGet.org trusted-publishing policy:

- Repository owner: `parvinus`
- Repository: `living-codemap`
- Workflow file: `publish-nuget.yml`
- Environment: leave empty

Run the **Publish NuGet packages** workflow. Enter the NuGet.org profile name and release version. The workflow exchanges GitHub's OIDC token for a short-lived NuGet API key.

## API-key fallback

Set a scoped API key in the current PowerShell process and run:

```powershell
$env:NUGET_API_KEY = 'use-a-secret-value-from-your-secret-store'
.\.scripts\publish-nuget.ps1
```

The script publishes all expected packages in dependency order. It does not save the API key.
