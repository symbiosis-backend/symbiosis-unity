#if UNITY_EDITOR
using System;
using System.IO;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// Local file queue: builds in the user's existing editor without opening a second instance.
[InitializeOnLoad]
public static class DLWDeviceTestBuildQueue
{
    [Serializable] private sealed class Request { public string outputPath; public string versionName; public int versionCode; }
    [Serializable] private sealed class Result { public string status; public string apk; public long bytes; public string error; }
    private static readonly object LogGate = new object();
    private static bool busy;
    private static string activeLog;
    private static string Root => Directory.GetParent(Application.dataPath).FullName;
    private static string RequestPath => Path.Combine(Root, "Temp/DlwDeviceTestBuildRequest.json");
    private static string ResultPath => Path.Combine(Root, "Temp/DlwDeviceTestBuildResult.json");

    static DLWDeviceTestBuildQueue() { EditorApplication.update += Tick; }

    private static void Tick()
    {
        if (busy || EditorApplication.isCompiling || EditorApplication.isUpdating || !File.Exists(RequestPath)) return;
        if (EditorApplication.isPlayingOrWillChangePlaymode) { EditorApplication.isPlaying = false; return; }
        busy = true;
        string previousOutput = Environment.GetEnvironmentVariable("BUILD_OUTPUT_PATH");
        string previousVersion = Environment.GetEnvironmentVariable("BUILD_VERSION_NAME");
        string previousCode = Environment.GetEnvironmentVariable("BUILD_VERSION_CODE");
        try
        {
            Request request = JsonUtility.FromJson<Request>(File.ReadAllText(RequestPath));
            File.Delete(RequestPath);
            if (request == null || request.versionCode <= 0 || string.IsNullOrWhiteSpace(request.versionName)) throw new InvalidOperationException("Invalid device-test build request.");
            string output = Path.GetFullPath(Path.Combine(Root, request.outputPath ?? ""));
            string allowed = Path.GetFullPath(Path.Combine(Root, "Builds/Android")) + Path.DirectorySeparatorChar;
            if (!output.StartsWith(allowed, StringComparison.OrdinalIgnoreCase) || !output.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) throw new InvalidOperationException("Device-test APK must stay inside Builds/Android.");
            Directory.CreateDirectory(Path.GetDirectoryName(output));
            activeLog = output + ".build.log";
            File.WriteAllText(activeLog, DateTime.UtcNow.ToString("o") + " Starting isolated device-test APK build.\n");
            WriteResult(new Result { status = "building", apk = output });
            Application.logMessageReceivedThreaded += CaptureLog;
            Environment.SetEnvironmentVariable("BUILD_OUTPUT_PATH", output);
            Environment.SetEnvironmentVariable("BUILD_VERSION_NAME", request.versionName);
            Environment.SetEnvironmentVariable("BUILD_VERSION_CODE", request.versionCode.ToString());
            AndroidCiBuild.BuildDeviceTestApk();
            WriteResult(new Result { status = "succeeded", apk = output, bytes = new FileInfo(output).Length });
        }
        catch (Exception error)
        {
            WriteResult(new Result { status = "failed", error = Redact(error.Message) });
            CaptureLog(error.Message, error.StackTrace, LogType.Exception);
        }
        finally
        {
            Application.logMessageReceivedThreaded -= CaptureLog;
            Environment.SetEnvironmentVariable("BUILD_OUTPUT_PATH", previousOutput);
            Environment.SetEnvironmentVariable("BUILD_VERSION_NAME", previousVersion);
            Environment.SetEnvironmentVariable("BUILD_VERSION_CODE", previousCode);
            activeLog = null;
            busy = false;
        }
    }

    private static void WriteResult(Result result) { Directory.CreateDirectory(Path.GetDirectoryName(ResultPath)); File.WriteAllText(ResultPath, JsonUtility.ToJson(result, true)); }
    private static string Redact(string value)
    {
        string text = value ?? "";
        text = Regex.Replace(text, @"(?i)(access[_-]?token|password|secret|authorization)\s*[=:]\s*[^\s,;]+", "$1=[redacted]");
        return Regex.Replace(text, @"(?i)Bearer\s+\S+", "Bearer [redacted]");
    }
    private static void CaptureLog(string message, string trace, LogType type)
    {
        if (string.IsNullOrEmpty(activeLog)) return;
        if (type != LogType.Error && type != LogType.Exception && type != LogType.Warning && !Regex.IsMatch(message ?? "", "Build|Gradle|IL2CPP|Bee|Shader|DLW\\.RasterArt", RegexOptions.IgnoreCase)) return;
        try { lock (LogGate) File.AppendAllText(activeLog, DateTime.UtcNow.ToString("o") + " " + type + " " + Redact(message) + "\n"); } catch (IOException) { }
    }
}
#endif
