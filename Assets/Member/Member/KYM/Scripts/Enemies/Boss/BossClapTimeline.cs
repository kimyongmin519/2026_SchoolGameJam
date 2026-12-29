using System;

namespace KYM.Enemies.Bosses
{
    public enum BossClapStage
    {
        Extend,
        Wait,
        Warning,
        Close,
        Hold,
        Retract,
        Finished
    }

    /// <summary>Pure timing model. Interval checks preserve events across a long physics step.</summary>
    public sealed class BossClapTimeline
    {
        public double ExtensionEndTime { get; }
        public double TargetLockTime { get; }
        public double ClosingStartTime { get; }
        public double ImpactTime { get; }
        public double RetractionStartTime { get; }
        public double TotalDuration { get; }
        public double DamageEndTime { get; }

        public BossClapTimeline(double extensionDuration = 1d, double waitDuration = 0.5d,
            double warningDuration = 0.5d, double closingDuration = 0.2d,
            double holdDuration = 0.3d, double retractionDuration = 0.5d,
            double damagingHoldDuration = 0.05d)
        {
            ExtensionEndTime = Duration(extensionDuration);
            TargetLockTime = ExtensionEndTime + Duration(waitDuration);
            ClosingStartTime = TargetLockTime + Duration(warningDuration);
            ImpactTime = ClosingStartTime + Duration(closingDuration);
            RetractionStartTime = ImpactTime + Duration(holdDuration);
            TotalDuration = RetractionStartTime + Duration(retractionDuration);
            DamageEndTime = ImpactTime + Math.Min(Duration(holdDuration), Duration(damagingHoldDuration));
        }

        private static double Duration(double value) =>
            double.IsNaN(value) || double.IsInfinity(value) ? 0d : Math.Max(0d, value);

        public BossClapStage GetStage(double time)
        {
            if (time < ExtensionEndTime) return BossClapStage.Extend;
            if (time < TargetLockTime) return BossClapStage.Wait;
            if (time < ClosingStartTime) return BossClapStage.Warning;
            if (time < ImpactTime) return BossClapStage.Close;
            if (time < RetractionStartTime) return BossClapStage.Hold;
            if (time < TotalDuration) return BossClapStage.Retract;
            return BossClapStage.Finished;
        }

        public double GetStageProgress(double time)
        {
            switch (GetStage(time))
            {
                case BossClapStage.Extend: return Progress(time, 0d, ExtensionEndTime);
                case BossClapStage.Wait: return Progress(time, ExtensionEndTime, TargetLockTime);
                case BossClapStage.Warning: return Progress(time, TargetLockTime, ClosingStartTime);
                case BossClapStage.Close: return Progress(time, ClosingStartTime, ImpactTime);
                case BossClapStage.Hold: return Progress(time, ImpactTime, RetractionStartTime);
                case BossClapStage.Retract: return Progress(time, RetractionStartTime, TotalDuration);
                default: return 1d;
            }
        }

        private static double Progress(double time, double start, double end) =>
            end <= start ? 1d : Math.Max(0d, Math.Min(1d, (time - start) / (end - start)));

        public bool IsDamageActive(double time) => time == ImpactTime || time > ImpactTime && time < DamageEndTime;

        public bool OverlapsDamageWindow(double previousTime, double currentTime) =>
            CrossesImpact(previousTime, currentTime) ||
            currentTime > previousTime && previousTime >= ImpactTime && previousTime < DamageEndTime;

        public bool CrossesImpact(double previousTime, double currentTime) =>
            currentTime > previousTime && previousTime < ImpactTime && currentTime >= ImpactTime;
    }
}
