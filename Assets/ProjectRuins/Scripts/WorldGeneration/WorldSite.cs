using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    public sealed class WorldSite : MonoBehaviour
    {
        public Site Placement { get; internal set; }
        public bool Production { get; internal set; }
        public string Id => Placement.Id;
        public DecayState State { get; private set; }
        public StructurePlan Structure { get; private set; }
        public DamageStage Stage { get; private set; }
        private (Mesh mesh, Material[] materials)[] stages;
        private (Mesh mesh, Material[] materials)[] distantStages;
        private MeshFilter distantFilter;
        private MeshRenderer distantRenderer;
        private CollapseView collapse;
        private MeshFilter filter;
        private MeshRenderer meshRenderer;
        private MeshCollider collision;
        internal GameObject Belongings;
        private (Mesh mesh, Material[] materials) fullPavement, wornPavement;

        internal void PreparePavement(int slot, Material[] palette, System.Collections.Generic.List<Mesh> owned)
        {
            filter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
            fullPavement = (filter.sharedMesh, meshRenderer.sharedMaterials);
            var pavement = new BlockMesh();
            StreetGeometry.Build(pavement, Placement, strippedCycle: true);
            var worn = pavement.Finish(Id + "/locked rim", palette, slot, out var materials);
            owned.Add(worn);
            wornPavement = (worn, materials);
        }

        internal void PrepareDetail(int slot, Material[] palette, System.Collections.Generic.List<Mesh> owned)
        {
            bool tree = Placement.Kind == SiteKind.Tree;
            distantStages = new (Mesh, Material[])[tree ? 1 : (int)DamageStage.PartialCollapse];
            for (int i = 0; i < distantStages.Length; i++)
            {
                var builder = new BlockMesh();
                if (tree) StreetTree.Build(builder, Placement.Variant, distant: true);
                else StreetGeometry.Building(builder, Placement, (DamageStage)i, distant: true);
                var mesh = builder.Finish(Id + "/LOD1/" + (DamageStage)i, palette, slot, out var materials);
                mesh.UploadMeshData(true);
                owned.Add(mesh);
                distantStages[i] = (mesh, materials);
            }
            var far = new GameObject("LOD1") { hideFlags = HideFlags.DontSave };
            far.transform.SetParent(transform, false);
            distantFilter = far.AddComponent<MeshFilter>();
            distantRenderer = far.AddComponent<MeshRenderer>();
            SetDistant(DamageStage.Intact);
            var group = gameObject.AddComponent<LODGroup>();
            group.SetLODs(new[]
            {
                new LOD(tree ? .14f : .29f, new Renderer[] { GetComponent<MeshRenderer>() }),
                new LOD(0, new Renderer[] { distantRenderer })
            });
            BlendDetail(group);
            group.RecalculateBounds();
            Production = true;
        }

        // Distance-driven dithering keeps scrubbing and repeated movie samples independent of wall time.
        internal static void BlendDetail(LODGroup group)
        {
            var levels = group.GetLODs();
            levels[0].fadeTransitionWidth = .14f;
            group.fadeMode = LODFadeMode.CrossFade;
            group.animateCrossFading = false;
            group.SetLODs(levels);
        }

        private void SetDistant(DamageStage stage)
        {
            // The partial shell and final rubble share the exact damaged shell at both distances.
            int index = (int)stage;
            var shape = index < distantStages.Length ? distantStages[index] : stages[index];
            distantFilter.sharedMesh = shape.mesh;
            distantRenderer.sharedMaterials = shape.materials;
        }

        internal void PrepareBuilding(int slot, Material[] palette, System.Collections.Generic.List<Mesh> owned, Material impactMaterial)
        {
            filter = GetComponent<MeshFilter>();
            meshRenderer = GetComponent<MeshRenderer>();
            collision = gameObject.AddComponent<MeshCollider>();
            collision.sharedMesh = filter.sharedMesh;
            stages = new (Mesh, Material[])[(int)DamageStage.Ruins + 1];
            stages[0] = (filter.sharedMesh, meshRenderer.sharedMaterials);
            for (int i = 1; i < stages.Length; i++)
            {
                var builder = new BlockMesh();
                var moving = i == (int)DamageStage.PartialCollapse ? new CollapseView(this) : null;
                StreetGeometry.Building(builder, Placement, (DamageStage)i, moving);
                var mesh = builder.Finish(Id + "/" + (DamageStage)i, palette, slot, out var materials);
                owned.Add(mesh);
                stages[i] = (mesh, materials);
                if (moving != null)
                {
                    collapse = moving;
                    collapse.Build(Placement, StreetGeometry.Wall(Placement.Variant), slot, palette, owned, impactMaterial);
                }
            }
        }

        internal void SetClimate(DecayEnvironment climate)
        {
            if (Structure != null) Structure = Structure.ForClimate(climate);
        }

        internal void KeepColliderMeshes(System.Collections.Generic.HashSet<Mesh> keep)
        {
            foreach (var stage in stages) keep.Add(stage.mesh);
        }

        private void ApplyStructure(double year)
        {
            var next = Structure.Evaluate(year);
            collapse.Evaluate(year - Structure.CollapseYear, next);
            if (next == Stage) return;
            var shape = stages[(int)next];
            filter.sharedMesh = shape.mesh;
            meshRenderer.sharedMaterials = shape.materials;
            collision.sharedMesh = shape.mesh;
            SetDistant(next);
            Stage = next;
        }

        private DecayModel primary, trim, glass, timber;

        internal bool Bind(int seed)
        {
            var kind = Placement.Kind;
            var material = DecayModel.PrimaryMaterial(kind);
            if (!material.HasValue) return false;
            primary = new DecayModel(seed, Id, material.Value);
            if (Placement.Floors > 0) Structure = new StructurePlan(seed, Placement);
            if (kind == SiteKind.Road)
                trim = new DecayModel(seed, Id + "/grate", DecayMaterial.Steel);
            else if (kind is SiteKind.Shop or SiteKind.Apartment or SiteKind.Bench or SiteKind.Pavement)
                trim = new DecayModel(seed, Id + "/trim", DecayMaterial.PaintedSteel);
            if (kind is SiteKind.Shop or SiteKind.Apartment or SiteKind.Car or SiteKind.Shelter)
                glass = new DecayModel(seed, Id + "/glass", DecayMaterial.Glass);
            if (kind == SiteKind.Shelter)
                timber = new DecayModel(seed, Id + "/seat", DecayMaterial.Wood);
            return true;
        }

        internal Color EvaluateSurface(double year, DecayEnvironment climate)
        {
            if (Structure != null) ApplyStructure(year);
            State = primary.Evaluate(year, climate);
            if (Placement.Kind == SiteKind.Pavement)
            {
                var shape = year * ClimateModel.RustRate(climate) >= 61 + Placement.Variant % 47
                    ? wornPavement : fullPavement;
                if (filter.sharedMesh != shape.mesh)
                {
                    filter.sharedMesh = shape.mesh;
                    meshRenderer.sharedMaterials = shape.materials;
                }
            }
            if (Belongings)
            {
                bool visible = year * ClimateModel.WearRate(climate) < 3 + Placement.Variant % 12;
                if (visible != Belongings.activeSelf) Belongings.SetActive(visible);
            }
            return new Color((float)State.Wear,
                (float)(trim?.Evaluate(year, climate).Corrosion ?? State.Corrosion),
                (float)(glass?.Evaluate(year, climate).Wear ?? 0),
                (float)(timber?.Evaluate(year, climate).Wear ?? State.Wear));
        }
    }
}
