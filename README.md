# Living Codemap

Living Codemap is a local code-reuse map for AI coding agents.

It indexes a selected project on the user's machine and stores symbol metadata, code relationships, and search embeddings in a project-local database. It does not send source code or code metadata to a remote service.

## Status

This repository is an initial scaffold. The package, local container, C# analyzer, and agent query service will be added in phases.

## Design goals

- Work with projects that are not related to Prophet-Bot.
- Install through a package instead of copying source into the target project.
- Run the codemap database locally through Docker.
- Keep each project's index separate.
- Support local embeddings and offline indexing.
- Help an agent choose between reuse, extension, and new code.

## Prophet-Bot integration

Prophet-Bot will use Living Codemap through a project adapter and the published package. Prophet-Bot rules must not become dependencies of the Living Codemap core.

## License

Living Codemap uses Apache License 2.0 with the Commons Clause condition. This permits use in a larger commercial product, but does not permit selling Living Codemap itself or a substantially similar re-release as a standalone product.

This is source-available licensing, not OSI-approved open-source licensing. Review the license with qualified legal counsel before the first public release.
