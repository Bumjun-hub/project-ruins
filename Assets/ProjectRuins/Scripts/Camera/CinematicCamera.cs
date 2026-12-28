using System;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ProjectRuins.Cinematics
{
    public interface IFrameWriter : IDisposable
    {
        void Write(Camera camera, int frame);
        string Complete();
    }

    public enum NavigationMode { Fixed, Free, Drone }

    public sealed class CinematicCamera
    {
        // The editor registers its encoder. A player only needs the real-time preview.
        public static Func<IntersectionWorld, TimelapseShot, FilmEffects, IFrameWriter> OpenWriter { get; set; }
        private readonly IntersectionWorld world;
        private readonly Camera camera;
        private readonly SimulationClock clock;
        private TimelapseShot shot;
        private Pose anchor;
        private double year, rate, elapsed;
        private int seed, frame;
        private DecayEnvironment climate;
        private bool resume;
        private IFrameWriter writer;
        private FilmEffects effects;
        public bool NorthRoute { get; private set; }
        public NavigationMode Mode { get; private set; }
        public bool Running { get; private set; }
        public string Result { get; private set; }

        public CinematicCamera(IntersectionWorld world, Camera camera)
        {
            this.camera = camera;
            this.world = world;
            clock = world.Clock;
        }

        public void Select(NavigationMode mode)
        {
            if (Running) return;
            if (NorthRoute)
            {
                NorthRoute = false;
                world.CloseNorth();
                var p = world.transform.InverseTransformPoint(camera.transform.position);
                if (p.z > 39) camera.transform.position = world.transform.TransformPoint(p.x, p.y, 39);
            }
            Mode = mode;
            if (mode == NavigationMode.Drone)
                SetPose(ToCity(new Pose(new Vector3(0, 30, -19), Quaternion.Euler(55, 0, 0))));
        }

        public void SelectNorth()
        {
            if (Running) return;
            var start = new Pose(new Vector3(2, 1.68f, 33), Quaternion.identity);
            world.ObserveNorth(start.position);
            if (world.NorthRoad == null) return;
            Mode = NavigationMode.Free;
            NorthRoute = true;
            SetPose(ToCity(start));
        }

        private Pose ToCity(Pose local)
        {
            var root = world.transform;
            if (root.localToWorldMatrix == Matrix4x4.identity) return local;
            return new Pose(root.TransformPoint(local.position), root.rotation * local.rotation);
        }

        public void Move(Vector3 movement, Vector2 look, float distance)
        {
            if (Running || Mode == NavigationMode.Fixed || !camera) return;
            if (!float.IsFinite(distance) || distance < 0) throw new ArgumentOutOfRangeException(nameof(distance));
            var root = world.transform;
            var local = new Pose(root.InverseTransformPoint(camera.transform.position),
                Quaternion.Inverse(root.rotation) * camera.transform.rotation);
            var pose = Fly(local, Mode, movement, look, distance, NorthRoute);
            if (NorthRoute) world.ObserveNorth(pose.position);
            SetPose(ToCity(pose));
        }

        public void Navigate(float seconds)
        {
            if (Running || Mode == NavigationMode.Fixed || !camera || !Application.isFocused) return;
            if (ReadFlight(seconds, out var move, out var look, out var distance)) Move(move, look, distance);
        }

        internal static bool ReadFlight(float seconds, out Vector3 move, out Vector2 look, out float distance)
        {
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            move = Vector3.zero;
            if (keys != null)
            {
                move.x = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
                move.y = (keys.eKey.isPressed ? 1 : 0) - (keys.qKey.isPressed ? 1 : 0);
                move.z = (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0);
            }
            look = mouse != null && mouse.rightButton.isPressed ? mouse.delta.ReadValue() : Vector2.zero;
            float speed = keys != null && keys.shiftKey.isPressed ? 14 : 5;
            distance = speed * Mathf.Min(seconds, .1f);
            return move != Vector3.zero || look != Vector2.zero;
        }

        public static Pose Fly(Pose pose, NavigationMode mode, Vector3 movement, Vector2 look, float distance, bool northRoute = false)
        {
            if (mode == NavigationMode.Fixed) return pose;
            bool drone = mode == NavigationMode.Drone;
            Vector3 angles = pose.rotation.eulerAngles;
            float pitch = Mathf.DeltaAngle(0, angles.x) - look.y * .14f;
            float yaw = angles.y + look.x * .14f;
            Quaternion rotation = Quaternion.Euler(Mathf.Clamp(pitch, drone ? 30 : -85, 85), yaw, 0);
            Quaternion heading = drone ? Quaternion.Euler(0, yaw, 0) : rotation;
            Vector3 delta = heading * new Vector3(movement.x, 0, movement.z) + Vector3.up * movement.y;
            Vector3 p = pose.position + Vector3.ClampMagnitude(delta, 1) * distance;
            p.x = Mathf.Clamp(p.x, -39, 39);
            var port = CityPlan.Intersection[Heading.North];
            float side = port.Width / 2 + port.WalkWidth - .25f;
            bool onApproach = northRoute && (pose.position.z > 39 || Mathf.Abs(p.x) <= side);
            p.z = Mathf.Clamp(p.z, -39, onApproach ? port.Z + CityPlan.NeighborhoodLength - .25f : 39);
            if (northRoute && pose.position.z >= port.Z && Mathf.Abs(pose.position.x) > side)
                p.z = Mathf.Max(port.Z + .25f, p.z);
            if (p.z > 39)
            {
                float extent = p.z >= port.Z ? CityPlan.NeighborhoodHalfWidth - .25f : side;
                p.x = Mathf.Clamp(p.x, -extent, extent);
            }
            p.y = Mathf.Clamp(p.y, drone ? 27 : .7f, 48);
            return new Pose(p, rotation);
        }

        public void Begin(TimelapseShot take, bool export, FilmOptions options = FilmOptions.Standard)
        {
            if (Running || !camera || take.FrameCount < 2) throw new InvalidOperationException("Invalid shot state.");
            if (export && OpenWriter == null) throw new NotSupportedException("No encoder registered.");
            shot = take;
            anchor = new Pose(camera.transform.position, camera.transform.rotation);
            seed = world.Seed;
            climate = world.Climate;
            year = clock.Year;
            resume = clock.IsPlaying;
            rate = clock.YearsPerSecond;
            var years = new double[take.FrameCount];
            for (int i = 0; i < years.Length; i++) years[i] = take.Sample(i, anchor).year;
            if (take.Path == ShotPath.Hold) options &= ~FilmOptions.Shake;
            effects = new FilmEffects(world, camera, years, take.BuildingId, options, !export);
            try
            {
                writer = export ? OpenWriter(world, take, effects) ??
                    throw new InvalidOperationException("Missing frame writer.") : null;
            }
            catch
            {
                effects.Dispose();
                effects = null;
                throw;
            }
            elapsed = 0;
            frame = 0;
            Result = null;
            Running = true;
            clock.Pause();
        }

        public void Tick(double delta)
        {
            if (!Running) return;
            if (!camera || seed != world.Seed || !climate.Equals(world.Climate) || clock.IsPlaying)
            {
                Stop();
                return;
            }

            try
            {
                if (frame >= shot.FrameCount)
                {
                    Result = writer?.Complete();
                    Stop();
                    return;
                }
                var sample = shot.Sample(frame, anchor);
                // Hold anchors are already world-space. All authored paths use region coordinates.
                var pose = shot.Path == ShotPath.Hold ? anchor : ToCity(sample.pose);
                if (NorthRoute) world.ObserveNorth(world.transform.InverseTransformPoint(pose.position));
                clock.Seek(sample.year);
                SetPose(effects.Apply(pose, frame));
                if (writer != null)
                {
                    writer.Write(camera, frame);
                    frame++;
                }
                else
                {
                    // Always present the last pose once, even if a slow frame spans the endpoint.
                    elapsed += delta;
                    frame = frame == shot.FrameCount - 1 ? shot.FrameCount :
                        Math.Min(shot.FrameCount - 1, (int)(elapsed * TimelapseShot.Fps));
                }
            }
            catch
            {
                Stop();
                throw;
            }
        }

        public void Stop()
        {
            if (!Running) return;
            Running = false;
            try { writer?.Dispose(); }
            finally
            {
                writer = null;
                effects.Dispose();
                effects = null;
                if (NorthRoute) world.ObserveNorth(world.transform.InverseTransformPoint(anchor.position));
                if (camera) SetPose(anchor);
                clock.Pause();
                clock.SetRate(rate);
                clock.Seek(year);
                if (resume) clock.Play();
            }
        }

        private void SetPose(Pose pose) => camera.transform.SetPositionAndRotation(pose.position, pose.rotation);
    }
}
