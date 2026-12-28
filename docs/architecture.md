# Living Codemap architecture

Living Codemap is a standalone product. A target project installs its package and selects its own local index directory.

The default deployment is local:

1. The package reads the target solution.
2. The C# analyzer extracts symbols and relationships.
3. A local Docker container stores the codemap.
4. The local service returns ranked reuse candidates.

The service must bind to localhost by default. The default workflow must work without network access after dependencies and models are available locally.

Prophet-Bot is the first planned consumer. Its trading and layer rules belong in a separate project adapter.
