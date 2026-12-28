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

Do not publish a package from an uncommitted working tree.
