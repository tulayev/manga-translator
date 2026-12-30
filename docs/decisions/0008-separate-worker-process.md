# 0008: A separate worker process with shared business logic

Status: Accepted
Date: 2026-12-30

Supersedes [0001](0001-modular-monolith.md).

## Context

Decision 0001 ran background work inside the API process. The owner asked for a separate project, with the business logic kept in one place for both. Hosting on AWS later is also likely, where the API and the GPU work may need different servers.

## Decision

Build two small host applications on the same Domain, Application and Infrastructure projects:

| Host | Contains only |
|---|---|
| `MangaTranslator.Api` | HTTP endpoints, authentication, error mapping, service registration |
| `MangaTranslator.Worker` | The loops that pick up work, and service registration |

- All business logic is in Domain and Application. Hosts call it and never copy it.
- The hosts do not reference each other. They share PostgreSQL and file storage, and PostgreSQL is the queue.
- Only the worker loads AI models and talks to Ollama.
- The worker records a regular heartbeat with the state of its dependencies in the database. The API's readiness page reads it.

## Alternatives considered

| Option | Why not |
|---|---|
| Worker inside the API (0001) | Heavy work and native libraries could slow down or crash the API |
| Worker calling the API over HTTP | Adds an internal API and authentication for no gain |
| A message broker | One more service to run; PostgreSQL is enough at this size |

## Consequences

- A crash while processing an image no longer affects the website.
- Untrusted archives and PDFs are opened outside the API process.
- Two backend processes must be started in development.
- The API can accept uploads while the worker is stopped. That work waits, and the readiness page says why.
- Both hosts must use the same storage folder. On separate servers this needs shared storage, such as S3.
