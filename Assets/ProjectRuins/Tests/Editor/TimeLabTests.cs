using System.Collections;
using NUnit.Framework;
using ProjectRuins.Core;
using ProjectRuins.Editor;
using ProjectRuins.Environment;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ProjectRuins.Tests
{
    public sealed class TimeLabTests
    {
        [UnityTest]
        public IEnumerator SavedSceneConnectsTransportAndRestoresProbe()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(TimeLabScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;

            var driver = Object.FindAnyObjectByType<SimulationDriver>();
            var clock = driver.Clock;
            var document = driver.GetComponent<UIDocument>();
            var root = document.rootVisualElement;
            var probe = Object.FindAnyObjectByType<TimelineProbe>();
            var cursor = probe.transform.Find("Cursor");
            var column = probe.transform.Find("Column 1");
            var slider = root.Q<Slider>("timeline");
            var target = root.Q<TextField>("target");
            var go = root.Q<Button>("go");
            var play = root.Q<Button>("play");

            Assert.That(clock.Year, Is.Zero);
            Assert.That(cursor.localPosition.x, Is.EqualTo(TimelineProbe.StartX));
            Assert.That(column.localScale.y, Is.EqualTo(TimelineProbe.BaseHeight));
            slider.value = 10;
            Assert.That(clock.Year, Is.EqualTo(10));
            var tenYearPosition = cursor.localPosition;
            var tenYearScale = column.localScale;
            Assert.That(tenYearScale.y, Is.GreaterThan(TimelineProbe.BaseHeight));

            target.value = "1000";
            Submit(go);
            Assert.That(clock.Year, Is.EqualTo(1000));
            Assert.That(cursor.localPosition.x, Is.EqualTo(TimelineProbe.EndX));
            Assert.That(column.localScale.y, Is.GreaterThan(tenYearScale.y));
            Assert.That(play.enabledSelf, Is.False);
            Submit(root.Q<Button>("reverse"));
            Submit((Button)root.Q("rates")[3]);
            Assert.That(clock.YearsPerSecond, Is.EqualTo(-25));
            Submit(play);
            Assert.That(clock.IsPlaying, Is.True);
            yield return null;
            yield return null;
            Assert.That(clock.Year, Is.LessThan(1000));
            Submit(play);
            Assert.That(clock.IsPlaying, Is.False);

            target.value = "NaN";
            double before = clock.Year;
            Submit(go);
            Assert.That(target.ClassListContains("invalid"), Is.True);
            Assert.That(clock.Year, Is.EqualTo(before));
            target.value = "10";
            target.Focus();
            using (var enter = KeyDownEvent.GetPooled('\n', KeyCode.Return, EventModifiers.None))
            {
                enter.target = root.panel.focusController.focusedElement ?? target;
                target.SendEvent(enter);
            }
            target.Blur();
            Assert.That(target.ClassListContains("invalid"), Is.False);
            Assert.That(root.Q<Label>("year").text, Is.EqualTo("10.00"));
            Assert.That(slider.value, Is.EqualTo(10));
            Assert.That(cursor.localPosition, Is.EqualTo(tenYearPosition));
            Assert.That(column.localScale, Is.EqualTo(tenYearScale));

            probe.enabled = false;
            clock.Seek(500);
            Assert.That(column.localScale, Is.EqualTo(tenYearScale));
            probe.enabled = true;
            Assert.That(column.localScale.y, Is.GreaterThan(tenYearScale.y));
            Assert.That(cursor.localPosition.x, Is.EqualTo(0));

            clock.SetRate(1);
            Submit(play);
            slider.value = 525;
            Assert.That(clock.IsPlaying, Is.False);
            Assert.That(root.Q<Label>("year").text, Is.EqualTo("525.00"));
            Assert.That(probe.transform.Find("Column 6").localScale.y,
                Is.EqualTo(TimelineProbe.BaseHeight + 0.25f * TimelineProbe.Rise).Within(0.00001f));

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(TimeLabScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var restored = Object.FindAnyObjectByType<SimulationDriver>();
            Assert.That(restored.Clock.Year, Is.Zero);
            Assert.That(restored.Clock.IsPlaying, Is.False);
            Assert.That(restored.GetComponent<UIDocument>().rootVisualElement.Q<Label>("year").text, Is.EqualTo("0.00"));
        }

        [UnityTearDown]
        public IEnumerator LeavePlayMode()
        {
            if (Application.isPlaying)
                yield return new ExitPlayMode();
        }

        private static void Submit(Button button)
        {
            using var evt = NavigationSubmitEvent.GetPooled();
            evt.target = button;
            button.SendEvent(evt);
        }
    }
}
