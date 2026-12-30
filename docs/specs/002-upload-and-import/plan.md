# 002: Upload and import, technical plan

Spec: [spec.md](spec.md)

## Approach

```mermaid
sequenceDiagram
  participant U as Browser
  participant A as API
  participant S as Storage
  participant D as PostgreSQL
  participant I as Worker process
  U->>A: Upload files
  A->>A: Check limits, types and signatures
  A->>S: Store the upload
  A->>D: Create project (Importing)
  A-->>U: 202 with project ID
  I->>D: Claim project
  I->>S: Extract and validate pages
  I->>D: Save pages, project Ready
  U->>A: Ask for project status
```

Every upload takes this route, including a single image, so there is one code path to test.

- **Quick checks in the request:** size, count, extension, declared type, file signature, languages.
- **Checks in the background:** decoding every image, archive contents, PDF pages.
- **Worker:** the separate `MangaTranslator.Worker` process ([decision 0008](../../decisions/0008-separate-worker-process.md)) handles one import at a time. PostgreSQL is the queue: a project in the `Importing` state is work to do. The import use case itself lives in Application; the worker only runs the loop. Phase 5 adds translation to the same process.
- **Heartbeat:** the worker records its state and that of its dependencies every 15 seconds. After 60 seconds without one, the API reports the worker as not running.

## Interfaces and contracts

Application interfaces:

| Interface | Responsibility |
|---|---|
| `IFileStorage` | Save, open and delete by server-generated key |
| `IUploadReader` | Turn one upload kind into a sequence of candidate pages. One implementation each for images, archives and PDF. |
| `IImageInspector` | Check that an image decodes, and return its format, size and orientation |
| `IProjectRepository` | User access to projects, always filtered by owner |
| `IImportQueue` | Claim, renew, release and finish imports |
| `IPendingDeletionQueue` | Folders waiting to be deleted |
| `IWorkerHeartbeatStore` | The latest sign of life from the worker |

| Method and path | Purpose | Success |
|---|---|---|
| `POST /api/projects` | Upload as multipart form | 202 |
| `GET /api/projects` | List own projects, in pages of results | 200 |
| `GET /api/projects/{projectId}` | Status, pages and skipped files | 200 |
| `DELETE /api/projects/{projectId}` | Delete project and files | 204 |
| `GET /api/projects/{projectId}/pages/{pageId}/source` | Original image | 200 |

Failures: 400 validation, 404 not found or not owned, 413 too large, 415 unsupported type, 429 too many uploads.

## Data changes

- `projects`: owner, name, target language, source language (empty means automatic), status, failure reason, upload keys, created time. Index on owner and created time.
- `pages`: project, order, original name, storage key, format, width, height. Unique index on project and order.
- `skipped_files`: project, original name, reason.
- `pending_file_deletions`: storage key, added time. Written in the same transaction that deletes the records, and emptied by the worker, so a crash cannot leave files behind.
- `worker_heartbeats`: worker name, last seen time, dependency states.

Project states: `Importing -> Ready | ImportFailed`. The domain enforces the transitions.

## Libraries

| Library | Version | Note |
|---|---|---|
| `SharpCompress` (MIT) | 1.0.0 | Reads ZIP and RAR as a stream |
| `PDFtoImage` (MIT) | 5.2.1 | Last version on SkiaSharp 3.119; from 5.3.0 it needs 4.x |
| `SkiaSharp` | 3.119.4 | Pinned to the 3.119 line for `RapidOcrNet`, see [decision 0003](../../decisions/0003-detection-and-ocr-models.md) |

PDF pages are converted to PNG with a long side of 2,400 pixels. One page is held in memory at a time.

## Failure handling

- The worker deletes any partial pages before it starts, which makes a repeated import safe.
- A claim lasts 2 minutes and is renewed during long imports. After a crash, the import restarts once the claim has ended. An orderly shutdown gives the project back at once.
- The deletion of an upload's files is planned before they are stored and cancelled when the project is saved. An upload that fails halfway is therefore removed after an hour.
- An import interrupted 3 times is marked as failed, so that a file that crashes the server cannot block the queue forever.
- Known problems (password, damaged archive, limit, no pages, disk full) have fixed reason codes and readable messages. Anything else gets a general message with an identifier that is also in the log.

## Security

- Archive limits count the bytes actually unpacked, not the sizes claimed in headers.
- Image dimensions are read from the header and checked before the image is decoded.
- Storage keys are random identifiers. The storage service also refuses any key that resolves outside its root.
- Images are served with their verified type, `nosniff`, and private caching.
- Original file names are treated as untrusted text and used only for display.

## Test approach

| Criteria | Test |
|---|---|
| AC-002-02 (ordering), project states, limits | Unit |
| AC-002-05, 06, 08, 09, 12 | Unit tests on readers with small generated files |
| AC-002-01, 04, 07, 10, 11, 13, 14, 15, 16 | Integration |
| AC-002-02 (CBR), AC-002-03 | Integration with generated files |
| FR-002-21 | Angular component tests in phase 6 |

SharpCompress cannot create RAR files, so the tests write a minimal RAR 5 archive with uncompressed entries themselves. Compressed and solid RAR archives are therefore not covered by automated tests and need a manual check with a real file.

## Risks

- PDF and archive parsers handle untrusted input. They run in the worker process, so a crash does not affect the API. Limits and up-to-date packages reduce the remaining risk.
- The conversion size for PDF pages is an estimate. It is checked against OCR quality in phase 3.
