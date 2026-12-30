# Manga Translator

Upload a manga page or a whole manga, choose a language, and get the same manga back with its text translated in place. Everything runs on your own computer, free of charge.

> **Status:** the project foundation is in place. Uploading and translating are not built yet. Progress is tracked in [docs/README.md](docs/README.md).

Target languages: English, Russian and Uzbek.

## Documentation

This project uses spec-driven development. Start with [docs/README.md](docs/README.md). The design is described in [docs/architecture.md](docs/architecture.md), and the reasons behind it in [docs/decisions](docs/decisions/).

## Requirements

- [.NET SDK 10](https://dotnet.microsoft.com/download)
- [Node.js 24](https://nodejs.org/)
- [Docker](https://www.docker.com/), for PostgreSQL
- [Ollama](https://ollama.com/download), for the translation model
- [PowerShell 7](https://learn.microsoft.com/powershell/), for the setup scripts
- About 5 GB of free disk space for models

A GPU is optional. Ollama uses a supported one automatically.

## Setup

Run these from the repository root:

```powershell
pwsh scripts/setup-dev.ps1       # creates local secrets and starts PostgreSQL on port 5433
pwsh scripts/setup-models.ps1    # downloads about 4 GB of models and checks them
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

Open http://localhost:4200. The API reports its state at http://localhost:4200/health/ready. The worker logs at startup whether the database, Ollama and the models are ready.

## Test

```powershell
dotnet test MangaTranslator.slnx                         # integration tests need Docker
npm test --prefix src/MangaTranslator.Web -- --watch=false
pwsh scripts/check-traceability.ps1                      # every requirement has a proof
```

## Model licences

| Model | Use | Licence |
|---|---|---|
| `ogkalu/comic-text-and-bubble-detector` | Finding text and bubbles | Apache-2.0 |
| `monkt/paddleocr-onnx` (PP-OCRv5) | General OCR | Apache-2.0 |
| `mayocream/manga-ocr-onnx` | Japanese OCR | Apache-2.0 |
| `translategemma:4b` | Translation | Gemma terms of use |

Models are downloaded by the setup script and are not part of this repository.
