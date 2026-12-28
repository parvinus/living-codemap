# Security policy

## Supported versions

Living Codemap is in prerelease development. Security fixes apply to the current `main` branch.

## Report a vulnerability

Do not open a public issue for a vulnerability that could expose source code, code metadata, credentials, or a local database. Use GitHub private vulnerability reporting for this repository.

Include the affected version, operating system, reproduction steps, and expected impact. Do not include private source code or credentials in the report.

## Security boundaries

- Source code and code metadata stay on the local machine.
- PostgreSQL connections must use a local host.
- Docker publishes PostgreSQL on `127.0.0.1` only.
- The default workflow has no telemetry or remote synchronization.
- Connection strings and passwords must not be committed.
