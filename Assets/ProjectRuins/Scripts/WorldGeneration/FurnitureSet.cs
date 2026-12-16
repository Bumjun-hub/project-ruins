using System;
using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;
using Object = UnityEngine.Object;

namespace ProjectRuins.WorldGeneration
{
    internal sealed class FurnitureSet
    {
        private readonly Dictionary<SiteKind, GameObject> prefabs = new();

        public FurnitureSet()
        {
            foreach (var kind in new[] { SiteKind.Signal, SiteKind.Lamp, SiteKind.Bench, SiteKind.Shelter, SiteKind.Bin })
            {
                var prefab = Resources.Load<GameObject>("EP01/" + kind);
                if (Valid(prefab))
                    prefabs.Add(kind, prefab);
                else
                    Debug.LogWarning($"[Ruins] Missing or invalid EP01/{kind}. Using test geometry.");
            }
        }

        private static bool Valid(GameObject prefab)
        {
            if (!prefab || !prefab.TryGetComponent(out LODGroup group) || group.lodCount != 2) return false;
            var levels = group.GetLODs();
            foreach (var level in levels)
            {
                if (level.renderers.Length != 1 || !level.renderers[0]) return false;
                var renderer = level.renderers[0];
                if (!renderer.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh || !filter.sharedMesh.isReadable)
                    return false;
                var materials = renderer.sharedMaterials;
                if (materials.Length != filter.sharedMesh.subMeshCount) return false;
                foreach (var mat in materials)
                    if (!mat || !mat.shader || !Enum.TryParse(mat.name, out Paint paint) || paint.ToString() != mat.name ||
                        !Enum.IsDefined(typeof(Paint), paint)) return false;
            }
            return levels[0].renderers[0].gameObject == prefab &&
                levels[1].renderers[0].transform.parent == prefab.transform;
        }

        public GameObject Spawn(Site site, Transform parent)
        {
            if (!prefabs.TryGetValue(site.Kind, out var prefab)) return null;
            var go = Object.Instantiate(prefab, parent, false);
            go.name = site.Id;
            go.hideFlags = go.transform.GetChild(0).gameObject.hideFlags = HideFlags.DontSave;
            return go;
        }

        public static void Bind(WorldSite view, int slot, Material[] palette, List<Mesh> owned)
        {
            var site = view.Placement;
            // The plan's X-facing signals and -Z-facing seating use +Z-forward production models.
            view.transform.localRotation *= Quaternion.Euler(0, site.Kind == SiteKind.Signal ? 90 : 180, 0);
            foreach (var level in view.GetComponent<LODGroup>().GetLODs())
            {
                var renderer = level.renderers[0];
                var filter = renderer.GetComponent<MeshFilter>();
                var mesh = Object.Instantiate(filter.sharedMesh);
                owned.Add(mesh);
                mesh.hideFlags = HideFlags.DontSave;
                var lookup = new Vector2[mesh.vertexCount];
                Array.Fill(lookup, new Vector2(slot, 0));
                mesh.SetUVs(1, lookup);
                filter.sharedMesh = mesh;
                var materials = renderer.sharedMaterials;
                for (int i = 0; i < materials.Length; i++)
                {
                    var paint = Enum.Parse<Paint>(materials[i].name);
                    if (site.Kind == SiteKind.Signal &&
                        (paint == Paint.Red && site.Turn % 2 == 1 || paint == Paint.Green && site.Turn % 2 == 0))
                        paint = Paint.Slate;
                    materials[i] = palette[(int)paint];
                }
                renderer.sharedMaterials = materials;
            }
            view.Production = true;
        }
    }
}
