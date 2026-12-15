using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.Core
{
    [DisallowMultipleComponent]
    public sealed class SimulationDriver : MonoBehaviour
    {
        public SimulationClock Clock { get; } = new SimulationClock();

        private void Update()
        {
            if (Clock.IsPlaying)
                Clock.Advance(Time.unscaledDeltaTime);
        }
    }
}
