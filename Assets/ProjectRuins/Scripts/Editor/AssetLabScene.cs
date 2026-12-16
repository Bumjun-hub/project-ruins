using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using static ProjectRuins.Editor.AssetCatalog;

namespace ProjectRuins.Editor
{
    public static class AssetLabScene
    {
        public const string ScenePath = Root + "/Scenes/AssetLab.unity";
        public const string SamplePath = TestModels + "/MetricCase.prefab";
        private const string Materials = Root + "/Materials/";

        [MenuItem("Tools/Project Ruins/Open or Create Asset Lab")]
        public static void OpenOrCreate()
        {
            if (!CanOpen()) return;
            if (File.Exists(ScenePath))
            {
                EditorSceneManager.OpenScene(ScenePath);
                return;
            }

            Material[] axes = LoadAxes();
            EnsureFolder(TestModels);
            EnsureFolder(Root + "/Scenes");
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            GameObject sample = AssetDatabase.LoadAssetAtPath<GameObject>(SamplePath);
            if (!sample)
            {
                if (File.Exists(SamplePath)) throw new IOException("Cannot load " + SamplePath);
                sample = MakeSample();
                var record = Register(sample);
                record.purpose = "Asset Lab 치수·정면·바닥 피벗 검증용";
                record.source = "PROJECT RUINS / Unity Cube Primitive / AssetLabScene.MakeSample";
                record.rights = "프로젝트 자체 구성. Unity 기본 형상과 프로젝트 테스트 재질 사용.";
                record.expectedSize = new Vector3(2, 1.2f, 1);
                EditorUtility.SetDirty(record);
                AssetDatabase.SaveAssetIfDirty(record);
            }
            BuildStage(sample, axes);
            if (!EditorSceneManager.SaveScene(scene, ScenePath))
                throw new IOException("Cannot save " + ScenePath);
            Debug.Log("[Ruins] Saved " + ScenePath);
        }

        private static bool CanOpen() => !EditorApplication.isPlayingOrWillChangePlaymode &&
            (Application.isBatchMode || EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo());

        // Use an untitled scene so inspection never replaces an object in a saved scene.
        public static void Preview(GameObject model)
        {
            if (!IsModel(model)) throw new ArgumentException("Expected a model asset.");
            if (!CanOpen()) return;
            EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            Selection.activeGameObject = BuildStage(model, new[]
                { Surface("Lab Axis X"), Surface("Lab Axis Y"), Surface("Lab Axis Z") });
            if (SceneView.lastActiveSceneView) SceneView.lastActiveSceneView.FrameSelected();
        }

        private static GameObject MakeSample()
        {
            var root = new GameObject("MetricCase");
            try
            {
                Material shell = Surface("Lab Graphite");
                Material trim = Surface("Lab Porcelain");
                Material orange = Surface("Lab Copper");
                Transform t = root.transform;
                Box(t, "Body", shell, 0, .58f, 0, 1.96f, 1.04f, .96f);
                Box(t, "Lid", trim, 0, 1.15f, 0, 2, .10f, 1);
                Box(t, "Base", shell, 0, .04f, 0, 2, .08f, 1);
                Box(t, "Front +Z", orange, 0, .82f, .49f, .46f, .16f, .02f);
                for (int sign = -1; sign <= 1; sign += 2)
                {
                    Box(t, "Band", orange, sign * .72f, .59f, 0, .10f, 1.02f, .99f);
                    Box(t, "Latch", trim, sign * .72f, .96f, .48f, .18f, .22f, .04f);
                }
                var collider = root.AddComponent<BoxCollider>();
                collider.size = new Vector3(2, 1.2f, 1);
                collider.center = new Vector3(0, .6f, 0);
                return PrefabUtility.SaveAsPrefabAsset(root, SamplePath);
            }
            finally { UnityEngine.Object.DestroyImmediate(root); }
        }

        private static GameObject BuildStage(GameObject model, Material[] axisMaterials)
        {
            Material stone = Surface("Lab Stone");
            Material dark = Surface("Lab Graphite");
            Material white = Surface("Lab Porcelain");
            Material orange = Surface("Lab Copper");
            var stage = new GameObject("Metric references [TEST]").transform;
            Box(stage, "Ground", stone, 0, -.06f, 0, 60, .1f, 60);
            var grid = new GameObject("Grid 1 m").transform;
            grid.SetParent(stage, false);
            for (int i = -5; i <= 5; i++)
            {
                Box(grid, "X " + i, white, i, -.006f, 0, .018f, .006f, 10);
                Box(grid, "Z " + i, white, 0, -.006f, i, 10, .006f, .018f);
            }

            Box(stage, "Reference 1 m", white, 2.5f, .5f, 0, 1, 1, 1);
            var ruler = new GameObject("Height 2 m / 10 cm ticks").transform;
            ruler.SetParent(stage, false);
            ruler.localPosition = new Vector3(-1.65f, 0, 0);
            Box(ruler, "Post", dark, 0, 1, 0, .22f, 2, .14f);
            for (int i = 0; i <= 20; i++)
            {
                float width = i % 5 == 0 ? .20f : .09f;
                Box(ruler, i * 10 + " cm", i % 5 == 0 ? orange : white,
                    .11f - width / 2, i * .1f, .074f, width, .022f, .01f);
            }

            var axes = new GameObject("Axes 1 m").transform;
            axes.SetParent(stage, false);
            axes.localPosition = new Vector3(-3.2f, 0, 1.15f);
            Axis(axes, "+X", Vector3.right, axisMaterials[0]);
            Axis(axes, "+Y", Vector3.up, axisMaterials[1]);
            Axis(axes, "+Z", Vector3.forward, axisMaterials[2]);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(model);
            instance.transform.position = Vector3.zero;
            PrefabUtility.RecordPrefabInstancePropertyModifications(instance.transform);
            var camera = new GameObject("Main Camera", typeof(Camera)).GetComponent<Camera>();
            camera.tag = "MainCamera";
            camera.orthographic = true;
            camera.orthographicSize = 2.55f;
            camera.transform.position = new Vector3(-5, 5.7f, 10);
            camera.transform.LookAt(new Vector3(.35f, .65f, .15f));
            var key = new GameObject("Key Light", typeof(Light)).GetComponent<Light>();
            key.type = LightType.Directional;
            key.transform.rotation = Quaternion.Euler(49, 135, 0);
            key.intensity = .98f;
            key.shadows = LightShadows.Soft;
            RenderSettings.sun = key;
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color32(155, 167, 185, 255);
            return instance;
        }

        private static void Axis(Transform parent, string name, Vector3 direction, Material material)
        {
            var axis = new GameObject(name).transform;
            axis.SetParent(parent, false);
            axis.localRotation = Quaternion.FromToRotation(Vector3.forward, direction);
            Box(axis, "Shaft", material, 0, 0, .5f, .046f, .046f, 1);
            Box(axis, "Tip", material, 0, 0, .94f, .108f, .108f, .12f);
        }

        private static Material Surface(string name)
        {
            var material = AssetDatabase.LoadAssetAtPath<Material>(Materials + name + ".mat");
            return material ? material : throw new FileNotFoundException(name);
        }

        private static Material[] LoadAxes() => new[]
        {
            AxisMaterial("X", new Color32(201, 56, 33, 255)),
            AxisMaterial("Y", new Color32(50, 150, 87, 255)),
            AxisMaterial("Z", new Color32(39, 107, 206, 255))
        };

        private static Material AxisMaterial(string axis, Color color)
        {
            string path = Materials + "Lab Axis " + axis + ".mat";
            if (File.Exists(path)) return Surface("Lab Axis " + axis);
            var mat = new Material(Surface("Lab Copper"));
            mat.SetColor("_BaseColor", color);
            AssetDatabase.CreateAsset(mat, path);
            return mat;
        }

        private static void Box(Transform parent, string name, Material material,
            float x, float y, float z, float width, float height, float depth)
        {
            var box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            UnityEngine.Object.DestroyImmediate(box.GetComponent<BoxCollider>());
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = new Vector3(x, y, z);
            box.transform.localScale = new Vector3(width, height, depth);
            box.GetComponent<Renderer>().sharedMaterial = material;
        }
    }
}
