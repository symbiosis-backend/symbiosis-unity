$ErrorActionPreference = 'Stop'
$projectRoot = Split-Path -Parent (Split-Path -Parent $PSScriptRoot)
$helper = Get-Content -Raw -LiteralPath (Join-Path $projectRoot 'Assets\Scripts\Content\FullGameContentFirstInstallRestart.cs')
$stubs = @'
namespace UnityEngine {
    public static class Application { public static string persistentDataPath; }
    public static class Debug {
        public static void Log(object value) { }
        public static void LogWarning(object value) { }
    }
}
'@
Add-Type -TypeDefinition ($helper + "`n" + $stubs) -CompilerOptions '/define:UNITY_ANDROID'
$root = Join-Path ([IO.Path]::GetTempPath()) ('dlw-first-install-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null
try {
    [UnityEngine.Application]::persistentDataPath = $root
    $helperType = [UnityEngine.Application].Assembly.GetType('MahjongGame.Content.FullGameContentFirstInstallRestart')
    $begin = $helperType.GetMethod('TryBegin', [Reflection.BindingFlags]'Static,NonPublic')
    if (-not $begin.Invoke($null, @('full-game-v1'))) { throw 'First verified-install marker was not created.' }
    $marker = Join-Path $root 'DownloadedContent\first-full-install-restart-v1.ok'
    if (-not (Test-Path -LiteralPath $marker)) { throw 'Marker was not persisted.' }
    $first = [IO.File]::ReadAllBytes($marker)
    if ($begin.Invoke($null, @('full-game-v1'))) { throw 'Same installation scheduled a repeat restart.' }
    if ($begin.Invoke($null, @('full-game-v2'))) { throw 'Content update scheduled another first-install restart.' }
    if ([Convert]::ToBase64String($first) -ne [Convert]::ToBase64String([IO.File]::ReadAllBytes($marker))) {
        throw 'A later attempt changed the original marker.'
    }
    if (@(Get-ChildItem -LiteralPath (Split-Path $marker) -Filter '*.tmp').Count -ne 0) { throw 'Atomic write left temporary files.' }
    $blocked = Join-Path $root 'blocked'
    [IO.File]::WriteAllText($blocked, 'not a directory')
    [UnityEngine.Application]::persistentDataPath = $blocked
    if ($begin.Invoke($null, @('full-game-v1'))) { throw 'Failed marker write incorrectly scheduled restart.' }
    Write-Output 'First full install restart: persisted once, no repeat on update, atomic cleanup, write failure PASS'
} finally {
    $resolved = (Resolve-Path -LiteralPath $root).Path
    $parent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
    if (-not $resolved.StartsWith($parent, [StringComparison]::OrdinalIgnoreCase) -or
        [IO.Path]::GetFileName($resolved) -notmatch '^dlw-first-install-[0-9a-f]{32}$') { throw 'Unsafe test cleanup path.' }
    Remove-Item -LiteralPath $resolved -Recurse -Force
}
