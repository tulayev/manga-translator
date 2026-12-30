# 002: Upload and import

Status: Draft, awaiting owner review

## Purpose

A user uploads one page or a whole manga in a common format, and gets a project whose pages are in the right order and ready to translate.

## User stories

- As a reader, I want to upload a single page or several images, so that I can translate a short excerpt.
- As a reader, I want to upload a whole volume as CBZ, CBR or PDF, so that I do not have to unpack it.
- As a reader, I want to know which files were skipped and why, so that no page goes missing unnoticed.

## Requirements

| ID | Requirement |
|---|---|
| FR-002-01 | A user can create a project from one or more PNG, JPEG or WebP images. |
| FR-002-02 | A user can create a project from one ZIP, CBZ, RAR or CBR archive. |
| FR-002-03 | A user can create a project from one PDF, where each PDF page becomes one project page. |
| FR-002-04 | The user chooses the target language: English, Russian or Uzbek. |
| FR-002-05 | The source language is detected automatically unless the user chooses Japanese, English, Russian, Uzbek, Korean or Chinese. |
| FR-002-06 | Separate images keep the order in which they were sent. Archive images are ordered by name with numbers compared as numbers, so page 2 comes before page 10. |
| FR-002-07 | A file is accepted only if its extension, declared type and actual content agree. |
| FR-002-08 | An upload over any limit in the limits table is refused or fails with a message naming that limit. |
| FR-002-09 | The upload request ends once the files are stored. Unpacking continues in the background, and the project shows whether it is importing, ready or failed. |
| FR-002-10 | Unusable files inside an archive are skipped. The project lists each one with a reason. |
| FR-002-11 | An import with no usable page fails with a reason the user can understand. |
| FR-002-12 | A failed import leaves no pages or image files behind. |
| FR-002-13 | An import interrupted by a restart runs again from the beginning, without duplicate pages. |
| FR-002-14 | Page images keep the exact bytes that were uploaded. PDF pages are saved without quality loss after conversion to images. |
| FR-002-15 | Names from uploaded files are never used as storage paths. |
| FR-002-16 | A user can list their projects, newest first, and open one to see its pages and their images. |
| FR-002-17 | A user can delete a project, including its image files. |
| FR-002-18 | Another user's project, page or image is answered as "not found". |
| FR-002-19 | A project is named by the user, or after the first uploaded file when no name is given. |
| FR-002-20 | A user can start at most 10 uploads per minute. |
| FR-002-21 | The web app offers drag and drop, image previews, upload progress and clear errors. Built in phase 6. |
| FR-002-22 | When background processing is not running, the health page says so. Waiting uploads are kept and imported once it runs again. |

### Limits

| Limit | Value |
|---|---|
| Whole upload | 500 MB |
| One image | 30 MB |
| Pages in a project | 500 |
| Image size | 50 megapixels, with no side longer than 40,000 pixels |
| Smallest image side | 100 pixels |
| Entries in an archive | 2,000 |
| Archive contents after unpacking | 2 GB, and no more than 100 times the archive's size |

The values are configurable. The long side limit leaves room for tall webtoon pages.

## Acceptance criteria

**AC-002-01** (FR-002-01, FR-002-06, FR-002-19)
- When a user uploads `b.png` and then `a.jpg` without a project name
- Then the project is named `b` and its pages are in the order `b.png`, `a.jpg`

**AC-002-02** (FR-002-02, FR-002-06)
- Given one CBZ and one CBR, each containing `page10.png`, `page2.png` and `page1.png`
- When each is imported
- Then the pages are in the order 1, 2, 10

**AC-002-03** (FR-002-03, FR-002-14)
- Given a PDF with 3 pages
- When it is imported
- Then the project has 3 pages in PDF order, saved in a lossless format

**AC-002-04** (FR-002-04, FR-002-05)
- When an upload names a target language other than English, Russian or Uzbek
- Then it is refused
- And when no source language is given, the project records it as automatic

**AC-002-05** (FR-002-07)
- Given a text file renamed to `page.png`
- When it is uploaded by itself
- Then it is refused with a message that it is not a valid image

**AC-002-06** (FR-002-08)
- Given an archive whose contents unpack beyond the limit, whatever size its headers claim
- When it is imported
- Then unpacking stops at the limit, the import fails and names that limit

**AC-002-07** (FR-002-09)
- Given a large PDF
- When it is uploaded
- Then the response arrives before its pages are converted, and the project is shown as importing and later as ready

**AC-002-08** (FR-002-10)
- Given an archive with 2 valid pages, one damaged image and one text file
- When it is imported
- Then the project is ready with 2 pages and lists 2 skipped files with their reasons

**AC-002-09** (FR-002-11, FR-002-12)
- Given an archive containing only text files, and another protected by a password
- When each is imported
- Then each fails with its own reason, and neither leaves page records or files

**AC-002-10** (FR-002-13)
- Given an import that stopped halfway because the server restarted
- When the server starts again
- Then the project becomes ready with each page present exactly once

**AC-002-11** (FR-002-14)
- When a page image is uploaded and then downloaded
- Then the two files are byte-for-byte identical

**AC-002-12** (FR-002-15)
- Given an archive entry named `../../evil.png`
- When it is imported
- Then nothing is written outside the storage folder

**AC-002-13** (FR-002-16, FR-002-18)
- Given projects owned by users A and B
- When A lists projects, and then asks for B's project, page and image directly
- Then A sees only their own project, and each direct request answers "not found"

**AC-002-14** (FR-002-17)
- When a user deletes a project
- Then its records and files no longer exist
- And another user's attempt to delete it answers "not found" and deletes nothing

**AC-002-15** (FR-002-20)
- When a user sends an 11th upload within a minute
- Then it is refused with a "try again later" response

**AC-002-16** (FR-002-22)
- Given the background worker is stopped
- When a user uploads a page
- Then the upload is accepted and stays importing, and the health page reports that the worker is not running
- And once the worker starts, the project becomes ready

## Edge cases

| Situation | Expected behaviour |
|---|---|
| Images mixed with an archive or PDF, or two archives | Refused: one kind of upload per project |
| Archive inside an archive | Skipped and listed |
| Folders inside an archive | Included, ordered by full path |
| Hidden and system files, such as `__MACOSX` or `Thumbs.db` | Ignored and not listed |
| The same image twice | Kept twice |
| Photo with a stored rotation | Shown upright; the stored file is unchanged |
| Animated WebP | Skipped, because it is not a page |
| Project deleted during import | The import stops and its files are removed |
| Disk becomes full | The import fails with a reason and its files are removed |
| Empty file or empty upload | Refused |

## Out of scope

- Adding, removing or reordering pages after the upload
- Resuming an interrupted upload
- Keeping the original archive or PDF after its pages are imported
- Storage quotas per user
- 7z, EPUB, AVIF, HEIC and TIFF
