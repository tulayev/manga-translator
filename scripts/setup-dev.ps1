#Requires -Version 7
<#
.SYNOPSIS
Prepares the local database: creates .env, stores the connection string in user secrets, starts PostgreSQL.
.DESCRIPTION
Safe to run again. An existing .env is kept, because the database volume was created with its password.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$envFile = Join-Path $root '.env'

if (-not (Test-Path $envFile)) {
    $password = [Convert]::ToHexString([Security.Cryptography.RandomNumberGenerator]::GetBytes(24))
    Set-Content $envFile "POSTGRES_PASSWORD=$password"
    Write-Host 'Created .env with a random database password.'
}

$passwordLine = Get-Content $envFile | Where-Object { $_ -match '^POSTGRES_PASSWORD=.+' } | Select-Object -First 1
if (-not $passwordLine) { throw 'POSTGRES_PASSWORD is empty in .env.' }
$password = $passwordLine.Split('=', 2)[1]

$connection = "Host=localhost;Port=5433;Database=manga_translator;Username=manga_translator;Password=$password"
# Passed through standard input so the password does not appear in the process list.
@{ 'ConnectionStrings:Database' = $connection } | ConvertTo-Json |
    dotnet user-secrets set --project (Join-Path $root 'src/MangaTranslator.Api') | Out-Null
if ($LASTEXITCODE -ne 0) { throw 'Could not store the connection string in user secrets.' }

docker compose --project-directory $root up --detach --wait database
if ($LASTEXITCODE -ne 0) { throw 'PostgreSQL did not start. Is Docker running?' }
Write-Host 'The database is ready on localhost:5433.'
