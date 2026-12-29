using System.IO;
using ProjectRuins.WorldGeneration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace ProjectRuins.Editor
{
    public static class NeighborhoodScene
    {
        public const string ScenePath = AssetCatalog.Root + "/Scenes/SilentNeighborhood.unity";

        [MenuItem("Tools/Project Ruins/Open or Create Silent Neighborhood")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }
            var material = AssetDatabase.LoadAssetAtPath<Material>(AssetCatalog.Root + "/Materials/Lab Stone.mat");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetCatalog.Root + "/Shaders/StreetSurface.shader");
            if (!material || !shader) throw new FileNotFoundException("Missing neighbourhood materials.");
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var world = new GameObject("Silent Neighborhood").AddComponent<NeighborhoodWorld>();
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.transform.position = new Vector3(-5, 7, -27);
            camera.transform.LookAt(new Vector3(13, 2.5f, -4));
            camera.fieldOfView = 54;
            camera.farClipPlane = 150;
            var sun = new GameObject("Morning Light", typeof(Light)).GetComponent<Light>();
            IntersectionLighting.Morning(camera, sun);
            world.Initialize(material, shader, camera);
            if (!EditorSceneManager.SaveScene(scene, ScenePath)) throw new IOException(ScenePath);
            Selection.activeGameObject = world.gameObject;
        }
    }

    [CustomEditor(typeof(NeighborhoodWorld))]
    public sealed class NeighborhoodInspector : UnityEditor.Editor
    {
        public override bool RequiresConstantRepaint() => Application.isPlaying && ((NeighborhoodWorld)target).Clock.IsPlaying;

        public override void OnInspectorGUI()
        {
            var world = (NeighborhoodWorld)target;
            serializedObject.Update();
            EditorGUILayout.LabelField("EP.02   /   Silent Neighborhood", EditorStyles.boldLabel);
            EditorGUILayout.PropertyField(serializedObject.FindProperty("citySeed"));
            if (serializedObject.ApplyModifiedProperties()) world.Generate(serializedObject.FindProperty("citySeed").intValue);
            EditorGUI.BeginChangeCheck();
            float year = EditorGUILayout.Slider("World Year", (float)world.Clock.Year, 0, 1000);
            if (EditorGUI.EndChangeCheck()) { world.Clock.Pause(); world.Clock.Seek(year); SceneView.RepaintAll(); }
            if (world.View is { } area)
                EditorGUILayout.LabelField("정원 확산", $"풀 {area.Herbs}  ·  덩굴 구간 {area.VineSections}  ·  새 나무 {area.Saplings}");
            EditorGUILayout.HelpBox("Play  ·  WASD 이동 / 우클릭 회전 / Q·E 높이\nSpace 재생·정지 / R 역방향 / Home 0년\n1 온대 / 2 건조 / 3 고온다습\n4 현관 / 5 지붕 / 6 마당 (동쪽 두 번째 집)", MessageType.Info);
        }
    }
}
