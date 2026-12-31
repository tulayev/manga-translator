# 003: Text detection and OCR

Status: Approved 2026-12-30

## Purpose

The application finds the text on a page, reads it, and recognises its language. The result is a list of text blocks in reading order, ready to be translated one by one.

## User stories

- As a reader, I want dialogue found inside and outside speech bubbles, so that nothing important stays untranslated.
- As a reader, I want the language recognised for me, so that I only choose the language I want to read.
- As a careful editor, I want doubtful text marked, so that I know where to look.

## Requirements

| ID | Requirement | Phase |
|---|---|---|
| FR-003-01 | Text is found inside speech bubbles and outside them. Each region has a type, a position and a confidence. | 3 |
| FR-003-02 | The text of each region is read, with a confidence and the position of its parts. | 3 |
| FR-003-03 | Horizontal text and vertical Japanese text are both read. | 3 |
| FR-003-04 | Unless the user chose it, the source language is recognised from the text of the whole project: Japanese, English, Russian, Uzbek, Korean or Chinese. | 3 |
| FR-003-05 | When there is too little text to be sure of the language, the result is marked as uncertain. | 3 |
| FR-003-06 | Text that belongs to one bubble forms one block. Texts of different bubbles are never joined. | 3 |
| FR-003-07 | Blocks are numbered in reading order: from right to left for Japanese, otherwise from left to right, and from top to bottom. | 3 |
| FR-003-08 | Each block has a lasting identifier and keeps the parts it was made from. | 3 |
| FR-003-09 | A block that was found or read with low confidence is marked for review. It is not translated, and its part of the page stays unchanged. | 3 |
| FR-003-10 | A page without text is a normal result with no blocks. | 3 |
| FR-003-11 | Very tall pages are read completely, without cutting text in half or reporting it twice. | 4 |
| FR-003-12 | Light text on a dark background is read. | 4 |
| FR-003-13 | The reading models do not stay in memory while a page is translated, so that the translation model can start on a computer with 16 GB. | 3 |

## Acceptance criteria

**AC-003-01** (FR-003-01, FR-003-02, FR-003-06)
- Given the sample page with "I...!" in a bubble and two separate lines of dialogue on white
- When it is processed
- Then three separate dialogue blocks are found with the right text

**AC-003-02** (FR-003-03)
- Given a page with a vertical Japanese sentence in a bubble, written in two columns
- When it is processed
- Then one block contains the whole sentence, with the right column first

**AC-003-03** (FR-003-04, FR-003-05)
- Given texts in each of the six languages
- When the language is recognised
- Then each one is identified correctly
- And a project containing only "!?" and "12" is marked as uncertain

**AC-003-04** (FR-003-07)
- Given four bubbles, two above and two below
- When the source is Japanese, then the order is top right, top left, bottom right, bottom left
- And when it is English, the order is top left, top right, bottom left, bottom right

**AC-003-05** (FR-003-08)
- Given a block made of three lines
- Then it keeps all three lines with their positions, in order

**AC-003-06** (FR-003-09)
- Given a region read with a confidence below the limit
- Then its block is marked for review with the reason, and is neither translated nor cleaned

**AC-003-07** (FR-003-10)
- When a page without text is processed
- Then it succeeds with no blocks

**AC-003-08** (FR-003-11)
- Given a page 10 times taller than wide, with a bubble at every place where the page is divided for processing
- Then each bubble is found exactly once with its complete text

**AC-003-09** (FR-003-12)
- Given white text in a black bubble
- Then it is read correctly

**AC-003-10** (FR-003-13)
- When the text of a page has been read
- Then the reading models are released before the first block is translated
- And the next page is read with the same result as before

## Edge cases

| Situation | Expected behaviour |
|---|---|
| Drawn sound effects | Often missed or marked for review; the artwork stays unchanged |
| Small pronunciation hints beside Japanese characters | Not part of the text |
| Two languages on one page | Each block is read, and the main language is used for the project |
| Two bubbles that touch | Kept apart when they are detected separately; otherwise one block that the user can edit |
| Tilted text | Read when slightly tilted; otherwise marked for review |

## Out of scope

- Redrawing or explaining sound effects
- Recognising who is speaking
- Recognising panels as such; reading order is estimated from positions
