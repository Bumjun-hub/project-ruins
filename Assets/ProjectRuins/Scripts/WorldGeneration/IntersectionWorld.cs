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
        private readonly CitySession session = new(IntersectionPlan.DefaultSeed);
        public SimulationClock Clock => session.Clock;
        public DecayEnvironment Climate => session.Climate;
        private GameObject northCap;
        private readonly List<GameObject> northInfill = new();
        private int northSlot;
        private Matrix4x4 regionMatrix;
        public NorthRoadView NorthRoad { get; private set; }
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

        public void SetClimate(DecayEnvironment climate) => session.SetClimate(climate);

        // Observer coordinates are relative to EP.01. Approach early, release well behind the seam.
        public void ObserveNorth(Vector3 localEye)
        {
            if (!float.IsFinite(localEye.x) || !float.IsFinite(localEye.y) || !float.IsFinite(localEye.z))
                throw new ArgumentOutOfRangeException(nameof(localEye));
            if (!northCap) return;
            float lateral = Mathf.Abs(localEye.x);
            float remaining = CityPlan.Intersection[Heading.North].Z - localEye.z;
            if (NorthRoad != null)
            {
                if (remaining > 20 || (lateral > 19 && !CityPlan.InsideNeighborhood(localEye.x, localEye.z))) CloseNorth();
                return;
            }
            if (remaining > 12 || (lateral > 14 && !CityPlan.InsideNeighborhood(localEye.x, localEye.z))) return;
            var next = new NorthRoadView(session.Seed, northCap, northInfill);
            try
            {
                next.Prepare(northCap.transform.parent, palette, surfaceValues.Length - 1, northSlot);
                WriteNorth(next.Evaluate(Clock.Year, Climate));
                next.Show();
                NorthRoad = next;
            }
            catch
            {
                next.Release();
                throw;
            }
        }

        private void WriteNorth(Color state)
        {
            surfaceValues[^1] = state;
            decayMap.SetPixel(surfaceValues.Length - 1, 0, state);
            decayMap.Apply(false);
        }

        public void CloseNorth()
        {
            if (NorthRoad == null) return;
            NorthRoad.Release();
            NorthRoad = null;
            WriteNorth(Color.clear);
        }

        private void ApplySpace()
        {
            regionMatrix = transform.worldToLocalMatrix;
            bool moved = regionMatrix != Matrix4x4.identity;
            void Bind(Material material)
            {
                if (material.shader != streetShader) return;
                if (moved)
                {
                    material.SetMatrix("_WorldToRegion", regionMatrix);
                    material.EnableKeyword("_REGION_SPACE");
                }
                else material.DisableKeyword("_REGION_SPACE");
            }
            foreach (var material in palette) Bind(material);
            foreach (var paint in vehiclePaints.Values) Bind(paint);
        }

        private void ApplyClimate()
        {
            if (!decayMap) return;
            foreach (var site in surfaces) site.SetClimate(Climate);
            float moisture = (float)ClimateModel.Moisture(Climate);
            foreach (var material in palette)
                if (material.shader == streetShader) material.SetFloat("_Moisture", moisture);
            foreach (var paint in vehiclePaints.Values) paint.SetFloat("_Moisture", moisture);
            ApplyYear(Clock.Year);
        }
        private readonly List<WorldSite> surfaces = new List<WorldSite>();
        private Texture2D decayMap;
        private Texture2D groundContact;
        private StreetLightMap lightMap;
        private Color[] surfaceValues;
        private Transform generated;
        private Material[] palette;
        private Material impactMaterial;
        private readonly Dictionary<Material, Material> vehiclePaints = new();
        private readonly List<Mesh> meshes = new List<Mesh>();

        #if RUINS_BENCHMARK || UNITY_EDITOR
        internal IReadOnlyList<Mesh> GeneratedMeshes => meshes;
#endif

        public void Initialize(Material template, int worldSeed)
        {
            if (!template) throw new ArgumentNullException(nameof(template));
            prototype = template;
            Generate(worldSeed);
        }

        private void OnEnable()
        {
            session.ClimateChanged += ApplyClimate;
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
            if (palette != null && transform.worldToLocalMatrix != regionMatrix) ApplySpace();
            if (Application.IsPlaying(gameObject) && Clock.IsPlaying)
                session.Advance(Time.unscaledDeltaTime);
        }

        private static readonly Unity.Profiling.ProfilerMarker YearMarker = new("Ruins.Year");

        private void ApplyYear(double year)
        {
            using var scope = YearMarker.Auto();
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
            lightMap?.Evaluate(year);
            AverageCorrosion = MetalCount == 0 ? 0 : corrosion / MetalCount;
            if (NorthRoad != null) surfaceValues[^1] = NorthRoad.Evaluate(year, Climate);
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
            bool reopen = NorthRoad != null;
            Clear();
            session.SetSeed(worldSeed);
            seed = CityPlan.Intersection.SeedFor(session.Seed);
#if UNITY_EDITOR
            generatedSeed = seed;
#endif
            // Texel zero is clear for trees. The unused final texel belongs to the EP.02 road.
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
                {
                    var cap = StreetHorizon.Build(generated, site, slot, palette, meshes, northInfill);
                    if (site.Id == CityPlan.Intersection[Heading.North].RoadId)
                    {
                        northCap = cap;
                        northSlot = slot;
                    }
                }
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
                if (site.Kind == SiteKind.Pavement) view.PreparePavement(slot, palette, meshes);
                if (site.Floors > 0 || site.Kind == SiteKind.Tree) view.PrepareDetail(slot, palette, meshes);
                if (site.Floors > 0)
                {
                    view.PrepareBuilding(slot, palette, meshes, impactMaterial);
                    buildings.Add(site.Id, view);
                }
            }
            BuildingCount = buildings.Count;
            if (streetShader)
            {
                lightMap = new StreetLightMap(views);
                var grain = Resources.Load<Texture2D>("RuinsSurface");
                if (!grain) throw new InvalidOperationException("Missing RuinsSurface material data.");
                void BindStreet(Material material)
                {
                    material.SetTexture("_StreetLightMap", lightMap.Map);
                    material.SetTexture("_SurfaceGrain", grain);
                }
                foreach (var material in palette)
                    if (material.shader == streetShader) BindStreet(material);
                foreach (var paint in vehiclePaints.Values) BindStreet(paint);
            }
            PlantCandidates = plants.Count - trees.Count;
            streetImpacts = new StreetImpactView(generated, sites, views, plants, palette, impactMaterial, meshes);
            // Glass copies, pivot changes and UV assignments must finish before discarding CPU data.
            // Editor geometry inspection still needs access to vertices and submesh indices.
            if (!Application.isEditor)
            {
                var collisionMeshes = new HashSet<Mesh>();
                foreach (var building in buildings.Values) building.KeepColliderMeshes(collisionMeshes);
                foreach (var mesh in meshes)
                    if (mesh.isReadable && !collisionMeshes.Contains(mesh)) mesh.UploadMeshData(true);
            }
            vegetation = new VegetationView(transform, plants, trees, buildings, streetImpacts);
            regionMatrix = Matrix4x4.identity;
            if (transform.worldToLocalMatrix != regionMatrix) ApplySpace();
            ApplyClimate();
            if (reopen) ObserveNorth(new Vector3(0, 0, CityPlan.NeighborhoodCentre));
        }

        private static GameObject Child(string label, Transform parent)
        {
            var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(parent, false);
            return go;
        }

        private void OnDisable()
        {
            session.ClimateChanged -= ApplyClimate;
            Clock.TimeChanged -= ApplyYear;
#if UNITY_EDITOR
            UnityEditor.Undo.undoRedoPerformed -= OnUndo;
#endif
            Clear();
        }

        private void Clear()
        {
            NorthRoad?.Release();
            northInfill.Clear();
            NorthRoad = null;
            northCap = null;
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
            if (lightMap != null) Release(lightMap.Map);
            lightMap = null;
            surfaceValues = null;
        }

        internal static void Release(UnityEngine.Object item)
        {
            if (Application.isPlaying) Destroy(item);
            else DestroyImmediate(item);
        }
    }
}
