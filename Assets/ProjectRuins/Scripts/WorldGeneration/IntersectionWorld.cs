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
        public SimulationClock Clock { get; } = new SimulationClock();
        public DecayEnvironment Climate { get; private set; } = DecayEnvironment.Baseline;
        private VegetationView vegetation;
        private StreetImpactView streetImpacts;
        public event Action StateChanged;
        public int PlantCandidates { get; private set; }
        public int ActivePlants => WeedCount + VineSections + SaplingCount;
        public int SurfaceCount => surfaces.Count;
        public int MetalCount { get; private set; }
        public double AverageWear { get; private set; }
        public double AverageCorrosion { get; private set; }
        private readonly Dictionary<string, WorldSite> buildings = new();
        public WorldSite PilotShop => Building(CollapseSequence.Pilot);
        public WorldSite Building(string id) => buildings.TryGetValue(id, out var site) ? site : null;
        public int BuildingCount { get; private set; }
        public int CollapsedCount { get; private set; }

        public int WeedCount => vegetation?.Weeds ?? 0;
        public int VineSections => vegetation?.Vines ?? 0;
        public int SaplingCount => vegetation?.Saplings ?? 0;
        public int NearPlants => vegetation?.Near ?? 0;
        public int FarPlants => vegetation?.Far ?? 0;
        public int PlantBatches => vegetation?.Draws ?? 0;

        public void SetClimate(DecayEnvironment climate)
        {
            if (Climate.Equals(climate)) return;
            Climate = climate;
            if (decayMap) ApplyClimate();
        }

        private void ApplyClimate()
        {
            foreach (var site in surfaces) site.SetClimate(seed, Climate);
            float moisture = (float)ClimateModel.Moisture(Climate);
            foreach (var material in palette)
                if (material.shader == streetShader) material.SetFloat("_Moisture", moisture);
            foreach (var paint in vehiclePaints.Values) paint.SetFloat("_Moisture", moisture);
            ApplyYear(Clock.Year);
        }
        private readonly List<WorldSite> surfaces = new List<WorldSite>();
        private Texture2D decayMap;
        private Texture2D groundContact;
        private Color[] surfaceValues;
        private Transform generated;
        private Material[] palette;
        private Material impactMaterial;
        private readonly Dictionary<Material, Material> vehiclePaints = new();
        private readonly List<Mesh> meshes = new List<Mesh>();

        public void Initialize(Material template, int worldSeed)
        {
            if (!template) throw new ArgumentNullException(nameof(template));
            prototype = template;
            Generate(worldSeed);
        }

        private void OnEnable()
        {
            Clock.TimeChanged += ApplyYear;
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

        private void Start()
        {
            if (Application.IsPlaying(gameObject) && !GetComponent<ProjectRuins.UI.IntersectionHud>())
                gameObject.AddComponent<ProjectRuins.UI.IntersectionHud>();
        }

        private void Update()
        {
            if (Application.IsPlaying(gameObject) && Clock.IsPlaying)
                Clock.Advance(Time.unscaledDeltaTime);
        }

        private void ApplyYear(double year)
        {
            if (!decayMap) return;
            double wear = 0, corrosion = 0;
            MetalCount = CollapsedCount = 0;
            for (int i = 0; i < surfaces.Count; i++)
            {
                var site = surfaces[i];
                surfaceValues[i + 1] = site.EvaluateSurface(year, Climate);
                wear += site.State.Wear;
                if (DecayModel.PrimaryMaterial(site.Placement.Kind) is DecayMaterial.Steel or DecayMaterial.PaintedSteel)
                {
                    MetalCount++;
                    corrosion += site.State.Corrosion;
                }
                if (site.Stage >= DamageStage.PartialCollapse) CollapsedCount++;
            }
            AverageWear = wear / surfaces.Count;
            AverageCorrosion = MetalCount == 0 ? 0 : corrosion / MetalCount;
            decayMap.SetPixels(surfaceValues);
            decayMap.Apply(false);
            streetImpacts?.Evaluate(year);
            vegetation?.Evaluate(year, Climate);
            StateChanged?.Invoke();
        }

        public void Generate(int worldSeed)
        {
            if (!prototype) throw new InvalidOperationException("Assign the URP prototype material.");
            var sites = IntersectionPlan.Generate(worldSeed);
            var plants = VegetationPlan.Build(worldSeed, sites);
            Clear();
            seed = worldSeed;
#if UNITY_EDITOR
            generatedSeed = seed;
#endif
            // Texel zero stays clear for trees. All surface materials share this world-local lookup.
            surfaceValues = new Color[sites.Count + 1];
            decayMap = new Texture2D(surfaceValues.Length, 1, TextureFormat.RGBAFloat, false, true)
            {
                name = "EP.01 Surface State", filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp, hideFlags = HideFlags.DontSave
            };
            palette = BlockMesh.CreatePalette(prototype, streetShader);
            foreach (var material in palette)
                if (material.shader == streetShader) material.SetTexture("_DecayMap", decayMap);
            groundContact = GroundContact.Bake(sites);
            if (streetShader)
                foreach (var paint in new[] { Paint.Asphalt, Paint.Paving, Paint.Stripe, Paint.CenterLine })
                    palette[(int)paint].SetTexture("_GroundContact", groundContact);
            var dust = Resources.Load<Shader>("RuinsImpact");
            if (dust) impactMaterial = new Material(dust) { hideFlags = HideFlags.DontSave };
            var furniture = new FurnitureSet();
            generated = Child("EP.01", transform).transform;
            var trees = new Dictionary<string, Transform>();
            var views = new List<WorldSite>(sites.Count);
            foreach (var site in sites)
            {
                var go = furniture.Spawn(site, generated);
                bool production = go != null;
                if (!production) go = Child(site.Id, generated);
                go.transform.localPosition = new Vector3(site.X,
                    site.Surface || site.Kind == SiteKind.Car ? 0 : IntersectionPlan.CurbHeight, site.Z);
                go.transform.localRotation = Quaternion.Euler(0, site.Turn * 90, 0);
                var view = go.AddComponent<WorldSite>();
                view.Placement = site;
                views.Add(view);
                if (site.Kind == SiteKind.Tree) trees.Add(site.Id, go.transform);
                int slot = 0;
                if (view.Bind(seed))
                {
                    surfaces.Add(view);
                    slot = surfaces.Count;
                }
                if (site.Kind is SiteKind.Road or SiteKind.Pavement)
                    StreetHorizon.Build(generated, site, slot, palette, meshes);
                if (production)
                {
                    Material paint = null;
                    if (site.Kind == SiteKind.Car)
                    {
                        var source = go.GetComponent<MeshRenderer>().sharedMaterial;
                        if (!vehiclePaints.TryGetValue(source, out paint))
                        {
                            paint = new Material(source) { hideFlags = HideFlags.DontSave };
                            paint.SetTexture("_DecayMap", decayMap);
                            vehiclePaints.Add(source, paint);
                        }
                    }
                    FurnitureSet.Bind(view, slot, palette, meshes, paint);
                    continue;
                }
                var builder = new BlockMesh();
                StreetGeometry.Build(builder, site);
                Mesh mesh = builder.Finish(site.Id, palette, slot, out Material[] materials);
                meshes.Add(mesh);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var renderer = go.AddComponent<MeshRenderer>();
                renderer.sharedMaterials = materials;
                if (site.Floors > 0 || site.Kind == SiteKind.Tree) view.PrepareDetail(slot, palette, meshes);
                if (site.Floors > 0)
                {
                    view.PrepareBuilding(slot, palette, meshes, impactMaterial);
                    buildings.Add(site.Id, view);
                }
            }
            BuildingCount = buildings.Count;
            PlantCandidates = plants.Count - trees.Count;
            streetImpacts = new StreetImpactView(generated, sites, views, plants, palette, impactMaterial, meshes);
            vegetation = new VegetationView(transform, plants, trees, buildings, streetImpacts);
            ApplyClimate();
        }

        private static GameObject Child(string label, Transform parent)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            return go;
        }

        private void OnDisable()
        {
            Clock.TimeChanged -= ApplyYear;
#if UNITY_EDITOR
            UnityEditor.Undo.undoRedoPerformed -= OnUndo;
#endif
            Clear();
        }

        private void Clear()
        {
            vegetation?.Dispose();
            vegetation = null;
            streetImpacts = null;
            surfaces.Clear();
            buildings.Clear();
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
            if (impactMaterial) Release(impactMaterial);
            impactMaterial = null;
            foreach (var paint in vehiclePaints.Values) Release(paint);
            vehiclePaints.Clear();
            if (decayMap) Release(decayMap);
            decayMap = null;
            if (groundContact) Release(groundContact);
            groundContact = null;
            surfaceValues = null;
        }

        internal static void Release(UnityEngine.Object item)
        {
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }
    }
}
