# Coding Standards

- Use nullable reference types.
- Prefer explicit, descriptive names over abbreviations.
- Keep methods focused and reasonably small.
- Prefer guard clauses.
- Do not use magic strings for business-critical values.
- Use enums/value objects/constants where they improve clarity.
- Use async/await for I/O-bound work.
- Always propagate CancellationToken through long-running operations.
- Do not use async void except for framework-required event handlers.
- Do not catch Exception unless you can handle or enrich the failure meaningfully.
- Use structured logging with useful identifiers.
- Avoid premature abstractions.
- Avoid unnecessary comments; explain why, not what.
- Do not disable analyzers just to make the build pass.
