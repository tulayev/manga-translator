#Requires -Version 7
<#
.SYNOPSIS
Downloads the detection, OCR and translation models. About 5.5 GB in total.
.DESCRIPTION
Files come from fixed revisions listed in models/manifest.json and are checked against SHA-256.
Valid files are kept and partial ones are resumed, so the script can be run again after an interruption.
#>
param([switch]$SkipOllama)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$modelsRoot = Join-Path $root 'models'
$manifest = Get-Content (Join-Path $modelsRoot 'manifest.json') -Raw | ConvertFrom-Json

$failures = $manifest.files | ForEach-Object -ThrottleLimit 4 -Parallel {
    $file = $_
    $target = Join-Path $using:modelsRoot $file.path
    $partial = "$target.partial"

    try {
        if ((Test-Path $target) -and (Get-FileHash $target -Algorithm SHA256).Hash -eq $file.sha256) {
            Write-Host "Already valid: $($file.path)"
            return
        }

        New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
        $url = "https://huggingface.co/$($file.repository)/resolve/$($file.revision)/$($file.source)"
        # Resuming an already complete file returns a response object, which must not be collected as a failure.
        Invoke-WebRequest $url -OutFile $partial -Resume -MaximumRetryCount 3 -RetryIntervalSec 5 -ProgressAction SilentlyContinue | Out-Null

        if ((Get-FileHash $partial -Algorithm SHA256).Hash -ne $file.sha256) {
            Remove-Item $partial
            throw 'checksum mismatch'
        }

        Move-Item $partial $target -Force
        Write-Host "Downloaded: $($file.path)"
    }
    catch {
        "$($file.path): $($_.Exception.Message)"
    }
}
if ($failures) { throw "Some model files failed:`n$($failures -join "`n")" }

if (-not $SkipOllama) {
    $ollama = (Get-Command ollama -ErrorAction SilentlyContinue)?.Source
    # A shell opened before Ollama was installed does not have it on PATH yet.
    if (-not $ollama -and $env:LOCALAPPDATA) { $ollama = Join-Path $env:LOCALAPPDATA 'Programs/Ollama/ollama.exe' }
    if (-not $ollama -or -not (Test-Path $ollama)) { throw 'Ollama is not installed. See https://ollama.com/download.' }

    foreach ($model in $manifest.ollamaModels) {
        & $ollama pull $model
        if ($LASTEXITCODE -ne 0) { throw "Could not download $model. Is Ollama running?" }
    }
}
Write-Host 'All models are ready.'
