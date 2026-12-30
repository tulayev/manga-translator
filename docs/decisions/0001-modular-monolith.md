# 0001: One modular backend application

Status: Superseded by [0008](0008-separate-worker-process.md)
Date: 2026-12-30

## Context

Translating a page is slow and must not block HTTP requests. The project must also stay easy to run and understand.

## Decision

Build one ASP.NET Core application with separate Domain, Application, Infrastructure and Api projects. A hosted background worker runs in the same process and takes jobs from PostgreSQL.

## Alternatives considered

| Option | Why not |
|---|---|
| Microservices | Adds deployment and messaging work with no benefit at this size |
| Separate Python service | Every needed capability is available in .NET through ONNX Runtime, OpenCV and Skia |
| Hangfire or a message broker | One worker reading a job table is enough, and it keeps job state in our own model |

## Consequences

- One thing to run and debug.
- Heavy image work shares the process with the API, so pages are processed one at a time.
- The worker can move to its own process later, because jobs are already claimed through the database.
