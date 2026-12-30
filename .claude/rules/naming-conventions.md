# Naming Conventions

## C#

- Types: PascalCase.
- Methods/properties: PascalCase.
- Private fields: _camelCase.
- Local variables/parameters: camelCase.
- Interfaces start with I.
- Async methods end with Async.
- DTOs end with Request, Response or Dto when appropriate.
- Commands/queries should have names describing the use case.

## Angular

- Components/classes: PascalCase.
- Files: kebab-case.
- Observables: use a consistent `$` suffix only where the project convention benefits from it.
- Signals should have names describing their state.
- Avoid generic names such as data, item, thing or helper when a domain-specific name is available.
