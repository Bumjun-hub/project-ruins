using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    public sealed class WorldSite : MonoBehaviour
    {
        public Site Placement { get; internal set; }
        public string Id => Placement.Id;
        public DecayState State { get; private set; }
        private DecayModel primary, trim, glass, timber;

        internal bool Bind(int seed)
        {
            var kind = Placement.Kind;
            var material = DecayModel.PrimaryMaterial(kind);
            if (!material.HasValue) return false;
            primary = new DecayModel(seed, Id, material.Value);
            if (kind == SiteKind.Road)
                trim = new DecayModel(seed, Id + "/grate", DecayMaterial.Steel);
            else if (kind is SiteKind.Shop or SiteKind.Apartment or SiteKind.Bench)
                trim = new DecayModel(seed, Id + "/trim", DecayMaterial.PaintedSteel);
            if (kind is SiteKind.Shop or SiteKind.Apartment or SiteKind.Car)
                glass = new DecayModel(seed, Id + "/glass", DecayMaterial.Glass);
            if (kind == SiteKind.Shelter)
                timber = new DecayModel(seed, Id + "/seat", DecayMaterial.Wood);
            return true;
        }

        internal Color EvaluateSurface(double year)
        {
            State = primary.Evaluate(year);
            return new Color((float)State.Wear,
                (float)(trim?.Evaluate(year).Corrosion ?? State.Corrosion),
                (float)(glass?.Evaluate(year).Wear ?? 0),
                (float)(timber?.Evaluate(year).Wear ?? State.Wear));
        }
    }
}
