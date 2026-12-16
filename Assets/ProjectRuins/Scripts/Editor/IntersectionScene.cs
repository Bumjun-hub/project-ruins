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
            }
            EditorGUILayout.HelpBox("Enter로 Seed를 적용해. 생성된 테스트 형상은 씬을 열 때 다시 만들어져.", MessageType.Info);
        }
    }

    [CustomEditor(typeof(WorldSite))]
    public sealed class WorldSiteInspector : UnityEditor.Editor
    {
        private DecayModel preview;
        private float year = 10;

        public override void OnInspectorGUI()
        {
            Site site = ((WorldSite)target).Placement;
            EditorGUILayout.LabelField("Site ID", site.Id);
            EditorGUILayout.LabelField("Type", site.Kind.ToString());
            EditorGUILayout.LabelField("Position X / Z", $"{site.X:F3} / {site.Z:F3} m");
            EditorGUILayout.LabelField("Local footprint", $"{site.Width:F2} × {site.Depth:F2} m");
            EditorGUILayout.LabelField("Rotation Y", $"{site.Turn * 90}°");
            var material = DecayModel.PrimaryMaterial(site.Kind);
            if (material.HasValue && !string.IsNullOrEmpty(site.Id))
            {
                if (preview == null)
                {
                    var world = ((WorldSite)target).GetComponentInParent<IntersectionWorld>();
                    if (world) preview = new DecayModel(world.Seed, site.Id, material.Value);
                }
                if (preview != null)
                {
                    EditorGUILayout.Space();
                    EditorGUILayout.LabelField($"Decay v{DecayModel.Version} · {preview.Material}", EditorStyles.boldLabel);
                    year = EditorGUILayout.Slider("Preview Year", year, 0, (float)SimulationClock.MaxYear);
                    var state = preview.Evaluate(year);
                    EditorGUILayout.LabelField("Wear", state.Wear.ToString("P2"));
                    EditorGUILayout.LabelField("Corrosion", state.Corrosion.ToString("P2"));
                }
            }
            EditorGUILayout.HelpBox("자동 생성된 테스트 형상이야. 개별 수정은 재생성할 때 사라져.", MessageType.Info);
        }
    }
}
