using System;
using System.Globalization;
using ProjectRuins.Core;
using ProjectRuins.Simulation;
using UnityEngine;
using UnityEngine.UIElements;

namespace ProjectRuins.UI
{
    [RequireComponent(typeof(UIDocument), typeof(SimulationDriver))]
    [DefaultExecutionOrder(100)]
    public sealed class TimeLabControls : MonoBehaviour
    {
        private readonly double[] ratesInYears = { 0.25, 1, 5, 25, 100 };

        private SimulationClock clock;
        private Label year;
        private Label status;
        private VisualElement indicator;
        private VisualElement rates;
        private Button play;
        private Button reverse;
        private Slider timeline;
        private TextField target;
        private Button go;
        private double displayedYear;

        private void OnEnable()
        {
            var document = GetComponent<UIDocument>();
            if (!document.panelSettings || !document.visualTreeAsset)
            {
                Debug.LogError("Time Lab needs its panel settings and UI document.", this);
                enabled = false;
                return;
            }

            clock = GetComponent<SimulationDriver>().Clock;
            var root = document.rootVisualElement;
            year = root.Q<Label>("year");
            status = root.Q<Label>("status");
            indicator = root.Q("indicator");
            rates = root.Q("rates");
            play = root.Q<Button>("play");
            reverse = root.Q<Button>("reverse");
            timeline = root.Q<Slider>("timeline");
            target = root.Q<TextField>("target");
            go = root.Q<Button>("go");

            foreach (double rate in ratesInYears)
            {
                var button = new Button(() => SelectRate(rate)) { text = rate.ToString(CultureInfo.InvariantCulture) };
                rates.Add(button);
            }

            timeline.highValue = (float)SimulationClock.MaxYear;
            timeline.RegisterValueChangedCallback(Scrub);
            play.clicked += TogglePlay;
            reverse.clicked += Reverse;
            go.clicked += Jump;
            target.RegisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            target.RegisterValueChangedCallback(ClearError);
            clock.TimeChanged += DisplayTime;
            clock.PlaybackChanged += DisplayTransport;
            displayedYear = double.NaN;
            DisplayTime(clock.Year);
            DisplayTransport();
        }

        private void OnDisable()
        {
            if (clock == null)
                return;

            clock.TimeChanged -= DisplayTime;
            clock.PlaybackChanged -= DisplayTransport;
            timeline.UnregisterValueChangedCallback(Scrub);
            play.clicked -= TogglePlay;
            reverse.clicked -= Reverse;
            go.clicked -= Jump;
            target.UnregisterCallback<KeyDownEvent>(OnKey, TrickleDown.TrickleDown);
            target.UnregisterValueChangedCallback(ClearError);
            rates.Clear();
            clock = null;
        }

        private void TogglePlay()
        {
            if (clock.IsPlaying)
                clock.Pause();
            else
                clock.Play();
        }

        private void Reverse() => clock.SetRate(-clock.YearsPerSecond);

        private void SelectRate(double magnitude) => clock.SetRate(Math.Sign(clock.YearsPerSecond) * magnitude);

        private void Scrub(ChangeEvent<float> change)
        {
            clock.Pause();
            clock.Seek(change.newValue);
        }

        private void OnKey(KeyDownEvent evt)
        {
            if (evt.keyCode == KeyCode.Return || evt.keyCode == KeyCode.KeypadEnter)
            {
                Jump();
                evt.StopPropagation();
            }
        }

        private void ClearError(ChangeEvent<string> _) => target.RemoveFromClassList("invalid");

        private void Jump()
        {
            if (!double.TryParse(target.value, NumberStyles.Float, CultureInfo.InvariantCulture, out double value) ||
                double.IsInfinity(value) || double.IsNaN(value))
            {
                target.AddToClassList("invalid");
                return;
            }

            clock.Pause();
            clock.Seek(value);
            target.SetValueWithoutNotify(clock.Year.ToString(CultureInfo.InvariantCulture));
        }

        private void DisplayTime(double value)
        {
            timeline.SetValueWithoutNotify((float)value);
            double rounded = Math.Round(value, 2);
            if (rounded != displayedYear)
            {
                year.text = rounded.ToString("F2", CultureInfo.InvariantCulture);
                displayedYear = rounded;
            }
        }

        private void DisplayTransport()
        {
            bool playing = clock.IsPlaying;
            play.text = playing ? "PAUSE" : "PLAY";
            bool backwards = clock.YearsPerSecond < 0;
            status.text = !playing ? "PAUSED" : backwards ? "REWINDING" : "PLAYING";
            indicator.EnableInClassList("running", playing);
            reverse.EnableInClassList("selected", backwards);
            for (int i = 0; i < ratesInYears.Length; i++)
                rates[i].EnableInClassList("selected", ratesInYears[i] == Math.Abs(clock.YearsPerSecond));

            play.SetEnabled(clock.CanPlay);
        }
    }
}
