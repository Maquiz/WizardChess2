#requires -Version 7.3
# Run the copy in the game's release directory. No credentials or network access.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$Stage,
    [Parameter(Mandatory)][string]$Player,
    [ValidateSet('Feature','Playtest')][string]$Scope = 'Feature',
    [string]$ExtraAsset
)
$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
$policy = Join-Path $PSScriptRoot 'criteria.json'
$criteria = Get-Content -LiteralPath $policy -Raw | ConvertFrom-Json -AsHashtable
$manifest = Join-Path $Stage 'assets/manifest.json'
$envelope = Get-Content -LiteralPath $manifest -Raw | ConvertFrom-Json
$payload = [Convert]::FromBase64String($envelope.payload)
$rsa = [Security.Cryptography.RSA]::Create()
try {
    $rsa.ImportFromPem($criteria.publicKey)
    if (!$rsa.VerifyData($payload,[Convert]::FromBase64String($envelope.signature),
        [Security.Cryptography.HashAlgorithmName]::SHA256,[Security.Cryptography.RSASignaturePadding]::Pss)) {
        throw 'Publisher signature mismatch.'
    }
} finally { $rsa.Dispose() }
$info = [Text.Encoding]::UTF8.GetString($payload) | ConvertFrom-Json
$exe = Get-Item -LiteralPath $Player
if ($info.game -cne $criteria.game -or $info.executable -cne $criteria.executable -or $exe.Name -cne $criteria.executable -or
    $info.build -lt 1 -or $info.tag -cne "v$($info.build)" -or !$info.parts.Count -or [string]::IsNullOrWhiteSpace($info.notes)) {
    throw 'Unexpected game, player, build, notes or parts.'
}
if ($Scope -eq 'Playtest' -and $info.notes -notmatch '\bplaytest\b') { throw 'Label playtest builds in the signed release notes.' }
$dir = $exe.DirectoryName
$data = $exe.BaseName + '_Data'
foreach ($file in $exe.Name,'UnityPlayer.dll',"$data/globalgamemanagers","$data/level0","$data/boot.config") {
    if ((Get-Item -LiteralPath (Join-Path $dir $file)).Length -le 0) { throw "Empty player file $file" }
}
if (Select-String -LiteralPath "$dir/$data/boot.config" -Pattern '^(player-connection-debug|wait-for-native-debugger|development)=1') {
    throw 'Debug player configuration detected.'
}

# Compare the reviewed player with every member of the signed split ZIP.
$temp = [IO.Path]::GetTempFileName()
try {
    $output = [IO.File]::OpenWrite($temp)
    try {
        $index = 0
        foreach ($part in $info.parts) {
            if ($part.name -cne ('part-{0:D4}.bin' -f $index++)) { throw 'Unexpected part sequence.' }
            $stream = [IO.File]::OpenRead((Join-Path $Stage "assets/$($part.name)"))
            try {
                if ($stream.Length -ne $part.size -or (Get-FileHash -InputStream $stream).Hash -cne $part.sha256) { throw "Bad part $($part.name)" }
                $stream.Position = 0
                $stream.CopyTo($output)
            } finally { $stream.Dispose() }
        }
    } finally { $output.Dispose() }
    $files = [Collections.Generic.Dictionary[string,IO.FileInfo]]::new([StringComparer]::Ordinal)
    foreach ($item in Get-ChildItem -LiteralPath $dir -Force -Recurse) {
        if ($item.Attributes -band [IO.FileAttributes]::ReparsePoint) { throw 'Remove links from the player.' }
        $relative = [IO.Path]::GetRelativePath($dir,$item.FullName).Replace('\','/')
        if ($item.PSIsContainer -or $relative -match 'DoNotShip|\.pdb$') { continue }
        if ($relative -match '(^|/)\.|\.(pem|pfx|key|log|env)$') { throw "Review $relative" }
        $files.Add($relative,$item)
    }
    $zip = [IO.Compression.ZipFile]::OpenRead($temp)
    try {
        foreach ($entry in $zip.Entries) {
            $file = $files[$entry.FullName]
            if (!$file -or $entry.Length -ne $file.Length) { throw "Unexpected or changed $($entry.FullName)" }
            $inputStream = $entry.Open()
            try {
                if ((Get-FileHash -InputStream $inputStream).Hash -cne (Get-FileHash -LiteralPath $file.FullName).Hash) { throw "Changed $($entry.FullName)" }
            } finally { $inputStream.Dispose() }
            [void]$files.Remove($entry.FullName)
        }
        if ($files.Count) { throw 'Staged archive is missing player files.' }
    } finally { $zip.Dispose() }
} finally { [IO.File]::Delete($temp) }

$checks = [ordered]@{ startup='Start this player and check for crashes and blocking errors.' }
if ($criteria.game -eq 'emberwake') { $checks.schema='Compare generated bindings with the deployed server schema.' }
if ($Scope -eq 'Feature') {
    if (!$criteria.features.Count) { throw 'Missing feature criteria.' }
    foreach ($key in $criteria.features.Keys) { $checks.Add($key,$criteria.features[$key]) }
    $checks.regression='Run relevant regression tests and record their results.'
    $checks.scope='Confirm the planned scope for this build is complete and all acceptance criteria passed.'
} else { $checks.limits='Record known playtest limitations and untested features.' }

$identity = [ordered]@{
    game=$info.game; build=$info.build; scope=$Scope
    manifest=(Get-FileHash -LiteralPath $manifest).Hash
    criteria=(Get-FileHash -LiteralPath $policy).Hash
    checker=(Get-FileHash -LiteralPath $PSCommandPath).Hash
    extraAsset=if ($ExtraAsset) { (Get-FileHash -LiteralPath $ExtraAsset).Hash } else { '' }
}
$path = Join-Path $Stage "$Scope.review.json"
if (!(Test-Path -LiteralPath $path)) {
    $template = [ordered]@{ candidate=$identity; reviewer=''; blockers=@('Triage outstanding issues'); checks=[ordered]@{} }
    foreach ($id in $checks.Keys) { $template.checks[$id]=@{ requirement=$checks[$id]; passed=$false; evidence='' } }
    $template | ConvertTo-Json -Depth 6 | Set-Content -LiteralPath $path -Encoding utf8NoBOM
}
$bytes = [IO.File]::ReadAllBytes($path)
$review = [Text.Encoding]::UTF8.GetString($bytes) | ConvertFrom-Json -AsHashtable
foreach ($field in $identity.Keys) {
    if ($identity[$field] -cne $review.candidate[$field]) { throw "Stale review ($field). Preserve it separately and review this candidate again." }
}
$pending = @(
    if ($review.reviewer -isnot [string] -or !$review.reviewer.Trim()) { 'Identify the reviewer.' }
    if ($review.blockers -isnot [array] -or $review.blockers.Count) { "Unresolved blockers $($review.blockers -join ', ')" }
    foreach ($id in $checks.Keys) {
        $item = $review.checks[$id]
        if (!$item -or $item.requirement -cne $checks[$id] -or $item.passed -isnot [bool] -or !$item.passed -or
            $item.evidence -isnot [string] -or !$item.evidence.Trim()) { "$id - $($checks[$id])" }
    }
)
if ($pending.Count) { throw "BLOCKED $($info.game) $($info.tag) $Scope. Review $path`n$($pending -join [Environment]::NewLine)" }
$approval = [Convert]::ToHexString([Security.Cryptography.SHA256]::HashData($bytes))
Write-Host "READY FOR APPROVAL | $($info.game) $($info.tag) | $Scope | $($review.reviewer)"
Write-Host "$($info.notes) | Review $path"
foreach ($id in $checks.Keys) { Write-Host "$id - $($review.checks[$id].evidence)" }
Write-Host "Approval ID $approval"
$approval
