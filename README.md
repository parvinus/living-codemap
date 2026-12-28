# Living Codemap

Living Codemap is a local code-reuse map for AI coding agents.

It indexes a selected project on the user's machine and stores symbol metadata, code relationships, and search embeddings in a project-local database. It does not send source code or code metadata to a remote service.

## Status

This repository is an initial scaffold. The package, local container, C# analyzer, and agent query service will be added in phases.

## Design goals

- Install through a package without copying Living Codemap source.
- Run the codemap database locally through Docker.
- Keep each code index separate.
- Support local embeddings and offline indexing.
- Rank existing code for reuse, extension, or replacement.
- Keep source code and code metadata on the user's machine.

## License

Living Codemap uses Apache License 2.0 with the Commons Clause condition. The license permits use and modification, but it does not permit selling Living Codemap itself or a substantially similar standalone re-release.

This is source-available licensing, not OSI-approved open-source licensing. Review the license with qualified legal counsel before the first public release.
