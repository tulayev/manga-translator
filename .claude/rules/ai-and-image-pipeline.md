# AI and Image Pipeline Rules

The visual translation pipeline is the project's differentiating feature.

## Pipeline

OCR -> text grouping -> region/bubble estimation -> mask -> cleanup/inpainting -> translation -> text fitting -> rendering -> output image.

## Rules

- Keep OCR, translation, region detection, cleanup and rendering separate.
- Preserve OCR confidence and coordinates.
- Do not translate each OCR word independently when they belong to one sentence/block.
- Group text based on spatial proximity, orientation and reading order.
- Support vertical Japanese text where the selected OCR engine allows it.
- Keep source and translated text associated with the same stable block identifier.
- Preserve original image dimensions unless resizing is explicitly requested.
- Never overwrite the source image.
- Make generated images reproducible where practical.
- Use deterministic image-processing algorithms for cleanup when possible.
- If bubble detection is uncertain, prefer a safe fallback rather than destroying artwork.
- Automatically fit translated text to the available region.
- Avoid text overflow.
- Keep margins inside speech bubbles.
- Preserve line breaks when they improve readability, but allow language-specific reflow.
- Store processing diagnostics needed for debugging.

## Quality

The application should prefer "slightly imperfect but safe" over "aggressively edited and visually damaged".

If the system cannot confidently clean a region, mark it for manual editing.
