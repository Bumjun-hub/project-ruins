using System;
using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class IntersectionWorld : MonoBehaviour
    {
        [SerializeField, HideInInspector] private int seed = IntersectionPlan.DefaultSeed;
        [SerializeField] private Material prototype;
        [SerializeField] private Shader streetShader;
        public int Seed => seed;
        private Transform generated;
        private Material[] palette;
        private readonly List<Mesh> meshes = new List<Mesh>();

        public void Initialize(Material template, int worldSeed)
        {
            if (!template) throw new ArgumentNullException(nameof(template));
            prototype = template;
            Generate(worldSeed);
        }

        private void OnEnable()
        {
            if (prototype) Generate(seed);
#if UNITY_EDITOR
            UnityEditor.Undo.undoRedoPerformed += OnUndo;
#endif
        }

#if UNITY_EDITOR
        private int generatedSeed;
        private void OnUndo()
        {
            if (prototype && generatedSeed != seed) Generate(seed);
        }
#endif

        public void Generate(int worldSeed)
        {
            if (!prototype) throw new InvalidOperationException("Assign the URP prototype material.");
            var sites = IntersectionPlan.Generate(worldSeed);
            IntersectionPlan.Validate(sites);
            Clear();
            seed = worldSeed;
#if UNITY_EDITOR
            generatedSeed = seed;
#endif
            palette = BlockMesh.CreatePalette(prototype, streetShader);
            generated = Child("EP.01 [TEST]", transform).transform;
            foreach (var site in sites)
            {
                var go = Child(site.Id, generated);
                go.transform.localPosition = new Vector3(site.X,
                    site.Surface || site.Kind == SiteKind.Car ? 0 : IntersectionPlan.CurbHeight, site.Z);
                go.transform.localRotation = Quaternion.Euler(0, site.Turn * 90, 0);
                go.AddComponent<WorldSite>().Placement = site;
                var builder = new BlockMesh();
                StreetGeometry.Build(builder, site);
                Mesh mesh = builder.Finish(site.Id, palette, out Material[] materials);
                meshes.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;
            }
        }

        private static GameObject Child(string label, Transform parent)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            return go;
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.Undo.undoRedoPerformed -= OnUndo;
#endif
            Clear();
        }

        private void Clear()
        {
            if (generated)
            {
                generated.gameObject.SetActive(false);
                Release(generated.gameObject);
                generated = null;
            }
            foreach (var mesh in meshes) Release(mesh);
            meshes.Clear();
            if (palette != null)
                foreach (var material in palette) Release(material);
            palette = null;
        }

        private static void Release(UnityEngine.Object item)
        {
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }
    }
}
