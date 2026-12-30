# Product specification

Status: Approved 2026-12-30

## Problem

Readers often find manga only in a language they do not read well. Translation tools usually show the translation beside the page, which breaks the reading experience.

## Product

Upload a page or a whole manga, choose a language, and get the same manga back with its text translated in place. The artwork is untouched.

## Users

- **Reader:** wants a readable translation with no manual work.
- **Careful editor:** also wants to correct lines and render the page again.

## Main flow

1. Register or log in.
2. Upload images, an archive or a PDF.
3. Choose English, Russian or Uzbek. The source language is detected.
4. Watch progress by stage and page.
5. Compare original and translated pages.
6. Optionally edit a line and regenerate the page.
7. Download the result.

## Scope of version 1

| Area | Included |
|---|---|
| Target languages | English, Russian, Uzbek (Latin alphabet) |
| Source languages | Japanese and English are the priority. Russian, Uzbek, Korean and Chinese are best effort. |
| Input | PNG, JPEG, WebP, ZIP/CBZ, RAR/CBR, PDF |
| Output | Single image, CBZ, PDF |
| Layouts | Paged manga and tall webtoon pages |

## Not in version 1

- Other target languages, or Uzbek in Cyrillic
- Redrawing artistic sound effects
- Imitating the original lettering style
- Sharing projects between users
- Fetching manga from websites
- Mobile apps

## Product-wide requirements

| ID | Requirement |
|---|---|
| NFR-01 | After installation and model download, the whole product works with no internet connection. |
| NFR-02 | The product works without a GPU. A supported GPU may be used for translation when present. |
| NFR-03 | A translated page has exactly the same width and height as its source. |
| NFR-04 | Pixels outside text masks and rendered text areas are identical to the source before output encoding. |
| NFR-05 | Uploaded originals are never modified. |
| NFR-06 | A user can never read or change another user's project, page, block or image. |
| NFR-07 | No HTTP request waits for page translation to finish. |
| NFR-08 | A server restart does not lose queued work or finished pages. |
| NFR-09 | One failed page does not stop the other pages of a project. |
| NFR-10 | Text that does not fit is reported to the user and never silently cut. |
| NFR-11 | Rendered text correctly shows Cyrillic and the Uzbek letters oʻ and gʻ. |
| NFR-12 | Failures record the stage, a reason and an identifier that can be found in the logs. |

Speed targets are deliberately missing. They will be set after real measurements in phase 3.

## Success criteria

- A viewer understands the product within 30 seconds of seeing a before/after page.
- On clean speech bubbles, no original lettering stays visible and the bubble border is intact.
- A new developer can run the project from the README on a clean machine.

## Open questions

| Question | Resolved in |
|---|---|
| Which model gives acceptable Uzbek? See [decision 0004](decisions/0004-local-translation-runtime.md). | Phase 3, by the owner reviewing samples |
| What processing time per page is realistic on CPU and on GPU? | Phase 3, by measurement |

## Glossary

| Term | Meaning |
|---|---|
| Project | One upload by one user: a single page or a whole manga |
| Page | One image within a project |
| Region | An area where text was detected, with a type and confidence |
| Bubble | A drawn speech balloon |
| Free text | Text outside any bubble |
| Fragment | One piece of text returned by OCR, with its position |
| Block | Fragments that form one logical sentence or line of dialogue; the unit of translation and editing |
| Mask | The exact pixels treated as original lettering |
| Cleanup | Removing the original lettering |
| Rendering | Drawing the translated text |
| Job | One background run that translates a project or some of its pages |
| Review flag | A mark saying that a person should check a block |
