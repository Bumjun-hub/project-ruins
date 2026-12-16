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
        public static Func<IntersectionWorld, TimelapseShot, Pose, IFrameWriter> OpenWriter { get; set; }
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
            Mode = mode;
            if (mode == NavigationMode.Drone)
                camera.transform.SetPositionAndRotation(new Vector3(0, 30, -19), Quaternion.Euler(55, 0, 0));
        }

        public void Navigate(float seconds)
        {
            if (Running || Mode == NavigationMode.Fixed || !camera || !Application.isFocused) return;
            var keys = Keyboard.current;
            var mouse = Mouse.current;
            Vector3 move = Vector3.zero;
            if (keys != null)
            {
                move.x = (keys.dKey.isPressed ? 1 : 0) - (keys.aKey.isPressed ? 1 : 0);
                move.y = (keys.eKey.isPressed ? 1 : 0) - (keys.qKey.isPressed ? 1 : 0);
                move.z = (keys.wKey.isPressed ? 1 : 0) - (keys.sKey.isPressed ? 1 : 0);
            }
            Vector2 look = mouse != null && mouse.rightButton.isPressed ? mouse.delta.ReadValue() : Vector2.zero;
            if (move == Vector3.zero && look == Vector2.zero) return;
            float speed = keys != null && keys.shiftKey.isPressed ? 14 : 5;
            var pose = Fly(new Pose(camera.transform.position, camera.transform.rotation),
                Mode, move, look, speed * Mathf.Min(seconds, .1f));
            SetPose(pose);
        }

        public static Pose Fly(Pose pose, NavigationMode mode, Vector3 movement, Vector2 look, float distance)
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
            p.z = Mathf.Clamp(p.z, -39, 39);
            p.y = Mathf.Clamp(p.y, drone ? 27 : .7f, 48);
            return new Pose(p, rotation);
        }

        public void Begin(TimelapseShot take, bool export)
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
            writer = export ? OpenWriter(world, take, anchor) : null;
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
                clock.Seek(sample.year);
                SetPose(sample.pose);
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
