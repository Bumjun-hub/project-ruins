using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.Editor
{
    // Local +Z faces the road. All dimensions are metres.
    internal static class StreetFurniture
    {
        public static BlockMesh Build(SiteKind kind, bool detail)
        {
            var m = new BlockMesh();
            switch (kind)
            {
                case SiteKind.Bench: Seat(m, detail); break;
                case SiteKind.Shelter: Shelter(m, detail); break;
                case SiteKind.Lamp: Light(m, detail); break;
                case SiteKind.Signal: Signal(m, detail); break;
                case SiteKind.Bin: Bin(m, detail); break;
                default: throw new System.ArgumentOutOfRangeException(nameof(kind));
            }
            return m;
        }

        private static void Seat(BlockMesh m, bool detail)
        {
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float x = sign * .83f;
                m.Box(Shadow, x, .025f, 0, .16f, .05f, .62f);
                m.Box(Slate, x, .22f, 0, .085f, .39f, .12f);
                m.Box(Shadow, x, .39f, 0, .085f, .075f, .62f);
                m.Box(Slate, x, .65f, -.335f, .065f, .58f, .06f);
                if (!detail) continue;
                m.Tube(Shadow, new(x,.43f,.23f), new(x,.68f,.16f), .027f, .027f);
                m.Tube(Shadow, new(x,.68f,.16f), new(x,.68f,-.33f), .028f, .028f);
                for (int k = -1; k <= 1; k += 2)
                    m.Box(Grate, x, .056f, .25f*k, .04f, .012f, .04f);
            }
            if (!detail)
            {
                m.Box(Timber, 0, .458f, 0, 2.2f, .064f, .64f);
                m.Box(Timber, 0, .77f, -.275f, 2.2f, .37f, .06f);
                return;
            }
            for (int i = -2; i <= 2; i++)
                m.Box(Timber, 0, .458f, i*.13f, 2.2f, .064f, .12f);
            for (int i = -1; i <= 1; i++)
            {
                m.Box(Timber, 0, .77f+i*.13f, -.275f, 2.2f, .11f, .06f);
                for (int sign = -1; sign <= 1; sign += 2)
                    m.Box(Grate, sign*.83f, .77f+i*.13f, -.244f, .024f, .024f, .006f);
            }
        }

        private static void Shelter(BlockMesh m, bool detail)
        {
            Seat(m, detail);
            m.Box(Slate, 0, 2.735f, 0, 5.4f, .13f, 2.1f);
            m.Box(Teal, -.63f, 2.627f, .985f, 4.1f, .11f, .095f);
            m.Box(Yellow, 1.26f, 2.626f, 1.037f, .25f, .109f, .012f);
            for (int i = -1; i <= 1; i++)
            {
                float x = i*2.48f;
                m.Box(Shadow, x, 1.33f, -.84f, .12f, 2.66f, .12f);
                if (!detail) continue;
                m.Box(Slate, x, .09f, -.84f, .235f, .18f, .235f);
                m.Box(Shadow, x, 2.61f, 0, .095f, .13f, 1.95f);
                m.Tube(Slate, new(x,2.08f,-.84f), new(x,2.6f,.05f), .05f, .04f);
            }
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(Frosted, side*1.24f, 1.4f, -.84f, 2.38f, 2.32f, .03f);
                if (!detail) continue;
                m.Box(Ivory, side*1.24f, 2.645f, .44f, 1.72f, .06f, .13f);
                m.Box(Cloud, side*1.24f, 1.08f, -.84f, 2.38f, .042f, .04f);
                m.Box(Shadow, side*1.24f, .23f, -.84f, 2.38f, .065f, .07f);
            }
            m.Box(Shadow, -1.84f, 1.5f, -.775f, .91f, 1.34f, .115f);
            m.Box(Ivory, -1.84f, 1.5f, -.71f, .835f, 1.24f, .022f);
            m.Box(Teal, -1.84f, 2.02f, -.688f, .82f, .19f, .01f);
            // High contrast bus pictogram and route 07, read from the pavement.
            m.Box(Teal, 1.97f, 2.460f, .99f, 1.15f, .42f, .09f);
            if (!detail) return;
            m.Box(Ivory, 2.29f, 2.47f, 1.037f, .23f, .25f, .008f);
            m.Box(Teal, 2.29f, 2.496f, 1.043f, .185f, .12f, .008f);
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Ivory, 2.29f+s*.076f, 2.332f, 1.038f, .041f, .04f, .008f);
                m.Box(Teal, 2.29f+s*.073f, 2.386f, 1.043f, .036f, .026f, .008f);
                m.Box(Ivory, 1.94f+s*.076f, 2.460f, 1.039f, .039f, .238f, .009f);
                m.Box(Ivory, 1.94f, 2.46f+s*.112f, 1.039f, .12f, .035f, .009f);
            }
            m.Box(Ivory, 1.687f, 2.572f, 1.039f, .184f, .035f, .009f);
            m.Box(Ivory, 1.657f, 2.450f, 1.039f, .04f, .236f, .009f, tilt:21);
            // Two schematic bus routes and the transfer marker, no borrowed signage.
            for (int i = 0; i < 6; i++)
            {
                float y = 1.82f - .157f*i;
                m.Box(Slate, -1.73f, y, -.685f, i%2==0 ? .45f : .32f, .024f, .012f);
                m.Box(Shadow, -2.1f, y, -.68f, .065f, .065f, .018f);
            }
            m.Box(Rust, -2.1f, 1.43f, -.69f, .026f, .79f, .014f);
            m.Box(Teal, -2.04f, 1.25f, -.69f, .022f, .44f, .014f);
            m.Box(Yellow, -2.07f, 1.35f, -.665f, .13f, .061f, .014f);
            for (int i = -4; i <= 4; i++)
                m.Box(Grate, i*.55f, 2.817f, 0, .03f, .034f, 2.05f);
        }

        private static void Light(BlockMesh m, bool detail)
        {
            int n = detail ? 16 : 6;
            m.Box(Shadow, 0, .045f, -.45f, .4f, .09f, .4f);
            m.Tube(Slate, new(0,.07f,-.45f), new(0,6.72f,-.45f), .108f,.056f,n);
            m.Tube(Slate, new(0,6.69f,-.45f), new(0,7,.02f), .061f,.046f,n);
            m.Box(Shadow, 0, 7, .31f, .34f, .12f, .68f);
            m.Box(Ivory, 0, 6.926f, .31f, .286f, .04f, .58f);
            if (!detail) return;
            m.Tube(Shadow, new(0,.085f,-.45f), new(0,.86f,-.45f), .155f,.132f,n);
            m.Tube(Slate, new(0,.86f,-.45f), new(0,.91f,-.45f), .134f,.101f,n);
            m.Box(Grate, 0, .45f, -.311f, .124f, .42f, .032f);
            for (int i = -3; i <= 3; i++)
                m.Box(Grate, 0, 7.074f, .31f+i*.071f, .23f, .028f, .024f);
            for (int i = -1; i <= 1; i += 2)
            for (int j = -1; j <= 1; j += 2)
                m.Box(Slate, i*.15f,.11f,-.45f+j*.15f,.047f,.04f,.047f);
        }

        private static void Signal(BlockMesh m, bool detail)
        {
            m.Box(Shadow, 0,.07f,0,.46f,.14f,.46f);
            m.Tube(Slate, new(0,.14f,-.105f), new(0,3.5f,-.105f), .106f,.07f,detail ? 16 : 6);
            m.Box(Shadow, 0,3.8f,-.21f,.5f,1.38f,.24f);
            m.Box(Yellow, 0,1.2f,-.105f,.19f,.31f,.19f);
            for (int i = 0; i < 3; i++)
            {
                float y = 4.22f - i*.42f;
                var color = i == 0 ? Red : i == 2 ? Green : Slate;
                if (!detail) { m.Box(color,0,y,-.066f,.26f,.26f,.06f); continue; }
                m.Round(color, new(0,y,-.066f), new(.145f,.145f,.045f), true);
                for (int j = 0; j < 12; j++)
                {
                    Vector3 Rim(int k, float z)
                    {
                        float angle = k * Mathf.PI / 12;
                        return new Vector3(.183f*Mathf.Cos(angle), y+.183f*Mathf.Sin(angle), z);
                    }
                    Vector3 a=Rim(j,-.095f), b=Rim(j+1,-.095f), c=Rim(j+1,.33f), d=Rim(j,.33f);
                    m.Quad(Shadow,a,b,c,d);
                    m.Quad(Shadow,d,c,b,a);
                }
            }
            if (!detail) return;
            m.Box(Grate,0,1.19f,.015f,.18f,.28f,.09f);
            m.Round(Yellow,new(0,1.2f,.066f),new(.055f,.055f,.018f),true);
            m.Box(Slate,0,3.05f,-.11f,.22f,.16f,.21f);
        }

        private static void Bin(BlockMesh m, bool detail)
        {
            m.Box(Shadow,0,.05f,0,.55f,.1f,.55f);
            m.Box(Slate,0,.42f,0,.58f,.72f,.58f);
            m.Box(Shadow,0,.855f,0,.49f,.19f,.49f);
            m.Box(Yellow,0,.772f,0,.613f,.035f,.613f);
            m.Box(Shadow,0,.995f,0,.66f,.09f,.66f);
            if (!detail) return;
            for (int i = -4; i <= 4; i++)
            for (int s = -1; s <= 1; s += 2)
            {
                m.Box(Grate,i*.064f,.42f,s*.3f,.043f,.65f,.022f);
                m.Box(Grate,s*.3f,.42f,i*.064f,.022f,.65f,.043f);
            }
            for (int x = -1; x <= 1; x += 2)
            for (int z = -1; z <= 1; z += 2)
                m.Box(Slate,x*.272f,.87f,z*.272f,.06f,.19f,.06f);
            m.Box(Slate,0,1.054f,0,.53f,.028f,.53f);
        }
    }
}
