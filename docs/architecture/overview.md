# Architecture overview

GAIA BPMN is a modular monolith. The desktop client is an Electron/React application that communicates with the ASP.NET Core API. The API owns validation, authorization, persistence, and local file storage operations.

## Boundaries

- **Domain**: process, element, property definition, and property value rules. No framework dependencies.
- **Application**: use-case orchestration and DTOs. It will remain the home for authorization decisions as features expand.
- **Infrastructure**: Entity Framework Core, PostgreSQL, local file storage, and external integrations.
- **API**: HTTP transport, Problem Details, authentication composition, and OpenAPI.
- **Desktop**: BPMN import/viewing, Input/Output editing, attachment management, and BPMN download. It never accesses the server filesystem directly.

The external BPMN editor contract is identifier-based. A process keeps the BPMN process id as its external key, and reimport matches the original file name within the same suborganization so two diagrams can share the same XML process id. Elements have identifiers scoped to their process. The API never assumes BPMN process or element IDs are globally unique.

Imported diagrams are stored in the API's local `storage/` directory and indexed in PostgreSQL. XML parsing prohibits DTDs and limits input files to 10 MB. Task Input/Output is persisted both relationally and as a GAIA extension so downloaded files retain the values.
