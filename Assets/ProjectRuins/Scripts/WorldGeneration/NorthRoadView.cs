using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    // Shared EP.02 view. Connected mode borrows the intersection's pavements and palette.
    public sealed class NorthRoadView
    {
        private readonly GameObject cap;
        private readonly DecayModel asphalt;
        private readonly List<Mesh> owned = new();
        private readonly List<GameObject> infill;
        private readonly GardenLot[] lots;
        private readonly Transform[] gardens;
        private readonly HouseDamageView[] houses;
        public HouseDamage DamageAt(int index) => houses[index].State;
        private VegetationView vegetation;
        public int Herbs => vegetation?.Weeds ?? 0;
        public int VineSections => vegetation?.Vines ?? 0;
        public int Saplings => vegetation?.Saplings ?? 0;
        public IReadOnlyList<GardenLot> Lots => lots;
        public Transform Root { get; private set; }
        public int Seed { get; }
        public DecayState State { get; private set; }

        internal NorthRoadView(int citySeed, GameObject cap = null, List<GameObject> infill = null)
        {
            this.cap = cap;
            this.infill = infill;
            Seed = CityPlan.Neighborhood.SeedFor(citySeed);
            lots = NeighborhoodPlan.Generate(Seed);
            gardens = new Transform[lots.Length];
            houses = new HouseDamageView[lots.Length];
            asphalt = new DecayModel(Seed, CityPlan.Neighborhood[Heading.South].RoadId, DecayMaterial.Asphalt);
        }

        internal void Prepare(Transform parent, Material[] palette, int slot, int capSlot)
        {
            CityPlan.Validate(CityPlan.Intersection, CityPlan.Neighborhood);
            var port = CityPlan.Intersection[Heading.North];
            float centre = CityPlan.NeighborhoodCentre;
            CityPlan.Neighborhood[Heading.South].Placed(0, 0, centre, 0).RequireMate(port);
            Root = new GameObject(CityPlan.Neighborhood.Id) { hideFlags = HideFlags.DontSave }.transform;
            Root.gameObject.SetActive(false);
            Root.SetParent(parent, false);
            if (cap) Root.localPosition = new Vector3(port.X, port.Y, centre);
            float half = CityPlan.NeighborhoodLength / 2;
            var roadMesh = Strip("approach", -half, half, slot);
            // A region has its own wear rate, but both joints meet the parent road exactly.
            var seam = roadMesh.vertices;
            for (int i = 0; i < seam.Length; i++) seam[i] = new Vector3(seam[i].x, half, capSlot);
            roadMesh.SetUVs(0, seam);
            Strip("distant road", half, StreetHorizon.End - centre, capSlot);
            Ground(0, CityPlan.NeighborhoodLength);
            if (cap)
            {
                float run = port.Z - port.Width / 2;
                Ground(-half - run / 2, run);
            }
            else
            {
                foreach (int side in new[] { -1, 1 })
                {
                    var ground = new BlockMesh();
                    ground.Box(Paint.Paving, side*38,.05f,0,60,.2f,100);
                    ground.Box(Paint.Curb, side*8.14f,.15f,0,.28f,.024f,100);
                    for (int row = 0; row < 10; row++)
                        ground.DistantTree(Seed ^ (row*31),new Vector3(side*31,.15f,row*8-36));
                    Add(ground, side < 0 ? "West walk" : "East walk", slot);
                    Add(GardenHouse.Horizon(side, Seed), side < 0 ? "South backdrop" : "North backdrop", slot);
                }
                Strip("southern approach", -50, -half, slot);
            }
            for (int i = 0; i < lots.Length; i++)
            {
                var lot = lots[i];
                var house = new GardenHouse(lot);
                var parcel = Add(house.Shell, lot.Id, slot);
                parcel.localPosition = new Vector3(lot.X, port.Curb, lot.Z);
                if (lot.X < 0) parcel.localRotation = Quaternion.Euler(0,180,0);
                houses[i] = new HouseDamageView(lot, house, (builder, label) =>
                {
                    var part = Add(builder, label, slot);
                    part.SetParent(parcel, false);
                    return part;
                });
                var tree = new BlockMesh();
                tree.DistantTree(lot.Variant, Vector3.zero);
                var canopy = Add(tree, lot.Id + " garden", slot);
                canopy.SetParent(parcel, false);
                canopy.localPosition = new Vector3(-Mathf.Abs(lot.X)+14,.05f, lot.TreeZ);
                gardens[i] = canopy;
            }

            vegetation = new VegetationView(Root, GardenVegetation.Build(lots));

            Mesh Strip(string label, float start, float end, int surface)
            {
                var builder = new BlockMesh();
                StreetHorizon.Avenue(builder, start, end, centre);
                var strip = Add(builder, label, surface);
                strip.localRotation = Quaternion.Euler(0, -90, 0);
                return strip.GetComponent<MeshFilter>().sharedMesh;
            }

            Transform Add(BlockMesh builder, string label, int surface)
            {
                var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(Root, false);
                var mesh = builder.Finish(label, palette, surface, out var materials);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;
                owned.Add(mesh);
                return go.transform;
            }

            void Ground(float z, float length)
            {
                Box(0, 0, port.Width);
                float side = (port.Width + port.WalkWidth) / 2;
                Box(-side, port.Curb, port.WalkWidth);
                Box(side, port.Curb, port.WalkWidth);
                void Box(float x, float height, float width)
                {
                    var box = Root.gameObject.AddComponent<BoxCollider>();
                    box.size = new Vector3(width, .2f, length);
                    box.center = new Vector3(x, height - .1f, z);
                }
            }
        }

        internal Color Evaluate(double year, DecayEnvironment climate)
        {
            for (int i = 0; i < gardens.Length; i++)
            {
                gardens[i].localScale = Vector3.one * (.45f + 1.23f * lots[i].Growth(year, climate));
                houses[i].Evaluate(year, climate);
            }
            vegetation.Evaluate(year, climate);
            State = asphalt.Evaluate(year, climate);
            return new Color((float)State.Wear, 0, (float)State.Wear, (float)State.Wear);
        }

        internal void Show()
        {
            if (cap) cap.SetActive(false);
            if (infill != null) foreach (var tower in infill) tower.SetActive(false);
            Root.gameObject.SetActive(true);
        }

        internal void Release()
        {
            vegetation?.Dispose();
            vegetation = null;
            if (Root)
            {
                Root.gameObject.SetActive(false);
                IntersectionWorld.Release(Root.gameObject);
            }
            if (cap) cap.SetActive(true);
            if (infill != null) foreach (var tower in infill) if (tower) tower.SetActive(true);
            foreach (var mesh in owned) IntersectionWorld.Release(mesh);
            owned.Clear();
        }
    }
}
