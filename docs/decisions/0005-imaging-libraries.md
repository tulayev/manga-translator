# 0005: OpenCV for cleanup, Skia for text

Status: Accepted
Date: 2026-12-30

## Context

Removing lettering needs masks, contours and inpainting. Drawing translations needs accurate measuring and correct Cyrillic and Uzbek letters.

## Decision

- `OpenCvSharp4` for masks, bubble shapes and inpainting.
- `SkiaSharp` 3.119.x with HarfBuzz for measuring and drawing text.
- A bundled comic-style font under the SIL Open Font License that covers Latin, Cyrillic and U+02BB. The exact font is chosen in phase 3 and proven by a glyph coverage test.
- Flat backgrounds are filled with their sampled colour. Inpainting is used only for textured backgrounds, and those blocks are flagged.

## Alternatives considered

| Option | Why not |
|---|---|
| Generative inpainting model | Slow on a CPU, can invent artwork, and is harder to reproduce |
| Drawing text with OpenCV | No proper font support |
| System fonts | Results would differ between machines |

## Consequences

- Cleanup is deterministic, so it can be tested on small generated images.
- Text over detailed artwork may leave visible traces.
