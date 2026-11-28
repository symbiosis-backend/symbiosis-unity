using System;
using System.Globalization;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;
using Unity.Profiling;
using Unity.Profiling.LowLevel.Unsafe;
using UnityEngine.SceneManagement;

// File-triggered, editor-only capture. It deliberately never enters Play Mode or changes scenes.
[InitializeOnLoad]
internal static class DLWSector34PerformanceCapture
{
    private const string RequestPath = "Library/DLWSector34Capture.request.json";
    private const string StatusPath = "Library/DLWSector34Capture.status.json";
    private const string TargetSceneName = "DLW_ShadowsQuarter";
    private const int WarmFrames = 60;
    private const int SampleFrames = 300;
    private const double PollIntervalSeconds = 1d;
    private const double WaitDeadlineSeconds = 300d;

    [Serializable]
    private sealed class Request { public string label; }

    [Serializable]
    private sealed class Status
    {
        public string stage;
        public string label;
        public string message;
        public string utc;
    }

    [Serializable]
    private sealed class Summary
    {
        public string label;
        public string scene;
        public string startedUtc;
        public string finishedUtc;
        public bool copperTowerLobbyOpenAtStart;
        public bool copperTowerLobbyOpenAtEnd;
        public int recordedFrames;
        public double playerLoopMedianMs;
        public double playerLoopP95Ms;
        public double frameIntervalMedianMs;
        public double frameIntervalP95Ms;
        public int playerLoopMissing;
        public int gcAllocatedMissing;
        public int batchesMissing;
        public int setPassMissing;
        public int verticesMissing;
        public int trianglesMissing;
        public string editorVersion;
        public string platform;
        public string deviceModel;
        public string operatingSystem;
        public string graphicsDevice;
        public int graphicsMemoryMb;
        public int systemMemoryMb;
        public int processorCount;
        public string limitations;
    }

    private struct Sample
    {
        internal float UnscaledDeltaTime;
        internal int UnityFrame;
        internal int Gen0Collections, Gen1Collections, Gen2Collections;
        internal long PlayerLoop;
        internal long GcAllocated;
        internal long Batches;
        internal long SetPass;
        internal long Vertices;
        internal long Triangles;
    }

    private sealed class Capture
    {
        internal readonly string Label;
        internal readonly double RequestedAt;
        internal readonly Sample[] Samples = new Sample[SampleFrames];
        internal readonly ProfilerRecorder[] Metrics = new ProfilerRecorder[MetricNames.Length];
        internal readonly long[,] MetricSamples = new long[SampleFrames, MetricNames.Length];
        internal string MetricDescriptions;
        internal ulong TargetSceneHandle;
        internal int WarmCount;
        internal int SampleCount;
        internal int LastFrame = int.MinValue;
        internal bool LobbyAtStart;
        internal string StartedUtc;
        internal ProfilerRecorder PlayerLoop;
        internal ProfilerRecorder GcAllocated;
        internal ProfilerRecorder Batches;
        internal ProfilerRecorder SetPass;
        internal ProfilerRecorder Vertices;
        internal ProfilerRecorder Triangles;

        internal Capture(string label, double requestedAt)
        {
            Label = label;
            RequestedAt = requestedAt;
        }
    }

    private static readonly string[] MetricNames = {
        "EditorLoop", "Main Thread", "Render Thread", "Canvas.BuildBatch",
        "Canvas.SendWillRenderCanvases", "UGUI.Rendering.UpdateBatches",
        "GC.Collect", "GC.Incremental.Collect", "Gfx.WaitForPresentOnGfxThread",
        "WaitForTargetFPS", "CPU Main Thread Frame Time", "CPU Render Thread Frame Time",
        "GPU Frame Time", "Draw Calls Count", "DLW.VectorMesh.Rebuild",
        "DLW.WorldVisibility.Refresh", "DLW.WorldVisibility.Show", "DLW.WorldVisibility.Hide"
    };

    private static Capture capture;
    private static double nextPollAt;
    private static string lastStage;

    static DLWSector34PerformanceCapture()
    {
        EditorApplication.update += Update;
        AssemblyReloadEvents.beforeAssemblyReload += CancelForReload;
        EditorApplication.quitting += CancelForQuit;
    }

    [MenuItem("Dynasty/Diagnostics/Record Sector34 300 Frames")]
    private static void RequestFromMenu()
    {
        if (capture != null || File.Exists(RequestPath))
            return;
        WriteText(RequestPath, JsonUtility.ToJson(new Request { label = "menu" }, true));
    }

    private static void Update()
    {
        if (capture == null)
        {
            PollForRequest();
            return;
        }

        if (EditorApplication.timeSinceStartup - capture.RequestedAt > WaitDeadlineSeconds)
        {
            Cancel("cancelled", "Timed out waiting for Play Mode sector 34.");
            return;
        }

        if (!EditorApplication.isPlaying)
        {
            if (capture.TargetSceneHandle != 0)
                Cancel("cancelled", "Play Mode stopped during capture.");
            return;
        }

        Scene active = SceneManager.GetActiveScene();
        if (capture.TargetSceneHandle == 0)
        {
            // This managed scene-name comparison happens at <=1 Hz while waiting, never per sample.
            if (EditorApplication.timeSinceStartup < nextPollAt) return;
            nextPollAt = EditorApplication.timeSinceStartup + PollIntervalSeconds;
            if (active.name != TargetSceneName) return;
            capture.TargetSceneHandle = active.handle.GetRawData();
            capture.LobbyAtStart = GameObject.Find("CopperTowerLobbyViewport") != null;
            capture.StartedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture);
            SetStage("warming", capture.Label, "Sector 34 found; warming 60 distinct frames.");
            return;
        }

        // Handle comparison avoids native-to-managed Scene.name allocation in the hot path.
        if (active.handle.GetRawData() != capture.TargetSceneHandle)
        {
            Cancel("cancelled", "Active scene changed during capture.");
            return;
        }

        int frame = Time.frameCount;
        if (frame == capture.LastFrame) return;
        capture.LastFrame = frame;
        if (capture.WarmCount < WarmFrames)
        {
            capture.WarmCount++;
            // Discover/start recorders early so their setup allocations and first
            // partial marker samples settle before the measured window.
            if (capture.WarmCount == 1) StartRecorders(capture);
            if (capture.WarmCount == WarmFrames)
            {
                SetStage("recording", capture.Label, "Recording 300 distinct frames.");
            }
            return;
        }

        RecordFrame(capture);
        if (capture.SampleCount >= SampleFrames)
            Complete(capture);
    }

    private static void PollForRequest()
    {
        if (EditorApplication.timeSinceStartup < nextPollAt) return;
        nextPollAt = EditorApplication.timeSinceStartup + PollIntervalSeconds;
        if (!File.Exists(RequestPath)) return;
        Request request;
        try { request = JsonUtility.FromJson<Request>(File.ReadAllText(RequestPath)); }
        catch (Exception exception)
        {
            ConsumeRequest();
            SetStage("invalid_request", string.Empty, exception.Message);
            return;
        }
        string label = request == null || string.IsNullOrWhiteSpace(request.label) ? "capture" : request.label.Trim();
        if (!ConsumeRequest())
        {
            SetStage("failed", label, "Could not consume capture request.");
            return;
        }
        capture = new Capture(label, EditorApplication.timeSinceStartup);
        SetStage("waiting", label, "Waiting for Play Mode active scene DLW_ShadowsQuarter; no scene navigation will occur.");
    }

    private static bool ConsumeRequest()
    {
        try
        {
            if (File.Exists(RequestPath)) File.Delete(RequestPath);
            return true;
        }
        catch { return false; }
    }

    private static void StartRecorders(Capture value)
    {
        // Discover exact registered category/name/unit; no guessed category or
        // per-sample enumeration. Keep unsupported metrics explicitly missing.
        var handles = new List<ProfilerRecorderHandle>();
        ProfilerRecorderHandle.GetAvailable(handles);
        var descriptions = new StringBuilder("column\tname\tunit\tcategory\trecorder_valid\n");
        var registeredDescriptions = new string[MetricNames.Length];
        foreach (var handle in handles)
        {
            var description = ProfilerRecorderHandle.GetDescription(handle);
            int index = Array.IndexOf(MetricNames, description.Name);
            if (index < 0 || value.Metrics[index].Valid) continue;
            value.Metrics[index] = Start(description.Category, description.Name);
            registeredDescriptions[index] = description.UnitType + "\t" + description.Category;
        }
        for (int index = 0; index < MetricNames.Length; index++)
            descriptions.Append("metric_").Append(index).Append('\t').Append(MetricNames[index]).Append('\t')
                .Append(registeredDescriptions[index] ?? "unavailable\tunavailable").Append('\t')
                .Append(value.Metrics[index].Valid).Append('\n');
        value.MetricDescriptions = descriptions.ToString();
        value.PlayerLoop = Start(ProfilerCategory.Internal, "PlayerLoop");
        value.GcAllocated = Start(ProfilerCategory.Memory, "GC Allocated In Frame");
        value.Batches = Start(ProfilerCategory.Render, "Batches Count");
        value.SetPass = Start(ProfilerCategory.Render, "SetPass Calls Count");
        value.Vertices = Start(ProfilerCategory.Render, "Vertices Count");
        value.Triangles = Start(ProfilerCategory.Render, "Triangles Count");
    }

    private static ProfilerRecorder Start(ProfilerCategory category, string name)
    {
        try { return ProfilerRecorder.StartNew(category, name, 1, ProfilerRecorderOptions.Default); }
        catch { return default; }
    }

    private static void RecordFrame(Capture value)
    {
        int index = value.SampleCount++;
        for (int metric = 0; metric < MetricNames.Length; metric++)
            value.MetricSamples[index, metric] = Read(value.Metrics[metric]);
        value.Samples[index] = new Sample
        {
            UnscaledDeltaTime = Time.unscaledDeltaTime,
            UnityFrame = Time.frameCount,
            Gen0Collections = GC.CollectionCount(0),
            Gen1Collections = GC.CollectionCount(1),
            Gen2Collections = GC.CollectionCount(2),
            PlayerLoop = Read(value.PlayerLoop),
            GcAllocated = Read(value.GcAllocated),
            Batches = Read(value.Batches),
            SetPass = Read(value.SetPass),
            Vertices = Read(value.Vertices),
            Triangles = Read(value.Triangles)
        };
    }

    private static long Read(ProfilerRecorder recorder) => recorder.Valid && recorder.Count > 0 ? recorder.LastValue : -1L;

    private static void Complete(Capture value)
    {
        DisposeRecorders(value);
        bool lobbyAtEnd = GameObject.Find("CopperTowerLobbyViewport") != null;
        try
        {
            string utc = DateTime.UtcNow.ToString("yyyyMMddTHHmmssZ", CultureInfo.InvariantCulture);
            string outputDirectory = "Logs/Performance";
            Directory.CreateDirectory(outputDirectory);
            string basePath = Path.Combine(outputDirectory, "sector34-" + utc + "-" + Guid.NewGuid().ToString("N"));
            WriteCsv(basePath + ".csv", value);
            WriteText(basePath + ".metrics.tsv", value.MetricDescriptions ?? "No metrics discovered.");
            Summary summary = BuildSummary(value, lobbyAtEnd);
            WriteText(basePath + ".json", JsonUtility.ToJson(summary, true));
            SetStage("completed", value.Label, "Wrote " + basePath.Replace('\\', '/') + ".{csv,json}");
        }
        catch (Exception exception)
        {
            SetStage("failed", value.Label, exception.Message);
        }
        finally { capture = null; }
    }

    private static Summary BuildSummary(Capture value, bool lobbyAtEnd)
    {
        long[] playerLoop = new long[SampleFrames];
        float[] frameIntervals = new float[SampleFrames];
        int playerLoopMissing = 0, gcMissing = 0, batchesMissing = 0, setPassMissing = 0, verticesMissing = 0, trianglesMissing = 0;
        for (int i = 0; i < SampleFrames; i++)
        {
            Sample sample = value.Samples[i];
            playerLoop[i] = sample.PlayerLoop;
            frameIntervals[i] = sample.UnscaledDeltaTime;
            if (sample.PlayerLoop < 0) playerLoopMissing++;
            if (sample.GcAllocated < 0) gcMissing++;
            if (sample.Batches < 0) batchesMissing++;
            if (sample.SetPass < 0) setPassMissing++;
            if (sample.Vertices < 0) verticesMissing++;
            if (sample.Triangles < 0) trianglesMissing++;
        }
        return new Summary
        {
            label = value.Label, scene = TargetSceneName, startedUtc = value.StartedUtc,
            finishedUtc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture),
            copperTowerLobbyOpenAtStart = value.LobbyAtStart, copperTowerLobbyOpenAtEnd = lobbyAtEnd,
            recordedFrames = value.SampleCount,
            playerLoopMedianMs = PercentileMilliseconds(playerLoop, 0.5d), playerLoopP95Ms = PercentileMilliseconds(playerLoop, .95d),
            frameIntervalMedianMs = PercentileMilliseconds(frameIntervals, 0.5d), frameIntervalP95Ms = PercentileMilliseconds(frameIntervals, .95d),
            playerLoopMissing = playerLoopMissing, gcAllocatedMissing = gcMissing, batchesMissing = batchesMissing,
            setPassMissing = setPassMissing, verticesMissing = verticesMissing, trianglesMissing = trianglesMissing,
            editorVersion = Application.unityVersion, platform = Application.platform.ToString(), deviceModel = SystemInfo.deviceModel,
            operatingSystem = SystemInfo.operatingSystem, graphicsDevice = SystemInfo.graphicsDeviceName,
            graphicsMemoryMb = SystemInfo.graphicsMemorySize, systemMemoryMb = SystemInfo.systemMemorySize,
            processorCount = SystemInfo.processorCount,
            limitations = "Editor Play Mode capture, not a device build. -1 CSV values and missing counters mean the named ProfilerRecorder was unavailable/invalid; zero is retained as a measured value."
        };
    }

    private static double PercentileMilliseconds(long[] values, double percentile)
    {
        long[] valid = Array.FindAll(values, value => value >= 0);
        if (valid.Length == 0) return -1d;
        Array.Sort(valid);
        return valid[Mathf.Clamp(Mathf.CeilToInt((float)(percentile * valid.Length)) - 1, 0, valid.Length - 1)] / 1000000d;
    }

    private static double PercentileMilliseconds(float[] values, double percentile)
    {
        float[] valid = Array.FindAll(values, value => value >= 0f);
        if (valid.Length == 0) return -1d;
        Array.Sort(valid);
        return valid[Mathf.Clamp(Mathf.CeilToInt((float)(percentile * valid.Length)) - 1, 0, valid.Length - 1)] * 1000d;
    }

    private static void WriteCsv(string path, Capture value)
    {
        StringBuilder csv = new StringBuilder(SampleFrames * 96);
        csv.Append("frame,unscaled_delta_seconds,playerloop_nanoseconds,gc_allocated_bytes,batches,setpass_calls,vertices,triangles,unity_frame,gc_gen0_collections,gc_gen1_collections,gc_gen2_collections");
        for (int metric = 0; metric < MetricNames.Length; metric++) csv.Append(",metric_").Append(metric);
        csv.AppendLine();
        for (int i = 0; i < SampleFrames; i++)
        {
            Sample sample = value.Samples[i];
            csv.Append(i).Append(',').Append(sample.UnscaledDeltaTime.ToString("R", CultureInfo.InvariantCulture)).Append(',')
                .Append(sample.PlayerLoop).Append(',').Append(sample.GcAllocated).Append(',').Append(sample.Batches).Append(',')
                .Append(sample.SetPass).Append(',').Append(sample.Vertices).Append(',').Append(sample.Triangles).Append(',')
                .Append(sample.UnityFrame).Append(',').Append(sample.Gen0Collections).Append(',')
                .Append(sample.Gen1Collections).Append(',').Append(sample.Gen2Collections);
            for (int metric = 0; metric < MetricNames.Length; metric++) csv.Append(',').Append(value.MetricSamples[i, metric]);
            csv.Append('\n');
        }
        WriteText(path, csv.ToString());
    }

    private static void CancelForReload() => Cancel("cancelled", "Domain reload interrupted capture.");
    private static void CancelForQuit() => Cancel("cancelled", "Editor quitting interrupted capture.");

    private static void Cancel(string stage, string message)
    {
        if (capture == null) return;
        DisposeRecorders(capture);
        SetStage(stage, capture.Label, message);
        capture = null;
    }

    private static void DisposeRecorders(Capture value)
    {
        for (int metric = 0; metric < value.Metrics.Length; metric++) value.Metrics[metric].Dispose();
        value.PlayerLoop.Dispose(); value.GcAllocated.Dispose(); value.Batches.Dispose();
        value.SetPass.Dispose(); value.Vertices.Dispose(); value.Triangles.Dispose();
    }

    private static void SetStage(string stage, string label, string message)
    {
        if (lastStage == stage) return;
        lastStage = stage;
        WriteText(StatusPath, JsonUtility.ToJson(new Status
        {
            stage = stage, label = label, message = message,
            utc = DateTime.UtcNow.ToString("o", CultureInfo.InvariantCulture)
        }, true));
    }

    private static void WriteText(string path, string text)
    {
        try { File.WriteAllText(path, text, new UTF8Encoding(false)); }
        catch (Exception exception) { Debug.LogWarning("[DynastyLegacy] Sector34 capture file write failed: " + exception.Message); }
    }
}
