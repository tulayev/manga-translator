# Manga Translator — Claude Code Project Instructions

## Project goal

Build a portfolio-quality, fully local/free manga translation application.

The application accepts manga page images, detects Japanese text, translates it locally, removes the original text, and renders the translated text back inside the original speech bubbles/text regions.

The "wow effect" is important: the final image should look like a translated manga page rather than a page with a separate translation panel.

## Core constraints

- No paid APIs or cloud AI are required for the default setup.
- Prefer local/open-source components.
- Do not send uploaded images or text to external services unless an explicit provider is added later.
- Keep provider integrations behind interfaces so local implementations can be replaced later.
- Do not hard-code secrets.
- Do not add unnecessary infrastructure.
- Favor a maintainable portfolio project over a research-grade computer-vision system.

## Expected architecture

Prefer a modular architecture similar to:

src/
  MangaTranslator.Api
  MangaTranslator.Application
  MangaTranslator.Domain
  MangaTranslator.Infrastructure
  MangaTranslator.Worker
  MangaTranslator.Web/

tests/
  MangaTranslator.UnitTests
  MangaTranslator.IntegrationTests

The exact structure may be adjusted after inspecting the repository, but responsibilities must remain separated.

### Backend responsibilities

- API: HTTP, authentication, validation, exception mapping.
- Application: use cases, commands/queries, DTOs, orchestration.
- Domain: entities, value objects, business rules.
- Infrastructure: EF Core, persistence, filesystem, OCR, translation, image processing.
- Worker: a separate process for long-running jobs. It calls the same Application use cases as the API and contains no business logic.

### Frontend responsibilities

Angular should use modern Angular patterns:
- standalone components
- signals where state is local/UI-oriented
- RxJS for async streams and HTTP workflows
- typed services/models
- lazy-loaded routes where useful
- clean separation between presentation and API access

## Main user flow

1. User uploads a manga image.
2. API validates the file.
3. A translation job is created.
4. Background processing:
   - loads the image;
   - detects text;
   - extracts OCR text and bounding boxes;
   - translates text;
   - creates masks for original text;
   - removes/inpaints original text;
   - renders translated text inside the detected region/speech bubble;
   - saves the translated image.
5. Frontend displays:
   - original image;
   - processing state;
   - translated image;
   - detected/translated text blocks when useful.
6. User can edit a translation and regenerate the page.

## AI/ML strategy

Default implementation must be local/free.

Use interfaces such as:

- IOcrService
- ITranslationService
- ITextRegionDetector
- IImageCleanupService
- ITextRenderer

Keep external providers optional.

The translation implementation should support a local model/runtime. The exact local runtime can be selected after checking the development environment. Do not assume a GPU.

OCR should support Japanese, including vertical manga text where practical.

## Image translation requirements

The most important visual feature is replacing the original text in-place.

A reasonable MVP pipeline:

1. OCR returns text + confidence + bounding boxes.
2. Group OCR boxes into logical text blocks.
3. Detect/estimate the surrounding speech-bubble/text region.
4. Create a mask covering the original text.
5. Remove the original text using a local image-processing technique such as inpainting or bubble-background reconstruction.
6. Translate the grouped text.
7. Render the translation inside the same region.
8. Automatically fit font size, line breaks and alignment to the available region.
9. Preserve the bubble border and surrounding artwork as much as reasonably possible.
10. If confidence is low, expose the block for manual correction instead of silently producing a bad result.

Do not promise perfect manga cleaning. Build a robust MVP and expose quality/confidence information.

## Engineering principles

- Follow SOLID and pragmatic Clean Architecture.
- Prefer small cohesive classes.
- Use dependency injection.
- Prefer async APIs for I/O.
- Pass CancellationToken through long-running operations.
- Avoid static mutable state.
- Do not put business logic in controllers.
- Do not put database logic in Angular components.
- Use typed DTOs.
- Validate all external input.
- Use structured logging.
- Handle failures explicitly.
- Avoid swallowing exceptions.
- Use meaningful names.
- Avoid speculative abstractions.

## Database

Use PostgreSQL or SQL Server based on the existing repository/environment; do not introduce a second relational database without a concrete reason.

Persist at least:
- users/auth data if authentication is implemented;
- translation projects/jobs;
- source image metadata;
- generated image metadata;
- OCR/translation blocks if needed for editing and regeneration.

Do not store large binary images directly in relational tables unless there is a clear reason. Prefer a filesystem/object-storage abstraction with a local filesystem implementation.

## API expectations

Provide clean endpoints for:
- uploading a page;
- creating/starting a translation;
- checking job status;
- retrieving source/result images;
- retrieving/editing translation blocks;
- regenerating a translated page.

Use consistent HTTP status codes and error responses.

## Frontend expectations

The UI should feel like a real product.

Minimum screens:
- upload/project page;
- processing/progress state;
- before/after viewer;
- translation editor;
- project/history page.

The before/after viewer should make the in-place translation visually obvious.

## Testing

Write tests for:
- application use cases;
- translation block grouping;
- text-fit calculations;
- validation;
- job state transitions;
- important image-processing boundaries where deterministic testing is possible.

Do not create meaningless tests just to increase coverage.

## Documentation

Keep README.md updated with:
- architecture;
- prerequisites;
- local setup;
- required local models/runtime;
- OCR language installation;
- how to run backend/frontend;
- how the image translation pipeline works;
- known limitations;
- screenshots/GIF instructions;
- future improvements.

## Spec-driven development

The specification in `docs/` is the source of truth. Start with `docs/README.md`, and treat `docs/constitution.md` as binding.

For every feature:

1. Write `docs/specs/NNN-feature/spec.md`, then `plan.md` and `tasks.md`, from `docs/templates/`.
2. Stop for the user's approval of the spec before writing feature code.
3. Write tests from the acceptance criteria and tag them with the requirement ID.
4. Implement, verify, then update `tasks.md`, `docs/traceability.md` and the status table in `docs/README.md`.

If behaviour must change, change the spec first in the same piece of work. Record major technical choices in `docs/decisions/`.

## Claude Code workflow

Before implementing a substantial feature:

1. Inspect the repository.
2. Identify existing conventions.
3. Produce a concise implementation plan.
4. Implement in small coherent steps.
5. Run relevant tests/builds.
6. Fix errors.
7. Summarize changed files and verification.

Do not rewrite working code merely to match your preferred style.

When a requirement is ambiguous, make the smallest reasonable assumption and document it rather than blocking progress.

## Definition of done

A feature is not done merely because code compiles.

For a user-visible feature:
- backend builds;
- frontend builds;
- relevant tests pass;
- happy path works locally;
- errors are handled;
- README/setup instructions are updated when necessary;
- no secrets are committed.
