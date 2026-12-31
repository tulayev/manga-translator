# 0010: Uzbek is offered as experimental, with Gemma 4

Status: Accepted
Date: 2026-12-31

## Context

[Spec 004](../specs/004-translation/spec.md) calls a model acceptable when at least 80% of 20 fixed English lines are good or understandable. The owner rated the Uzbek lines without seeing which model wrote them. The table shows every setting that was tried.

| Model | Setting | Good | Understandable | Wrong or refused | Acceptable |
|---|---|---|---|---|---|
| MADLAD-400 3B | Beam search with 4 beams | 10 | 4 | 6 | 70% |
| `gemma4:e2b` | Line alone | 8 | 5 | 7 | 65% |
| `gemma4:e2b` | Line alone, plain prompt | 7 | 6 | 7 | 65% |
| `gemma4:e2b` | With page context | 9 | 3 | 8 | 60% |
| MADLAD-400 3B | Greedy | 7 | 5 | 8 | 60% |
| NeuronAI-Uzbek | Line alone, either prompt | 0 | 2 | 18 | 10% |
| NeuronAI-Uzbek | With page context | 0 | 0 | 20 | 0% |

`gemma3:4b` had 6 to 18 of the 20 lines refused by the automatic checks and `translategemma:4b` all 20, so neither could reach 80% and they were not rated.

No model is acceptable. In that case the spec leaves the choice to the owner.

## Decision

The owner decided to offer Uzbek as experimental, translated by `gemma4:e2b` one line at a time. The app says that Uzbek is experimental wherever a target language is chosen.

`gemma4:e2b` is under Apache-2.0, according to the licence that is delivered with the model, so [decision 0009](0009-commercial-use-of-models.md) is met.

## Alternatives considered

| Option | Why not |
|---|---|
| MADLAD-400 3B | One line better out of 20, which is too little to prove a difference. It needs new code outside Ollama and peaked at about 7.4 GB of memory in the test. It dropped sentences and turned "I...!" into a religious statement. |
| Postpone Uzbek | The owner prefers an honest label over leaving the language out. |

## Consequences

- About one line in three may be wrong. Users can correct lines once the editor exists in phase 7.
- The test covered 20 lines from English only. Uzbek from Japanese is not measured.
- The model is a setting for each language, so a better one can replace it without code changes. The label goes away when a model reaches 80%.
- MADLAD-400 can be tried again. Its input must start with the word-start mark `▁` before the language tag, otherwise the output is unusable. It mostly answers in Cyrillic, which then has to be converted to Latin.
