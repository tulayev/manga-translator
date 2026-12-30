You are the lead engineer responsible for implementing a portfolio-quality Manga Translator in this repository.

Read CLAUDE.md and every file under .claude/rules/ before changing code. Treat them as project constraints.

## Product

Build a local/free manga translator.

A user uploads a manga page image or page images. The application:
1. detects Japanese/English text;
2. OCRs it with coordinates and confidence;
3. groups text into logical blocks;
4. translates each block locally to target language;
5. removes the original text from the image;
6. renders the translated text back inside the original speech bubble/text region;
7. returns a visually translated manga page.

The in-place replacement is the project's main "wow effect".

## Hard constraints

- Default setup must be free/local.
- Do not require OpenAI, Azure OpenAI, Google Cloud, AWS AI or any paid API.
- Do not require a GPU.
- Do not upload user images to third-party services.
- External AI providers may be supported later through interfaces, but they are not the default.
- Do not overengineer the project into microservices.
- Do not replace existing working code without first understanding it.
- Do not invent packages/APIs. Verify package compatibility before using them.
- Never commit secrets or model credentials.

## First task: inspect before coding

Before writing implementation code:

1. Inspect the entire repository.
2. Determine whether this is an empty repository or an existing project.
3. Identify the installed .NET/Node/Angular versions.
4. Identify existing architecture and conventions.
5. Check whether Docker is already configured.
6. Check available local CPU/RAM/GPU assumptions if discoverable.
7. Decide which local OCR, translation runtime and image-processing libraries are practical for this environment.
8. Produce a concise implementation plan.

If the repository is empty, propose the final solution structure and then create it.

## Preferred technical direction

Backend:
- modern ASP.NET Core 10;
- EF Core;
- relational database using the repository's existing choice, otherwise choose one sensible free option;
- local filesystem behind an abstraction;
- background processing for image translation;
- OpenCV-compatible image processing where useful;
- local OCR;
- local translation model/runtime.

Frontend:
- modern Angular;
- standalone components;
- signals for UI state;
- RxJS for asynchronous flows;
- clean upload/progress/viewer/editor experience.

Do not introduce a separate Python service unless the chosen local OCR/image-processing capability cannot reasonably be integrated into the .NET solution. If Python is genuinely necessary, explain why before adding it.

## Image translation pipeline

Implement the pipeline as separate components:

IOcrService
ITextBlockGrouper
ISpeechRegionDetector
IImageCleanupService
ITranslationService
ITranslatedTextRenderer

Names can differ if the existing architecture has better conventions.

### OCR

OCR result should contain at minimum:
- original text;
- confidence;
- bounding box;
- orientation when available;
- reading-order information where possible.

Support Japanese and attempt vertical text handling.

### Text grouping

Do not send every OCR word independently to translation.

Group nearby OCR results into logical sentences/blocks using spatial proximity, orientation and reading order.

Keep original OCR fragments associated with the grouped block.

### Speech bubble detection

Implement a practical local approach.

Prefer:
- contour/shape analysis;
- thresholding;
- connected components;
- OCR geometry;
- region expansion around text.

The detector should return a candidate region with confidence.

Do not claim universal manga-panel understanding. Manga pages vary enormously.

### Removing original text

This is critical.

Create a mask for original text.

For speech bubbles with a simple background:
- use bubble/background reconstruction or inpainting;
- preserve the bubble border.

For more complex backgrounds:
- use conservative inpainting and mark low-confidence results.

Never destroy the source image.

### Rendering translation

Render translated text inside the available bubble/region.

Requirements:
- automatic font-size fitting;
- word wrapping;
- sensible line spacing;
- horizontal/vertical alignment;
- margins;
- readable font;
- no overflow;
- support both Latin and Cyrillic output;
- preserve bubble shape as much as practical.

If the target language is Russian, handle Cyrillic fonts correctly.

The renderer should return diagnostics such as:
- chosen font size;
- number of lines;
- whether text was truncated;
- whether the region was too small.

Never silently truncate translated text.

## UX

Build a polished MVP:

### Upload
- drag and drop;
- image preview;
- validation;
- progress state.

### Translation
Show stages such as:
- Uploading
- OCR
- Detecting regions
- Translating
- Cleaning image
- Rendering text
- Completed

### Result
Show:
- original;
- translated result;
- before/after comparison;
- detected text blocks;
- confidence indicators.

### Editor
Allow a user to:
- edit translated text;
- regenerate a block/page;
- change target language if supported;
- download the generated image.

### History
Keep previous translation projects/pages.

## Backend design

Use a job state machine rather than a single boolean.

For example:

Pending
Processing
Completed
Failed
Cancelled

Store enough information to diagnose failures.

Long-running work must not happen synchronously inside an HTTP request.

Provide endpoints for:
- upload/create project;
- start translation;
- get job status;
- get project/page;
- get translation blocks;
- update translation text;
- regenerate result;
- retrieve generated image.

Use consistent validation and error responses.

## Database

Persist:
- projects;
- pages;
- translation jobs;
- OCR/translation blocks;
- processing metadata.

Keep image binaries in local storage, not in relational rows by default.

## Testing

Add meaningful tests for:
- text grouping;
- job state transitions;
- validation;
- translation orchestration;
- text fitting;
- retry/failure behavior;
- authorization/resource ownership.

Use fake OCR/translation/image services in application tests.

Do not call a real local LLM from unit tests.

## Development sequence

Implement in these phases and keep the application buildable after each phase.

### Phase 1
Repository setup and architecture.

### Phase 2
Upload + project/page persistence + local file storage.

### Phase 3
OCR integration and OCR block visualization.

### Phase 4
Local translation provider.

### Phase 5
Text grouping and reading order.

### Phase 6
Speech-region detection + masking + cleanup/inpainting.

### Phase 7
Translated text fitting and rendering.

### Phase 8
Background job pipeline and progress tracking.

### Phase 9
Angular polished UI and before/after viewer.

### Phase 10
Translation editor + regeneration.

### Phase 11
Tests, Docker, README, demo data and final cleanup.

Do not implement all phases in one giant change. After each phase, build/test and fix problems.

## Important implementation strategy

For the first visual prototype, optimize for one common case:

A manga speech bubble with a mostly white/light background and Japanese text.

Make that case look excellent first.

Then add fallbacks for:
- dark bubbles;
- irregular bubbles;
- vertical Japanese;
- text over artwork.

Do not spend days trying to solve every possible manga layout before the first end-to-end demo works.

## Quality bar

The final demo should be understandable in 30 seconds:

Upload a manga page -> wait -> see the same page with Japanese text replaced by a clean Russian/English translation inside the original bubbles.

The project should look like a real product, not a collection of AI experiments.

## Working style

- Explain major architectural choices briefly.
- Prefer the smallest implementation that satisfies the requirement.
- Ask only when a decision cannot reasonably be made from the repository/context.
- When there are multiple valid free/local options, choose one and document the trade-off.
- After each meaningful change, run the relevant build/tests.
- At the end of each phase, report:
  - what changed;
  - files changed;
  - commands run;
  - test/build result;
  - remaining limitations.

Start now by inspecting the repository and then give me the implementation plan before making the first substantial code change.
