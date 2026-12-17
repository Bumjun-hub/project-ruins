using System;
using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;
using UnityEngine.Rendering;

namespace ProjectRuins.WorldGeneration
{
    internal sealed class VegetationView : IDisposable
    {
        private const int BatchSize = 256;
        private readonly Transform root;
        private readonly List<Plant> plants;
        private readonly StreetImpactView impacts;
        private readonly Dictionary<string, Transform> streetTrees;
        private readonly Dictionary<string, WorldSite> buildings;
        private readonly Mesh[] meshes = new Mesh[6];
        private readonly Matrix4x4[][] batches = new Matrix4x4[6][];
        private readonly int[] used = new int[6];
        private readonly Matrix4x4[] instances;
        private readonly int[] kinds;
        private readonly float[] lodDistanceSquared;
        private readonly Material material;
        private int count;

        public int Weeds { get; private set; }
        public int Vines { get; private set; }
        public int Saplings { get; private set; }
        public int Near { get; private set; }
        public int Far { get; private set; }
        public int Draws { get; private set; }

        public VegetationView(Transform root, List<Plant> plants, Dictionary<string, Transform> trees,
            Dictionary<string, WorldSite> buildings, StreetImpactView impacts)
        {
            this.root = root;
            this.buildings = buildings;
            this.plants = plants;
            this.impacts = impacts;
            streetTrees = trees;
            instances = new Matrix4x4[plants.Count];
            kinds = new int[plants.Count];
            lodDistanceSquared = new float[plants.Count];
            Shader shader = Resources.Load<Shader>("RuinsVegetation");
            if (!shader || !shader.isSupported || !SystemInfo.supportsInstancing)
                throw new NotSupportedException("Vegetation needs the URP shader and GPU instancing.");
            material = new Material(shader) { enableInstancing = true, hideFlags = HideFlags.DontSave };
            for (int i = 0; i < meshes.Length; i++)
            {
                meshes[i] = PlantMeshes.Create((PlantKind)(i / 2), i % 2 == 1);
                batches[i] = new Matrix4x4[BatchSize];
            }
            RenderPipelineManager.beginCameraRendering += Render;
        }

        public void Evaluate(double year, DecayEnvironment climate)
        {
            count = Weeds = Vines = Saplings = 0;
            for (int i = 0; i < plants.Count; i++)
            {
                var plant = plants[i];
                if (plant.Kind == PlantKind.Vine)
                {
                    var stage = buildings[plant.SupportId].Stage;
                    if (stage == DamageStage.Ruins || stage == DamageStage.PartialCollapse && plant.LostOnCollapse)
                        continue;
                }
                float growth = plant.Growth(year, climate);
                if (plant.Kind == PlantKind.StreetTree)
                {
                    float width = 1 + growth * plant.Width;
                    streetTrees[plant.Id].localScale = new Vector3(width, 1 + growth * plant.Height, width);
                    continue;
                }
                if (growth <= .002f) continue;
                float distance;
                switch (plant.Kind)
                {
                    case PlantKind.Weed: Weeds++; distance = 22; break;
                    case PlantKind.Vine: Vines++; distance = 32; break;
                    default: Saplings++; distance = 46; break;
                }
                float spread = plant.Width * Mathf.Sqrt(growth);
                Vector3 scale = new Vector3(spread, growth * plant.Height, spread);
                instances[count] = Matrix4x4.TRS(new Vector3(plant.X, plant.Y, plant.Z),
                    Quaternion.Euler(0, plant.Yaw, 0), scale);
                // Shear the runner towards the foot of its next section as it climbs.
                var sway = impacts.Sway(i) * scale.y * (plant.Kind == PlantKind.Sapling ? .42f : .82f);
                instances[count].m01 = growth * plant.LeanX + sway.x;
                instances[count].m21 = growth * plant.LeanZ + sway.y;
                kinds[count] = (int)plant.Kind * 2;
                lodDistanceSquared[count] = distance * distance;
                count++;
            }
        }

        private void Render(ScriptableRenderContext context, Camera camera)
        {
            if (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView) return;
            if ((camera.cullingMask & (1 << root.gameObject.layer)) == 0) return;
            Near = Far = Draws = 0;
            if (count == 0) return;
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
            for (int i = 0; i < count; i++)
            {
                Matrix4x4 matrix = transform * instances[i];
                Vector3 anchor = matrix.GetColumn(3);
                bool far = (eye - anchor).sqrMagnitude > lodDistanceSquared[i];
                int batch = kinds[i] + (far ? 1 : 0);
                if (far) Far++;
                else Near++;
                batches[batch][used[batch]++] = matrix;
                if (used[batch] == BatchSize) Submit(parameters, batch);
            }
            for (int i = 0; i < meshes.Length; i++)
                if (used[i] != 0) Submit(parameters, i);
        }

        private void Submit(RenderParams parameters, int batch)
        {
            int length = used[batch];
            used[batch] = 0;
            Graphics.RenderMeshInstanced(parameters, meshes[batch], 0, batches[batch], length);
            Draws++;
        }

        public void Dispose()
        {
            RenderPipelineManager.beginCameraRendering -= Render;
            foreach (var mesh in meshes) IntersectionWorld.Release(mesh);
            IntersectionWorld.Release(material);
        }
    }
}
