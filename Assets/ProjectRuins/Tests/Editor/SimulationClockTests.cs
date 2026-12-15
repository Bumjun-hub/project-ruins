using System;
using System.Collections.Generic;
using NUnit.Framework;
using ProjectRuins.Simulation;

namespace ProjectRuins.Tests
{
    public sealed class SimulationClockTests
    {
        private SimulationClock clock;

        [SetUp]
        public void SetUp() => clock = new SimulationClock();

        [Test]
        public void StartsPausedAtOrigin()
        {
            Assert.That(clock.Year, Is.Zero);
            Assert.That(clock.YearsPerSecond, Is.EqualTo(1));
            Assert.That(clock.IsPlaying, Is.False);
        }

        [TestCase(-1, 0)]
        [TestCase(0, 0)]
        [TestCase(0.125, 0.125)]
        [TestCase(1000, 1000)]
        [TestCase(1001, 1000)]
        public void SeekClampsAndStaysPaused(double request, double expected)
        {
            clock.Seek(request);
            Assert.That(clock.Year, Is.EqualTo(expected));
            Assert.That(clock.IsPlaying, Is.False);
        }

        [TestCase(double.NaN)]
        [TestCase(double.PositiveInfinity)]
        [TestCase(double.NegativeInfinity)]
        public void NonFiniteCommandsAreAtomic(double value)
        {
            clock.Seek(10);
            clock.Play();
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Seek(value));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(value));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetRate(value));
            Assert.That(clock.Year, Is.EqualTo(10));
            Assert.That(clock.YearsPerSecond, Is.EqualTo(1));
            Assert.That(clock.IsPlaying, Is.True);
        }

        [Test]
        public void RejectsZeroRateAndNegativeDelta()
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.SetRate(0));
            Assert.Throws<ArgumentOutOfRangeException>(() => clock.Advance(-0.1));
        }

        [Test]
        public void RateChangesPauseAndReversePreservePosition()
        {
            clock.Play();
            clock.Advance(2);
            clock.SetRate(25);
            clock.Advance(0.5);
            clock.Pause();
            clock.Advance(10);
            Assert.That(clock.Year, Is.EqualTo(14.5));
            clock.SetRate(-0.25);
            clock.Play();
            clock.Advance(2);
            Assert.That(clock.Year, Is.EqualTo(14));
            clock.SetRate(1);
            clock.Advance(1);
            Assert.That(clock.Year, Is.EqualTo(15));
        }

        [TestCase(990, 10, 1000)]
        [TestCase(990, 100, 1000)]
        [TestCase(10, -10, 0)]
        [TestCase(10, -100, 0)]
        [TestCase(500, double.MaxValue, 1000)]
        public void ReachingEdgePausesBeforeNotificationAndAllowsReturn(double from, double rate, double edge)
        {
            clock.Seek(from);
            clock.SetRate(rate);
            clock.Play();
            bool? playingAtEdge = null;
            clock.TimeChanged += _ => playingAtEdge = clock.IsPlaying;
            clock.Advance(rate == double.MaxValue ? 2 : 1);
            Assert.That(clock.Year, Is.EqualTo(edge));
            Assert.That(playingAtEdge, Is.False);
            clock.Play();
            Assert.That(clock.IsPlaying, Is.False);
            clock.SetRate(-Math.Sign(rate));
            clock.Play();
            clock.Advance(1);
            Assert.That(clock.Year, Is.EqualTo(edge - Math.Sign(rate)));
        }

        [Test]
        public void SeekDuringPlaybackStopsOnlyAtOutgoingEdge()
        {
            clock.Play();
            clock.Seek(100);
            Assert.That(clock.IsPlaying, Is.True);
            clock.Seek(0);
            Assert.That(clock.IsPlaying, Is.True);
            clock.SetRate(-1);
            Assert.That(clock.IsPlaying, Is.False);
            clock.Seek(200);
            clock.Play();
            clock.Seek(0);
            Assert.That(clock.IsPlaying, Is.False);
        }

        [Test]
        public void PlaybackEventsDoNotRepeatForEveryFrameOrNoOp()
        {
            int changes = 0;
            clock.PlaybackChanged += () => changes++;
            clock.SetRate(1);
            clock.Pause();
            clock.Play();
            clock.Play();
            clock.Advance(1);
            clock.Advance(1);
            Assert.That(changes, Is.EqualTo(1));
            clock.SetRate(5);
            clock.Seek(1000);
            clock.Play();
            Assert.That(clock.CanPlay, Is.False);
            Assert.That(changes, Is.EqualTo(3));
            clock.Seek(10);
            Assert.That(clock.CanPlay, Is.True);
            Assert.That(changes, Is.EqualTo(4));
        }

        [Test]
        public void EventsReportOnlyChangesIncludingRestoredYear()
        {
            var years = new List<double>();
            clock.TimeChanged += years.Add;
            clock.Seek(-50);
            clock.Seek(10);
            clock.Seek(10);
            clock.Advance(10);
            clock.Play();
            clock.Advance(0);
            clock.Advance(1);
            clock.Seek(5000);
            clock.Seek(1500);
            clock.Seek(10);
            Assert.That(years, Is.EqualTo(new double[] { 10, 11, 1000, 10 }));
        }
    }
}
