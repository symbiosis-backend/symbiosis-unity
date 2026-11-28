using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.Networking;

namespace MahjongGame.Content
{
    public sealed partial class FullGameContentService
    {
        private const int MaximumNetworkAttempts = 3;
        private const double InactivityTimeoutSeconds = 45d;
        private const double FailureAdjustmentWindowSeconds = 6d;

        private DownloadBatch activeDownloadBatch;
        private int downloadEpoch;
        private bool applicationPaused;

        private enum DownloadStage
        {
            Queued,
            Downloading,
            AwaitingHash,
            Hashing,
            Verified
        }

        private sealed class DownloadJob
        {
            public FullGameContentPack Pack;
            public string FinalPath;
            public string PartPath;
            public DownloadStage Stage;
            public int Attempts;
            public bool RangeRestarted;
            public long RetainedBytes;
            public long RequestOffset;
            public long AccountedWireBytes;
            public long LastRequestBytes;
            public double LastProgressAt;
            public double NotBefore;
            public UnityWebRequest Request;
            public UnityWebRequestAsyncOperation Operation;
            public Task<string> HashTask;
        }

        private sealed class DownloadBatch
        {
            public int Epoch;
            public readonly List<DownloadJob> Jobs = new List<DownloadJob>();
            public readonly AdaptiveDownloadConcurrency Policy = new AdaptiveDownloadConcurrency();
            public readonly CancellationTokenSource HashCancellation = new CancellationTokenSource();
            public DownloadJob HashingJob;
            public long CachedBytes;
            public int CachedPackages;
            public long WireBytes;
            public string Failure;
            public bool CancellationStarted;
            public double LastFailureAdjustmentAt = double.NegativeInfinity;
        }

        private IEnumerator DownloadAllPacks()
        {
            DownloadBatch batch = null;
            Exception initializationFailure = null;
            try { batch = CreateDownloadBatch(); }
            catch (Exception error) { initializationFailure = error; }
            if (initializationFailure != null)
            {
                Fail("Download initialization: " + initializationFailure.Message);
                yield break;
            }

            activeDownloadBatch = batch;
            Debug.Log("[FullGameContent] Adaptive download ready: cached=" + batch.CachedPackages +
                      "/" + manifest.packs.Length + " queued=" + batch.Jobs.Count +
                      " initialConnections=" + batch.Policy.Limit + " maxConnections=8");
            double now = Time.realtimeSinceStartupAsDouble;
            batch.Policy.ResetSample(0L, now);
            progress.Reset();
            ShowBatchProgress(batch, now);

            while (IsCurrentBatch(batch) && busy && batch.Failure == null && !AllVerified(batch))
            {
                now = Time.realtimeSinceStartupAsDouble;
                if (applicationPaused)
                {
                    TouchActiveRequests(batch, now);
                    yield return null;
                    continue;
                }

                Exception pumpFailure = null;
                try
                {
                    PumpDownloads(batch, now);
                    ShowBatchProgress(batch, now);
                }
                catch (Exception error) { pumpFailure = error; }
                if (pumpFailure != null) SetBatchFailure(batch, "Download coordinator: " + pumpFailure.Message);

                if (batch.Failure != null || AllVerified(batch)) break;
                yield return null;
            }

            if (!IsCurrentBatch(batch)) yield break;
            if (batch.Failure != null || !AllVerified(batch))
            {
                if (batch.Failure == null) batch.Failure = "Download was cancelled";
                BeginBatchCancellation(batch);
                while (batch.HashingJob != null && batch.HashingJob.HashTask != null &&
                       !batch.HashingJob.HashTask.IsCompleted)
                    yield return null;
                ObserveCancelledHash(batch);
                activeDownloadBatch = null;
                if (busy) Fail(batch.Failure);
                yield break;
            }

            batch.HashCancellation.Dispose();
            activeDownloadBatch = null;
            progress.UpdateWithWireBytes(totalBytes, totalBytes, batch.WireBytes,
                Time.realtimeSinceStartupAsDouble);
            overlay.ShowProgress(progress);
        }

        private DownloadBatch CreateDownloadBatch()
        {
            var batch = new DownloadBatch { Epoch = ++downloadEpoch };
            foreach (FullGameContentPack pack in manifest.packs)
            {
                if (Cached(pack))
                {
                    batch.CachedBytes += pack.bytes;
                    batch.CachedPackages++;
                    continue;
                }

                var job = new DownloadJob
                {
                    Pack = pack,
                    FinalPath = PackFile(pack),
                    PartPath = PackFile(pack) + ".part",
                    Stage = DownloadStage.Queued
                };
                job.RetainedBytes = PartLength(job.PartPath);
                if (job.RetainedBytes > pack.bytes)
                {
                    DeleteIfPresent(job.PartPath);
                    job.RetainedBytes = 0L;
                }
                if (job.RetainedBytes == pack.bytes)
                    job.Stage = DownloadStage.AwaitingHash;
                batch.Jobs.Add(job);
            }
            return batch;
        }

        private void PumpDownloads(DownloadBatch batch, double now)
        {
            CompleteHashIfReady(batch, now);
            if (batch.Failure != null) return;

            foreach (DownloadJob job in batch.Jobs.Where(item => item.Stage == DownloadStage.Downloading).ToArray())
            {
                PumpRequest(batch, job, now);
                if (batch.Failure != null) return;
            }

            StartNextHash(batch);
            if (batch.Failure != null) return;

            for (int pass = 0; pass < 2; pass++)
            {
                int active = batch.Jobs.Count(job => job.Stage == DownloadStage.Downloading);
                while (active < batch.Policy.Limit)
                {
                    DownloadJob next = batch.Jobs.FirstOrDefault(job =>
                        job.Stage == DownloadStage.Queued && job.NotBefore <= now);
                    if (next == null) break;
                    try
                    {
                        StartRequest(next, now);
                        if (next.Stage == DownloadStage.Downloading) active++;
                    }
                    catch (Exception error)
                    {
                        RetryDisposedNetworkFailure(batch, next, now, true,
                            "Download could not start: " + next.Pack.name + " " + error.Message);
                        if (batch.Failure != null) break;
                    }
                }

                if (batch.Failure != null) return;
                if (pass == 0)
                {
                    active = batch.Jobs.Count(job => job.Stage == DownloadStage.Downloading);
                    bool backlog = batch.Jobs.Any(job => job.Stage == DownloadStage.Queued);
                    batch.Policy.Observe(batch.WireBytes, now, active >= batch.Policy.Limit, backlog);
                }
            }

            StartNextHash(batch);
        }

        private void StartRequest(DownloadJob job, double now)
        {
            long offset = PartLength(job.PartPath);
            if (offset > job.Pack.bytes)
            {
                DeleteIfPresent(job.PartPath);
                offset = 0L;
            }
            if (offset == job.Pack.bytes)
            {
                job.RetainedBytes = offset;
                job.Stage = DownloadStage.AwaitingHash;
                return;
            }

            job.Attempts++;
            UnityWebRequest request = UnityWebRequest.Get(job.Pack.url);
            try
            {
                request.downloadHandler = new DownloadHandlerFile(job.PartPath, offset > 0L)
                {
                    removeFileOnAbort = false
                };
                if (offset > 0L) request.SetRequestHeader("Range", "bytes=" + offset + "-");

                job.RequestOffset = offset;
                job.RetainedBytes = offset;
                job.AccountedWireBytes = 0L;
                job.LastRequestBytes = 0L;
                job.LastProgressAt = now;
                job.Request = request;
                job.Operation = request.SendWebRequest();
                job.Stage = DownloadStage.Downloading;
            }
            catch
            {
                try { request.Dispose(); } catch { }
                job.Request = null;
                job.Operation = null;
                throw;
            }
        }

        private void PumpRequest(DownloadBatch batch, DownloadJob job, double now)
        {
            AccountWireBytes(batch, job);
            long requestBytes = CurrentRequestBytes(job);
            if (requestBytes != job.LastRequestBytes)
            {
                job.LastRequestBytes = requestBytes;
                job.LastProgressAt = now;
            }

            if (job.RequestOffset > 0L && job.Request.responseCode == 200L)
            {
                RestartWithoutRange(batch, job, now, "Server ignored Range");
                return;
            }

            if (!job.Operation.isDone)
            {
                if (now - job.LastProgressAt > InactivityTimeoutSeconds)
                    RetryNetworkFailure(batch, job, now, true, "Download stalled: " + job.Pack.name);
                return;
            }

            long responseCode = job.Request.responseCode;
            UnityWebRequest.Result result = job.Request.result;
            string requestError = job.Request.error;
            string contentRange = job.Request.GetResponseHeader("Content-Range");
            DisposeRequest(batch, job, false);

            if (job.RequestOffset > 0L && responseCode == 200L)
            {
                RestartDisposedWithoutRange(batch, job, now, "Server ignored Range");
                return;
            }
            if (responseCode == 206L && !ValidContentRange(contentRange, job.RequestOffset, job.Pack.bytes))
            {
                RestartDisposedWithoutRange(batch, job, now, "Invalid Content-Range");
                return;
            }
            if (result != UnityWebRequest.Result.Success)
            {
                bool retryable = responseCode == 0L || responseCode == 408L || responseCode == 425L ||
                                 responseCode == 429L || responseCode >= 500L;
                if (responseCode >= 400L) RestorePartToOffset(job);
                RetryDisposedNetworkFailure(batch, job, now, retryable,
                    "Download failed: " + job.Pack.name + " HTTP=" + responseCode + " " + requestError);
                return;
            }

            job.RetainedBytes = PartLength(job.PartPath);
            if (job.RetainedBytes != job.Pack.bytes)
            {
                RetryDisposedNetworkFailure(batch, job, now, true,
                    "Download length mismatch: " + job.Pack.name);
                return;
            }
            job.Stage = DownloadStage.AwaitingHash;
        }

        private void StartNextHash(DownloadBatch batch)
        {
            if (batch.HashingJob != null || batch.CancellationStarted) return;
            DownloadJob job = batch.Jobs.FirstOrDefault(item => item.Stage == DownloadStage.AwaitingHash);
            if (job == null) return;
            job.Stage = DownloadStage.Hashing;
            batch.HashingJob = job;
            CancellationToken token = batch.HashCancellation.Token;
            string path = job.PartPath;
            job.HashTask = Task.Run(() => HashFile(path, token), token);
        }

        private void CompleteHashIfReady(DownloadBatch batch, double now)
        {
            DownloadJob job = batch.HashingJob;
            if (job == null || job.HashTask == null || !job.HashTask.IsCompleted) return;

            string actualHash = null;
            Exception hashFailure = null;
            try { actualHash = job.HashTask.GetAwaiter().GetResult(); }
            catch (OperationCanceledException) { if (!batch.CancellationStarted) hashFailure = new IOException("Hash cancelled"); }
            catch (Exception error) { hashFailure = error; }
            job.HashTask = null;
            batch.HashingJob = null;

            if (hashFailure != null)
            {
                SetBatchFailure(batch, "Hash failed: " + job.Pack.name + " " + hashFailure.Message);
                return;
            }
            if (!string.Equals(actualHash, job.Pack.sha256, StringComparison.Ordinal))
            {
                DeleteIfPresent(job.PartPath);
                job.RetainedBytes = 0L;
                if (job.Attempts >= MaximumNetworkAttempts)
                {
                    SetBatchFailure(batch, "Download integrity mismatch: " + job.Pack.name);
                    return;
                }
                job.Stage = DownloadStage.Queued;
                job.NotBefore = now + RetryDelay(job.Attempts);
                return;
            }

            Promote(job.PartPath, job.FinalPath, job.Pack.sha256);
            job.RetainedBytes = job.Pack.bytes;
            job.Stage = DownloadStage.Verified;
        }

        private void RetryNetworkFailure(DownloadBatch batch, DownloadJob job, double now,
            bool retryable, string error)
        {
            DisposeRequest(batch, job, true);
            job.RetainedBytes = Math.Min(job.Pack.bytes, PartLength(job.PartPath));
            RetryDisposedNetworkFailure(batch, job, now, retryable, error);
        }

        private void RetryDisposedNetworkFailure(DownloadBatch batch, DownloadJob job, double now,
            bool retryable, string error)
        {
            ReportAdaptiveFailure(batch, now);
            job.RetainedBytes = Math.Min(job.Pack.bytes, PartLength(job.PartPath));
            if (!retryable || job.Attempts >= MaximumNetworkAttempts)
            {
                SetBatchFailure(batch, error);
                return;
            }
            job.Stage = DownloadStage.Queued;
            job.NotBefore = now + RetryDelay(job.Attempts);
        }

        private void RestartWithoutRange(DownloadBatch batch, DownloadJob job, double now, string error)
        {
            DisposeRequest(batch, job, true);
            RestartDisposedWithoutRange(batch, job, now, error);
        }

        private void RestartDisposedWithoutRange(DownloadBatch batch, DownloadJob job, double now, string error)
        {
            // A full-body 200 appended to a retained part, or a mismatched 206,
            // poisons the file. Remove it even when the one allowed clean restart
            // has already been consumed so a UI retry cannot resume bad bytes.
            DeleteIfPresent(job.PartPath);
            job.RetainedBytes = 0L;
            if (job.RangeRestarted || job.Attempts >= MaximumNetworkAttempts)
            {
                SetBatchFailure(batch, error + ": " + job.Pack.name);
                return;
            }
            job.RangeRestarted = true;
            job.Stage = DownloadStage.Queued;
            job.NotBefore = now;
        }

        private void DisposeRequest(DownloadBatch batch, DownloadJob job, bool abort)
        {
            UnityWebRequest request = job.Request;
            if (request == null) return;
            AccountWireBytes(batch, job);
            if (abort)
            {
                try { request.Abort(); } catch { }
            }
            try { request.Dispose(); } catch { }
            job.Request = null;
            job.Operation = null;
        }

        private void AccountWireBytes(DownloadBatch batch, DownloadJob job)
        {
            if (job.Request == null) return;
            long current = CurrentRequestBytes(job);
            if (current <= job.AccountedWireBytes) return;
            long delta = current - job.AccountedWireBytes;
            batch.WireBytes = batch.WireBytes > long.MaxValue - delta
                ? long.MaxValue
                : batch.WireBytes + delta;
            job.AccountedWireBytes = current;
        }

        private void ShowBatchProgress(DownloadBatch batch, double now)
        {
            long downloaded = batch.CachedBytes;
            foreach (DownloadJob job in batch.Jobs)
            {
                long bytes;
                if (job.Stage == DownloadStage.Verified) bytes = job.Pack.bytes;
                else if (job.Stage == DownloadStage.Downloading)
                {
                    long requestBytes = CurrentRequestBytes(job);
                    bytes = requestBytes >= job.Pack.bytes - job.RequestOffset
                        ? job.Pack.bytes
                        : job.RequestOffset + requestBytes;
                }
                else bytes = Math.Min(job.Pack.bytes, job.RetainedBytes);
                downloaded = downloaded > totalBytes - bytes ? totalBytes : downloaded + bytes;
            }
            progress.UpdateWithWireBytes(downloaded, totalBytes, batch.WireBytes, now);
            progress.UpdatePackageCounts(
                batch.CachedPackages + batch.Jobs.Count(job => job.Stage == DownloadStage.Verified),
                manifest.packs.Length);
            overlay.ShowProgress(progress);
        }

        private void ReportAdaptiveFailure(DownloadBatch batch, double now)
        {
            if (now - batch.LastFailureAdjustmentAt < FailureAdjustmentWindowSeconds) return;
            batch.LastFailureAdjustmentAt = now;
            batch.Policy.ReportFailure(now);
        }

        private static double RetryDelay(int attempts) => Math.Min(4d, Math.Pow(2d, Math.Max(0, attempts - 1)));
        private static bool AllVerified(DownloadBatch batch) =>
            batch.Jobs.All(job => job.Stage == DownloadStage.Verified);

        private bool IsCurrentBatch(DownloadBatch batch) =>
            activeDownloadBatch == batch && batch.Epoch == downloadEpoch;

        private static long CurrentRequestBytes(DownloadJob job)
        {
            if (job.Request == null) return 0L;
            ulong bytes = job.Request.downloadedBytes;
            return bytes > (ulong)long.MaxValue ? long.MaxValue : (long)bytes;
        }

        private static long PartLength(string path) => File.Exists(path) ? new FileInfo(path).Length : 0L;

        private static void RestorePartToOffset(DownloadJob job)
        {
            if (!File.Exists(job.PartPath)) return;
            using (var stream = new FileStream(job.PartPath, FileMode.Open, FileAccess.Write, FileShare.None))
                stream.SetLength(job.RequestOffset);
            job.RetainedBytes = job.RequestOffset;
        }

        private static bool ValidContentRange(string value, long expectedStart, long expectedLength)
        {
            if (string.IsNullOrWhiteSpace(value) || !value.StartsWith("bytes ", StringComparison.OrdinalIgnoreCase))
                return false;
            string[] rangeAndLength = value.Substring(6).Split('/');
            if (rangeAndLength.Length != 2 || !long.TryParse(rangeAndLength[1], out long length) ||
                length != expectedLength)
                return false;
            string[] bounds = rangeAndLength[0].Split('-');
            return bounds.Length == 2 && long.TryParse(bounds[0], out long start) &&
                   long.TryParse(bounds[1], out long end) && start == expectedStart &&
                   end == expectedLength - 1L;
        }

        private static string HashFile(string path, CancellationToken cancellation)
        {
            var buffer = new byte[1024 * 1024];
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read,
                       buffer.Length, FileOptions.SequentialScan))
            using (var hash = SHA256.Create())
            {
                int read;
                while ((read = stream.Read(buffer, 0, buffer.Length)) > 0)
                {
                    cancellation.ThrowIfCancellationRequested();
                    hash.TransformBlock(buffer, 0, read, buffer, 0);
                }
                cancellation.ThrowIfCancellationRequested();
                hash.TransformFinalBlock(Array.Empty<byte>(), 0, 0);
                return BitConverter.ToString(hash.Hash).Replace("-", string.Empty).ToLowerInvariant();
            }
        }

        private static void SetBatchFailure(DownloadBatch batch, string error)
        {
            if (batch.Failure == null) batch.Failure = error;
        }

        private void BeginBatchCancellation(DownloadBatch batch)
        {
            if (batch.CancellationStarted) return;
            batch.CancellationStarted = true;
            batch.HashCancellation.Cancel();
            foreach (DownloadJob job in batch.Jobs)
                DisposeRequest(batch, job, true);
        }

        private static void ObserveCancelledHash(DownloadBatch batch)
        {
            Task<string> task = batch.HashingJob == null ? null : batch.HashingJob.HashTask;
            if (task != null && task.IsFaulted) _ = task.Exception;
            if (batch.HashingJob != null) batch.HashingJob.HashTask = null;
            batch.HashingJob = null;
            batch.HashCancellation.Dispose();
        }

        private static void TouchActiveRequests(DownloadBatch batch, double now)
        {
            foreach (DownloadJob job in batch.Jobs)
                if (job.Stage == DownloadStage.Downloading) job.LastProgressAt = now;
        }

        private void CancelActiveDownloadBatch()
        {
            DownloadBatch batch = activeDownloadBatch;
            if (batch == null) return;
            BeginBatchCancellation(batch);
            Task<string> task = batch.HashingJob == null ? null : batch.HashingJob.HashTask;
            if (task == null || task.IsCompleted)
                ObserveCancelledHash(batch);
            else
            {
                CancellationTokenSource cancellation = batch.HashCancellation;
                task.ContinueWith(completed =>
                {
                    if (completed.IsFaulted) _ = completed.Exception;
                    cancellation.Dispose();
                }, CancellationToken.None, TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            }
            activeDownloadBatch = null;
            downloadEpoch++;
        }

        private void OnApplicationPause(bool paused)
        {
            applicationPaused = paused;
            DownloadBatch batch = activeDownloadBatch;
            if (batch == null) return;
            double now = Time.realtimeSinceStartupAsDouble;
            TouchActiveRequests(batch, now);
            if (paused) batch.Policy.Pause();
            else
            {
                batch.Policy.ResetSample(batch.WireBytes, now);
                progress.Reset();
            }
        }
    }
}
