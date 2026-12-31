# 005: Cleanup and rendering, technical plan

Spec: [spec.md](spec.md) · Decision: [0005](../../decisions/0005-imaging-libraries.md)

## Approach

### Cleanup

1. **Find the bubble's inside.** Starting from the text, the connected background area within the detected bubble box is followed up to the border. If it leaks out, because the bubble is open, the text region is used instead.
2. **Mark the letters.** Pixels that differ from the background and form letter-sized shapes inside the text region are marked and slightly widened to include soft edges. Shapes connected to the border are never marked.
3. **Judge the background.** The colour spread around the letters decides between plain and patterned.
4. **Fill.** A plain background gets its own median colour. A patterned one gets inpainting, in phase 4.
5. **Check.** If the marked area is implausibly small or large for the text, the block is left alone and marked for review.

### Rendering

1. **Usable area.** The bubble's inside, reduced by a margin that depends on its size. For free text, it is the original text area, widened only into empty background and away from other blocks.
2. **Fitting.** For each font size, lines are filled using the width available at their height, so round bubbles are used well. The largest size that fits wins, up to 1.3 times the original letter height.
3. **Balance.** Among line breaks at that size, the one with the most even lines wins.
4. **Drawing.** Text is shaped with HarfBuzz and centred.

Fitting works on an interface that measures text, so it is tested without fonts.

## Interfaces and contracts

| Interface | Input | Output |
|---|---|---|
| `IImageCleanupService` | Image and blocks with translations | Cleaned image, usable area, method and review reasons per block |
| `ITranslatedTextRenderer` | Cleaned image, blocks, usable areas | Final image, font size, line count and fit result per block |

Fitting is decided before cleaning is applied, so that a text that does not fit leaves the original in place.

`TranslatePageHandler` in Application runs all steps of features 003 to 005 in order. The worker will call the same handler in phase 5.

## Preview tool

`tools/MangaTranslator.Preview` is a small command-line program for development. It runs `TranslatePageHandler` on a local image and writes the result, a picture with the detected areas, and a report with times and diagnostics. It contains no logic of its own.

## Font

Pangolin, under the SIL Open Font License, bundled with its licence. Of five free comic-style fonts with Russian letters (Pangolin, Comic Relief, Balsamiq Sans, Neucha and Shantell Sans), it is the only one that has the Uzbek ʻ (U+02BB). That sign has a gap as wide as a letter around it in this font, so it is drawn with the shape of ‘ (U+2018). The stored text keeps ʻ. A test checks that every required letter is there. The owner approved it, together with capitals and the text size, after seeing the first results on 2026-12-30.

## Test approach

| Criteria | Test |
|---|---|
| AC-005-01, 02, 04, 07, 10 | Image tests on small drawn pages |
| AC-005-03, 05 | Unit tests on fitting, plus image tests |
| AC-005-06 | Font test |
| AC-005-08, 09 | Phase 4 |
| AC-005-11 | Owner's judgement of the before/after images |

Tests check measurable properties, such as unchanged pixels outside a mask, and not exact pictures.

## Risks

- Text that touches the bubble border may be left in place, because separating it safely is hard.
- Russian and Uzbek texts are often longer than Japanese or English ones, so small bubbles will produce review marks.
