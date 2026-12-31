# Manga Translator

Upload a manga page or a whole manga, choose a language, and get the same manga back with its text translated in place. Everything runs on your own computer, free of charge.

> **Status:** the backend for accounts, uploading and importing works. Translating a page works as a command-line preview. The web screens are not built yet. Progress is tracked in [docs/README.md](docs/README.md).

Target languages: English, Russian and Uzbek. Uzbek is experimental: in a blind test of 20 lines, about one in three was wrong. See [decision 0010](docs/decisions/0010-uzbek-as-experimental.md).

## Documentation

This project uses spec-driven development. Start with [docs/README.md](docs/README.md). The design is described in [docs/architecture.md](docs/architecture.md), and the reasons behind it in [docs/decisions](docs/decisions/).

## Requirements

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js 24](https://nodejs.org/)
- [Docker](https://www.docker.com/), for PostgreSQL
- [Ollama](https://ollama.com/download), for the translation model
- [PowerShell 7](https://learn.microsoft.com/powershell/), for the setup scripts
- About 10 GB of free disk space for models

A GPU is optional. Ollama uses a supported one automatically.

## Setup

Run these from the repository root:

```powershell
pwsh scripts/setup-dev.ps1       # creates local secrets and starts PostgreSQL on port 5433
pwsh scripts/setup-models.ps1    # downloads about 9 GB of models and checks them
npm install --prefix src/MangaTranslator.Web
```

Both scripts can be run again safely.

## Run

In three terminals:

```powershell
dotnet run --project src/MangaTranslator.Api
dotnet run --project src/MangaTranslator.Worker
npm start --prefix src/MangaTranslator.Web
```

Open http://localhost:4200. The API reports its own state and that of the worker at http://localhost:4200/health/ready. In development, both create or update the database tables when they start.

Uploads, pages and login keys are stored in the `storage` folder, which is not part of the repository. The HTTP interface is described in [docs/api/openapi.yaml](docs/api/openapi.yaml).

### Translate a page from the command line

A development tool runs the translation without the web app. Ollama and the models are needed, but no database:

```powershell
dotnet run --project tools/MangaTranslator.Preview -- ru local-samples/out page.png
```

The target is `en`, `ru` or `uz`. The output folder receives the translated page, a picture with the areas that were found, and a report. Expect mistakes in Uzbek, which is experimental.

## Test

```powershell
dotnet test MangaTranslator.slnx                         # needs Docker and the downloaded models
npm test --prefix src/MangaTranslator.Web -- --watch=false
pwsh scripts/check-traceability.ps1                      # every requirement has a proof
```

## Model licences

| Model | Use | Licence |
|---|---|---|
| `ogkalu/comic-text-and-bubble-detector` | Finding text and bubbles | Apache-2.0 |
| `monkt/paddleocr-onnx` (PP-OCRv5) | General OCR | Apache-2.0 |
| `mayocream/manga-ocr-onnx` | Japanese OCR | Apache-2.0 |
| `translategemma:4b` | Translation into English and Russian | Gemma terms of use |
| `gemma4:e2b` | Translation into Uzbek | Apache-2.0 |

Models are downloaded by the setup script and are not part of this repository.

Translations are drawn with the font Pangolin, under the [SIL Open Font License](src/MangaTranslator.Infrastructure/Lettering/Fonts/Pangolin-OFL.txt).
