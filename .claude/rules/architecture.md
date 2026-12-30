# Architecture Rules

- Keep Domain independent from Infrastructure, ASP.NET Core and Angular.
- Application owns use cases and interfaces for external capabilities.
- Infrastructure implements Application interfaces.
- API is a thin delivery layer.
- Controllers/endpoints orchestrate requests; they do not contain business workflows.
- Long-running image translation must not block the HTTP request.
- Use a job abstraction and background processing.
- Image/OCR/translation operations must be replaceable through interfaces.
- Do not couple application code directly to a concrete OCR engine, LLM runtime or image library.
- Prefer dependency inversion over conditional provider logic scattered across the codebase.
- Avoid microservices for the MVP. Keep the application modular first.
