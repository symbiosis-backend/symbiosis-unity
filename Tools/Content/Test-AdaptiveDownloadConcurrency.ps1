Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$source = Join-Path $projectRoot 'Assets\Scripts\Content\AdaptiveDownloadConcurrency.cs'
Add-Type -Path $source

function Assert-Equal([int]$Expected, [int]$Actual, [string]$Message) {
    if ($Expected -ne $Actual) {
        throw "$Message expected=$Expected actual=$Actual"
    }
}

# Healthy aggregate throughput gains ramp from four to the maximum.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
$policy.ResetSample(0, 0)
Assert-Equal 5 ($policy.Observe(600, 6, $true, $true)) 'healthy baseline trial'
Assert-Equal 6 ($policy.Observe(1320, 12, $true, $true)) 'healthy keeps five'
Assert-Equal 7 ($policy.Observe(2220, 18, $true, $true)) 'healthy keeps six'
Assert-Equal 8 ($policy.Observe(3300, 24, $true, $true)) 'healthy reaches eight'
Assert-Equal 8 ($policy.Observe(4560, 30, $true, $true)) 'healthy stays at maximum'

# A trial that adds no throughput rolls back and observes the full cooldown.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
$policy.ResetSample(0, 0)
Assert-Equal 5 ($policy.Observe(600, 6, $true, $true)) 'plateau starts trial'
Assert-Equal 4 ($policy.Observe(1200, 12, $true, $true)) 'plateau rolls back'
Assert-Equal 4 ($policy.Observe(1800, 18, $true, $true)) 'plateau cooldown early'
Assert-Equal 4 ($policy.Observe(3200, 32, $true, $true)) 'plateau cooldown boundary is baseline'
Assert-Equal 5 ($policy.Observe(3800, 38, $true, $true)) 'plateau may retry after cooldown'

# Low absolute bandwidth is not classified by network type or reduced by itself.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
$policy.ResetSample(0, 0)
Assert-Equal 5 ($policy.Observe(60, 6, $true, $true)) 'slow stable starts measured trial'
Assert-Equal 4 ($policy.Observe(120, 12, $true, $true)) 'slow stable rolls back, not halves'

# Explicit transient failures halve with ceiling and respect the floor.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
Assert-Equal 2 ($policy.ReportFailure(1)) 'failure halves four'
Assert-Equal 1 ($policy.ReportFailure(2)) 'failure halves two'
Assert-Equal 1 ($policy.ReportFailure(3)) 'failure respects floor'

# Counter reset/decrease establishes a new baseline without a false decision.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
$policy.ResetSample(1000, 0)
Assert-Equal 4 ($policy.Observe(-1, 6, $true, $true)) 'counter wrap/reset baseline'
Assert-Equal 5 ($policy.Observe(600, 12, $true, $true)) 'counter resumes normally'

# Pause discards elapsed time; the first post-pause observation is a baseline.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
$policy.ResetSample(0, 0)
$policy.Pause()
Assert-Equal 4 ($policy.Observe(5000, 100, $true, $true)) 'pause ignores accumulated bytes/time'
Assert-Equal 5 ($policy.Observe(5600, 106, $true, $true)) 'pause new baseline measures normally'

# Tail work cannot start or evaluate trials unless backlog exists and all slots are busy.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
$policy.ResetSample(0, 0)
Assert-Equal 4 ($policy.Observe(600, 6, $false, $true)) 'unsaturated tail does not ramp'
Assert-Equal 4 ($policy.Observe(1200, 12, $true, $false)) 'no-backlog tail does not ramp'
Assert-Equal 5 ($policy.Observe(1800, 18, $true, $true)) 'ramp resumes only under full demand'

# A measured 35%+ collapse uses multiplicative decrease rather than a one-step rollback.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
$policy.ResetSample(0, 0)
Assert-Equal 5 ($policy.Observe(600, 6, $true, $true)) 'drop test starts trial'
Assert-Equal 3 ($policy.Observe(900, 12, $true, $true)) 'severe drop halves with ceiling'

# Scheduler-step regression: short packs finish at 2/4-second intervals. Sampling before
# immediate replacement continually reports an artificial unsaturated frame and never grows.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
$policy.ResetSample(0, 0)
$active = 4
$queued = 100
[long]$wireBytes = 0
for ($second = 1; $second -le 24; $second++) {
    if (($second % 2) -eq 0) {
        $active--
    }
    $wireBytes += [long]($active * 100)
    $policy.Observe($wireBytes, [double]$second, ($active -ge $policy.Limit), ($queued -gt 0)) | Out-Null
    $admitted = [Math]::Min([Math]::Max(0, $policy.Limit - $active), $queued)
    $active += $admitted
    $queued -= $admitted
}
Assert-Equal 4 $policy.Limit 'observe-before-admission reproduces completion starvation'

# Correct coordinator order refills the current limit before observing, then fills any slot
# opened by a healthy +1 decision. The same completion pattern reaches the measured maximum.
$policy = [MahjongGame.Content.AdaptiveDownloadConcurrency]::new()
$policy.ResetSample(0, 0)
$active = 4
$queued = 100
[long]$wireBytes = 0
for ($second = 1; $second -le 24; $second++) {
    if (($second % 2) -eq 0) {
        $active--
    }
    $admitted = [Math]::Min([Math]::Max(0, $policy.Limit - $active), $queued)
    $active += $admitted
    $queued -= $admitted
    $wireBytes += [long]($active * 100)
    $policy.Observe($wireBytes, [double]$second, ($active -ge $policy.Limit), ($queued -gt 0)) | Out-Null
    $admitted = [Math]::Min([Math]::Max(0, $policy.Limit - $active), $queued)
    $active += $admitted
    $queued -= $admitted
}
Assert-Equal 8 $policy.Limit 'admission-before-observe preserves adaptive windows'

Write-Output 'AdaptiveDownloadConcurrency: all focused tests passed.'
