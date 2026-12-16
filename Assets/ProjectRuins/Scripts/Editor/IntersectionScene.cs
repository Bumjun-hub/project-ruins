using System;
using System.IO;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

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
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(191, 208, 214, 255);
            var sun = new GameObject("Morning Light", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.55f;
            sun.color = new Color32(255, 235, 202, 255);
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .83f;
            sun.transform.rotation = Quaternion.Euler(38, 42, 0);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color32(167, 187, 202, 255);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogStartDistance = 28;
            RenderSettings.fogEndDistance = 100;
            RenderSettings.fogColor = camera.backgroundColor;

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
        public override void OnInspectorGUI()
        {
            Site site = ((WorldSite)target).Placement;
            EditorGUILayout.LabelField("Site ID", site.Id);
            EditorGUILayout.LabelField("Type", site.Kind.ToString());
            EditorGUILayout.LabelField("Position X / Z", $"{site.X:F3} / {site.Z:F3} m");
            EditorGUILayout.LabelField("Local footprint", $"{site.Width:F2} × {site.Depth:F2} m");
            EditorGUILayout.LabelField("Rotation Y", $"{site.Turn * 90}°");
            EditorGUILayout.HelpBox("자동 생성된 테스트 형상이야. 개별 수정은 재생성할 때 사라져.", MessageType.Info);
        }
    }
}
