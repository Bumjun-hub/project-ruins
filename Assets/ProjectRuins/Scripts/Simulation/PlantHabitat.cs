using System;
using System.Collections.Generic;

namespace ProjectRuins.Simulation
{
    public enum PlantSpecies { Grass, Yarrow, Fern, Ivy, Creeper, Birch, Maple, StreetTree }

    // Long-term exposure at establishment, independent of camera, shadow maps and time of playback.
    public readonly struct PlantHabitat
    {
        public readonly float Light, Retention;
        public readonly PlantSpecies Species;

        private PlantHabitat(float light, float retention, PlantSpecies species)
        {
            Light = Math.Clamp(light, 0, 1);
            Retention = Math.Clamp(retention, 0, 1);
            Species = species;
        }

        internal static PlantHabitat Ground(IReadOnlyList<Site> buildings, float x, float z, float mix, PlantKind kind)
        {
            float shade = 0;
            for (int i = 0; i < buildings.Count; i++)
            {
                var site = buildings[i];
                // Project the morning sky opening toward +Z, with soft edges near a building.
                float dz = site.Z - z - site.HalfZ;
                float dx = Math.Abs(site.X - x + .11f * Math.Max(0, dz)) - site.HalfX;
                if (dz < 0 || dx > 3) continue;
                float cover = Math.Clamp(1 - dz / (2.4f * site.FacadeHeight), 0, 1);
                shade = Math.Max(shade, cover * Math.Clamp(.75f - dx * .25f, 0, 1));
            }
            float light = 1 - .79f * shade;
            float edge = Math.Min(Math.Abs(x), Math.Abs(z));
            float gutter = Math.Max(0, 1 - Math.Abs(edge - 7.83f) / 1.2f);
            float hold = .14f + .51f * shade + .52f * gutter + (edge > 8 ? .14f : 0);
            if (kind == PlantKind.StreetTree) return new PlantHabitat(light, hold, PlantSpecies.StreetTree);
            if (kind == PlantKind.Sapling) return Sapling(light, hold, mix);
            return Herbs(light, hold, mix);
        }

        internal static PlantHabitat Sapling(float light, float hold, float mix) =>
            new(light, hold, mix < .18f + .57f * light ? PlantSpecies.Birch : PlantSpecies.Maple);

        internal static PlantHabitat Herbs(float light, float hold, float mix)
        {
            bool fern = mix < Math.Max(0, .75f * hold - .29f * light);
            return new PlantHabitat(light, hold, fern ? PlantSpecies.Fern :
                mix > .88f - .22f * light ? PlantSpecies.Yarrow : PlantSpecies.Grass);
        }

        internal static PlantHabitat Wall(int nx, int nz, float mix)
        {
            float light = .58f + .38f * nz - .1f * nx;
            return new PlantHabitat(light, .76f - .5f * light,
                mix < .82f - .64f * light ? PlantSpecies.Ivy : PlantSpecies.Creeper);
        }

        internal float LightFactor => Species switch
        {
            PlantSpecies.Fern or PlantSpecies.Ivy => 1.18f - .58f * Light,
            PlantSpecies.Birch or PlantSpecies.Yarrow => .44f + .73f * Light,
            _ => .75f + .33f * Light
        };
    }
}
