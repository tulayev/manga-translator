# Documentation

This project uses spec-driven development. The specification is written first, code follows it, and tests prove it.

## Where to look

| Document | Contents |
|---|---|
| [constitution.md](constitution.md) | Principles that every feature must respect |
| [product-spec.md](product-spec.md) | Users, goals, scope, product-wide requirements, glossary |
| [architecture.md](architecture.md) | Layers, data model, pipeline, jobs, deployment |
| [decisions/](decisions/) | Why each major choice was made, and what was rejected |
| [traceability.md](traceability.md) | Which test proves each requirement |
| [templates/](templates/) | Starting point for new specs and decisions |
| `specs/NNN-feature/` | One folder per feature, added when its phase starts |
| `api/openapi.yaml` | HTTP contract, added with the first endpoints in phase 2 |

## Features

| ID | Feature | Phase | Status |
|---|---|---|---|
| 001 | Accounts | 2 | In progress |
| 002 | Upload and import | 2 | In progress |
| 003 | Text detection and OCR | 3-4 | In progress |
| 004 | Translation | 3-4 | In progress |
| 005 | Cleanup and rendering | 3-4 | In progress |
| 006 | Translation jobs | 5 | Not started |
| 007 | Viewer and history | 6 | Not started |
| 008 | Editor and export | 7 | Not started |

Feature statuses: Not started, Draft, Approved, In progress, Verified.

Phase 0 (specification foundation) and phase 1 (project setup) are complete. Phase 2 (accounts, upload and import) is complete except for its web screens, which belong to phase 6. Setup is described in [the setup guide](../README.md).

## Workflow

1. **Specify.** Write `spec.md`: what the feature does and why, with numbered requirements and acceptance criteria. No implementation detail.
2. **Plan.** Write `plan.md` (design) and `tasks.md` (ordered work, linked to requirements).
3. **Review.** The project owner approves the spec. No feature code is written before this.
4. **Build.** Write tests from the acceptance criteria, then the code.
5. **Verify.** Run the tests and manual checks, then update `tasks.md`, `traceability.md` and this page.

## Rules

- Requirement IDs look like `FR-002-04`: functional requirement 4 of feature 002. Product-wide requirements look like `NFR-03`. IDs are never reused or renumbered.
- When behaviour needs to change, the spec changes first, in the same piece of work.
- Every requirement has an automated test or a documented manual check. Tests carry the requirement ID as a trait.
- Open questions are marked `NEEDS CLARIFICATION` and resolved before the affected code is written.
- A decision that is expensive to reverse gets a decision record. Accepted records are superseded by new ones, not rewritten.
