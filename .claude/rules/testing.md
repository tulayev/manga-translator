# Testing Rules

Prioritize behavior over implementation details.

Test:
- validation;
- use-case orchestration;
- translation job state transitions;
- OCR block grouping;
- translation block mapping;
- text fitting;
- failure/retry behavior;
- storage boundaries.

Use mocks/fakes for OCR, translation and image-processing providers in application tests.

Do not test third-party libraries.

For image-processing tests, prefer small deterministic fixtures and test measurable properties rather than brittle pixel-perfect snapshots unless a snapshot is genuinely useful.
