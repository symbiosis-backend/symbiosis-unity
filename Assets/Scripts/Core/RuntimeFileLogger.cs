using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace MahjongGame
{
    public static class RuntimeFileLogger
    {
        private const string LogFileName = "runtime.log";
        private const int MaximumPendingLines = 512;
        private static readonly object PendingLock = new object();
        private static readonly Queue<string> PendingLines = new Queue<string>();
        private static bool initialized;
        private static string logPath;
        private static int droppedLines;

        public static string LogPath
        {
            get
            {
                EnsureInitialized();
                return logPath;
            }
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
        private static void InitializeOnLoad()
        {
            EnsureInitialized();
        }

        public static void Write(string message)
        {
            EnsureInitialized();
            WriteLine("INFO", message);
        }

        private static void EnsureInitialized()
        {
            if (initialized)
                return;

            initialized = true;
            logPath = Path.Combine(Application.persistentDataPath, LogFileName);
            Application.logMessageReceived -= OnLogMessageReceived;
            Application.logMessageReceived += OnLogMessageReceived;
            SceneManager.sceneLoaded -= OnSceneLoaded;
            SceneManager.sceneLoaded += OnSceneLoaded;
            Application.lowMemory -= OnLowMemory;
            Application.lowMemory += OnLowMemory;

            if (Application.isPlaying && UnityEngine.Object.FindAnyObjectByType<RuntimeFileLoggerDriver>() == null)
            {
                GameObject host = new GameObject("RuntimeFileLogger");
                UnityEngine.Object.DontDestroyOnLoad(host);
                host.AddComponent<RuntimeFileLoggerDriver>();
            }

            WriteLine("BOOT", "Runtime logger initialized. Version=" + Application.version);
            WriteLine("BOOT", "Package=" + Application.identifier + ", Platform=" + Application.platform + ", DataPath=" + Application.persistentDataPath);
            WriteLine("BOOT", "Device=" + SystemInfo.deviceModel + ", OS=" + SystemInfo.operatingSystem + ", CPU=" + SystemInfo.processorType);
            WriteLine("BOOT", "Graphics=" + SystemInfo.graphicsDeviceType + ", Device=" + SystemInfo.graphicsDeviceName + ", ShaderLevel=" + SystemInfo.graphicsShaderLevel);
        }

        private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
        {
            WriteLine("SCENE", "Loaded " + scene.name + " (" + mode + ")");
        }

        private static void OnLowMemory()
        {
            WriteLine("LOWMEM", "Application.lowMemory received.");
            FlushPending();
        }

        private static void OnLogMessageReceived(string condition, string stackTrace, LogType type)
        {
            if (type == LogType.Log)
                return;

            string message = condition;
            if (!string.IsNullOrWhiteSpace(stackTrace))
                message += Environment.NewLine + stackTrace;

            WriteLine(type.ToString().ToUpperInvariant(), message);
        }

        private static void WriteLine(string level, string message)
        {
            string line = DateTime.UtcNow.ToString("O") + " [" + level + "] " + message + Environment.NewLine;
            lock (PendingLock)
            {
                if (PendingLines.Count >= MaximumPendingLines)
                {
                    PendingLines.Dequeue();
                    droppedLines++;
                }
                PendingLines.Enqueue(line);
            }
        }

        internal static void FlushPending()
        {
            if (!initialized || string.IsNullOrWhiteSpace(logPath))
                return;

            StringBuilder batch = null;
            lock (PendingLock)
            {
                if (PendingLines.Count == 0 && droppedLines == 0)
                    return;
                batch = new StringBuilder(Mathf.Max(1024, PendingLines.Count * 160));
                if (droppedLines > 0)
                {
                    batch.Append(DateTime.UtcNow.ToString("O"))
                        .Append(" [LOGGER] Dropped ").Append(droppedLines)
                        .Append(" old buffered lines.").AppendLine();
                    droppedLines = 0;
                }
                while (PendingLines.Count > 0)
                    batch.Append(PendingLines.Dequeue());
            }

            try { File.AppendAllText(logPath, batch.ToString()); }
            catch { }
        }
    }

    internal sealed class RuntimeFileLoggerDriver : MonoBehaviour
    {
        private float nextFlushAt;

        private void Update()
        {
            if (Time.unscaledTime < nextFlushAt)
                return;
            nextFlushAt = Time.unscaledTime + 1f;
            RuntimeFileLogger.FlushPending();
        }

        private void OnApplicationPause(bool paused)
        {
            if (paused)
                RuntimeFileLogger.FlushPending();
        }

        private void OnApplicationQuit() => RuntimeFileLogger.FlushPending();
        private void OnDestroy() => RuntimeFileLogger.FlushPending();
    }
}
