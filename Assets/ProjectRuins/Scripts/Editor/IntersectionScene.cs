using System.IO;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectRuins.Editor
{
    public static class IntersectionScene
    {
        public const string ScenePath = AssetCatalog.Root + "/Scenes/LastIntersection.unity";

        [MenuItem("Tools/Project Ruins/Open or Create Last Intersection")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            var template = AssetDatabase.LoadAssetAtPath<Material>(AssetCatalog.Root + "/Materials/Lab Stone.mat");
            if (!template) throw new FileNotFoundException("Missing Lab Stone material.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("The Last Intersection").AddComponent<IntersectionWorld>();
            world.Initialize(template, IntersectionPlan.DefaultSeed);

            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(-4, 10, -29);
            camera.transform.LookAt(new Vector3(1, 3.9f, 0));
            camera.fieldOfView = 57;
            camera.farClipPlane = 150;
            var sun = new GameObject("Morning Light", typeof(Light)).GetComponent<Light>();
            IntersectionLighting.Apply(world, camera, sun);

            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
            Selection.activeGameObject = world.gameObject;
            Debug.Log("[Ruins] Saved " + ScenePath);
        }
    }

    [CustomEditor(typeof(IntersectionWorld))]
    public sealed class IntersectionInspector : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() =>
            Application.isPlaying && ((IntersectionWorld)target).Clock.IsPlaying;

        internal static void Timeline(IntersectionWorld world, StructurePlan plan = null)
        {
            var clock = world.Clock;
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Time  /  EP.01", EditorStyles.boldLabel);
            EditorGUI.BeginChangeCheck();
            float year = EditorGUILayout.Slider("World Year", (float)clock.Year, 0, (float)SimulationClock.MaxYear);
            if (EditorGUI.EndChangeCheck()) Seek(year);
            using (new EditorGUILayout.HorizontalScope())
            {
                if (GUILayout.Button("0")) Seek(0);
                if (GUILayout.Button("1")) Seek(1);
                if (GUILayout.Button("10")) Seek(10);
                if (GUILayout.Button("25")) Seek(25);
                if (GUILayout.Button("50")) Seek(50);
                if (GUILayout.Button("100")) Seek(100);
                if (GUILayout.Button("1000")) Seek(1000);
            }
            if (plan != null)
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("Glass")) Seek(plan.GlassYear);
                    if (GUILayout.Button("Facade")) Seek(plan.FacadeYear);
                    if (GUILayout.Button("Collapse")) Seek(plan.CollapseYear);
                    if (GUILayout.Button("Ruins")) Seek(plan.RuinYear);
                }
            }
            if (Application.IsPlaying(world.gameObject))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("◀ 25 yr/s")) Play(-25);
                    if (GUILayout.Button("Pause")) clock.Pause();
                    if (GUILayout.Button("25 yr/s ▶")) Play(25);
                }
            }

            void Seek(double value)
            {
                clock.Pause();
                clock.Seek(value);
                EditorApplication.QueuePlayerLoopUpdate();
                SceneView.RepaintAll();
            }

            void Play(double rate)
            {
                clock.SetRate(rate);
                clock.Play();
            }
        }

        public override void OnInspectorGUI()
        {
            var world = (IntersectionWorld)target;
            EditorGUILayout.LabelField("EP.01   /   The Last Intersection", EditorStyles.boldLabel);
            EditorGUILayout.LabelField($"88 × 88 m    ·    Layout v{IntersectionPlan.Version}");
            serializedObject.Update();
            var material = serializedObject.FindProperty("prototype");
            if (!material.objectReferenceValue)
            {
                EditorGUILayout.HelpBox("Lab Stone 기준 재질을 연결해 줘.", MessageType.Error);
                EditorGUILayout.PropertyField(material);
                if (serializedObject.ApplyModifiedProperties() && material.objectReferenceValue && world.isActiveAndEnabled)
                    world.Generate(world.Seed);
                return;
            }
            using (new EditorGUI.DisabledScope(!world.isActiveAndEnabled))
            {
                int next = EditorGUILayout.DelayedIntField("World Seed", world.Seed);
                if (GUILayout.Button("Next Seed")) next = unchecked(world.Seed + 1);
                if (GUILayout.Button("Reset to " + IntersectionPlan.DefaultSeed)) next = IntersectionPlan.DefaultSeed;
                if (next != world.Seed)
                {
                    Undo.RecordObject(world, "Change intersection seed");
                    world.Generate(next);
                    EditorUtility.SetDirty(world);
                }
                if (GUILayout.Button("Regenerate")) world.Generate(world.Seed);
                Timeline(world);
                EditorGUILayout.Space();
                EditorGUILayout.LabelField("World Climate", EditorStyles.boldLabel);
                var climate = world.Climate;
                using (new EditorGUILayout.HorizontalScope())
                {
                    Preset("온대", ClimatePreset.Temperate);
                    Preset("건조", ClimatePreset.Arid);
                    Preset("고온다습", ClimatePreset.Tropical);
                }
                using (new EditorGUILayout.HorizontalScope())
                {
                    Preset("한랭", ClimatePreset.Cold);
                    Preset("강풍 해안", ClimatePreset.StormCoast);
                }
                double heat = Channel("Heat", climate.Heat);
                double humidity = Channel("Humidity", climate.Humidity);
                double rain = Channel("Rain", climate.Rain);
                double wind = Channel("Wind", climate.Wind);
                var nextClimate = GUILayout.Button("Reset Climate") ? DecayEnvironment.Baseline :
                    new DecayEnvironment(heat, humidity, rain, wind);
                if (!world.Climate.Equals(nextClimate))
                {
                    world.SetClimate(nextClimate);
                    EditorApplication.QueuePlayerLoopUpdate();
                    SceneView.RepaintAll();
                }

                void Preset(string label, ClimatePreset preset)
                {
                    var value = ClimateModel.Preset(preset);
                    if (GUILayout.Toggle(climate.Equals(value), label, "Button")) climate = value;
                }

                double Channel(string label, double value)
                {
                    EditorGUI.BeginChangeCheck();
                    float input = EditorGUILayout.Slider(label, (float)value, 0, 1);
                    return EditorGUI.EndChangeCheck() ? input : value;
                }

                EditorGUILayout.LabelField("Wear / Rust",
                    $"{ClimateModel.WearRate(nextClimate):F2}× / {ClimateModel.RustRate(nextClimate):F2}×");
                EditorGUILayout.LabelField("Glass / Collapse",
                    $"{ClimateModel.GlassRate(nextClimate):F2}× / {ClimateModel.StructureRate(nextClimate):F2}×");
                EditorGUILayout.LabelField("Weed clumps", world.WeedCount.ToString());
                EditorGUILayout.LabelField("Vine sections", world.VineSections.ToString());
                EditorGUILayout.LabelField("New trees", world.SaplingCount.ToString());
                EditorGUILayout.HelpBox("0년부터 같은 기후였다고 보고 재질·식생·건물을 다시 계산해. 기후는 씬에 저장되지 않아.", MessageType.Info);
            }
            EditorGUILayout.HelpBox("Enter로 Seed를 적용해. 거리 시설물과 테스트 형상은 씬을 열 때 다시 만들어져.", MessageType.Info);
        }
    }

    [CustomEditor(typeof(WorldSite))]
    public sealed class WorldSiteInspector : UnityEditor.Editor
    {
        private IntersectionWorld world;

        private void OnEnable() => world = ((WorldSite)target).GetComponentInParent<IntersectionWorld>();

        public override bool RequiresConstantRepaint() =>
            Application.isPlaying && world && world.Clock.IsPlaying;

        public override void OnInspectorGUI()
        {
            Site site = ((WorldSite)target).Placement;
            EditorGUILayout.LabelField("Site ID", site.Id);
            EditorGUILayout.LabelField("Type", site.Kind.ToString());
            EditorGUILayout.LabelField("Position X / Z", $"{site.X:F3} / {site.Z:F3} m");
            EditorGUILayout.LabelField("Local footprint", $"{site.Width:F2} × {site.Depth:F2} m");
            EditorGUILayout.LabelField("Rotation Y", $"{site.Turn * 90}°");
            var material = DecayModel.PrimaryMaterial(site.Kind);
            if (material.HasValue && world && !string.IsNullOrEmpty(site.Id))
            {
                var view = (WorldSite)target;
                var plan = view.Structure;
                IntersectionInspector.Timeline(world, plan);
                if (plan != null)
                {
                    EditorGUILayout.LabelField("Structure", view.Stage.ToString());
                    EditorGUILayout.LabelField("Glass / Facade", $"{plan.GlassYear} / {plan.FacadeYear} yr");
                    EditorGUILayout.LabelField("Collapse / Ruins", $"{plan.CollapseYear} / {plan.RuinYear} yr");
                }
                var state = view.State;
                EditorGUILayout.LabelField($"Decay v{DecayModel.Version} · {material.Value}", EditorStyles.boldLabel);
                EditorGUILayout.LabelField("Wear", state.Wear.ToString("P2"));
                EditorGUILayout.LabelField("Corrosion", state.Corrosion.ToString("P2"));
            }
            bool production = ((WorldSite)target).Production;
            EditorGUILayout.HelpBox(production && (site.Floors > 0 || site.Kind == SiteKind.Tree)
                ? "Seed로 제작한 모델이야. 가까이와 멀리서 보이는 메시가 자동으로 전환돼."
                : production
                ? "제작용 프리팹이야. 원본은 Prefabs/Production에서 확인해."
                : "자동 생성된 테스트 형상이야. 개별 수정은 재생성할 때 사라져.", MessageType.Info);
        }
    }
}
