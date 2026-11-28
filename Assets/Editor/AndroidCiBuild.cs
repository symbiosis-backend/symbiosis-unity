#if UNITY_EDITOR
using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

public static class AndroidCiBuild
{
    private const string DefaultApkOutputPath = "Builds/Android/symbiosis-latest.apk";
    private const string DefaultAabOutputPath = "Builds/Android/symbiosis-play-release.aab";
    private const string VersionFilePath = "ProjectSettings/SymbiosisVersion.json";

    public static void BuildApk()
    {
        BuildAndroid(ReadEnv("BUILD_OUTPUT_PATH", DefaultApkOutputPath), false, "APK");
    }

    // Explicit device-test variant: keep the Play installation and its private data intact.
    public static void BuildDeviceTestApk()
    {
        string originalId = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android);
        string originalName = PlayerSettings.productName;
        string originalVersion = PlayerSettings.bundleVersion;
        int originalCode = PlayerSettings.Android.bundleVersionCode;
        bool originalCustomKeystore = PlayerSettings.Android.useCustomKeystore;
        bool originalSplitBinary = PlayerSettings.Android.splitApplicationBinary;
        string originalIdEnvironment = Environment.GetEnvironmentVariable("BUILD_APPLICATION_ID");
        string originalNameEnvironment = Environment.GetEnvironmentVariable("BUILD_PRODUCT_NAME");
        string originalSigningEnvironment = Environment.GetEnvironmentVariable("DLW_TEST_DEBUG_SIGNING");
        try
        {
            Environment.SetEnvironmentVariable("BUILD_APPLICATION_ID", "com.ozkullar.dlsymbiosis.dev");
            Environment.SetEnvironmentVariable("BUILD_PRODUCT_NAME", "Dynasty: Legacy — Test");
            Environment.SetEnvironmentVariable("DLW_TEST_DEBUG_SIGNING", "1");
            // A device-test download must be directly installable as a single APK.
            PlayerSettings.Android.splitApplicationBinary = false;
            BuildApk();
        }
        finally
        {
            Environment.SetEnvironmentVariable("BUILD_APPLICATION_ID", originalIdEnvironment);
            Environment.SetEnvironmentVariable("BUILD_PRODUCT_NAME", originalNameEnvironment);
            Environment.SetEnvironmentVariable("DLW_TEST_DEBUG_SIGNING", originalSigningEnvironment);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, originalId);
            PlayerSettings.productName = originalName;
            PlayerSettings.bundleVersion = originalVersion;
            PlayerSettings.Android.bundleVersionCode = originalCode;
            PlayerSettings.Android.useCustomKeystore = originalCustomKeystore;
            PlayerSettings.Android.splitApplicationBinary = originalSplitBinary;
            AssetDatabase.SaveAssets();
        }
    }

    public static void BuildAab()
    {
        BuildAndroid(ReadEnv("BUILD_OUTPUT_PATH", DefaultAabOutputPath), true, "AAB");
    }

    private static void BuildAndroid(string outputPath, bool buildAppBundle, string artifactName)
    {
        // Full thin-content migration has already performed this before moving Resources.
        // Running it afterwards can recreate/import payload into the player.
        bool fullThinBuild = Environment.GetEnvironmentVariable("SYMBIOSIS_FULL_CONTENT_THIN_BUILD") == "1";
        if (!fullThinBuild)
            DLWRasterAtlasImporter.Ensure();
        else
        {
            Debug.Log("[AndroidCiBuild] Skipping raster import for prepared full thin-content build.");
            // Catch delayed editor callbacks which might have re-added game scenes/resources.
            FullGameContentBuild.Validate();
        }
        string absoluteOutputPath = ResolveProjectRelativePath(outputPath);
        AppVersion version = ReadVersionFile();
        string versionName = ReadEnv("BUILD_VERSION_NAME", version.versionName);
        string productName = ReadEnv("BUILD_PRODUCT_NAME", PlayerSettings.productName);
        int fallbackVersionCode = ReadIntEnv("BUILD_VERSION_CODE_OFFSET", 0) +
                                  ReadIntEnv("GITHUB_RUN_NUMBER", version.versionCode);
        int versionCode = ReadIntEnv("BUILD_VERSION_CODE", fallbackVersionCode);

        Directory.CreateDirectory(Path.GetDirectoryName(absoluteOutputPath) ?? "Builds/Android");
        if (File.Exists(absoluteOutputPath))
            File.Delete(absoluteOutputPath);

        PlayerSettings.productName = productName;
        PlayerSettings.bundleVersion = versionName;
        PlayerSettings.Android.bundleVersionCode = Math.Max(1, versionCode);
        PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, ReadEnv("BUILD_APPLICATION_ID", "com.ozkullar.dlsymbiosis"));
        PlayerSettings.Android.applicationEntry = AndroidApplicationEntry.Activity;
        PlayerSettings.Android.forceInternetPermission = true;
        PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARMv7 | AndroidArchitecture.ARM64;
        PlayerSettings.Android.minifyDebug = false;
        // R8 removed Java classes used through Unity JNI/reflection in 1.0.24,
        // causing some Android devices to stop during application startup.
        // Keep release minification disabled until all Ads/IAP SDK keep rules
        // are validated on physical devices and in a closed Play test track.
        PlayerSettings.Android.minifyRelease = false;
        if (!buildAppBundle && Environment.GetEnvironmentVariable("DLW_TEST_DEBUG_SIGNING") == "1")
            PlayerSettings.Android.useCustomKeystore = false;
        else
            ApplyKeystoreFromEnvironment();
        EditorUserBuildSettings.buildAppBundle = buildAppBundle;
#pragma warning disable 618
        // Unity 6000.5 can crash in IL2CPP SymbolsCollector while producing
        // line-number data. Release APKs do not need these debug symbols.
        EditorUserBuildSettings.androidCreateSymbols = AndroidCreateSymbols.Disabled;
#pragma warning restore 618

        string[] scenes = EditorBuildSettings.scenes
            .Where(scene => scene.enabled)
            .Select(scene => scene.path)
            .Where(path =>
            {
                bool exists = File.Exists(path);
                if (!exists)
                    Debug.LogWarning("[AndroidCiBuild] Skipping missing scene in Build Settings: " + path);

                return exists;
            })
            .ToArray();

        if (scenes.Length == 0)
        {
            throw new InvalidOperationException("No enabled scenes found in EditorBuildSettings.");
        }

        BuildPlayerOptions options = new BuildPlayerOptions
        {
            scenes = scenes,
            locationPathName = absoluteOutputPath,
            target = BuildTarget.Android,
            options = BuildOptions.None
        };

        bool splitApplicationBinary = PlayerSettings.Android.splitApplicationBinary;
        bool reportDependencies = PlayerSettings.Android.reportGooglePlayAppDependencies;
        BuildReport report;
        try
        {
            if (buildAppBundle)
                PlayerSettings.Android.splitApplicationBinary = true;
            if (Environment.GetEnvironmentVariable("SYMBIOSIS_SKIP_PLAY_DEPENDENCY_REPORT") == "1")
                PlayerSettings.Android.reportGooglePlayAppDependencies = false;
            report = BuildPipeline.BuildPlayer(options);
        }
        finally
        {
            PlayerSettings.Android.splitApplicationBinary = splitApplicationBinary;
            PlayerSettings.Android.reportGooglePlayAppDependencies = reportDependencies;
        }
        BuildSummary summary = report.summary;

        if (summary.result != BuildResult.Succeeded)
        {
            throw new InvalidOperationException("Android build failed: " + summary.result);
        }

        FileInfo artifact = new FileInfo(absoluteOutputPath);
        if (!artifact.Exists || artifact.Length <= 0)
        {
            throw new FileNotFoundException("Android build reported success, but the artifact was not created.", absoluteOutputPath);
        }

        Debug.Log("[AndroidCiBuild] " + artifactName + " built at " + artifact.FullName + " bytes=" + artifact.Length + " product=" + productName + " version=" + versionName + " code=" + versionCode + " backend=IL2CPP architectures=ARMv7|ARM64 symbols=disabled r8=disabled-hotfix");
    }

    private static string ResolveProjectRelativePath(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
            throw new ArgumentException("Build output path is empty.", nameof(path));

        if (Path.IsPathRooted(path))
            return Path.GetFullPath(path);

        string projectRoot = Directory.GetParent(Application.dataPath)?.FullName ?? Directory.GetCurrentDirectory();
        return Path.GetFullPath(Path.Combine(projectRoot, path));
    }

    private static void ApplyKeystoreFromEnvironment()
    {
        string keystorePath = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PATH");
        string keystorePass = Environment.GetEnvironmentVariable("ANDROID_KEYSTORE_PASS");
        string keyAliasName = Environment.GetEnvironmentVariable("ANDROID_KEY_ALIAS_NAME");
        string keyAliasPass = Environment.GetEnvironmentVariable("ANDROID_KEY_ALIAS_PASS");

        if (string.IsNullOrWhiteSpace(keystorePath) ||
            string.IsNullOrWhiteSpace(keystorePass) ||
            string.IsNullOrWhiteSpace(keyAliasName))
        {
            if (!string.Equals(Environment.GetEnvironmentVariable("ALLOW_ANDROID_DEBUG_SIGNING"), "true", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException("Android release signing is not configured. Set ANDROID_KEYSTORE_PATH, ANDROID_KEYSTORE_PASS, and ANDROID_KEY_ALIAS_NAME before building a deployable APK.");
            }

            PlayerSettings.Android.useCustomKeystore = false;
            Debug.Log("[AndroidCiBuild] Custom keystore not configured. Unity default signing will be used.");
            return;
        }

        PlayerSettings.Android.useCustomKeystore = true;
        PlayerSettings.Android.keystoreName = keystorePath;
        PlayerSettings.Android.keystorePass = keystorePass;
        PlayerSettings.Android.keyaliasName = keyAliasName;
        PlayerSettings.Android.keyaliasPass = string.IsNullOrWhiteSpace(keyAliasPass) ? keystorePass : keyAliasPass;
        Debug.Log("[AndroidCiBuild] Custom Android keystore configured.");
    }

    private static string ReadEnv(string name, string fallback)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrWhiteSpace(value) ? fallback : value.Trim();
    }

    private static int ReadIntEnv(string name, int fallback)
    {
        string value = Environment.GetEnvironmentVariable(name);
        return int.TryParse(value, out int result) ? result : fallback;
    }

    private static AppVersion ReadVersionFile()
    {
        if (!File.Exists(VersionFilePath))
        {
            throw new FileNotFoundException("Missing Android version file.", VersionFilePath);
        }

        AppVersion version = JsonUtility.FromJson<AppVersion>(File.ReadAllText(VersionFilePath));
        if (version == null || string.IsNullOrWhiteSpace(version.versionName) || version.versionCode <= 0)
        {
            throw new InvalidOperationException("Invalid version data in " + VersionFilePath);
        }

        return version;
    }

    [Serializable]
    private sealed class AppVersion
    {
        public string versionName;
        public int versionCode;
    }
}
#endif
