using ProjectRuins.Cinematics;
using ProjectRuins.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectRuins.WorldGeneration
{
    [ExecuteAlways, DisallowMultipleComponent]
    public sealed class NeighborhoodWorld : MonoBehaviour
    {
        [SerializeField] private Material prototype;
        [SerializeField] private Shader streetShader;
        [SerializeField] private Camera eye;
        [SerializeField] private int citySeed = IntersectionPlan.DefaultSeed;
        private readonly CitySession session = new(IntersectionPlan.DefaultSeed);
        private Material[] palette;
        private Texture2D decay;
        public NorthRoadView View { get; private set; }
        public SimulationClock Clock => session.Clock;
        public DecayEnvironment Climate => session.Climate;
        public void SetClimate(DecayEnvironment climate) => session.SetClimate(climate);

        public void Initialize(Material template, Shader surface, Camera camera)
        {
            prototype = template;
            streetShader = surface;
            eye = camera;
            Generate(citySeed);
        }

        private void OnEnable()
        {
            session.ClimateChanged += Refresh;
            Clock.TimeChanged += ApplyYear;
            if (prototype && streetShader) Generate(citySeed);
#if UNITY_EDITOR
            UnityEditor.Undo.undoRedoPerformed += RestoreSeed;
#endif
        }

#if UNITY_EDITOR
        private void RestoreSeed()
        {
            if (prototype && streetShader && session.Seed != citySeed) Generate(citySeed);
        }
#endif

        public void Generate(int seed)
        {
            if (!prototype || !streetShader) throw new System.InvalidOperationException("Missing EP.02 materials.");
            Clear();
            session.SetSeed(seed);
            citySeed = seed;
            decay = new Texture2D(2, 1, TextureFormat.RGBAFloat, false, true)
                { hideFlags = HideFlags.DontSave, filterMode = FilterMode.Point };
            decay.SetPixel(0,0,Color.clear);
            palette = BlockMesh.CreatePalette(prototype, streetShader);
            var grain = Resources.Load<Texture2D>("RuinsSurface");
            foreach (var material in palette)
                if (material.shader == streetShader)
                {
                    material.SetTexture("_SurfaceGrain", grain);
                    material.SetTexture("_DecayMap", decay);
                }
            View = new NorthRoadView(session.Seed);
            View.Prepare(transform, palette, 1, 1);
            Refresh();
            View.Show();
        }

        private void Refresh()
        {
            if (palette == null) return;
            foreach (var material in palette)
                if (material.shader == streetShader)
                    material.SetFloat("_Moisture", (float)ClimateModel.Moisture(Climate));
            ApplyYear(Clock.Year);
        }

        private void ApplyYear(double year)
        {
            if (View == null) return;
            decay.SetPixel(1, 0, View.Evaluate(year, Climate));
            decay.Apply(false);
        }

        public void InspectHouse(bool rooftop)
        {
            if (!eye || View == null) return;
            var lot = View.Lots[3]; // E-2, the second east-side house.
            var center = new Vector3(lot.X, IntersectionPlan.CurbHeight, lot.Z);
            var from = center + (rooftop ? new Vector3(-4.55f,lot.Eaves+8.5f,-2.48f)
                : new Vector3(-8.57f,1.73f,0));
            var target = center + (rooftop ? new Vector3(0,lot.Eaves+.72f,0) : new Vector3(-4,1.7f,0));
            eye.transform.SetPositionAndRotation(transform.TransformPoint(from),
                transform.rotation * Quaternion.LookRotation(target-from));
        }

        public void InspectYard()
        {
            if (!eye || View == null) return;
            var lot = View.Lots[3];
            float side = -Mathf.Sign(lot.TreeZ);
            var from = new Vector3(lot.X-7.2f,1.37f,lot.Z+side*1.35f);
            var target = new Vector3(lot.X-5.28f,.96f,lot.Z+side*3.35f);
            eye.transform.SetPositionAndRotation(transform.TransformPoint(from),
                transform.rotation * Quaternion.LookRotation(target-from));
        }

        private void Update()
        {
            if (!Application.IsPlaying(gameObject) || View == null) return;
            if (Clock.IsPlaying) session.Advance(Time.unscaledDeltaTime);
            if (!Application.isFocused) return;
            var keys = Keyboard.current;
            if (keys != null)
            {
                if (keys.spaceKey.wasPressedThisFrame)
                {
                    if (Clock.IsPlaying) Clock.Pause();
                    else { Clock.SetRate(Clock.Year >= SimulationClock.MaxYear ? -25 : 25); Clock.Play(); }
                }
                if (keys.rKey.wasPressedThisFrame) { Clock.SetRate(-Clock.YearsPerSecond); Clock.Play(); }
                if (keys.homeKey.wasPressedThisFrame) { Clock.Pause(); Clock.Seek(0); }
                if (keys.digit1Key.wasPressedThisFrame) SetClimate(DecayEnvironment.Baseline);
                if (keys.digit2Key.wasPressedThisFrame) SetClimate(ClimateModel.Preset(ClimatePreset.Arid));
                if (keys.digit3Key.wasPressedThisFrame) SetClimate(ClimateModel.Preset(ClimatePreset.Tropical));
                if (keys.digit4Key.wasPressedThisFrame) InspectHouse(false);
                if (keys.digit5Key.wasPressedThisFrame) InspectHouse(true);
                if (keys.digit6Key.wasPressedThisFrame) InspectYard();
            }
            if (!eye || !CinematicCamera.ReadFlight(Time.unscaledDeltaTime, out var move, out var look, out float distance)) return;
            var pose = new Pose(transform.InverseTransformPoint(eye.transform.position),
                Quaternion.Inverse(transform.rotation) * eye.transform.rotation);
            pose = CinematicCamera.Fly(pose, NavigationMode.Free, move, look, distance);
            float edge = CityPlan.NeighborhoodLength / 2 - .25f;
            pose.position.z = Mathf.Clamp(pose.position.z, -edge, edge);
            float side = CityPlan.NeighborhoodHalfWidth - .25f;
            pose.position.x = Mathf.Clamp(pose.position.x, -side, side);
            eye.transform.SetPositionAndRotation(transform.TransformPoint(pose.position), transform.rotation * pose.rotation);
        }

        private void OnDisable()
        {
#if UNITY_EDITOR
            UnityEditor.Undo.undoRedoPerformed -= RestoreSeed;
#endif
            session.ClimateChanged -= Refresh;
            Clock.TimeChanged -= ApplyYear;
            Clear();
        }

        private void Clear()
        {
            View?.Release();
            View = null;
            if (palette != null) foreach (var material in palette) IntersectionWorld.Release(material);
            palette = null;
            if (decay) IntersectionWorld.Release(decay);
            decay = null;
        }
    }
}
