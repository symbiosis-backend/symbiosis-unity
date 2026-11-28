param(
    [string]$XcodeAssembly = 'C:\Program Files\Unity\Hub\Editor\6000.5.1f1\Editor\Data\Tools\BuildPipeline\UnityEditor.iOS.Extensions.Xcode.dll'
)
$ErrorActionPreference = 'Stop'
$projectRoot = (Resolve-Path (Join-Path $PSScriptRoot '..\..')).Path
$source = Get-Content -LiteralPath (Join-Path $projectRoot 'Assets\Editor\IosAppTransportSecurityPostprocessor.cs') -Raw
$stubs = @'
namespace UnityEditor { public enum BuildTarget { iOS, Android } }
namespace UnityEditor.Build {
    public class BuildFailedException : System.Exception {
        public BuildFailedException(string message) : base(message) { }
    }
}
namespace UnityEditor.Callbacks {
    public class PostProcessBuildAttribute : System.Attribute {
        public PostProcessBuildAttribute(int order) { }
    }
}
'@
Add-Type -Path $XcodeAssembly
$references = @($XcodeAssembly) + @(Get-ChildItem -LiteralPath (Join-Path $PSHOME 'ref') -Filter '*.dll' | ForEach-Object FullName)
Add-Type -TypeDefinition ($source + "`n" + $stubs) -ReferencedAssemblies $references -CompilerOptions '/define:UNITY_EDITOR,UNITY_IOS'
$type = [IosAppTransportSecurityPostprocessor]
$apply = $type.GetMethod('Apply', [Reflection.BindingFlags]'Static,NonPublic')
foreach ($hasExisting in @($false, $true)) {
    $plist = [UnityEditor.iOS.Xcode.PlistDocument]::new()
    $plist.root.SetString('CFBundleIdentifier', 'test.ats.fixture')
    if ($hasExisting) {
        $ats = $plist.root.CreateDict('NSAppTransportSecurity')
        $ats.SetBoolean('NSAllowsArbitraryLoads', $true)
        $ats.CreateDict('NSExceptionDomains').CreateDict('fixture.invalid').SetBoolean('NSIncludesSubdomains', $true)
    }
    $apply.Invoke($null, @($plist)) | Out-Null
    $roundTrip = [UnityEditor.iOS.Xcode.PlistDocument]::new()
    $roundTrip.ReadFromString($plist.WriteToString())
    $ats = $roundTrip.root.values['NSAppTransportSecurity'].AsDict()
    if ($ats.values['NSAllowsArbitraryLoads'].AsBoolean()) { throw 'Global ATS opt-out retained.' }
    foreach ($key in @('NSAllowsArbitraryLoadsForMedia','NSAllowsArbitraryLoadsInWebContent')) {
        if (-not $ats.values[$key].AsBoolean()) { throw "Missing scoped AdMob exception: $key" }
    }
    if ($roundTrip.root.values['CFBundleIdentifier'].AsString() -ne 'test.ats.fixture') { throw 'Unrelated plist field changed.' }
    if ($hasExisting -and -not $ats.values.ContainsKey('NSExceptionDomains')) { throw 'Existing domain policy lost.' }
    $before = $roundTrip.WriteToString()
    $apply.Invoke($null, @($roundTrip)) | Out-Null
    if ($before -ne $roundTrip.WriteToString()) { throw 'ATS configuration is not idempotent.' }
}
$invalid = [UnityEditor.iOS.Xcode.PlistDocument]::new()
$invalid.root.SetString('NSAppTransportSecurity', 'invalid')
$rejected = $false
try { $apply.Invoke($null, @($invalid)) | Out-Null }
catch { if ($_.Exception.InnerException -is [UnityEditor.Build.BuildFailedException]) { $rejected = $true } else { throw } }
if (-not $rejected) { throw 'Malformed ATS dictionary was accepted.' }
# This must return before touching a path for an unrelated build target.
[IosAppTransportSecurityPostprocessor]::Configure([UnityEditor.BuildTarget]::Android, 'nonexistent-fixture-path')
Write-Output 'iOS ATS: actual Unity plist roundtrip, scoped exceptions, preservation, idempotency, malformed policy rejection, Android no-op PASS'
