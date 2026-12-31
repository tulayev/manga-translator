# 003: Text detection and OCR, technical plan

Spec: [spec.md](spec.md) · Decision: [0003](../../decisions/0003-detection-and-ocr-models.md)

## Approach

1. **Detect.** The comic detector returns three kinds of boxes: bubble, text in a bubble, and free text. Overlapping duplicates are removed, and each text is linked to the bubble that contains it.
2. **Read.** Each text region is cut out with a small margin and read by the general OCR.
3. **Recognise the language.** Characters are counted by script over all texts. Hiragana or katakana means Japanese, Hangul Korean, Cyrillic Russian, and Chinese characters alone Chinese. English and Uzbek share an alphabet and are told apart by typical words and letter pairs. To get that first text, a sample of regions is read with every reading model, and the most confident one is used.
4. **Read again.** All regions are then read with the model for the recognised language, unless that was the one already used. Japanese uses the manga OCR, which handles vertical text and pronunciation hints but gives no positions of single characters, so positions come from the detector. The general OCR cannot read vertical Japanese at all.
5. **Group and order.** Fragments in a region are joined into lines and sentences. Blocks are ordered in rows from top to bottom, with the direction given by the language.

## Interfaces and contracts

All live in Application and use its own geometry types, not those of a library.

| Interface | Input | Output |
|---|---|---|
| `ITextRegionDetector` | Image | Regions with kind, box, confidence and optional bubble box |
| `IOcrService` | Image, regions, language or none | The language it was read in, and fragments per region with text, box, confidence, orientation |

`SourceLanguageDetector`, `TextBlockGrouper` and `ReadingOrder` are plain classes in Application without interfaces: they are our own logic, with nothing to replace.

A `PageImage` holds decoded pixels and is created once per page. Rotation stored in the file is applied when decoding.

## Limits and thresholds

Thresholds for detection and reading confidence are settings.

| Setting | Value | Reason |
|---|---|---|
| Detection confidence for a region to be reported | 0.3 | Everything above it is listed |
| Detection confidence for editing | 0.5 | Below it, the block is marked for review |
| Reading confidence for editing | 0.6 | Below it, the block is marked for review |
| Enlargement before reading | Up to 2 times, on pages less than 1,800 pixels wide | On the sample page this fixed every misread line of dialogue |

## Technical notes

- ONNX sessions are created once and shared, because loading them is slow. They run on the CPU.
- `RapidOcrNet` brings ONNX Runtime 1.29.0. The project uses the same version for its own models.
- The manga OCR writes one character at a time and has no cached state, so its cost grows with text length. The output is limited to 300 characters. Its confidence is the average probability of the chosen characters.

## Data changes

None in phase 3. Blocks are stored in the database from phase 5, when jobs use the pipeline.

## Test approach

| Criteria | Test |
|---|---|
| AC-003-03, 04, 05, 06 | Unit tests on our own logic with fake readings |
| AC-003-10 | Unit test on the order of the steps, and a model test that reads a page again after the release |
| AC-003-01, 02, 07 | Model tests: real models on small pages drawn by the tests |
| AC-003-08, 09 | Phase 4 |

Model tests need the downloaded models, so they form a separate test project, `MangaTranslator.ModelTests`. They are run on their own to avoid exhausting memory, and never call Ollama.

## Risks

- The detector may miss small or unusual texts. The missed text simply stays on the page.
- General OCR may misread hand-lettered fonts. Quality is checked on real pages before phase 4.
