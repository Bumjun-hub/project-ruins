using System;
using ProjectRuins.Simulation;
using ProjectRuins.Cinematics;
using ProjectRuins.WorldGeneration;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.TextCore.Text;
using UnityEngine.TextCore.LowLevel;
using UnityEngine.UIElements;

namespace ProjectRuins.UI
{
    [DisallowMultipleComponent, RequireComponent(typeof(IntersectionWorld))]
    public sealed class IntersectionHud : MonoBehaviour
    {
        private static readonly int[] Rates = { 1, 5, 10, 25, 100 };
        private static readonly int[] Years = { 0, 1, 10, 25, 50, 100, 250, 500, 1000 };
        private static readonly string[] Climates = { "온대", "건조", "고온다습", "한랭", "강풍 해안" };
        private static readonly string[] Views = { "교차로", "가로수", "모퉁이 상가", "횡단보도", "자유 이동", "드론", "북쪽 주택가" };
        private static readonly string[] Percent = MakePercent();
        private static string[] MakePercent()
        {
            var labels = new string[101];
            for (int i = 0; i <= 100; i++) labels[i] = i + "%";
            return labels;
        }

        private IntersectionWorld world;
        private SimulationClock clock;
        private InputAction toggleUi, cancel;
        private Camera sceneCamera;
        private Pose original;
        private CinematicCamera director;
        private VisualElement film;
        private Button cinema;
        private Label filmStatus;
        private int directionIndex, typeIndex;
        private int pathIndex, rangeIndex, seconds = 10;
        private bool exporting;
        private FilmOptions filmOptions = FilmOptions.Standard;
        private UIDocument document;
        private PanelSettings panel;
        private FontAsset font;
        private VisualElement hud, options, views, legend, progress, rates, jumps, presets;
        private Label year, seed, preview, definitions;
        private readonly Label[] numbers = new Label[4];
        private readonly Slider[] channels = new Slider[4];
        private readonly Label[] amounts = new Label[4];
        private Slider timeline;
        private Button play, reverse, compare, climate, cameraMenu;
        private bool resume, comparing, hidden;
        private double savedYear;
        private int lastYear, lastSeed, lastCollapsed;
        private DecayEnvironment lastClimate;
        private bool first;

        private void OnEnable()
        {
            world = GetComponent<IntersectionWorld>();
            clock = world.Clock;
            sceneCamera = Camera.main;
            if (sceneCamera)
            {
                original = new Pose(sceneCamera.transform.position, sceneCamera.transform.rotation);
                director = new CinematicCamera(world, sceneCamera);
            }
            first = true;
            hidden = comparing = false;
            panel = ScriptableObject.CreateInstance<PanelSettings>();
            panel.themeStyleSheet = Resources.Load<ThemeStyleSheet>("IntersectionTheme");
            panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            panel.referenceResolution = new Vector2Int(1600, 900);
            panel.screenMatchMode = PanelScreenMatchMode.Expand;
            var host = new GameObject("EP.01 HUD");
            host.SetActive(false);
            host.transform.SetParent(transform, false);
            document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = Resources.Load<VisualTreeAsset>("IntersectionHud");
            host.SetActive(true);
            hud = document.rootVisualElement.Q("hud");
            // Read the Windows system face at runtime. No font binary is shipped with the project.
            string folder = System.Environment.GetFolderPath(System.Environment.SpecialFolder.Fonts);
            string path = System.IO.Path.Combine(folder, "malgun.ttf");
            if (System.IO.File.Exists(path))
                font = FontAsset.CreateFontAsset(path, 0, 64, 7, GlyphRenderMode.SDFAA, 1024, 1024);
            hud.style.unityTextGenerator = TextGeneratorType.Standard;
            if (font) hud.style.unityFontDefinition = FontDefinition.FromSDFFont(font);
            Bind();
            toggleUi = new InputAction("Toggle HUD", InputActionType.Button, "<Keyboard>/h");
            cancel = new InputAction("Cancel", InputActionType.Button, "<Keyboard>/escape");
            toggleUi.performed += _ => ToggleHidden();
            cancel.performed += _ => Cancel();
            toggleUi.Enable();
            cancel.Enable();
            world.StateChanged += Refresh;
            clock.PlaybackChanged += Transport;
            Refresh();
            Transport();
        }

        private void OnDisable()
        {
            if (clock == null) return;
            director?.Stop();
            if (world) world.CloseNorth();
            toggleUi?.Dispose();
            cancel?.Dispose();
            world.StateChanged -= Refresh;
            clock.PlaybackChanged -= Transport;
            if (comparing && world && world.isActiveAndEnabled) Restore();
            if (sceneCamera) sceneCamera.transform.SetPositionAndRotation(original.position, original.rotation);
            if (document)
            {
                document.gameObject.SetActive(false);
                Destroy(document.gameObject);
            }
            Destroy(panel);
            if (font) Destroy(font);
            clock = null;
        }

        private void Bind()
        {
            year = hud.Q<Label>("year");
            seed = hud.Q<Label>("seed");
            definitions = hud.Q<Label>("definitions");
            preview = hud.Q<Label>("preview");
            options = hud.Q("options");
            views = hud.Q("views");
            legend = hud.Q("legend");
            rates = hud.Q("rates");
            jumps = hud.Q("jumps");
            presets = hud.Q("presets");
            timeline = hud.Q<Slider>("timeline");
            timeline.highValue = (float)SimulationClock.MaxYear;
            timeline.RegisterValueChangedCallback(e => Seek(Math.Round(e.newValue)));
            progress = new VisualElement { pickingMode = PickingMode.Ignore };
            progress.AddToClassList("fill");
            timeline.Q(className: "unity-base-slider__tracker").Add(progress);
            foreach (int y in Years)
                jumps.Add(new Button(() => Seek(y)) { name = "jump" + y, text = y + "년" });
            foreach (int r in Rates)
                rates.Add(new Button(() => clock.SetRate(Math.Sign(clock.YearsPerSecond) * r))
                    { name = "rate" + r, text = r + "×" });

            play = hud.Q<Button>("play");
            reverse = hud.Q<Button>("reverse");
            compare = hud.Q<Button>("compare");
            climate = hud.Q<Button>("climate");
            cameraMenu = hud.Q<Button>("camera");
            play.clicked += TogglePlay;
            reverse.clicked += () => clock.SetRate(-clock.YearsPerSecond);
            compare.clicked += Compare;
            climate.clicked += () => ToggleMenu(options);
            cameraMenu.clicked += () => ToggleMenu(views);
            cameraMenu.text = "시점  ·  " + Views[0];
            cameraMenu.SetEnabled(sceneCamera != null);
            hud.Q<Button>("hide").clicked += ToggleHidden;
            hud.Q<Button>("details").clicked += () => ToggleMenu(legend);
            for (int i = 0; i < Views.Length; i++)
            {
                int index = i;
                views.Insert(i, new Button(() => SelectView(index)) { name = "view" + i, text = Views[i] });
            }
            views[0].AddToClassList("active");
            BindCinema();
            for (int i = 0; i < Climates.Length; i++)
            {
                var preset = (ClimatePreset)i;
                presets.Add(new Button(() => world.SetClimate(ClimateModel.Preset(preset)))
                    { name = preset.ToString(), text = Climates[i] });
            }

            string[] labels = { "기온", "습도", "강수", "바람" };
            string[] metrics = { "식생", "노후화", "부식", "붕괴" };
            for (int i = 0; i < 4; i++)
            {
                int index = i;
                var row = new VisualElement();
                row.AddToClassList("row");
                row.AddToClassList("channel");
                row.Add(new Label(labels[i]));
                channels[i] = new Slider(0, 1) { name = "channel" + i };
                channels[i].RegisterValueChangedCallback(e => SetChannel(index, e.newValue));
                row.Add(channels[i]);
                amounts[i] = new Label();
                amounts[i].AddToClassList("value");
                row.Add(amounts[i]);
                hud.Q("channels").Add(row);

                var metric = new VisualElement();
                metric.AddToClassList("row");
                metric.AddToClassList("metric");
                metric.Add(new Label(metrics[i]));
                numbers[i] = new Label { name = "metric" + i };
                numbers[i].AddToClassList("number");
                metric.Add(numbers[i]);
                hud.Q("stats").Add(metric);
            }
            CloseMenus();
            preview.style.display = DisplayStyle.None;
        }

        private void SetChannel(int index, float value)
        {
            var c = world.Climate;
            world.SetClimate(new DecayEnvironment(index == 0 ? value : c.Heat, index == 1 ? value : c.Humidity,
                index == 2 ? value : c.Rain, index == 3 ? value : c.Wind));
        }

        private void ToggleMenu(VisualElement menu)
        {
            bool open = menu.style.display.value == DisplayStyle.None;
            CloseMenus();
            if (open) menu.style.display = DisplayStyle.Flex;
        }

        private void CloseMenus() => film.style.display = options.style.display = views.style.display = legend.style.display = DisplayStyle.None;

        private void SelectView(int index)
        {
            if (!sceneCamera) return;
            if (index == 6) director.SelectNorth();
            else director.Select(index == 4 ? NavigationMode.Free : index == 5 ? NavigationMode.Drone : NavigationMode.Fixed);
            var t = sceneCamera.transform;
            void Aim(Vector3 eye, Vector3 target)
            {
                t.position = world.transform.TransformPoint(eye);
                t.LookAt(world.transform.TransformPoint(target));
            }
            switch (index)
            {
                case 0: t.SetPositionAndRotation(original.position, original.rotation); break;
                case 1: Aim(new Vector3(10, 2.1f, 6.4f), new Vector3(19, 4, 12.7f)); break;
                case 2: Aim(new Vector3(13, 14, 1), new Vector3(23, 6, 22)); break;
                case 3: Aim(new Vector3(13.9f, 1.62f, 6.37f), new Vector3(6, 1.1f, 7.05f)); break;
            }
            for (int i = 0; i < Views.Length; i++) views[i].EnableInClassList("active", i == index);
            cameraMenu.text = "시점  ·  " + Views[index];
            CloseMenus();
        }

        private void BindCinema()
        {
            film = hud.Q("film");
            filmStatus = hud.Q<Label>("filmStatus");
            cinema = hud.Q<Button>("cinema");
            cinema.SetEnabled(sceneCamera != null);
            cinema.clicked += () => ToggleMenu(film);
            var normal = new[] { "0 → 1000년", "0 → 100년", "1000 → 0년" };
            var collapse = new[] { "붕괴", "붕괴 후 복원", "역재생" };
            void Effect(string id, FilmOptions option)
            {
                var button = film.Q<Button>(id);
                button.clicked += () =>
                {
                    filmOptions ^= option;
                    UpdateEffects();
                };
            }
            void UpdateEffects()
            {
                bool hold = pathIndex == (int)ShotPath.Hold;
                var shake = film.Q<Button>("shake");
                shake.SetEnabled(!hold);
                Set(shake, "진동", !hold && (filmOptions & FilmOptions.Shake) != 0);
                Set(film.Q<Button>("sound"), "소리", (filmOptions & FilmOptions.Sound) != 0);
                Set(film.Q<Button>("grade"), "색 보정", (filmOptions & FilmOptions.Grade) != 0);
                bool vertical = (filmOptions & FilmOptions.Portrait) != 0;
                var format = film.Q<Button>("portrait");
                format.text = vertical ? "세로 9:16" : "가로 16:9";
                if (CinematicCamera.OpenWriter != null)
                    filmStatus.text = (vertical ? "1080 × 1920" : "1920 × 1080") + "   /   30 fps   /   Recordings";
                void Set(Button b, string title, bool enabled)
                {
                    b.text = title + (enabled ? " 켬" : " 끔");
                    b.EnableInClassList("active", enabled);
                }
            }
            Effect("shake", FilmOptions.Shake);
            Effect("sound", FilmOptions.Sound);
            Effect("grade", FilmOptions.Grade);
            Effect("portrait", FilmOptions.Portrait);
            UpdateEffects();
            void UpdateRangeTitle()
            {
                bool falling = pathIndex == (int)ShotPath.Collapse;
                film.Q("collapseTarget").style.display = falling ? DisplayStyle.Flex : DisplayStyle.None;
                film.Q<Label>("rangeTitle").text = falling ? "붕괴 시작부터 8년간" : "경과 연도";
            }
            Choices("directions", new[] { "동", "남", "서", "북" }, directionIndex, i => directionIndex = i);
            Choices("types", new[] { "상가", "아파트" }, typeIndex, i => typeIndex = i);
            UpdateRangeTitle();
            Choices("paths", new[] { "거리 진입", "공중 선회", "구도 고정", "건물 붕괴" }, pathIndex, i =>
            {
                bool wasCollapse = pathIndex == (int)ShotPath.Collapse;
                pathIndex = i;
                UpdateEffects();
                bool isCollapse = i == (int)ShotPath.Collapse;
                if (isCollapse == wasCollapse) return;
                UpdateRangeTitle();
                rangeIndex = 0;
                for (int j = 0; j < 3; j++)
                {
                    var button = film.Q<Button>("ranges" + j);
                    button.text = (isCollapse ? collapse : normal)[j];
                    button.EnableInClassList("active", j == 0);
                }
            });
            Choices("ranges", pathIndex == (int)ShotPath.Collapse ? collapse : normal, rangeIndex, i => rangeIndex = i);
            Choices("duration", new[] { "10초", "20초", "30초" }, seconds / 10 - 1, i => seconds = (i + 1) * 10);
            hud.Q<Button>("watch").clicked += () => StartTake(false);
            var record = hud.Q<Button>("record");
            if (CinematicCamera.OpenWriter != null)
            {
                record.clicked += () => StartTake(true);
            }
            else record.style.display = DisplayStyle.None;

            void Choices(string id, string[] titles, int selected, Action<int> select)
            {
                var row = film.Q(id);
                for (int i = 0; i < titles.Length; i++)
                {
                    int index = i;
                    var button = new Button(() =>
                    {
                        select(index);
                        for (int j = 0; j < row.childCount; j++)
                            row[j].EnableInClassList("active", index == j);
                    }) { name = id + i, text = titles[i] };
                    button.EnableInClassList("active", selected == i);
                    row.Add(button);
                }
            }
        }

        private void StartTake(bool export)
        {
            if (director == null || director.Running || comparing) return;
            try
            {
                TimelapseShot shot;
                if (pathIndex == (int)ShotPath.Collapse)
                {
                    string id = "ESWN"[directionIndex] + (typeIndex == 0 ? "-corner" : "-residence");
                    var target = world.Building(id);
                    shot = new TimelapseShot(target.Placement, target.Structure, ShotYears.Fall + rangeIndex, seconds);
                }
                else shot = new TimelapseShot((ShotPath)pathIndex, (ShotYears)rangeIndex, seconds);
                director.Begin(shot, export, filmOptions);
                exporting = export;
                CloseMenus();
                hidden = true;
                hud.style.display = DisplayStyle.None;
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                filmStatus.text = "촬영 시작 실패 · Console을 확인해 줘.";
            }
        }

        private void LateUpdate()
        {
            if (director == null) return;
            if (!director.Running)
            {
                director.Navigate(Time.unscaledDeltaTime);
                if (director.NorthRoute && sceneCamera)
                {
                    var p = world.transform.InverseTransformPoint(sceneCamera.transform.position);
                    string status = world.NorthRoad != null && CityPlan.InsideNeighborhood(p.x, p.z) ? "EP.02  ·  주택가" :
                        world.NorthRoad != null ? "EP.01  ·  북쪽 연결" : "EP.01  ·  연결 해제";
                    if (cameraMenu.text != status) cameraMenu.text = status;
                }
                return;
            }
            try
            {
                director.Tick(Time.unscaledDeltaTime);
                if (!director.Running)
                    EndTake(!exporting ? null : director.Result == null ?
                        "촬영이 중단됐어." : "저장 완료 · Recordings 폴더에서 확인해 줘.");
            }
            catch (Exception ex)
            {
                Debug.LogException(ex);
                EndTake("촬영 실패 · Console을 확인해 줘.");
            }
        }

        private void EndTake(string message)
        {
            if (hidden) ToggleHidden();
            if (message == null) return;
            filmStatus.text = message;
            film.style.display = DisplayStyle.Flex;
        }

        private void Seek(double value)
        {
            clock.Pause();
            clock.Seek(value);
            timeline.SetValueWithoutNotify((float)clock.Year);
        }

        private void TogglePlay()
        {
            if (clock.IsPlaying) clock.Pause();
            else clock.Play();
        }

        private void Compare()
        {
            if (comparing) { Restore(); return; }
            if (clock.Year == 0) return;
            CloseMenus();
            resume = clock.IsPlaying;
            savedYear = clock.Year;
            comparing = true;
            preview.text = $"초기 모습   /   {savedYear:0.##}년으로 돌아가려면 비교 종료";
            Seek(0);
            ComparisonState();
        }

        private void Restore()
        {
            comparing = false;
            clock.Seek(savedYear);
            if (resume) clock.Play();
            ComparisonState();
        }

        private void ComparisonState()
        {
            preview.style.display = comparing ? DisplayStyle.Flex : DisplayStyle.None;
            compare.text = comparing ? "비교 종료" : "0년 비교";
            compare.EnableInClassList("active", comparing);
            hud.Q("transport").SetEnabled(!comparing);
            timeline.SetEnabled(!comparing);
            jumps.SetEnabled(!comparing);
            climate.SetEnabled(!comparing);
            cinema.SetEnabled(!comparing && sceneCamera);
        }

        public void ToggleHidden()
        {
            if (director != null && director.Running) return;
            CloseMenus();
            hidden = !hidden;
            hud.style.display = hidden ? DisplayStyle.None : DisplayStyle.Flex;
            if (!hidden) { first = true; Refresh(); Transport(); }
        }

        private void Cancel()
        {
            if (director != null && director.Running)
            {
                try { director.Stop(); }
                finally { EndTake("중단했어. 이전 시점으로 돌아왔어."); }
            }
            else if (hidden) ToggleHidden();
            else if (comparing) Restore();
            else CloseMenus();
        }

        private void Transport()
        {
            bool backwards = clock.YearsPerSecond < 0;
            play.text = clock.IsPlaying ? "일시정지" : "재생";
            play.SetEnabled(clock.CanPlay);
            reverse.text = backwards ? "역방향" : "정방향";
            reverse.EnableInClassList("active", backwards);
            for (int i = 0; i < Rates.Length; i++)
                rates[i].EnableInClassList("active", Rates[i] == Math.Abs(clock.YearsPerSecond));
        }

        private void Refresh()
        {
            // Direct Inspector seeks also end the temporary comparison.
            if (comparing && clock.Year > 0)
            {
                comparing = false;
                ComparisonState();
            }
            if (hidden) return;
            if (first || world.Seed != lastSeed)
            {
                lastSeed = world.Seed;
                seed.text = $"EP.01    /    SEED {lastSeed}";
                definitions.text = $"식생    잡초·덩굴 구간·새 나무 후보 {world.PlantCandidates:N0}개 중 성장 비율\n" +
                    $"노후화    대표 재질 {world.SurfaceCount}개의 평균 노후도\n" +
                    $"부식    금속 대표 재질 {world.MetalCount}개의 평균 부식도\n" +
                    $"붕괴    건물 {world.BuildingCount}동 중 부분 붕괴 또는 폐허인 동수\n\n" +
                    "배속 단위는 초당 경과 연수입니다.  H 키로 UI를 복원합니다.";
            }
            if (first || !lastClimate.Equals(world.Climate)) RefreshClimate();
            int elapsed = (int)clock.Year;
            if (first || elapsed != lastYear)
            {
                lastYear = elapsed;
                year.text = elapsed.ToString("D3");
                for (int i = 0; i < Years.Length; i++)
                    jumps[i].EnableInClassList("active", elapsed == Years[i]);
            }
            compare.SetEnabled(comparing || clock.Year > 0);
            timeline.SetValueWithoutNotify((float)clock.Year);
            progress.style.width = Length.Percent((float)(clock.Year * 100 / SimulationClock.MaxYear));
            numbers[0].text = Fraction(world.ActivePlants / (double)world.PlantCandidates);
            numbers[1].text = Fraction(world.AverageWear);
            numbers[2].text = Fraction(world.AverageCorrosion);
            if (first || lastCollapsed != world.CollapsedCount)
            {
                lastCollapsed = world.CollapsedCount;
                numbers[3].text = $"{lastCollapsed}/{world.BuildingCount}";
            }
            first = false;
        }

        private static string Fraction(double value) => Percent[(int)Math.Round(value * 100)];

        private void RefreshClimate()
        {
            lastClimate = world.Climate;
            string name = "직접 설정";
            for (int i = 0; i < Climates.Length; i++)
            {
                bool match = ClimateModel.Preset((ClimatePreset)i).Equals(lastClimate);
                presets[i].EnableInClassList("active", match);
                if (match) name = Climates[i];
            }
            climate.text = "기후  ·  " + name;
            Display(0, lastClimate.Heat);
            Display(1, lastClimate.Humidity);
            Display(2, lastClimate.Rain);
            Display(3, lastClimate.Wind);

            void Display(int i, double value)
            {
                channels[i].SetValueWithoutNotify((float)value);
                amounts[i].text = value.ToString("F2");
            }
        }
    }
}
