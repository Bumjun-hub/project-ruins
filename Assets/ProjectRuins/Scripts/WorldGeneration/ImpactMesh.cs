using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.WorldGeneration
{
    // One immutable mesh per set of impacts. RuinsImpact evaluates every burst from the same
    // absolute clock as the slabs, including while scrubbing backwards or recording.
    internal sealed partial class ImpactMesh
    {
        private readonly List<Vector3> centres = new();
        private readonly List<Vector4> corners = new(), timing = new(), travel = new();
        private readonly List<int> indices = new();
        private uint state;

        private float Random()
        {
            state = unchecked(state * 1664525u + 1013904223u);
            return (state >> 8) / 16777216f;
        }

        public void Add(CollapseSequence.Fall fall, Vector3 edge, Vector3 contact, Vector3 outward,
            int variant, int level)
        {
            Burst((float)fall.Release, (float)fall.Impact, edge, contact, outward, variant, level, false, fall.Baked);
            if (fall.Baked) Spall((float)fall.Impact, contact, outward, level);
        }

        public void Ground(float time, Vector3 point, Vector3 direction, int variant) =>
            Burst(time, time, point, point, direction, variant, 0, true);

        private void Burst(float release, float impact, Vector3 edge, Vector3 contact, Vector3 outward,
            int variant, int level, bool ground, bool baked = false)
        {
            state = (uint)variant;
            Vector3 along = Vector3.Cross(Vector3.up, outward);
            // Small leaks at the failed joint precede the larger, faster jet at the floor.
            for (int i = ground ? 2 : 0; i < 8; i++)
            {
                bool seam = i < 2;
                float start = (seam ? release : impact) + (Random() - (ground ? 0 : .45f)) * .23f;
                float strength = seam ? .49f : .75f + .055f * level + .36f * Random();
                Vector3 centre = (seam ? edge : contact) + along * (Random() - .5f) * 2.2f;
                if (baked && !seam)
                {
                    start = i == 2 ? impact : Mathf.Max(impact, start);
                    if (i == 2) centre = contact;
                }
                Vector3 drift = outward * (.7f + Random() * 3.1f) + along * (Random() - .5f) * 4.7f;
                if (ground) strength *= .91f;
                bool spilling = !ground && !seam && i % 3 == 0;
                drift.y = ground ? .6f + Random() * 1.7f : seam ? -1.9f : spilling ? -1.4f - Random() * 3.2f : .53f + Random() * 3.6f;
                var motion = new Vector4(drift.x * strength, drift.y, drift.z * strength, seam ? .33f : .28f + .20f * Random());
                var pulse = new Vector4(start, .85f + Random() * 1.25f, strength * (1.35f + Random() * 1.25f), Random());
                int first = centres.Count;
                Vertex(centre, new Vector4(-1,-1,0,0), pulse, motion);
                Vertex(centre, new Vector4(-1, 1,0,0), pulse, motion);
                Vertex(centre, new Vector4( 1, 1,0,0), pulse, motion);
                Vertex(centre, new Vector4( 1,-1,0,0), pulse, motion);
                Triangle(first, 0, 1, 2);
                Triangle(first, 0, 2, 3);
            }

            for (int i = ground ? 3 : 0; i < 11; i++)
            {
                bool seam = i < 3;
                float start = (seam ? release : impact) + Random() * .15f;
                Vector3 centre = (seam ? edge : contact) + along * (Random() - .5f) * 2.35f;
                Vector3 velocity = outward * (.7f + Random() * 2.7f) + along * (Random() - .5f) * 4;
                float life = ground ? .59f : seam ? .84f : .55f + Random() * .45f;
                var motion = new Vector4(velocity.x, ground ? 3.65f : seam ? .9f : 2.3f + Random() * 3, velocity.z, 1);
                var pulse = new Vector4(start, life, .04f + .115f * Random(), Random());
                int first = centres.Count;
                Vertex(centre, new Vector4(-1,-.3f,-.7f,1), pulse, motion);
                Vertex(centre, new Vector4(.9f,-.4f,-.5f,1), pulse, motion);
                Vertex(centre, new Vector4(.2f,-.2f,.8f,1), pulse, motion);
                Vertex(centre, new Vector4(-.2f,.75f,.1f,1), pulse, motion);
                Triangle(first, 0, 1, 2);
                Triangle(first, 0, 2, 3);
                Triangle(first, 1, 0, 3);
                Triangle(first, 2, 1, 3);
            }
        }

        private void Vertex(Vector3 centre, Vector4 corner, Vector4 pulse, Vector4 motion)
        {
            centres.Add(centre);
            corners.Add(corner);
            timing.Add(pulse);
            travel.Add(motion);
        }

        private void Triangle(int first, int a, int b, int c)
        {
            indices.Add(first + a);
            indices.Add(first + b);
            indices.Add(first + c);
        }

        public Mesh Finish()
        {
            var mesh = new Mesh { name = "Slab impacts", hideFlags = HideFlags.DontSave };
            mesh.SetVertices(centres);
            mesh.SetUVs(0, corners);
            mesh.SetUVs(1, timing);
            mesh.SetUVs(2, travel);
            mesh.SetTriangles(indices, 0);
            var bounds = mesh.bounds;
            bounds.Expand(18); // Include billboards at maximum drift beyond the initial contact point.
            mesh.bounds = bounds;
            return mesh;
        }
    }
}
