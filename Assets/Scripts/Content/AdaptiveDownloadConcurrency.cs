using System;

namespace MahjongGame.Content
{
    /// <summary>
    /// Pure admission-limit policy for parallel downloads. Reducing Limit never implies
    /// aborting active work; the scheduler should only defer starting replacements.
    /// </summary>
    public sealed class AdaptiveDownloadConcurrency
    {
        private const double WindowSeconds = 6d;
        private const double TrialGain = 1.08d;
        private const double SevereDrop = 0.65d;
        private const double CooldownSeconds = 20d;

        private readonly int minimum;
        private readonly int maximum;
        private long sampleBytes;
        private double sampleTime;
        private double stableThroughput;
        private int stableLimit;
        private bool hasSample;
        private bool trialActive;
        private bool paused;
        private bool cooldownActive;
        private double cooldownUntil;

        public AdaptiveDownloadConcurrency(int start = 4, int min = 1, int max = 8)
        {
            if (min < 1) throw new ArgumentOutOfRangeException(nameof(min));
            if (max < min) throw new ArgumentOutOfRangeException(nameof(max));
            if (start < min || start > max) throw new ArgumentOutOfRangeException(nameof(start));
            minimum = min;
            maximum = max;
            Limit = start;
            stableLimit = start;
        }

        public int Limit { get; private set; }

        public int Observe(long cumulativeWireBytes, double now, bool saturated, bool backlog)
        {
            cumulativeWireBytes = Math.Max(0L, cumulativeWireBytes);
            if (!IsFinite(now))
                return Limit;

            if (paused)
            {
                paused = false;
                SetSample(cumulativeWireBytes, now);
                return Limit;
            }

            if (cooldownActive)
            {
                if (now < cooldownUntil)
                {
                    SetSample(cumulativeWireBytes, now);
                    return Limit;
                }
                cooldownActive = false;
                SetSample(cumulativeWireBytes, now);
                return Limit;
            }

            if (!hasSample || now <= sampleTime || cumulativeWireBytes < sampleBytes)
            {
                SetSample(cumulativeWireBytes, now);
                return Limit;
            }

            if (!saturated || !backlog)
            {
                SetSample(cumulativeWireBytes, now);
                return Limit;
            }

            double elapsed = now - sampleTime;
            if (elapsed < WindowSeconds)
                return Limit;

            double throughput = (cumulativeWireBytes - sampleBytes) / elapsed;
            SetSample(cumulativeWireBytes, now);

            if (stableThroughput > 0d && throughput <= stableThroughput * SevereDrop)
                return ReduceWithCooldown(now);

            if (trialActive)
            {
                if (stableThroughput <= 0d || throughput >= stableThroughput * TrialGain)
                {
                    stableLimit = Limit;
                    stableThroughput = throughput;
                    trialActive = false;
                    BeginTrialIfPossible();
                }
                else
                {
                    Limit = stableLimit;
                    trialActive = false;
                    BeginCooldown(now);
                }
                return Limit;
            }

            stableLimit = Limit;
            stableThroughput = throughput;
            BeginTrialIfPossible();
            return Limit;
        }

        public int ReportFailure(double now)
        {
            Limit = Math.Max(minimum, (Limit + 1) / 2);
            stableLimit = Limit;
            stableThroughput = 0d;
            trialActive = false;
            hasSample = false;
            BeginCooldown(IsFinite(now) ? now : 0d);
            return Limit;
        }

        public void Pause()
        {
            paused = true;
            hasSample = false;
        }

        public void ResetSample(long cumulativeWireBytes, double now)
        {
            paused = false;
            if (!IsFinite(now))
            {
                hasSample = false;
                return;
            }
            SetSample(Math.Max(0L, cumulativeWireBytes), now);
        }

        private int ReduceWithCooldown(double now)
        {
            Limit = Math.Max(minimum, (Limit + 1) / 2);
            stableLimit = Limit;
            stableThroughput = 0d;
            trialActive = false;
            BeginCooldown(now);
            return Limit;
        }

        private void BeginTrialIfPossible()
        {
            if (Limit >= maximum) return;
            stableLimit = Limit;
            Limit++;
            trialActive = true;
        }

        private void BeginCooldown(double now)
        {
            cooldownActive = true;
            cooldownUntil = now + CooldownSeconds;
        }

        private void SetSample(long bytes, double now)
        {
            sampleBytes = bytes;
            sampleTime = now;
            hasSample = true;
        }

        private static bool IsFinite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);
    }
}
