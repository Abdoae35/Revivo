# Revivo project guidance

Maintain one project-wide Postman collection at `postman/Revivo.postman_collection.json`. When implementing or changing an API endpoint, update that collection and organize requests under the appropriate feature folder. Keep credentials and real secrets out of the collection and its environment files.

## Current handoff

The Flutter/backend documentation package is ready in [docs/REVIVO_FLUTTER_BACKEND_HANDOFF.md](docs/REVIVO_FLUTTER_BACKEND_HANDOFF.md), with endpoint index, implementation checklist and confirmed gaps alongside it. It covers all 39 mapped business endpoints and the existing Figma design (see [docs/MOBILE_DESIGN_HANDOFF.md](docs/MOBILE_DESIGN_HANDOFF.md)). Runtime OpenAPI lists all operations but lacks response schemas, so no export was shipped. Backend functionality is unchanged; native Flutter implementation and user testing remain separate work. See [PROJECT_HISTORY.md](PROJECT_HISTORY.md) for verification and limitations.
