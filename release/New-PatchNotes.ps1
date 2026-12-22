#requires -Version 7.3
# Kept alongside each game's release checks. No credentials, network or player modifications.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateRange(1,2147483647)][int]$Build,
    [ValidateSet('Feature','Playtest')][string]$Scope = 'Feature',
    [string]$Since
)
$ErrorActionPreference = 'Stop'
$PSNativeCommandUseErrorActionPreference = $true
$root = Split-Path $PSScriptRoot
$game = (Get-Content "$PSScriptRoot/criteria.json" -Raw | ConvertFrom-Json).game
$baseline = Get-Content "$PSScriptRoot/patch-base.json" -Raw | ConvertFrom-Json
$folder = Join-Path $PSScriptRoot '.patches'
$version = "0.1.$Build"
$path = Join-Path $folder "$version.$Scope.json"
if (Test-Path -LiteralPath $path) {
    Write-Host "Keeping existing draft $path"
    return $path
}
if ($Build -le $baseline.build) { throw "Choose a newer build than $($baseline.build)." }
[void][IO.Directory]::CreateDirectory($folder)
foreach ($file in Get-ChildItem -LiteralPath $folder -Filter '*.published.json' -File) {
    $receipt = Get-Content -LiteralPath $file.FullName -Raw | ConvertFrom-Json
    if ($receipt.game -eq $game -and $receipt.build -gt $baseline.build -and $receipt.build -lt $Build) {
        $baseline = $receipt
    }
}
if (!$Since) {
    $Since = $baseline.revision
    # A release-only push may omit the developer's private source history.
    # Use the commit that added this project's baseline on a fresh checkout.
    if (!$baseline.version) {
        $present = & {
            $PSNativeCommandUseErrorActionPreference = $false
            git -C $root rev-parse -q --verify --end-of-options "$Since^{commit}"
        }
        if (!$present) {
            $Since = git -C $root log -1 --format=%H --diff-filter=A -- release/patch-base.json
            if (!$Since) { throw 'Missing patch history. Specify -Since with a known source commit.' }
            Write-Host "Using the first patch tooling commit on this checkout: $Since"
        }
    }
}
$from = git -C $root rev-parse --verify --end-of-options "$Since^{commit}"
$head = git -C $root rev-parse HEAD
# Prefer explicitly authored player-facing lines. Otherwise suggest gameplay subjects only.
$subjects = @(git -C $root log --reverse --no-merges --format='%s%x1f%(trailers:key=Patch-Note,valueonly,separator=%x1f)' "$from..$head" -- . ':(exclude)release/**' ':(exclude,glob,icase)**/*.md')
$lines = @(foreach ($commit in $subjects) {
    $parts = $commit -split [char]31
    $summary = $parts[0]
    if ($parts.Count -gt 1 -and $parts[1]) { $parts[1..($parts.Count-1)]; continue }
    if ($summary -match '^(feat|fix|perf|balance|gameplay)(\([^)]*\))?!?:\s*(.+)$') { $Matches[3]; continue }
    if ($summary -match '^(add|fix|improve|rebalance|adjust|reduce|increase|prevent|restore|remove|redesign|change|correct|allow|introduce)\w*\b' -and
        $summary -notmatch '\b(test[s]?|CI|build pipeline|launcher|documentation|tooling|publisher|editor scripts?)\b') { $summary }
}) | Where-Object { $_ -and $_.Trim() } | Select-Object -Unique
# Working files can be different from the reviewed player. Keep these hints local.
$changes = @(git -C $root status --porcelain=v1 -uall -- ':(glob)**/Assets/**' ':(glob)**/ProjectSettings/**' ':(glob)**/Packages/manifest.json')
$hints = @($changes | Where-Object { $_ -notmatch '\.meta$' } | Select-Object -First 30)
$draft = [ordered]@{
    game=$game; build=$Build; version=$version; scope=$Scope
    since=$from; revision=$head
    notes=@(if ($Scope -eq 'Playtest') { 'Playtest' }; foreach ($line in $lines) { "- $($line.Trim())" })
    reviewed=$false
    localReviewOnly=[ordered]@{
        changedFiles=$changes.Count; examples=$hints
        reminder='Confirm the changes in this player, add missing changes and known limitations, and remove private or technical details. Only notes are public.'
    }
}
$draft | ConvertTo-Json -Depth 5 | Out-File -LiteralPath $path -Encoding utf8NoBOM -NoClobber
Write-Host "Drafted $game v$version from $from through $head. $($changes.Count) working tree changes to review."
Write-Host ($draft.notes -join [Environment]::NewLine)
$path
