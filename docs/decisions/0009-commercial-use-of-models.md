# 0009: Only models that allow commercial use

Status: Accepted
Date: 2026-12-30

## Context

The product may earn money in the future. Some translation models allow only non-commercial use.

## Decision

Every model used or shipped by default must allow commercial use. `nllb-200-distilled-600M` (CC-BY-NC-4.0) is ruled out, which removes candidate 3 from [decision 0004](0004-local-translation-runtime.md).

For Uzbek, phase 3 compares:

1. `gemma3:4b`, through Ollama.
2. `google/madlad400-3b-mt` (Apache-2.0, lists Uzbek), after proving that it can run from .NET.
3. `translategemma:4b`, only as the baseline, after its poor first test.

If none is good enough, further candidates are searched for under the same licence rule. If that also fails, the owner decides whether Uzbek ships as experimental or is postponed.

## Alternatives considered

| Option | Why not |
|---|---|
| Use NLLB now and replace it later | Quality tuning would be redone, and the replacement might be forgotten |

## Consequences

- Uzbek has fewer candidates, so it is a larger risk than before.
- Gemma models allow commercial use under Google's Gemma terms, which include usage restrictions. These terms, and those of every other model, must be reviewed again before any commercial launch.
