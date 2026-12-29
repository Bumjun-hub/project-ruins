using System;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.Cinematics
{
    public enum GardenView { Street, Yard, Door, Roof }

    // The two cuts share the inspection marks but give the narrow frame more breathing room.
    public readonly struct NeighborhoodShot
    {
        public const int Fps = TimelapseShot.Fps;
        public readonly bool Portrait;
        private readonly GardenLot lot;
        public int Frames => (Portrait ? 15 : 30) * Fps;
        public float Fov => Portrait ? 76 : 54;

        public NeighborhoodShot(GardenLot lot, bool portrait)
        {
            if (lot.Id != "E-2") throw new ArgumentException("Expected E-2.", nameof(lot));
            this.lot = lot;
            Portrait = portrait;
        }

        public Pose Mark(GardenView view, float slide = 0)
        {
            var center = new Vector3(lot.X, IntersectionPlan.CurbHeight, lot.Z);
            float side = -Mathf.Sign(lot.TreeZ);
            Vector3 from, target;
            switch (view)
            {
                case GardenView.Street:
                    from = Portrait ? new Vector3(2, 8, -28) : new Vector3(-5, 7, -27);
                    from += new Vector3(2, -2, 6) * slide;
                    target = Portrait ? new Vector3(13, 2.5f, -6) : new Vector3(13, 2.5f, -4);
                    break;
                case GardenView.Yard:
                    from = new Vector3(lot.X-7.2f, 1.37f, lot.Z+side*(1.35f+.42f*slide));
                    target = new Vector3(lot.X-5.28f, .96f, lot.Z+side*3.35f);
                    break;
                case GardenView.Door:
                    from = center + new Vector3(Portrait ? -9.6f : -8.57f, 1.73f, slide);
                    target = center + new Vector3(-4, 1.7f, 0);
                    break;
                case GardenView.Roof:
                    from = center + new Vector3(-4.55f+slide, lot.Eaves+8.5f, -2.48f-slide);
                    target = center + new Vector3(0, lot.Eaves+.72f, 0);
                    break;
                default: throw new ArgumentOutOfRangeException(nameof(view));
            }
            return new Pose(from, Quaternion.LookRotation(target-from));
        }

        public (double year, Pose pose) Sample(int frame)
        {
            if ((uint)frame >= Frames) throw new ArgumentOutOfRangeException(nameof(frame));
            int second = Portrait ? Fps / 2 : Fps;
            var shot = this;
            (double, Pose) Cut(int start, int end, int first, int last, GardenView view)
            {
                double u = (frame-start*second) / (double)((end-start)*second-1);
                float slide = Mathf.SmoothStep(0, 1, (float)u);
                if (view == GardenView.Street && start > 0) { slide = 1-slide; u *= u; }
                else if (view != GardenView.Street) slide = slide*2-1;
                return (first + (last-first)*u, shot.Mark(view, slide));
            }
            if (frame < 5*second) return Cut(0, 5, 0, 8, GardenView.Street);
            if (frame < 10*second) return Cut(5, 10, 8, 25, GardenView.Yard);
            if (frame < 16*second) return Cut(10, 16, 25, 58, GardenView.Door);
            if (frame < 23*second) return Cut(16, 23, 58, 110, GardenView.Roof);
            return Cut(23, 30, 110, 1000, GardenView.Street);
        }
    }
}
