using System;
using System.IO;
using ProjectRuins.Core;
using ProjectRuins.Environment;
using ProjectRuins.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UIElements;
using Object = UnityEngine.Object;

namespace ProjectRuins.Editor
{
    public static class TimeLabScene
    {
        private const string Root = "Assets/ProjectRuins";
        public const string ScenePath = Root + "/Scenes/TimeLab.unity";

        [MenuItem("Tools/Project Ruins/Open or Create Time Lab")]
        public static void OpenOrCreate()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
                throw new InvalidOperationException("Stop Play Mode before opening Time Lab.");

            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                return;

            if (Application.isBatchMode)
            {
                bool windows = BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone,
                    BuildTarget.StandaloneWindows64);
                Debug.Log($"[Ruins] Unity {Application.unityVersion}, target {EditorUserBuildSettings.activeBuildTarget}, " +
                          $"Windows x64 supported: {windows}, pipeline: {GraphicsSettings.currentRenderPipeline?.name}");
            }

            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                Debug.Log("[Ruins] Opened existing Time Lab.");
                return;
            }

            Create();
        }

        private static void Create()
        {
            foreach (string folder in new[] { "Scenes", "Materials", "Settings" })
            {
                if (!AssetDatabase.IsValidFolder(Root + "/" + folder))
                    AssetDatabase.CreateFolder(Root, folder);
            }

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var driver = new GameObject("Time Engine", typeof(SimulationDriver)).GetComponent<SimulationDriver>();
            CreateStage(driver);
            CreateControls(driver.gameObject);
            AssetDatabase.SaveAssets();
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Cannot save " + ScenePath);
            Debug.Log("[Ruins] Saved " + ScenePath);
        }

        private static void CreateStage(SimulationDriver driver)
        {
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 4.75f;
            camera.farClipPlane = 90f;
            camera.clearFlags = CameraClearFlags.SolidColor;
            camera.backgroundColor = new Color32(208, 203, 191, 255);
            camera.transform.position = new Vector3(7, 11, -20);
            camera.transform.LookAt(Vector3.zero);

            var sun = new GameObject("Key Light", typeof(Light)).GetComponent<Light>();
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(45, 59, 0);
            sun.color = new Color32(255, 239, 215, 255);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color32(162, 174, 189, 255);

            Material ground = Surface("Lab Stone", new Color32(213, 208, 195, 255));
            Material slab = Surface("Lab Porcelain", new Color32(239, 235, 221, 255));
            Material dark = Surface("Lab Graphite", new Color32(64, 76, 79, 255));
            Material accent = Surface("Lab Copper", new Color32(255, 100, 28, 255));

            var stage = new GameObject("Time Scale [TEST]").transform;
            Block(stage, "Ground", ground, new Vector3(0, -0.35f, 0), new Vector3(80, 0.1f, 80));
            Block(stage, "Plinth", slab, new Vector3(0, -0.15f, 0), new Vector3(11.4f, 0.3f, 3.2f));
            Block(stage, "Track", dark, new Vector3(0, 0.005f, -0.75f), new Vector3(10.4f, 0.01f, 0.18f));

            var ticks = new GameObject("Scale").transform;
            ticks.SetParent(stage, false);
            for (int i = 0; i <= 20; i++)
            {
                float x = Mathf.Lerp(TimelineProbe.StartX, TimelineProbe.EndX, i / 20f);
                float length = i % 2 == 0 ? 0.36f : 0.15f;
                Block(ticks, "Tick " + i, dark, new Vector3(x, 0.005f, -1 - length / 2),
                    new Vector3(0.026f, 0.01f, length));
            }

            var columns = new Transform[10];
            for (int i = 0; i < columns.Length; i++)
            {
                float x = Mathf.Lerp(TimelineProbe.StartX, TimelineProbe.EndX, (i + 0.5f) / columns.Length);
                columns[i] = Block(stage, "Column " + (i + 1), dark,
                    new Vector3(x, TimelineProbe.BaseHeight / 2, 0.35f), new Vector3(0.88f, TimelineProbe.BaseHeight, 1.42f));
            }

            var cursor = Block(stage, "Cursor", accent,
                new Vector3(TimelineProbe.StartX, 1.45f, -0.75f), new Vector3(0.17f, 2.9f, 0.28f));
            Block(cursor, "Foot", accent, new Vector3(0, -0.48f, -0.97f), new Vector3(1.9f, 0.04f, 3));
            var probe = new SerializedObject(stage.gameObject.AddComponent<TimelineProbe>());
            probe.FindProperty("driver").objectReferenceValue = driver;
            probe.FindProperty("cursor").objectReferenceValue = cursor;
            SerializedProperty array = probe.FindProperty("columns");
            array.arraySize = columns.Length;
            for (int i = 0; i < columns.Length; i++)
                array.GetArrayElementAtIndex(i).objectReferenceValue = columns[i];
            probe.ApplyModifiedPropertiesWithoutUndo();
        }

        private static Transform Block(Transform parent, string name, Material material, Vector3 position, Vector3 size)
        {
            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            Object.DestroyImmediate(block.GetComponent<BoxCollider>());
            block.name = name;
            block.transform.SetParent(parent, false);
            block.transform.localPosition = position;
            block.transform.localScale = size;
            block.GetComponent<Renderer>().sharedMaterial = material;
            return block.transform;
        }

        private static Material Surface(string name, Color color)
        {
            string path = Root + "/Materials/" + name + ".mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material)
                return material;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (!shader)
                throw new InvalidOperationException("URP Lit is required.");
            material = new Material(shader) { name = name };
            material.SetColor("_BaseColor", color);
            material.SetFloat("_Smoothness", 0.23f);
            AssetDatabase.CreateAsset(material, path);
            return material;
        }

        private static void CreateControls(GameObject host)
        {
            const string path = Root + "/Settings/TimeLabPanel.asset";
            var panel = AssetDatabase.LoadAssetAtPath<PanelSettings>(path);
            if (!panel)
            {
                panel = ScriptableObject.CreateInstance<PanelSettings>();
                panel.themeStyleSheet = Load<ThemeStyleSheet>("UI/TimeLab.tss");
                panel.scaleMode = PanelScaleMode.ScaleWithScreenSize;
                panel.referenceResolution = new Vector2Int(1600, 900);
                panel.screenMatchMode = PanelScreenMatchMode.Expand;
                AssetDatabase.CreateAsset(panel, path);
            }

            var document = host.AddComponent<UIDocument>();
            document.panelSettings = panel;
            document.visualTreeAsset = Load<VisualTreeAsset>("UI/TimeLab.uxml");
            host.AddComponent<TimeLabControls>();
        }

        private static T Load<T>(string asset) where T : Object
        {
            T value = AssetDatabase.LoadAssetAtPath<T>(Root + "/" + asset);
            if (!value)
                throw new FileNotFoundException(asset);
            return value;
        }
    }
}
