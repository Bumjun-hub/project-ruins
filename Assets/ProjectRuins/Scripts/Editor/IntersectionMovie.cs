using System;
using System.IO;
using ProjectRuins.Cinematics;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor;
using UnityEditor.Media;
using UnityEngine;

namespace ProjectRuins.Editor
{
    // Capture the camera alone. UI Toolkit draws the HUD on a separate screen panel.
    [InitializeOnLoad]
    internal sealed class IntersectionMovie : IFrameWriter
    {
        public const int Width = 1920, Height = 1080;
        private readonly string directory;
        private readonly RenderTexture target;
        private readonly Texture2D pixels;
        private MediaEncoder encoder;
        private StreamWriter log, regions;
        private readonly IntersectionWorld host;
        private bool published;

        static IntersectionMovie()
        {
            CinematicCamera.OpenWriter = (world, shot, anchor) => new IntersectionMovie(world, shot, anchor);
        }

        private IntersectionMovie(IntersectionWorld world, TimelapseShot shot, Pose anchor)
        {
            host = world;
            string root = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Recordings"));
            directory = Path.Combine(root, $"EP01-{world.Seed}-{shot.Path}-{DateTime.Now:yyyyMMdd-HHmmss}-{Guid.NewGuid():N}");
            Directory.CreateDirectory(directory);
            try
            {
                log = new StreamWriter(Path.Combine(directory, "frames.csv"));
                var c = world.Climate;
                log.WriteLine(FormattableString.Invariant($"# EP01 v{TimelapseShot.Version},seed={world.Seed},heat={c.Heat:R},humidity={c.Humidity:R},rain={c.Rain:R},wind={c.Wind:R},path={shot.Path},building={shot.BuildingId},years={shot.Years},seconds={shot.Seconds},fps={TimelapseShot.Fps}"));
                log.WriteLine("frame,year,x,y,z,qx,qy,qz,qw,fov,rgbaHash");
                regions = new StreamWriter(Path.Combine(directory, "regions.csv"));
                regions.WriteLine("frame,region,version,seed,year,heat,humidity,rain,wind,localX,localY,localZ,qx,qy,qz,qw");
                target = new RenderTexture(Width, Height, 24, RenderTextureFormat.ARGB32);
                pixels = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
                var track = new VideoTrackAttributes
                {
                    width = Width, height = Height, frameRate = new MediaRational(TimelapseShot.Fps),
                    includeAlpha = false, bitRateMode = VideoBitrateMode.High
                };
                encoder = new MediaEncoder(Path.Combine(directory, "partial.mp4"), track);
                this.shot = shot;
                this.anchor = anchor;
            }
            catch
            {
                Dispose();
                throw;
            }
        }

        private readonly TimelapseShot shot;
        private readonly Pose anchor;

        public void Write(Camera camera, int frame)
        {
            var previous = camera.targetTexture;
            var active = RenderTexture.active;
            try
            {
                camera.targetTexture = target;
                camera.Render();
                RenderTexture.active = target;
                pixels.ReadPixels(new Rect(0, 0, Width, Height), 0, 0, false);
                if (!encoder.AddFrame(pixels)) throw new IOException("MP4 frame encoding failed.");
                var p = camera.transform.position;
                var q = camera.transform.rotation;
                var hash = Hash128.Compute(pixels.GetRawTextureData<byte>());
                double year = shot.Sample(frame, anchor).year;
                log.WriteLine(FormattableString.Invariant($"{frame},{year:R},{p.x:R},{p.y:R},{p.z:R},{q.x:R},{q.y:R},{q.z:R},{q.w:R},{camera.fieldOfView:R},{hash}"));
                var link = host.NorthRoad;
                var eye = host.transform.InverseTransformPoint(p);
                bool inside = link != null && CityPlan.InsideTrial(eye.x, eye.z);
                var area = inside ? CityPlan.NorthTrial : CityPlan.Intersection;
                var root = inside ? link.Root : host.transform;
                var local = root.InverseTransformPoint(p);
                var rotation = Quaternion.Inverse(root.rotation) * q;
                var c = host.Climate;
                regions.WriteLine(FormattableString.Invariant($"{frame},{area.Id},{area.Version},{area.SeedFor(host.Seed)},{year:R},{c.Heat:R},{c.Humidity:R},{c.Rain:R},{c.Wind:R},{local.x:R},{local.y:R},{local.z:R},{rotation.x:R},{rotation.y:R},{rotation.z:R},{rotation.w:R}"));
            }
            finally
            {
                RenderTexture.active = active;
                camera.targetTexture = previous;
            }
        }

        public string Complete()
        {
            CloseEncoder();
            string output = Path.Combine(directory, "timelapse.mp4");
            File.Move(Path.Combine(directory, "partial.mp4"), output);
            published = true;
            Debug.Log("[Ruins] " + output);
            return output;
        }

        private void CloseEncoder()
        {
            var current = encoder;
            encoder = null;
            current?.Dispose();
        }

        public void Dispose()
        {
            try { CloseEncoder(); }
            finally
            {
                if (target) { target.Release(); UnityEngine.Object.Destroy(target); }
                if (pixels) UnityEngine.Object.Destroy(pixels);
                log?.Dispose();
                log = null;
                regions?.Dispose();
                regions = null;
                if (!published) Debug.Log("[Ruins] Incomplete take: " + directory);
            }
        }
    }
}
