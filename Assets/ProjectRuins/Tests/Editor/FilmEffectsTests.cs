using System;
using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectRuins.Cinematics;
using ProjectRuins.Editor;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using Object = UnityEngine.Object;

namespace ProjectRuins.Tests
{
    public sealed class FilmEffectsTests
    {
        private static double[] Years(TimelapseShot shot) =>
            Enumerable.Range(0, shot.FrameCount).Select(i => shot.Sample(i, default).year).ToArray();

        [TestCase(1716, ClimatePreset.Temperate)]
        [TestCase(471, ClimatePreset.StormCoast)]
        [TestCase(1707, ClimatePreset.Arid)]
        public void EachContactLandsOnItsFirstVisibleFrame(int seed, ClimatePreset preset)
        {
            var climate = ClimateModel.Preset(preset);
            foreach (var site in IntersectionPlan.Generate(seed).Where(s => s.Floors > 0))
            {
                var plan = new StructurePlan(seed, site, climate);
                var years = Years(new TimelapseShot(site, plan, ShotYears.Return, 10));
                var track = new ImpactTimeline(seed, climate, years, site.Id);
                var hits = new bool[track.Count];
                var breaks = new bool[track.Count];
                for (int bay = 0; bay < StructurePlan.Bays(site); bay++)
                for (int row = 0; row < CollapseSequence.Rows(site); row++)
                for (int floor = StructurePlan.RemainingFloors(site, bay); floor < site.Floors; floor++)
                {
                    var fall = CollapseSequence.ForCell(site, bay, row, floor);
                    hits[Array.FindIndex(years, y => y >= plan.CollapseYear + fall.Impact)] = true;
                    breaks[Array.FindIndex(years, y => y >= plan.CollapseYear + fall.Release)] = true;
                }
                Assert.IsTrue(hits.Contains(true));
                for (int i = 0; i < track.Count; i++)
                {
                    var cue = track[i];
                    Assert.AreEqual(hits[i], cue.Impact > 0);
                    Assert.AreEqual(breaks[i], cue.Release > 0);
                    Assert.LessOrEqual(Math.Abs(cue.Pitch), .49f);
                    Assert.LessOrEqual(Math.Abs(cue.Roll), .31f);
                    Assert.LessOrEqual(Math.Abs(cue.Lift), .054f);
                    if (i >= track.Count / 2) Assert.AreEqual(0, cue.Dust);
                }
                int first = Array.IndexOf(hits, true);
                Assert.AreEqual(0, track[first-1].Pitch);
                Assert.Greater(track[first].Pitch, 0);
            }
        }

        [Test]
        public void CompressedTimeAndSoundAreBoundedAndRepeatable()
        {
            var climate = DecayEnvironment.Baseline;
            var years = Years(new TimelapseShot(ShotPath.Approach, ShotYears.Millennium, 1));
            var track = new ImpactTimeline(1716, climate, years);
            var sound = StreetSound.Render(track, 1716, climate);
            Assert.AreEqual(96000, sound.Length);
            Assert.AreEqual(0, sound[0]);
            Assert.AreEqual(0, sound[^1]);
            Assert.IsTrue(sound.All(v => float.IsFinite(v) && Math.Abs(v) <= 1));
            Assert.IsTrue(sound.SequenceEqual(StreetSound.Render(track, 1716, climate)));
            Array.Reverse(years);
            var reverse = new ImpactTimeline(1716, climate, years);
            var wind = StreetSound.Render(reverse, 1716, climate);
            Assert.IsTrue(wind.Any(v => Math.Abs(v) > .001));
            Assert.IsTrue(Enumerable.Range(0, reverse.Count).All(i => reverse[i].Impact == 0));
            int start = Enumerable.Range(0, track.Count).First(i => track[i].Release > 0 || track[i].Impact > 0);
            Assert.IsTrue(sound.Take(start * StreetSound.Stride).SequenceEqual(wind.Take(start * StreetSound.Stride)));
            Assert.AreNotEqual(sound[start * StreetSound.Stride], wind[start * StreetSound.Stride]);
            Assert.IsTrue(sound.Any(v => Math.Abs(v) > .1f));
            Assert.Throws<ArgumentOutOfRangeException>(() => new ImpactTimeline(1, climate, new[]{0d, double.NaN}));
            Assert.Throws<ArgumentException>(() => new ImpactTimeline(1, climate, new[]{0d, 1d}, "unknown"));
        }

        [UnityTest]
        public IEnumerator FormatsShareCuesAndPreviewRestoresLensProfileAndAudio()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            var camera = Camera.main;
            var initial = camera.transform.position;
            var profile = camera.GetComponent<Volume>().sharedProfile;
            var fov = camera.fieldOfView;
            var rect = camera.rect;
            var shop = world.PilotShop;
            var shot = new TimelapseShot(shop.Placement, shop.Structure, ShotYears.Fall, 2);
            var years = Years(shot);
            using (var landscape = new FilmEffects(world, camera, years, shot.BuildingId, FilmOptions.Standard, false))
            using (var portrait = new FilmEffects(world, camera, years, shot.BuildingId,
                FilmOptions.Standard | FilmOptions.Portrait, false))
            using (var steady = new FilmEffects(world, camera, years, shot.BuildingId, FilmOptions.None, false))
            {
                bool moved = false;
                for (int i = 0; i < shot.FrameCount; i++)
                {
                    var p = shot.Sample(i, default).pose;
                    var shake = landscape.Apply(p, i);
                    Assert.AreEqual(shake, portrait.Apply(p, i));
                    Assert.AreEqual(p, steady.Apply(p, i));
                    Assert.IsTrue(steady.Audio(i).IsEmpty);
                    Assert.IsTrue(landscape.Audio(i).SequenceEqual(portrait.Audio(i)));
                    moved |= shake.position != p.position;
                }
                Assert.IsTrue(moved);
            }
            var director = new CinematicCamera(world, camera);
            director.Begin(shot, false, FilmOptions.Standard | FilmOptions.Portrait);
            director.Tick(.1);
            Assert.AreEqual(76, camera.fieldOfView);
            var audio = Resources.FindObjectsOfTypeAll<AudioSource>()
                .Single(a => a.clip && a.clip.name == "EP.01 Street");
            Assert.AreEqual(2 * StreetSound.SampleRate, audio.clip.samples);
            Assert.AreEqual(2, audio.clip.channels);
            director.Stop();
            Assert.IsFalse(audio.gameObject.activeInHierarchy);
            Assert.AreEqual(initial, camera.transform.position);
            Assert.AreEqual(rect, camera.rect);
            Assert.AreEqual(fov, camera.fieldOfView);
            Assert.AreSame(profile, camera.GetComponent<Volume>().sharedProfile);
            yield return null;
            Assert.IsTrue(audio == null);
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
