# 0003: Local detection and OCR models

Status: Accepted, to be validated in phase 3
Date: 2026-12-30

## Context

The product must find text inside and outside bubbles, and read both horizontal text and vertical Japanese, without Python or a GPU.

## Decision

Run these models with ONNX Runtime on the CPU:

| Task | Model | Licence |
|---|---|---|
| Bubble and text regions | `ogkalu/comic-text-and-bubble-detector` | Apache-2.0 |
| General OCR | PP-OCRv5 from `monkt/paddleocr-onnx`, through `RapidOcrNet` 4.2.0 | Apache-2.0 |
| Japanese OCR | `mayocream/manga-ocr-onnx` | Apache-2.0 |

A setup script downloads fixed revisions and verifies their checksums. Model files are not committed.

## Alternatives considered

| Option | Why not |
|---|---|
| Bubble detection by contours only | Fails on open bubbles and free text. Contours are still used to refine shapes. |
| Tesseract | Not designed for manga lettering or vertical dialogue |
| `l0wgear/manga-ocr-2025-onnx` | Much smaller, but its repository declares no licence |

## Consequences

- `RapidOcrNet` 4.2.0 is built against SkiaSharp 3.119.1, so SkiaSharp stays on 3.119.x.
- The Japanese model returns text without per-character positions, so positions and region confidence come from the detector.
- Artistic sound effects will often be missed or misread. They are left untouched and flagged.
