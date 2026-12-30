#Requires -Version 7
<#
.SYNOPSIS
Fails when a requirement has no proof listed in docs/traceability.md, or a finished automated one has no tagged test.
#>
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$idPattern = '(?:NFR-\d{2}|FR-\d{3}-\d{2})'

$specs = @(Get-Item (Join-Path $root 'docs/product-spec.md')) +
    @(Get-ChildItem (Join-Path $root 'docs/specs') -Recurse -Filter 'spec.md' -ErrorAction SilentlyContinue)
$required = $specs | Get-Content | Select-String "^\|\s*($idPattern)\s*\|" |
    ForEach-Object { $_.Matches[0].Groups[1].Value } | Sort-Object -Unique

$rows = @{}
Get-Content (Join-Path $root 'docs/traceability.md') |
    Select-String "^\|\s*($idPattern)\s*\|\s*(.*?)\s*\|.*\|\s*(\w+)\s*\|\s*$" | ForEach-Object {
        $groups = $_.Matches[0].Groups
        $rows[$groups[1].Value] = @{ Proof = $groups[2].Value; Status = $groups[3].Value }
    }

$testFiles = @(Get-ChildItem (Join-Path $root 'tests') -Recurse -Filter '*.cs') +
    @(Get-ChildItem (Join-Path $root 'src/MangaTranslator.Web/src') -Recurse -Filter '*.spec.ts' -ErrorAction SilentlyContinue)
$tested = $testFiles | Get-Content | Select-String $idPattern -AllMatches |
    ForEach-Object { $_.Matches.Value } | Sort-Object -Unique

$problems = @(
    foreach ($id in $required) {
        if (-not $rows.ContainsKey($id) -or -not $rows[$id].Proof) { "${id}: no test or manual check listed" }
        elseif ($rows[$id].Status -ne 'Planned' -and $rows[$id].Proof -match 'Automated' -and $id -notin $tested) {
            "${id}: marked $($rows[$id].Status), but no test is tagged with it"
        }
    }
    foreach ($id in $rows.Keys | Sort-Object) { if ($id -notin $required) { "${id}: listed but not defined in any spec" } }
)

if ($problems) { $problems | Write-Host; exit 1 }
Write-Host "$(@($required).Count) requirements checked, no gaps."
