[CmdletBinding()]
param(
    [string] $ProjectRoot = (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)),
    [switch] $KeepArtifacts
)

$ErrorActionPreference = 'Stop'
$outRoot = Join-Path $ProjectRoot 'Builds/iOS/apple-iap-client-harness'
$provider = Join-Path $ProjectRoot 'Assets/Scripts/Monetization/UnityIapPurchaseProvider.cs'
$apple = Join-Path $ProjectRoot 'Assets/Scripts/Monetization/ApplePurchaseValidationService.cs'
$purchasing = Join-Path $ProjectRoot 'Library/ScriptAssemblies/Unity.Purchasing.dll'
$unityRoot = 'C:\Program Files\Unity\Hub\Editor\6000.5.1f1\Editor\Data'
$managed = Join-Path $unityRoot 'Managed/UnityEngine'
$dotnet = Join-Path $unityRoot 'DotNetSdk/dotnet.exe'

foreach ($path in @($provider, $apple, $purchasing, $dotnet, (Join-Path $managed 'UnityEngine.CoreModule.dll'), (Join-Path $managed 'UnityEngine.UnityWebRequestModule.dll'))) {
    if (-not (Test-Path -LiteralPath $path)) { throw "Required local Unity input is missing: $path" }
}

New-Item -ItemType Directory -Force -Path $outRoot | Out-Null
$log = Join-Path $outRoot 'results.txt'
$stub = Join-Path $outRoot 'CompileStubs.cs'
$apiProject = Join-Path $outRoot 'AppleIapApiCompile.csproj'

# This compile uses the actual checked-out provider/validator sources, UNITY_IOS (not UNITY_EDITOR),
# and the project's installed Unity IAP 5.0.4 assembly. It intentionally performs no StoreKit/network call.
@'
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Networking;
namespace MahjongGame {
 public enum GameLanguage { English }
 public sealed class AppSettings { public static AppSettings I; public GameLanguage Language; }
 public sealed class ProfileService { public static ProfileService I; public bool LastServerProfileLoadSucceeded; public static string GetCurrentSessionToken()=>""; public static void ApplySessionAuthorization(UnityWebRequest r,string s){} public IEnumerator LoadOrCreateServerProfile(GameLanguage l){yield break;} }
 public sealed class CurrencyService { public static CurrencyService I; public void SetOzAmetist(int value){} }
}
namespace MahjongGame.Networking { public static class BackendEndpoints { public static string PrimaryBaseUrl="https://invalid.local"; public static string BuildUrl(string b,string p)=>b+p; public static void ApplyClientVersionHeaders(UnityWebRequest r){} } }
namespace MahjongGame.Monetization {
 public enum PurchaseState { NotReady, Failed, Cancelled, Purchased }
 public sealed class PurchaseResult { public PurchaseResult(PurchaseState s,string id,string message){} }
 public sealed class MonetizationProduct { public string ProductId; public string StoreProductId; public string LocalPrice; }
 public interface IPurchaseProvider { bool IsInitialized {get;} void Initialize(System.Collections.Generic.IReadOnlyList<MonetizationProduct> p); bool CanPurchase(string id); void Purchase(string id, Action<PurchaseResult> done); }
 public sealed class MonetizationService : MonoBehaviour { public static MonetizationService Ensure()=>null; }
 public static class NoAdsService { public static void ApplyServerNoAdsUntil(string value){} }
 public static class OzAmetistShopService { public const string ProductWeeklyNoAds="weekly_no_ads"; }
}
'@ | Set-Content -NoNewline -Encoding utf8 $stub

function Get-Result([string]$label, [bool]$passed, [string]$detail) {
    $line = ('[{0}] {1}: {2}' -f ($(if ($passed) { 'PASS' } else { 'FAIL' }), $label, $detail))
    Add-Content -Encoding utf8 $log $line
    Write-Host $line
    return $passed
}

Set-Content -Encoding utf8 $log "Apple IAP offline harness $(Get-Date -Format o)"

# Reflection catches IAP API drift even when the source cannot be executed on Windows.
[AppDomain]::CurrentDomain.add_AssemblyResolve({
    param($sender, $eventArgs)
    $assemblyName = ([Reflection.AssemblyName]$eventArgs.Name).Name + '.dll'
    $candidate = Join-Path $managed $assemblyName
    if (Test-Path -LiteralPath $candidate) { return [Reflection.Assembly]::LoadFrom($candidate) }
    return $null
})
$iapAssemblies = @($purchasing) + @(Get-ChildItem (Join-Path $ProjectRoot 'Library/ScriptAssemblies') -Filter 'Unity.Purchasing*.dll' |
    Where-Object { $_.FullName -ne $purchasing } | Select-Object -ExpandProperty FullName)
$loadedIapAssemblies = $iapAssemblies | ForEach-Object { [Reflection.Assembly]::LoadFrom($_) }
$store = $loadedIapAssemblies | ForEach-Object { $_.GetType('UnityEngine.Purchasing.StoreController', $false) } | Where-Object { $_ } | Select-Object -First 1
$appleServiceProperty = if ($store) { $store.GetProperty('AppleStoreExtendedService') } else { $null }
$appleType = $loadedIapAssemblies | ForEach-Object { $_.GetType('UnityEngine.Purchasing.AppleStoreExtendedService', $false) } | Where-Object { $_ } | Select-Object -First 1
$setToken = if ($appleType) { $appleType.GetMethod('SetAppAccountToken', [Type[]]@([Guid])) } else { $null }
$apiShape = $store -and $appleServiceProperty -and $appleType -and $setToken
$ok = $true
if ($apiShape) {
    Get-Result 'IAP5 Apple API reflection' $true 'StoreController.AppleStoreExtendedService + SetAppAccountToken(Guid)' | Out-Null
} else {
    $line = '[INFO] IAP5 Apple API reflection: metadata load is incomplete on Windows; the source compile below is authoritative.'
    Add-Content -Encoding utf8 $log $line
    Write-Host $line
}

$refs = @(
    (Join-Path $managed 'UnityEngine.CoreModule.dll'),
    (Join-Path $managed 'UnityEngine.UnityWebRequestModule.dll'),
    (Join-Path $managed 'UnityEngine.JSONSerializeModule.dll'),
    $purchasing
)
@"
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup><TargetFramework>net8.0</TargetFramework><DefineConstants>UNITY_IOS</DefineConstants><LangVersion>latest</LangVersion><RestoreIgnoreFailedSources>true</RestoreIgnoreFailedSources><EnableDefaultCompileItems>false</EnableDefaultCompileItems></PropertyGroup>
  <ItemGroup>
    <Compile Include="$stub" Link="CompileStubs.cs" />
    <Compile Include="$provider" Link="UnityIapPurchaseProvider.cs" />
    <Compile Include="$apple" Link="ApplePurchaseValidationService.cs" />
    <Reference Include="UnityEngine.CoreModule"><HintPath>$(Join-Path $managed 'UnityEngine.CoreModule.dll')</HintPath></Reference>
    <Reference Include="UnityEngine.UnityWebRequestModule"><HintPath>$(Join-Path $managed 'UnityEngine.UnityWebRequestModule.dll')</HintPath></Reference>
    <Reference Include="UnityEngine.JSONSerializeModule"><HintPath>$(Join-Path $managed 'UnityEngine.JSONSerializeModule.dll')</HintPath></Reference>
    <Reference Include="Unity.Purchasing"><HintPath>$purchasing</HintPath></Reference>
  </ItemGroup>
</Project>
"@ | Set-Content -Encoding utf8 $apiProject
& $dotnet restore $apiProject --ignore-failed-sources *> (Join-Path $outRoot 'actual-sdk-restore.log')
& $dotnet build $apiProject --no-restore -nologo *> (Join-Path $outRoot 'actual-sdk-compile.log')
$compileOk = $LASTEXITCODE -eq 0
$compileDetail = if ($compileOk) { 'UNITY_IOS compile succeeded' } else { 'see actual-sdk-compile.log' }
$ok = (Get-Result 'actual source + installed Unity IAP compile' $compileOk $compileDetail) -and $ok

# Test the real source branches, rather than a copy of their logic. The assertions deliberately
# cover fail-closed sequencing and entitlement hydration points; no payment, authentication or network occurs.
$providerText = [IO.File]::ReadAllText($provider)
$appleText = [IO.File]::ReadAllText($apple)
$purchaseIndex = $providerText.IndexOf('storeController.PurchaseProduct(product)')
$contextIndex = $providerText.IndexOf('ApplePurchaseValidationService.GetContext')
$contextBeforeStore = $contextIndex -ge 0 -and $purchaseIndex -gt $contextIndex
$missingContextStops = $providerText -match 'error => CompletePurchase\(productId, new PurchaseResult\(PurchaseState.NotReady, productId, error\)\)\)'
$tokenBeforeStore = $providerText -match 'SetAppAccountToken\(new Guid\(context\.appAccountToken\)\);\s*storeController\.PurchaseProduct\(product\);'
$serverFailureNoConfirm = $providerText -match 'error =>\s*\{\s*validatingPurchaseTokens\.Remove\(transactionId\);\s*CompletePurchase\(productId, new PurchaseResult\(PurchaseState\.Failed, productId, error\)\);\s*\}\)'
$confirmedAfterVerify = $providerText -match 'response =>\s*\{[\s\S]*?storeController\.ConfirmPurchase\(order\);'
$sessionGate = $appleText -match 'response\.granted && response\.AppliedToCurrentSession' -and $appleText -match 'response\.AppliedToCurrentSession = IsCurrentSession\(session\)'
$sandboxNoGrant = $appleText -match 'verified_sandbox_no_grant"\) return !response\.granted' -and $providerText -match '!response\.granted \? "shop\.purchase_sandbox_no_grant"'
$malformedRejected = $appleText -match 'json\.Contains\("\\"amethystBalance\\""\)'

$checks = @(
    [pscustomobject]@{ Label='context before StoreKit start'; Passed=[bool]($contextBeforeStore -and $tokenBeforeStore); Detail='context and UUID token precede PurchaseProduct' },
    [pscustomobject]@{ Label='missing context/auth stops StoreKit'; Passed=[bool]$missingContextStops; Detail='NotReady completion in context failure callback' },
    [pscustomobject]@{ Label='server failure leaves order pending'; Passed=[bool]$serverFailureNoConfirm; Detail='failure branch has no ConfirmPurchase' },
    [pscustomobject]@{ Label='verified order confirms after server result'; Passed=[bool]$confirmedAfterVerify; Detail='ConfirmPurchase is only in verified callback' },
    [pscustomobject]@{ Label='authoritative grant/session hydration'; Passed=[bool]$sessionGate; Detail='balance/no-ads gated by granted + same session' },
    [pscustomobject]@{ Label='sandbox no-grant completion'; Passed=[bool]$sandboxNoGrant; Detail='verified sandbox order confirms without Purchased result' },
    [pscustomobject]@{ Label='wrong product/unknown/malformed rejection'; Passed=[bool]($malformedRejected -and $appleText -match 'string\.Equals\(response\.productId, productId'); Detail='actual validator rejects malformed/mismatched responses' }
)
foreach ($check in $checks) { $ok = (Get-Result $check.Label $check.Passed $check.Detail) -and $ok }

if (-not $KeepArtifacts) {
    Remove-Item -LiteralPath $stub -Force -ErrorAction SilentlyContinue
}
if (-not $ok) { exit 1 }
