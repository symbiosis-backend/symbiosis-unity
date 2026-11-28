using System;

namespace MahjongGame.Content
{
    /// <summary>Pure byte-rate estimator. It deliberately does not imply partial-bundle resume support.</summary>
    public sealed class RemoteContentDownloadProgress
    {
        private const double MinSampleSeconds = 0.25d;
        private const double Smoothing = 0.25d;
        private long lastBytes = -1;
        private double lastTime = -1d;
        private bool lastSampleHadProgress;

        public long DownloadedBytes { get; private set; }
        public long TotalBytes { get; private set; }
        public double BytesPerSecond { get; private set; }
        public int TotalPackages { get; private set; }
        public int CompletedPackages { get; private set; }
        public int RemainingPackages => Math.Max(0, TotalPackages - CompletedPackages);

        public bool HasKnownSize => TotalBytes > 0;
        public bool HasMeasurableSpeed => lastSampleHadProgress && BytesPerSecond > 1d;
        public double Progress01 => !HasKnownSize ? 0d : Math.Max(0d, Math.Min(1d, (double)DownloadedBytes / TotalBytes));
        public long RemainingBytes => !HasKnownSize ? 0L : Math.Max(0L, TotalBytes - DownloadedBytes);
        public TimeSpan? EstimatedRemaining => !HasKnownSize || !HasMeasurableSpeed || RemainingBytes <= 0L
            ? (TimeSpan?)null
            : TimeSpan.FromSeconds(RemainingBytes / BytesPerSecond);

        public void Reset()
        {
            DownloadedBytes = 0L;
            TotalBytes = 0L;
            BytesPerSecond = 0d;
            TotalPackages = 0;
            CompletedPackages = 0;
            lastBytes = -1L;
            lastTime = -1d;
            lastSampleHadProgress = false;
        }

        public void Update(long downloadedBytes, long totalBytes, double realtimeSeconds)
        {
            DownloadedBytes = Math.Max(0L, downloadedBytes);
            TotalBytes = Math.Max(0L, totalBytes);
            SampleRate(DownloadedBytes, realtimeSeconds);
        }

        // Retained partial files contribute to completion, never to measured wire speed.
        public void UpdateWithWireBytes(long downloadedBytes, long totalBytes, long wireBytes, double realtimeSeconds)
        {
            DownloadedBytes = Math.Max(0L, downloadedBytes);
            TotalBytes = Math.Max(0L, totalBytes);
            SampleRate(Math.Max(0L, wireBytes), realtimeSeconds);
        }

        public void UpdatePackageCounts(int completedPackages, int totalPackages)
        {
            TotalPackages = Math.Max(0, totalPackages);
            CompletedPackages = Math.Max(0, Math.Min(TotalPackages, completedPackages));
        }

        private void SampleRate(long sampleBytes, double realtimeSeconds)
        {
            if (lastTime >= 0d && realtimeSeconds > lastTime + MinSampleSeconds && sampleBytes >= lastBytes)
            {
                long transferredBytes = sampleBytes - lastBytes;
                double instantaneous = transferredBytes / (realtimeSeconds - lastTime);
                BytesPerSecond = BytesPerSecond <= 0d ? instantaneous : BytesPerSecond + (instantaneous - BytesPerSecond) * Smoothing;
                lastSampleHadProgress = transferredBytes > 0L;
                lastBytes = sampleBytes;
                lastTime = realtimeSeconds;
            }
            else if (lastTime < 0d)
            {
                lastBytes = sampleBytes;
                lastTime = realtimeSeconds;
                lastSampleHadProgress = false;
            }
            else if (sampleBytes < lastBytes)
            {
                // A new operation may report a smaller byte count; do not carry its old speed/ETA over.
                BytesPerSecond = 0d;
                lastBytes = sampleBytes;
                lastTime = realtimeSeconds;
                lastSampleHadProgress = false;
            }
        }
    }
}
