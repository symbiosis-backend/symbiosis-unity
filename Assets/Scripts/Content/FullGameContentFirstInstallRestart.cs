using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace MahjongGame.Content
{
    internal static class FullGameContentFirstInstallRestart
    {
        private const string CompletionMarkerName = "first-full-install-restart-v1.ok";

        private static string MarkerDirectory =>
            Path.Combine(Application.persistentDataPath, "DownloadedContent");
        private static string CompletionMarker =>
            Path.Combine(MarkerDirectory, CompletionMarkerName);
        internal static bool TryBegin(string contentVersion)
        {
#if (UNITY_ANDROID || UNITY_IOS) && !UNITY_EDITOR
            if (File.Exists(CompletionMarker)) return false;
            try
            {
                Directory.CreateDirectory(MarkerDirectory);
                string value = "version=" + (contentVersion ?? string.Empty) + "\ncompletedUtc=" +
                    DateTime.UtcNow.ToString("O") + "\n";
                WriteAtomic(CompletionMarker, value);
                Debug.Log("[FullContent] First full install completed; content bootstrap restart marked.");
                return true;
            }
            catch (Exception error)
            {
                Debug.LogWarning("[FullContent] Could not mark first-install restart: " +
                    error.Message);
            }
#endif
            return false;
        }

        private static void WriteAtomic(string path, string value)
        {
            if (File.Exists(path)) return;
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                byte[] bytes = Encoding.UTF8.GetBytes(value);
                using (var stream = new FileStream(temporary, FileMode.CreateNew,
                           FileAccess.Write, FileShare.None))
                {
                    stream.Write(bytes, 0, bytes.Length);
                    stream.Flush(true);
                }
                try { File.Move(temporary, path); }
                catch (IOException)
                {
                    if (!File.Exists(path)) throw;
                    DeleteQuietly(temporary);
                }
            }
            finally
            {
                DeleteQuietly(temporary);
            }
        }

        private static void DeleteQuietly(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); }
            catch { }
        }
    }
}
