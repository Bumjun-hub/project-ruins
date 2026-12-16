using System;
using NUnit.Framework;
using ProjectRuins.Cinematics;
using UnityEngine;

namespace ProjectRuins.Tests
{
    public sealed class CinematicTests
    {
        [TestCase(ShotPath.Approach)]
        [TestCase(ShotPath.Orbit)]
        [TestCase(ShotPath.Hold)]
        public void RewindRetracesEveryFrame(ShotPath path)
        {
            var start = new Pose(new Vector3(2, 3, 5), Quaternion.Euler(15, 35, 0));
            var forward = new TimelapseShot(path, ShotYears.Millennium, 10);
            var rewind = new TimelapseShot(path, ShotYears.Rewind, 10);
            Assert.That(forward.FrameCount, Is.EqualTo(300));
            Assert.That(forward.Sample(0, start).year, Is.Zero);
            Assert.That(forward.Sample(299, start).year, Is.EqualTo(1000));
            double previous = -1;
            for (int i = 0; i < forward.FrameCount; i++)
            {
                var sample = forward.Sample(i, start);
                Assert.That(sample.year, Is.GreaterThan(previous));
                Assert.That(sample, Is.EqualTo(rewind.Sample(299 - i, start)));
                if (path == ShotPath.Hold) Assert.That(sample.pose, Is.EqualTo(start));
                previous = sample.year;
            }
            if (path != ShotPath.Hold)
                Assert.That(forward.Sample(0, start).pose, Is.Not.EqualTo(forward.Sample(299, start).pose));
        }

        [Test]
        public void CenturyAndFrameBounds()
        {
            var shot = new TimelapseShot(ShotPath.Hold, ShotYears.Century, 30);
            Assert.That(shot.Sample(899, Pose.identity).year, Is.EqualTo(100));
            Assert.Throws<ArgumentOutOfRangeException>(() => shot.Sample(-1, Pose.identity));
            Assert.Throws<ArgumentOutOfRangeException>(() => shot.Sample(900, Pose.identity));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TimelapseShot(default, default, 0));
            Assert.Throws<ArgumentOutOfRangeException>(() => new TimelapseShot((ShotPath)4, default, 10));
        }

        [Test]
        public void DroneTravelsHorizontallyAndFreeFollowsPitch()
        {
            var start = new Pose(new Vector3(0, 30, 0), Quaternion.Euler(55, 0, 0));
            Pose Move(NavigationMode mode) => CinematicCamera.Fly(start, mode, Vector3.forward, Vector2.zero, 5);
            Assert.That(Move(NavigationMode.Fixed), Is.EqualTo(start));
            Assert.That(Move(NavigationMode.Free).position.y, Is.LessThan(30));
            Assert.That(Move(NavigationMode.Drone).position, Is.EqualTo(new Vector3(0, 30, 5)));
            var low = CinematicCamera.Fly(start, NavigationMode.Drone, Vector3.down, Vector2.up * 500, 50);
            Assert.That(low.position.y, Is.EqualTo(27));
            Assert.That(low.rotation.eulerAngles.x, Is.EqualTo(30).Within(.01));
            var edge = CinematicCamera.Fly(start, NavigationMode.Free, Vector3.right, Vector2.zero, 100);
            Assert.That(edge.position.x, Is.EqualTo(39));
        }
    }
}
