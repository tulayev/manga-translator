# Data Layer Rules

- Use EF Core for relational persistence.
- Keep DbContext usage inside Infrastructure.
- Do not inject DbContext into Domain objects.
- Prefer explicit entity configurations over large attribute-heavy entities.
- Use migrations for schema changes.
- Do not expose EF entities directly from API endpoints.
- Use DTOs for API contracts.
- Use AsNoTracking for read-only queries where appropriate.
- Avoid N+1 queries.
- Do not load image binaries into database rows by default.
- Store image metadata and a storage key/path in the database.
- Hide storage implementation behind an abstraction so local filesystem can later be replaced by S3/object storage.
