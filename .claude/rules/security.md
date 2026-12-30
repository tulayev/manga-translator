# Security Rules

- Never commit API keys, passwords, tokens or model credentials.
- Validate file size, MIME type and extension.
- Do not trust client-provided filenames.
- Generate server-side storage names.
- Prevent path traversal.
- Store uploads outside publicly writable executable directories.
- Do not expose arbitrary filesystem paths through API responses.
- Authenticate project/image access.
- Authorize access to resources by owner/user.
- Rate-limit expensive processing where appropriate.
- Do not execute uploaded files.
- Treat OCR text and translated text as untrusted data.
