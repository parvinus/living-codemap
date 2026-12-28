# Living Codemap architecture

Living Codemap installs as a package and uses a selected local index directory.

The default deployment is local:

1. The package reads the selected solution.
2. The C# analyzer extracts symbols and relationships.
3. A local Docker container stores the codemap.
4. The local service returns ranked reuse candidates.

The service must bind to localhost by default. The default workflow must work without network access after dependencies and models are available locally.
