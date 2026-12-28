using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    // A temporary, synchronously prepared neighbour. The adjoining block meshes already
    // own both sidewalks. They stay visible and contribute only one set of surfaces.
    public sealed class NorthRoadView
    {
        private readonly GameObject cap;
        private readonly DecayModel asphalt;
        private Mesh roadMesh, tailMesh;
        public Transform Root { get; private set; }
        public int Seed { get; }
        public DecayState State { get; private set; }

        internal NorthRoadView(GameObject cap, int citySeed)
        {
            this.cap = cap;
            Seed = CityPlan.NorthTrial.SeedFor(citySeed);
            asphalt = new DecayModel(Seed, CityPlan.NorthTrial[Heading.South].RoadId, DecayMaterial.Asphalt);
        }

        internal void Prepare(Material[] palette, int slot, int capSlot)
        {
            CityPlan.Validate(CityPlan.Intersection, CityPlan.NorthTrial);
            var port = CityPlan.Intersection[Heading.North];
            float centre = CityPlan.TrialCentre;
            CityPlan.NorthTrial[Heading.South].Placed(0, 0, centre, 0).RequireMate(port);
            Root = new GameObject(CityPlan.NorthTrial.Id) { hideFlags = HideFlags.DontSave }.transform;
            Root.gameObject.SetActive(false);
            Root.SetParent(cap.transform.parent, false);
            Root.localPosition = new Vector3(port.X, port.Y, centre);
            float half = CityPlan.TrialLength / 2;
            roadMesh = Strip("approach", -half, half, slot);
            // A region has its own wear rate, but both joints meet the parent road exactly.
            var seam = roadMesh.vertices;
            for (int i = 0; i < seam.Length; i++) seam[i] = new Vector3(seam[i].x, half, capSlot);
            roadMesh.SetUVs(0, seam);
            tailMesh = Strip("distant road", half, StreetHorizon.End - centre, capSlot);
            // The crossing test also supplies the previously visual-only approach with walkable surfaces.
            Ground(0, CityPlan.TrialLength);
            float run = port.Z - port.Width / 2;
            Ground(-half - run / 2, run);

            Mesh Strip(string label, float start, float end, int surface)
            {
                var builder = new BlockMesh();
                StreetHorizon.Avenue(builder, start, end, centre);
                var go = new GameObject(label) { hideFlags = HideFlags.DontSave };
                go.transform.SetParent(Root, false);
                go.transform.localRotation = cap.transform.localRotation;
                var mesh = builder.Finish(label, palette, surface, out var materials);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                go.AddComponent<MeshRenderer>().sharedMaterials = materials;
                return mesh;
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
            State = asphalt.Evaluate(year, climate);
            return new Color((float)State.Wear, 0, (float)State.Wear, (float)State.Wear);
        }

        internal void Show()
        {
            cap.SetActive(false);
            Root.gameObject.SetActive(true);
        }

        internal void Release()
        {
            if (Root)
            {
                Root.gameObject.SetActive(false);
                IntersectionWorld.Release(Root.gameObject);
            }
            if (cap) cap.SetActive(true);
            if (roadMesh) IntersectionWorld.Release(roadMesh);
            if (tailMesh) IntersectionWorld.Release(tailMesh);
        }
    }
}
