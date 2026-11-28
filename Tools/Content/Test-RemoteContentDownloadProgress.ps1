$ErrorActionPreference = 'Stop'

$projectRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$sourcePath = Join-Path $projectRoot 'Assets\Scripts\Content\RemoteContentDownloadProgress.cs'
Add-Type -TypeDefinition (Get-Content -Raw -LiteralPath $sourcePath)

$progress = [MahjongGame.Content.RemoteContentDownloadProgress]::new()

if ($progress.HasKnownSize -or $progress.HasMeasurableSpeed -or $progress.RemainingBytes -ne 0 -or $null -ne $progress.EstimatedRemaining) {
    throw 'Initial zero state is invalid.'
}

$progress.Update(0, 1000, 0)
$progress.Update(100, 1000, 0.3)
if (-not $progress.HasMeasurableSpeed -or [Math]::Abs($progress.Progress01 - 0.1) -gt 0.0001 -or $progress.RemainingBytes -ne 900 -or $null -eq $progress.EstimatedRemaining) {
    throw 'Measured transfer must expose byte progress, speed and ETA.'
}

$progress.Update(100, 1000, 0.6)
if ($progress.HasMeasurableSpeed -or $null -ne $progress.EstimatedRemaining) {
    throw 'A stalled transfer must not retain a measurable ETA.'
}

$progress.Update(1000, 1000, 0.9)
if ($progress.RemainingBytes -ne 0 -or $null -ne $progress.EstimatedRemaining -or [Math]::Abs($progress.Progress01 - 1) -gt 0.0001) {
    throw 'Completed transfer state is invalid.'
}

$progress.Update(20, 1000, 1.2)
if ($progress.HasMeasurableSpeed -or $null -ne $progress.EstimatedRemaining -or $progress.RemainingBytes -ne 980) {
    throw 'Restarted transfer retained stale speed or ETA.'
}

$progress.Reset()
if ($progress.HasKnownSize -or $progress.HasMeasurableSpeed -or $progress.RemainingBytes -ne 0) {
    throw 'Reset state is invalid.'
}

# Retained partial/cache bytes affect completion but must not inflate measured wire speed.
$progress.UpdateWithWireBytes(500, 1000, 0, 2.0)
$progress.UpdateWithWireBytes(600, 1000, 100, 2.3)
if (-not $progress.HasMeasurableSpeed -or [Math]::Abs($progress.BytesPerSecond - (100 / 0.3)) -gt 0.1) {
    throw 'Resumed transfer counted retained bytes as new wire throughput.'
}

$progress.UpdatePackageCounts(7, 10)
if ($progress.CompletedPackages -ne 7 -or $progress.TotalPackages -ne 10 -or $progress.RemainingPackages -ne 3) {
    throw 'Package counts are invalid.'
}
$progress.UpdatePackageCounts(12, 10)
if ($progress.CompletedPackages -ne 10 -or $progress.RemainingPackages -ne 0) {
    throw 'Package counts were not clamped.'
}

Write-Output 'RemoteContentDownloadProgress: bytes/wire-resume/packages/reset PASS'
