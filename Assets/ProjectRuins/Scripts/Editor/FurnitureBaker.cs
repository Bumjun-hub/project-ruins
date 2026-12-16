using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjectRuins.Editor
{
    public static class FurnitureBaker
    {
        private const string Root = AssetCatalog.Root + "/Prefabs/Production";
        private const string Models = Root + "/Resources/EP01";
        private static readonly (SiteKind kind, Vector3 size)[] Specs =
        {
            (SiteKind.Bench, new(2.2f, .955f, .685f)),
            (SiteKind.Shelter, new(5.4f, 2.834f, 2.1f)),
            (SiteKind.Lamp, new(.4f, 7.088f, 1.3f)),
            (SiteKind.Signal, new(.5f, 4.49f, .66f)),
            (SiteKind.Bin, new(.66f, 1.068f, .66f))
        };

        [MenuItem("Tools/Project Ruins/Rebuild Street Furniture")]
        public static void Bake()
        {
            AssetCatalog.EnsureFolder(Models);
            AssetCatalog.EnsureFolder(Root + "/Materials");
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(AssetCatalog.Root + "/Shaders/StreetSurface.shader");
            if (!shader) throw new System.InvalidOperationException("Missing Street Surface");
            var template = new Material(shader);
            var palette = BlockMesh.CreatePalette(template, shader);
            try
            {
                foreach (var spec in Specs) BakeOne(spec.kind, spec.size, palette);
                AssetDatabase.SaveAssets();
            }
            finally
            {
                foreach (var material in palette) Object.DestroyImmediate(material);
                Object.DestroyImmediate(template);
            }
        }

        private static void BakeOne(SiteKind kind, Vector3 size, Material[] palette)
        {
            var root = new GameObject(kind.ToString());
            try
            {
                var far = new GameObject("LOD1");
                far.transform.SetParent(root.transform, false);
                var nearRenderer = AddLevel(root, kind, true, palette);
                var farRenderer = AddLevel(far, kind, false, palette);
                var group = root.AddComponent<LODGroup>();
                float threshold = kind is SiteKind.Lamp or SiteKind.Signal or SiteKind.Shelter ? .16f : .08f;
                group.SetLODs(new[] { new LOD(threshold, new Renderer[] { nearRenderer }),
                    new LOD(0, new Renderer[] { farRenderer }) });
                group.RecalculateBounds();
                var prefab = PrefabUtility.SaveAsPrefabAsset(root, $"{Models}/{kind}.prefab");
                var record = AssetCatalog.Register(prefab);
                record.expectedSize = size;
                record.usage = AssetUse.Production;
                record.purpose = "EP.01 / " + kind;
                record.source = $"PROJECT RUINS / StreetFurniture.cs / {kind} v1 / 2026-12-17";
                record.rights = "프로젝트 자체 제작 메시와 재질. EP.01 실행 파일 및 촬영 영상용. 외부 모델·텍스처 없음.";
                EditorUtility.SetDirty(record);
                var report = AssetValidation.Check(record);
                if (report.Errors.Count > 0)
                    throw new System.InvalidOperationException(kind + ": " + string.Join(", ", report.Errors));
            }
            finally { Object.DestroyImmediate(root); }
        }

        private static MeshRenderer AddLevel(GameObject go, SiteKind kind, bool detail, Material[] palette)
        {
            string id = kind + (detail ? "_LOD0" : "_LOD1");
            var mesh = StreetFurniture.Build(kind, detail).Finish(id, palette, 0, out var materials);
            mesh.hideFlags = HideFlags.None;
            // Centre both levels on their mounting footprint. Project each flat face in metre units.
            var points = mesh.vertices;
            var normals = mesh.normals;
            var uv = new Vector2[points.Length];
            var offset = kind == SiteKind.Bench ? new Vector3(0,0,.0225f) : Vector3.zero;
            for (int i = 0; i < points.Length; i++)
            {
                points[i] += offset;
                var n = normals[i];
                var u = Vector3.Cross(Mathf.Abs(n.y) > .9f ? Vector3.forward : Vector3.up, n).normalized;
                uv[i] = new Vector2(Vector3.Dot(points[i], u), Vector3.Dot(points[i], Vector3.Cross(n,u)));
            }
            mesh.vertices = points;
            mesh.uv = uv;
            mesh.RecalculateBounds();
            go.AddComponent<MeshFilter>().sharedMesh = Save(mesh, $"{Root}/{id}.asset");
            for (int i = 0; i < materials.Length; i++)
            {
                var material = materials[i];
                string path = $"{Root}/Materials/{material.name}.mat";
                var saved = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (!saved)
                    saved = Save(new Material(material) { name = material.name, hideFlags = HideFlags.None }, path);
                materials[i] = saved;
            }
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            return renderer;
        }

        private static T Save<T>(T item, string path) where T : Object
        {
            var saved = AssetDatabase.LoadAssetAtPath<T>(path);
            if (!saved)
            {
                AssetDatabase.CreateAsset(item, path);
                return item;
            }
            EditorUtility.CopySerialized(item, saved);
            Object.DestroyImmediate(item);
            return saved;
        }
    }
}
