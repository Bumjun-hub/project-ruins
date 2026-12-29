using System;
using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectRuins.WorldGeneration
{
    internal sealed class VegetationView : IDisposable
    {
        private static readonly Unity.Profiling.ProfilerMarker GrowthMarker = new("Ruins.Growth");
        private static readonly Unity.Profiling.ProfilerMarker RenderMarker = new("Ruins.Instances");
        private const int BatchSize = 256;
        private readonly Transform root;
        private readonly Plant[] plants;
        private readonly Plant.GrowthCurve[] curves;
        private DecayEnvironment? previousClimate;
        private readonly StreetImpactView impacts;
        private readonly Dictionary<string, Transform> streetTrees;
        private readonly Dictionary<string, WorldSite> buildings;
        // Street trees own their own LODGroup. Smaller species share two meshes each.
        private const int Streams = (int)PlantSpecies.StreetTree * 2;
        private readonly Mesh[] meshes = new Mesh[Streams];
        // Each stream can leave one partly filled block. Preserve original submission order.
        private readonly Matrix4x4[] packed;
        private readonly (int mesh, int start, int length)[] commands;
        private readonly int[] starts = new int[Streams];
        private readonly int[] used = new int[Streams];
        private readonly Matrix4x4[] instances;
        private readonly float[] growthByPlant;
        private readonly int[] active;
        private bool dirty = true;
        private Vector3 lastEye;
        private Matrix4x4 lastRoot;
        private readonly Material material;
        private int count;

        public int Weeds { get; private set; }
        public int Vines { get; private set; }
        public int Saplings { get; private set; }
        public int Near { get; private set; }
        public int Far { get; private set; }
        public int Draws { get; private set; }

        // The neighbourhood has fixed vine supports and owns its original garden trees.
        public VegetationView(Transform root, List<Plant> plants) : this(root, plants, null, null, null) { }

        public VegetationView(Transform root, List<Plant> plants, Dictionary<string, Transform> trees,
            Dictionary<string, WorldSite> buildings, StreetImpactView impacts)
        {
            this.root = root;
            this.buildings = buildings;
            this.plants = plants.ToArray();
            curves = new Plant.GrowthCurve[plants.Count];
            this.impacts = impacts;
            streetTrees = trees;
            instances = new Matrix4x4[plants.Count];
            growthByPlant = new float[plants.Count];
            active = new int[plants.Count];
            commands = new (int, int, int)[plants.Count / BatchSize + meshes.Length];
            packed = new Matrix4x4[commands.Length * BatchSize];
            // A referenced, instancing-enabled material keeps the required variants in Windows builds.
            var template = Resources.Load<Material>("RuinsPlantInstances");
            if (!template || !template.enableInstancing || !template.shader.isSupported || !SystemInfo.supportsInstancing)
                throw new NotSupportedException("Vegetation needs the URP material and GPU instancing.");
            material = new Material(template) { hideFlags = HideFlags.DontSave };
            for (int i = 0; i < meshes.Length; i++)
                meshes[i] = PlantMeshes.Create((PlantSpecies)(i / 2), i % 2 == 1);
            RenderPipelineManager.beginCameraRendering += Render;
        }

        public void Evaluate(double year, DecayEnvironment climate)
        {
            using var scope = GrowthMarker.Auto();
            if (!previousClimate.HasValue || !previousClimate.Value.Equals(climate))
            {
                for (int i = 0; i < plants.Length; i++) curves[i] = plants[i].ForClimate(climate);
                previousClimate = climate;
            }
            int previous = count;
            count = Weeds = Vines = Saplings = 0;
            for (int i = 0; i < plants.Length; i++)
            {
                ref readonly var plant = ref plants[i];
                float growth = curves[i].Sample(year);
                if (growth <= .002f && plant.Kind != PlantKind.StreetTree) continue;
                if (plant.Kind == PlantKind.Vine && buildings != null)
                {
                    var stage = buildings[plant.SupportId].Stage;
                    if (stage == DamageStage.Ruins || stage == DamageStage.PartialCollapse && plant.LostOnCollapse)
                        continue;
                }
                if (plant.Kind == PlantKind.StreetTree)
                {
                    float width = 1 + growth * plant.Width;
                    streetTrees[plant.Id].localScale = new Vector3(width, 1 + growth * plant.Height, width);
                    continue;
                }
                switch (plant.Kind)
                {
                    case PlantKind.Weed: Weeds++; break;
                    case PlantKind.Vine: Vines++; break;
                    default: Saplings++; break;
                }
                // Cache by candidate, not by visible index. Vines can disappear in the middle.
                if (active[count] != i) dirty = true;
                active[count++] = i;
                ref var matrix = ref instances[i];
                float height = growth * plant.Height;
                if (growthByPlant[i] != growth)
                {
                    growthByPlant[i] = growth;
                    float spread = plant.Width * Mathf.Sqrt(growth);
                    matrix = Matrix4x4.TRS(new Vector3(plant.X, plant.Y, plant.Z),
                        Quaternion.Euler(0, plant.Yaw, 0), new Vector3(spread, height, spread));
                    dirty = true;
                }
                // Always sample the current impact, even when the plant is fully grown.
                var sway = impacts != null && impacts.PlantsMoving
                    ? impacts.Sway(i) * height * (plant.Kind == PlantKind.Sapling ? .42f : .82f)
                    : Vector2.zero;
                float x = growth * plant.LeanX + sway.x, z = growth * plant.LeanZ + sway.y;
                if (matrix.m01 != x || matrix.m21 != z) dirty = true;
                matrix.m01 = x;
                matrix.m21 = z;
            }
            dirty |= count != previous;
        }

        private void Render(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView) return;
            if (!root || !root.gameObject.activeInHierarchy) return;
            if ((camera.cullingMask & (1 << root.gameObject.layer)) == 0) return;
            using var scope = RenderMarker.Auto();
            if (count == 0)
            {
                Near = Far = Draws = 0;
                return;
            }
            var parameters = new RenderParams(material)
            {
                camera = camera,
                layer = root.gameObject.layer,
                receiveShadows = true,
                shadowCastingMode = ShadowCastingMode.TwoSided,
                lightProbeUsage = LightProbeUsage.Off
            };
            Vector3 eye = camera.transform.position;
            Matrix4x4 transform = root.localToWorldMatrix;
            if (dirty || !lastEye.Equals(eye) || !lastRoot.Equals(transform)) Pack(eye, transform);
            for (int i = 0; i < Draws; i++)
            {
                var (mesh, start, length) = commands[i];
                Graphics.RenderMeshInstanced(parameters, meshes[mesh], 0, packed, length, start);
            }
        }

        private void Pack(Vector3 eye, Matrix4x4 transform)
        {
            Near = Far = Draws = 0;
            int next = 0;
            bool local = transform.Equals(Matrix4x4.identity);
            for (int i = 0; i < count; i++)
            {
                int index = active[i];
                var matrix = local ? instances[index] : transform * instances[index];
                Vector3 anchor = matrix.GetColumn(3);
                PlantKind kind = plants[index].Kind;
                float distance = kind switch { PlantKind.Weed => 22, PlantKind.Vine => 32, _ => 46 };
                bool far = (eye - anchor).sqrMagnitude > distance * distance;
                if (far) Far++;
                else Near++;
                int batch = (int)plants[index].Habitat.Species * 2 + (far ? 1 : 0);
                if (used[batch] == 0) starts[batch] = next++ * BatchSize;
                packed[starts[batch] + used[batch]++] = matrix;
                if (used[batch] == BatchSize) Finish(batch);
            }
            for (int i = 0; i < meshes.Length; i++)
                if (used[i] != 0) Finish(i);
            lastRoot = transform;
            lastEye = eye;
            dirty = false;
        }

        private void Finish(int batch)
        {
            commands[Draws++] = (batch, starts[batch], used[batch]);
            used[batch] = 0;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Render;
            foreach (var mesh in meshes) IntersectionWorld.Release(mesh);
            IntersectionWorld.Release(material);
        }
    }
}
