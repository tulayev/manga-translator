# 0011: Gemma 4 for all target languages

Status: Accepted
Date: 2026-12-31

## Context

[Spec 004](../specs/004-translation/spec.md) compares models on fixed manga lines. For Russian, the owner rated 20 lines translated from English without seeing which model wrote them. A model is acceptable from 80%.

| Model | Setting | Good | Understandable | Wrong | Acceptable |
|---|---|---|---|---|---|
| `gemma3:4b` | Line alone, plain prompt | 19 | 1 | 0 | 100% |
| `translategemma:4b` | Line alone | 16 | 4 | 0 | 100% |
| `gemma4:e2b` | With page context | 18 | 1 | 1 | 95% |
| `gemma4:e2b` | Line alone | 17 | 2 | 1 | 95% |
| `gemma4:e2b` | Line alone, plain prompt | 14 | 5 | 1 | 95% |
| `gemma3:4b` | Line alone | 14 | 3 | 3 | 85% |
| `gemma3:4b` | With page context | 14 | 2 | 4 | 80% |

The rating covers English originals only, while Japanese is a main source language. The same models therefore also translated 8 Japanese lines into Russian and English. Claude judged these while seeing the model names, so this is weaker evidence than the rating:

- Into Russian, the winner of the rating got about half of the lines wrong, one of them with the opposite meaning. `gemma4:e2b` with page context had one mistranslated line.
- Into English, `gemma4:e2b` and `translategemma:4b` were about equal. Every model got the same line wrong.

## Decision

`gemma4:e2b` translates into every target language: with page context into English and Russian, and one line at a time into Uzbek, as in [decision 0010](0010-uzbek-as-experimental.md).

The spec's rule, by which the best rating wins, would have chosen `gemma3:4b` for Russian. The owner accepted this exception, because the difference is one line out of 20 and the result from Japanese is much better.

`gemma4:e2b` is under Apache-2.0, according to the licence that is delivered with the model, so [decision 0009](0009-commercial-use-of-models.md) is met.

## Alternatives considered

| Option | Why not |
|---|---|
| `gemma3:4b` for Russian | Poor results from Japanese. Gemma terms of use with usage restrictions. |
| `translategemma:4b` for English and Russian | No clear advantage, a second model to install, and the same terms of use |

## Consequences

- One model of 4.6 GB is installed instead of two, and nothing is reloaded when the target language changes.
- Quality from Japanese was checked on 8 lines only, and has to be confirmed on real pages.
- The other models can still be set for each language in the configuration.
