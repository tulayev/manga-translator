# 004: Translation, technical plan

Spec: [spec.md](spec.md) · Decisions: [0004](../../decisions/0004-local-translation-runtime.md), [0009](../../decisions/0009-commercial-use-of-models.md), [0010](../../decisions/0010-uzbek-as-experimental.md), [0011](../../decisions/0011-gemma4-for-all-languages.md)

## Approach

`TranslateBlocksHandler` in Application decides what needs translating, calls the model, checks each answer and retries. `ITranslationService` only talks to the model.

| Interface | Input | Output |
|---|---|---|
| `ITranslationService` | Text, source language, target language, neighbouring lines, attempt number | Raw answer |

The checks on answers belong to Application, so they apply to every future model.

- **Checks:** not empty, right alphabet for the target, not equal to the source, no line that starts an explanation, and no more than 4 times the source length plus 20 characters. Japanese and Chinese sources get a larger allowance, because their text is much shorter. Words that mix alphabets, Turkish letters in Uzbek and code characters such as `}` are refused too. So is the same word or phrase 5 times in a row, unless the source repeats itself at least 3 times.
- **Endless answers:** Ollama stops a model that repeats itself. This counts as an unusable answer and is tried again. Every other server error fails the page with its reason.
- **Uzbek:** the variants `'`, `‘`, `’`, `` ` `` and `´` after O or G become ʻ (U+02BB). Elsewhere they become ʼ (U+02BC).
- **Repeatable answers:** temperature 0 and a fixed seed. A retry uses another seed and a small temperature, since the same request would give the same answer.
- **Prompts:** TranslateGemma has a fixed, documented format. General models get a short instruction and return JSON in a set structure. A plain style with one sentence exists for small models that such an instruction confuses. A prompt style is part of each model's configuration.

## Configuration

`Ollama:ModelsByTargetLanguage` becomes a list per target language with model name and prompt style. The health check keeps verifying that the models are installed.

## Model comparison

A command in the preview tool translates the fixed lines with every candidate and writes a local page on which the owner rates each translation, and a separate key. The page shows equal translations once, shuffles their order on every line and does not name models. A model with more than 20% refused lines is not shown, because it cannot reach the required 80%.

| Candidate | How it runs | Note |
|---|---|---|
| `translategemma:4b`, `gemma3:4b` | Ollama | Gemma terms of use |
| `gemma4:e2b` | Ollama, 4.6 GB | Apache-2.0. The larger `e4b` is 6.6 GB and does not fit the 6 GB graphics card. |
| NeuronAI-Uzbek | Ollama, imported from the publisher's own files | Apache-2.0, based on Qwen3-4B. The newer NeuronAI-4B is non-commercial and excluded. |
| MADLAD-400 3B | ONNX Runtime, about 3.7 GB in the export that was tested | Apache-2.0. Tried last, because it needs extra code. Tested with a separate program that is not part of the repository. |

Each licence is checked at its source before a model becomes a default.

## Failure handling

- Ollama not reachable, model missing, or no answer within the time limit: the page fails with a specific reason.
- The model crashes while starting: the request is sent again after 5 seconds, up to 2 times. `gemma4:e2b` reserves more memory than is usually free on a computer with 16 GB, so its start depends on Windows enlarging the page file in time. To lower the need, the reading models are released first (FR-003-13), and the weights are read directly from the file (`use_mmap`), which saves about 2 GB.
- Loading a model takes several seconds, and far longer on the very first run, so the time limit for the first answer is 5 minutes.

## Test approach

| Criteria | Test |
|---|---|
| AC-004-01 to 06, 08, 10 | Unit tests with a fake model and a fake HTTP server |
| AC-004-07 | Manual check with networking disabled |
| AC-004-09 | Component test in phase 6 |
| Choosing the models | Manual, judged by the owner |

## Risks

- **Uzbek is below the bar.** The chosen model reached 65% instead of 80%, so Uzbek is offered as experimental.
- Context improves tone but may leak neighbouring lines into an answer. The length check catches most of these.
