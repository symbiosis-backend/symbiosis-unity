[CmdletBinding()]
param(
    [string]$SourceProject = 'C:\Unity Projects\Symbiosis',
    [string]$SnapshotProject = 'C:\Unity Projects\Symbiosis-release-ios-20261128'
)
$ErrorActionPreference = 'Stop'
$source = (Resolve-Path -LiteralPath $SourceProject).Path.TrimEnd('\')
$snapshot = [IO.Path]::GetFullPath($SnapshotProject).TrimEnd('\')
if ($snapshot -eq $source -or $snapshot.StartsWith($source + '\', [StringComparison]::OrdinalIgnoreCase)) {
    throw 'The release snapshot must be outside the authoring project.'
}
if ((Split-Path -Leaf $snapshot) -notlike '*-release-*') { throw 'Use a distinct -release- snapshot directory.' }
if (Test-Path -LiteralPath $snapshot) { throw 'Refusing to overwrite an existing release snapshot. Choose a new destination.' }
New-Item -ItemType Directory -Path $snapshot | Out-Null
# Copy authored inputs, including untracked assets. Never copy credentials, Library,
# .git, generated builds, user settings, art-source archives or other workspace data.
foreach ($relative in @('Assets','Packages','ProjectSettings','Tools\iOS','Tools\Content')) {
    $from = Join-Path $source $relative
    if (-not (Test-Path -LiteralPath $from -PathType Container)) { throw "Required source directory missing: $relative" }
    $to = Join-Path $snapshot $relative
    & robocopy $from $to /E /COPY:DAT /DCOPY:DAT /R:1 /W:1 /NFL /NDL /NJH /NJS /NP
    if ($LASTEXITCODE -gt 7) { throw "Snapshot copy failed: $relative, exit $LASTEXITCODE" }
}
$version = Get-Content -LiteralPath (Join-Path $snapshot 'ProjectSettings\SymbiosisVersion.json') -Raw | ConvertFrom-Json
$receipt = [ordered]@{
    date = '2026-11-28'; source = $source; snapshot = $snapshot
    version = $version.versionName; sourceBuildNumber = $version.versionCode
    state = 'AUTHORED_SNAPSHOT_ONLY'; platform = 'iOS'
    notes = 'Not compiled, not signed, not uploaded. Build platform-specific content on macOS before player export.'
}
$receipt | ConvertTo-Json | Set-Content -LiteralPath (Join-Path $snapshot 'ios-snapshot-receipt.json') -Encoding utf8
Write-Output "Prepared isolated authored snapshot: $snapshot"
