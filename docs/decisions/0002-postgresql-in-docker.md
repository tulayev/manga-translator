# 0002: PostgreSQL in Docker Compose

Status: Accepted
Date: 2026-12-30

## Context

The project needs one relational database. The development machine has PostgreSQL 17 installed and Docker running.

## Decision

Use PostgreSQL 17 in Docker Compose on host port 5433, through EF Core 10 and the Npgsql provider 10.x. Integration tests start their own temporary container.

## Alternatives considered

| Option | Why not |
|---|---|
| The installed PostgreSQL | Needs personal credentials and is harder to reproduce elsewhere |
| SQL Server | Heavier container and no advantage here |
| SQLite | Weaker support for safely claiming jobs |

## Consequences

- Docker must be running for development and integration tests.
- Port 5433 avoids a clash with an installed PostgreSQL on 5432.
- The Npgsql provider stays on 10.x to match EF Core 10; its latest release is 11.0.0.
