# 005: Cleanup and rendering

Status: Approved 2026-12-30

## Purpose

The original lettering disappears and the translation takes its place, so that the page looks as if it had been published in the reader's language. This is the visible heart of the product.

## User stories

- As a reader, I want the translation inside the original bubble, so that I can read the page naturally.
- As a reader, I want the drawings untouched.
- As a careful editor, I want to know where the result needs a second look.

## Requirements

| ID | Requirement | Phase |
|---|---|---|
| FR-005-01 | Original lettering is removed only for blocks that have a translation to put in its place. | 3 |
| FR-005-02 | Bubble borders and all artwork outside the lettering stay unchanged. | 3 |
| FR-005-03 | On a plain background, lettering is replaced by the background colour and leaves no visible trace. | 3 |
| FR-005-04 | On a patterned background or artwork, the gap is filled carefully from its surroundings, and the block is marked for review. | 4 |
| FR-005-05 | When lettering cannot be told apart from the drawing, the original stays and the block is marked for review. | 3 |
| FR-005-06 | The translation is centred inside the bubble with a margin and never touches the border. | 3 |
| FR-005-07 | Text outside bubbles is drawn in the area of the original text, and never over other text or bubbles. | 3 |
| FR-005-08 | The text is as large as fits, but not much larger than the original lettering. | 3 |
| FR-005-09 | Lines break between words. A word is divided with a hyphen only when it does not fit otherwise. | 3 |
| FR-005-10 | When a text does not fit at the smallest readable size, the original stays and the block is marked for review. Text is never cut. | 3 |
| FR-005-11 | The translation is drawn in capital letters, as is usual in comics. | 3 |
| FR-005-12 | The font has every letter of English, Russian and Uzbek. A block with a missing character is marked for review instead of showing a placeholder. | 3 |
| FR-005-13 | Text is dark on a light background and light on a dark one. | 4 |
| FR-005-14 | Text over artwork has an outline that keeps it readable. | 4 |
| FR-005-15 | The result is a new lossless image with the size of the original. The original file is not changed. | 3 |
| FR-005-16 | Each block records how it was cleaned, the font size, the number of lines and every reason for review. | 3 |
| FR-005-17 | The same page, translations and settings give the same image. | 3 |

## Acceptance criteria

**AC-005-01** (FR-005-02, FR-005-03)
- Given a white bubble with a black border and black text on a drawn background
- When the text is replaced
- Then no pixel of the original lettering remains inside the bubble
- And every pixel of the border and outside the bubble is unchanged

**AC-005-02** (FR-005-01, FR-005-05)
- Given one translated block and one marked for review
- Then only the area of the first one changes

**AC-005-03** (FR-005-06, FR-005-08)
- Given a round bubble and a short, a medium and a long translation
- Then every drawn pixel is inside the bubble with the margin kept, and a longer text is never drawn larger than a shorter one

**AC-005-04** (FR-005-07)
- Given two texts on white that are close to each other
- Then their translations do not overlap

**AC-005-05** (FR-005-09, FR-005-10)
- Given a narrow bubble and a long Russian word
- Then the word is divided with a hyphen
- And given a text far too long for the bubble, the original stays, the block is marked for review, and nothing is drawn

**AC-005-06** (FR-005-11, FR-005-12)
- When "Щётка, ёлка" and "Gʻoz oʻtdi" are drawn
- Then they appear in capitals with every letter present

**AC-005-07** (FR-005-15, FR-005-17)
- When the same page is processed twice
- Then both results are identical and have the size of the original, and the original file has not changed

**AC-005-08** (FR-005-04, FR-005-14)
- Given text over a patterned background
- Then the lettering is removed, the new text has an outline, and the block is marked for review

**AC-005-09** (FR-005-13)
- Given white text in a black bubble
- Then the translation is white on black

**AC-005-10** (FR-005-16)
- When a page is finished
- Then each block states its cleaning method, font size, line count and review reasons

**AC-005-11** (all)
- When the owner looks at the sample page in Russian, English and Uzbek
- Then they judge the result good enough to show to others

## Edge cases

| Situation | Expected behaviour |
|---|---|
| Tall, narrow bubble made for vertical Japanese | The whole width of the bubble is used, not only the original column |
| Bubble without a closed border, or cut by the page edge | The area of the original text is used |
| Two texts in one joined bubble | Each stays in its own part |
| Grey or slightly dirty scan | Treated as plain when the variation is small |
| Tilted original text | The translation is drawn straight |
| Title or logo over artwork | Marked for review; replaced from phase 4 on when the lettering can be separated |

## Out of scope

- Copying the original font or lettering style
- Curved or tilted text
- Artificial intelligence that repaints artwork
