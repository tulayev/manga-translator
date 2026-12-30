# 0007: Spec-driven development

Status: Accepted
Date: 2026-12-30

## Context

The owner asked for spec-driven development with everything documented.

## Decision

Follow the workflow in [docs/README.md](../README.md): approved spec, plan and tasks before code, and a link from every requirement to its proof. Specs are plain Markdown in the repository.

## Alternatives considered

| Option | Why not |
|---|---|
| An external spec toolkit | Another dependency; templates and a small check script are enough |
| Writing all eight specs up front | Later specs depend on what the phase 3 image prototype shows |

## Consequences

- Each phase pauses for spec review.
- A spec that no longer matches the code is treated as a defect.
