# 0004: Ollama for translation, with a model per target language

Status: Accepted for the runtime; the Uzbek candidates are replaced by [0009](0009-commercial-use-of-models.md), and the models are decided in [0010](0010-uzbek-as-experimental.md) and [0011](0011-gemma4-for-all-languages.md)
Date: 2026-12-30

## Context

Translation must be local and free, produce English, Russian and Uzbek, and fit a 6 GB GPU or run on the CPU.

## Decision

Use Ollama behind `ITranslationService`. The model is configured per target language. `translategemma:4b` is the starting default.

### Undecided: Uzbek

A user reports that Uzbek is in TranslateGemma's prompt template but not in its technical report, so its quality is unknown. In phase 3 the same manga lines are translated by each candidate, in this order of preference:

1. `translategemma:4b`: needs nothing extra.
2. `gemma3:4b`: also runs in Ollama.
3. `nllb-200-distilled-600M` as ONNX: lists Uzbek, but its licence (CC-BY-NC-4.0) forbids commercial use. Requires the owner's explicit acceptance.

`google/madlad400-3b-mt` (Apache-2.0, lists Uzbek) is the reserve. Running it from .NET is unproven.

#### Early evidence, 2026-12-30

A smoke test of three short English lines through `translategemma:4b` gave unusable Uzbek:

- The output was in Cyrillic, even when Latin script (`uz-Latn`) was requested.
- Meanings were wrong. "Don't be afraid, Denji!" became "Ҳурматинг, Денжи!", roughly "Your respect, Denji!".

English and Russian lines in the same test were good. The sample is tiny, but it makes candidate 1 unlikely for Uzbek. The configuration still names it as a placeholder until the phase 3 comparison.

The owner reviews the samples, and a new decision record states the result.

For English and Russian, `translategemma:4b` is also compared with `gemma3:4b` given whole-page context.

## Alternatives considered

| Option | Why not |
|---|---|
| Model embedded through LLamaSharp | GPU setup and changing models are harder |
| Cloud translation | Breaks the local and free principle |

## Consequences

- Ollama is a separate prerequisite, and the application must explain clearly when it is unavailable.
- Gemma models are distributed under Google's Gemma terms, not an open-source licence. The README must say so.
