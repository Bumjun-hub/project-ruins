using System;
using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    // One column per building, in region coordinates. The first two rows describe the
    // footprint and bay axis. The remaining rows store the roof line seen by the glass.
    internal sealed class StreetLightMap
    {
        private const int Columns = 8, MaxBays = 5;
        private readonly Color[] pixels = new Color[Columns * (2 + MaxBays)];
        private readonly Roof[] roofs;
        private bool uploaded;
        public Texture2D Map { get; }

        private readonly struct Roof
        {
            public readonly WorldSite Building;
            public readonly int Pixel;
            private readonly float full, drop;
            private readonly CollapseSequence.Fall fall;

            public Roof(WorldSite building, int column, int bay, int bays)
            {
                Building = building;
                Pixel = (2 + bay) * Columns + column;
                Site site = building.Placement;
                full = site.FacadeHeight + IntersectionPlan.CurbHeight;
                int lost = site.Floors - StructurePlan.RemainingFloors(site, bay);
                drop = lost * 3.2f;
                // Approximate a whole bay with its middle row's top plate.
                int distance = (site.Variant & 1) == 0 ? bay : bays - 1 - bay;
                fall = lost == 0 ? default : new CollapseSequence.Fall(distance, lost - 1, lost,
                    CollapseSequence.Delay(site, bay, CollapseSequence.Rows(site) / 2));
            }

            public float Height(double year)
            {
                if (Building.Stage == DamageStage.Ruins) return 0;
                if (Building.Stage != DamageStage.PartialCollapse || drop == 0) return full;
                return full - drop * (float)fall.Displacement(year - Building.Structure.CollapseYear);
            }
        }

        public StreetLightMap(List<WorldSite> views)
        {
            var samples = new List<Roof>();
            int column = 0;
            foreach (var building in views)
            {
                Site site = building.Placement;
                if (site.Floors == 0) continue;
                int bays = StructurePlan.Bays(site);
                if (column >= Columns || bays > MaxBays)
                    throw new InvalidOperationException("EP.01 reflection layout exceeded");
                pixels[column] = new Color(site.X, site.Z, site.HalfX - .7f, site.HalfZ - .7f);
                var axis = Quaternion.Euler(0, site.Turn * 90, 0) * Vector3.right;
                pixels[Columns + column] = new Color(axis.x, axis.z, bays / (site.Width - 1.4f), bays);
                for (int bay = 0; bay < bays; bay++)
                    samples.Add(new Roof(building, column, bay, bays));
                column++;
            }
            roofs = samples.ToArray();
            Map = new Texture2D(Columns, 2 + MaxBays, TextureFormat.RGBAFloat, false, true)
            {
                name = "EP.01 Street light map", hideFlags = HideFlags.DontSave,
                filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp
            };
        }

        public void Evaluate(double year)
        {
            bool changed = !uploaded;
            foreach (var roof in roofs)
            {
                float height = roof.Height(year);
                if (pixels[roof.Pixel].r == height) continue;
                pixels[roof.Pixel].r = height;
                changed = true;
            }
            if (!changed) return;
            Map.SetPixels(pixels);
            Map.Apply(false);
            uploaded = true;
        }
    }
}
