using System;
using ProjectRuins.Cinematics;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UIElements;

namespace ProjectRuins.UI
{
    internal sealed class NeighborhoodHud : IDisposable
    {
        private readonly NeighborhoodWorld world;
        private readonly Camera eye;
        private readonly SimulationClock clock;
        private readonly HudPanel screen;
        private readonly VisualElement root, fill;
        private readonly Slider timeline;
        private readonly Button play, reverse;
        private readonly Label year, seed, growth;
        private readonly int[] speeds = { 1, 10, 25, 100 };
        private readonly int[] years = { 0, 20, 45, 65, 100, 250, 500, 1000 };
        private readonly Button[] rates, jumps, climates;
        private int shownYear = -1, shownSeed;
        private bool hidden, resume;
        private Pose origin;
        private double savedYear, savedRate, elapsed;
        private float savedFov;
        private NeighborhoodShot shot;
        private FilmEffects film;
        private VisualElement leftMatte, rightMatte;

        public NeighborhoodHud(NeighborhoodWorld world, Camera eye)
        {
            this.world = world;
            this.eye = eye;
            clock = world.Clock;
            screen = new HudPanel(world.transform, "EP.02 HUD", "NeighborhoodHud");
            root = screen.Root;
            year = root.Q<Label>("year");
            seed = root.Q<Label>("seed");
            growth = root.Q<Label>("growth");
            play = root.Q<Button>("play");
            reverse = root.Q<Button>("reverse");
            play.clicked += Toggle;
            reverse.clicked += Reverse;
            root.Q<Button>("street").clicked += () => world.Inspect(GardenView.Street);
            root.Q<Button>("door").clicked += () => world.InspectHouse(false);
            root.Q<Button>("roof").clicked += () => world.InspectHouse(true);
            root.Q<Button>("yard").clicked += world.InspectYard;
            root.Q<Button>("hide").clicked += Hide;
            root.Q<Button>("landscape").clicked += () => Preview(false);
            root.Q<Button>("vertical").clicked += () => Preview(true);
            rates = Add("rates", speeds.Length, i => speeds[i]+"×",
                i => clock.SetRate(Math.Sign(clock.YearsPerSecond)*speeds[i]));
            jumps = Add("jumps", years.Length, i => years[i]+"년", i => Seek(years[i]));
            string[] names = { "온대", "건조", "고온다습" };
            climates = Add("climates", names.Length, i => names[i],
                i => world.SetClimate(ClimateModel.Preset((ClimatePreset)i)));
            root.Query<Button>().ForEach(button => button.focusable = false);
            timeline = root.Q<Slider>("timeline");
            timeline.RegisterValueChangedCallback(e => Seek(Math.Round(e.newValue)));
            fill = new VisualElement { pickingMode = PickingMode.Ignore };
            fill.AddToClassList("fill");
            timeline.Q(className: "unity-base-slider__tracker").Add(fill);
            clock.PlaybackChanged += Transport;
            Transport();
            Refresh(true);
        }

        private Button[] Add(string group, int count, Func<int,string> label, Action<int> click)
        {
            var parent = root.Q(group);
            var buttons = new Button[count];
            for (int i = 0; i < count; i++)
            {
                int index = i;
                buttons[i] = new Button(() => click(index)) { name = group+i, text = label(i) };
                parent.Add(buttons[i]);
            }
            return buttons;
        }

        private void Seek(double value) { clock.Pause(); clock.Seek(value); }
        private void Toggle()
        {
            if (clock.IsPlaying) { clock.Pause(); return; }
            if (!clock.CanPlay) clock.SetRate(-clock.YearsPerSecond);
            clock.Play();
        }
        private void Reverse() { clock.SetRate(-clock.YearsPerSecond); clock.Play(); }
        private void Hide()
        {
            hidden = !hidden;
            root.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (!hidden) Refresh(true);
        }

        private void Transport()
        {
            play.text = clock.IsPlaying ? "일시정지" : "재생";
            reverse.text = clock.YearsPerSecond < 0 ? "역방향" : "정방향";
            for (int i = 0; i < rates.Length; i++)
                rates[i].EnableInClassList("active", Math.Abs(clock.YearsPerSecond) == speeds[i]);
        }

        public void Refresh(bool force)
        {
            if (hidden || film != null || world.View == null) return;
            int now = (int)clock.Year;
            if (force || shownSeed != world.Seed)
            {
                shownSeed = world.Seed;
                seed.text = "EP.02    /    주택가     ·     SEED " + shownSeed;
                for (int i = 0; i < climates.Length; i++)
                    climates[i].EnableInClassList("active", world.Climate.Equals(ClimateModel.Preset((ClimatePreset)i)));
            }
            else if (now == shownYear) return;
            shownYear = now;
            year.text = now+"년";
            timeline.SetValueWithoutNotify(now);
            fill.style.width = Length.Percent(now*.1f);
            for (int i = 0; i < jumps.Length; i++) jumps[i].EnableInClassList("active", years[i] == now);
            var garden = world.View;
            growth.text = $"풀  {garden.Herbs:N0}     덩굴  {garden.VineSections:N0}     새 나무  {garden.Saplings}";
        }

        private void Preview(bool portrait)
        {
            if (film != null) return;
            shot = new NeighborhoodShot(world.View.Lots[3], portrait);
            origin = new Pose(eye.transform.position, eye.transform.rotation);
            savedYear = clock.Year;
            savedRate = clock.YearsPerSecond;
            savedFov = eye.fieldOfView;
            resume = clock.IsPlaying;
            elapsed = 0;
            film = new FilmEffects(world, eye, shot, true);
            clock.Pause();
            eye.fieldOfView = shot.Fov;
            root.style.display = DisplayStyle.None;
            if (portrait)
            {
                // Cover any previous backbuffer content outside the camera viewport.
                leftMatte = Matte(0, eye.rect.xMin);
                rightMatte = Matte(eye.rect.xMax, 1-eye.rect.xMax);
            }
            ShowFrame(0);
        }

        private VisualElement Matte(float x, float width)
        {
            var mask = new VisualElement { pickingMode = PickingMode.Ignore };
            mask.style.position = Position.Absolute;
            mask.style.top = mask.style.bottom = 0;
            mask.style.left = Length.Percent(100*x);
            mask.style.width = Length.Percent(100*width);
            mask.style.backgroundColor = Color.black;
            root.parent.Add(mask);
            return mask;
        }

        private void ShowFrame(int frame)
        {
            world.ApplyShot(shot, frame);
            film.Apply(new Pose(eye.transform.position, eye.transform.rotation), frame);
        }

        public void Stop()
        {
            if (film == null) return;
            leftMatte?.RemoveFromHierarchy();
            rightMatte?.RemoveFromHierarchy();
            leftMatte = rightMatte = null;
            film.Dispose();
            film = null;
            if (eye)
            {
                eye.fieldOfView = savedFov;
                eye.transform.SetPositionAndRotation(origin.position, origin.rotation);
            }
            clock.Seek(savedYear);
            clock.SetRate(savedRate);
            if (resume) clock.Play();
            root.style.display = DisplayStyle.Flex;
            Refresh(true);
        }

        public bool Tick(float delta, Keyboard keys)
        {
            if (film != null)
            {
                elapsed += delta;
                int frame = (int)(elapsed * NeighborhoodShot.Fps);
                if (frame >= shot.Frames || keys != null && keys.escapeKey.wasPressedThisFrame) Stop();
                else ShowFrame(frame);
                return true;
            }
            if (keys == null) return false;
            if (keys.hKey.wasPressedThisFrame || hidden && keys.escapeKey.wasPressedThisFrame) Hide();
            if (keys.spaceKey.wasPressedThisFrame) Toggle();
            if (keys.rKey.wasPressedThisFrame) Reverse();
            if (keys.homeKey.wasPressedThisFrame) Seek(0);
            return false;
        }

        public void Dispose()
        {
            Stop();
            clock.PlaybackChanged -= Transport;
            screen.Dispose();
        }
    }
}
