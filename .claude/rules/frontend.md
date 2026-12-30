# Frontend Rules

- Use modern Angular standalone APIs.
- Prefer signals for local UI state.
- Use RxJS for HTTP and asynchronous workflows.
- Keep API calls in typed services.
- Keep business logic out of templates.
- Avoid giant components.
- Use reusable components for upload, progress, image comparison and translation editing.
- Handle loading, empty, error and retry states.
- Do not expose internal API models unnecessarily; map responses to frontend models.
- The translation viewer is a primary feature and should work well on desktop.
- Do not make the UI dependent on polling forever; stop polling on terminal job states and handle failures.
