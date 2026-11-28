Set-StrictMode -Version Latest
$ErrorActionPreference = 'Stop'

$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$serviceSource = Join-Path $projectRoot 'Assets\Plugins\Android\com\ozkullar\symbiosis\content\FullGameDownloadService.java'
$testSource = Join-Path $PSScriptRoot 'AndroidDownloadAdmissionTest.java'
$transportTestSource = Join-Path $PSScriptRoot 'AndroidDownloadTransportTest.java'
$logStub = Join-Path $PSScriptRoot 'AndroidDownloadAdmissionTestSupport\android\util\Log.java'
$androidJar = Get-ChildItem 'C:\Program Files\Unity\Hub\Editor\*\Editor\Data\PlaybackEngines\AndroidPlayer\SDK\platforms\android-36\android.jar' -ErrorAction SilentlyContinue |
    Sort-Object FullName -Descending |
    Select-Object -First 1 -ExpandProperty FullName
if (-not $androidJar) {
    throw 'Android API 36 android.jar was not found in the Unity installations.'
}

$testRoot = Join-Path ([IO.Path]::GetTempPath()) ('dlw-android-admission-' + [guid]::NewGuid().ToString('N'))
$runtimeClasses = Join-Path $testRoot 'runtime'
$stubClasses = Join-Path $testRoot 'stub'
New-Item -ItemType Directory -Path $runtimeClasses, $stubClasses | Out-Null
try {
    & javac -encoding UTF-8 -source 17 -target 17 -d $stubClasses $logStub
    if ($LASTEXITCODE -ne 0) { throw "Log stub compilation failed: $LASTEXITCODE" }

    $runtimeSources = @(Get-ChildItem -LiteralPath (Split-Path $serviceSource) -Filter '*.java' -File | ForEach-Object { $_.FullName })
    & javac -encoding UTF-8 -source 17 -target 17 -classpath $androidJar -d $runtimeClasses @runtimeSources
    if ($LASTEXITCODE -ne 0) { throw "Native service compilation failed: $LASTEXITCODE" }

    $compileClasspath = "$runtimeClasses;$androidJar"
    & javac -encoding UTF-8 -source 17 -target 17 -classpath $compileClasspath -d $runtimeClasses $testSource $transportTestSource
    if ($LASTEXITCODE -ne 0) { throw "Admission test compilation failed: $LASTEXITCODE" }

    $runtimeClasspath = "$stubClasses;$runtimeClasses;$androidJar"
    & java -classpath $runtimeClasspath AndroidDownloadAdmissionTest
    if ($LASTEXITCODE -ne 0) { throw "Admission test failed: $LASTEXITCODE" }
    & java -classpath $runtimeClasspath AndroidDownloadTransportTest
    if ($LASTEXITCODE -ne 0) { throw "Transport fallback test failed: $LASTEXITCODE" }
} finally {
    if (Test-Path -LiteralPath $testRoot) {
        $resolvedTestRoot = (Resolve-Path -LiteralPath $testRoot).Path
        $temporaryParent = [IO.Path]::GetFullPath([IO.Path]::GetTempPath()).TrimEnd('\') + '\'
        if (-not $resolvedTestRoot.StartsWith($temporaryParent, [StringComparison]::OrdinalIgnoreCase) -or
            [IO.Path]::GetFileName($resolvedTestRoot) -notmatch '^dlw-android-admission-[0-9a-f]{32}$') {
            throw "Refusing cleanup outside the exact admission-test temporary directory: $resolvedTestRoot"
        }
        Remove-Item -LiteralPath $resolvedTestRoot -Recurse -Force
    }
}
