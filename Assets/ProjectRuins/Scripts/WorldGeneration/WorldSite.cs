using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    public sealed class WorldSite : MonoBehaviour
    {
        public Site Placement { get; internal set; }
        public string Id => Placement.Id;
    }
}
