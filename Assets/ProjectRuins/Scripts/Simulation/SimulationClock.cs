using System;

namespace ProjectRuins.Simulation
{
    /// <summary>Elapsed years since abandonment. A negative rate runs the clock backwards.</summary>
    public sealed class SimulationClock
    {
        public const double MinYear = 0;
        public const double MaxYear = 1000;

        public double Year { get; private set; }
        public double YearsPerSecond { get; private set; } = 1;
        public bool IsPlaying { get; private set; }
        public bool CanPlay => YearsPerSecond > 0 ? Year < MaxYear : Year > MinYear;

        /// <summary>Emitted once per actual change, with the absolute, bounded year.</summary>
        public event Action<double> TimeChanged;

        /// <summary>Playback, rate or availability changed, including during a seek.</summary>
        public event Action PlaybackChanged;

        public void Play() => SetPlaying(CanPlay);
        public void Pause() => SetPlaying(false);

        private void SetPlaying(bool playing)
        {
            if (IsPlaying == playing)
                return;
            IsPlaying = playing;
            PlaybackChanged?.Invoke();
        }

        public void SetRate(double yearsPerSecond)
        {
            RequireFinite(yearsPerSecond, nameof(yearsPerSecond));
            if (yearsPerSecond == 0)
                throw new ArgumentOutOfRangeException(nameof(yearsPerSecond), "Use Pause to stop playback.");

            if (YearsPerSecond == yearsPerSecond)
                return;
            YearsPerSecond = yearsPerSecond;
            IsPlaying &= CanPlay;
            PlaybackChanged?.Invoke();
        }

        public void Seek(double year)
        {
            RequireFinite(year, nameof(year));
            SetYear(year);
        }

        public void Advance(double deltaSeconds)
        {
            RequireFinite(deltaSeconds, nameof(deltaSeconds));
            if (deltaSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(deltaSeconds));
            if (IsPlaying && deltaSeconds > 0)
                SetYear(Year + deltaSeconds * YearsPerSecond);
        }

        private void SetYear(double value)
        {
            // Clamp even when the product of two finite inputs overflows.
            double bounded = Math.Clamp(value, MinYear, MaxYear);
            if (Year == bounded)
                return;
            bool couldPlay = CanPlay;
            Year = bounded;
            IsPlaying &= CanPlay;
            if (couldPlay != CanPlay)
                PlaybackChanged?.Invoke();
            TimeChanged?.Invoke(Year);
        }

        private static void RequireFinite(double value, string parameter)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentOutOfRangeException(parameter, "Expected a finite number.");
        }
    }
}
