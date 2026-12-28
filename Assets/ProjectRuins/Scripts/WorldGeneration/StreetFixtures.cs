using System.Collections.Generic;
using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    // Local +Y is up. The pavement owns all fixed metalwork, including the bicycle.
    internal static class StreetFixtures
    {
        public static void Build(BlockMesh m, CornerFixture item, bool stripped)
        {
            int variant = item.Variant;
            switch (item.Kind)
            {
                case FixtureKind.Bollard:
                    m.Box(Grate, 0,.025f,0, .21f,.05f,.21f);
                    m.Tube(Shadow, Vector3.up * .045f, Vector3.up * .81f, .081f,.065f, 10);
                    m.Tube(Yellow, Vector3.up * .63f, Vector3.up * .72f, .074f,.072f, 10);
                    m.Round(Slate, Vector3.up * .81f, new(.066f,.028f,.066f));
                    break;
                case FixtureKind.Rail:
                    for (int i = -1; i <= 1; i += 2)
                    {
                        m.Box(Grate, i,.018f,0, .096f,.036f,.18f);
                        m.Tube(Slate, new(i,0,0), new(i,.85f,0), .044f,.039f);
                        m.Tube(Ivory, new(i,.67f,0), new(i,.76f,0), .045f,.045f);
                    }
                    m.Tube(Slate, new(-1,.82f,0), new(1,.82f,0), .038f,.038f);
                    m.Tube(Slate, new(-1,.36f,0), new(1,.36f,0), .021f,.021f);
                    for (int i = -3; i <= 3; i++)
                        m.Box(Grate, i*.244f,.59f,0, .022f,.46f,.022f);
                    break;
                case FixtureKind.Cabinet:
                    Cabinet(m, variant);
                    break;
                case FixtureKind.CycleStand:
                    Cycle(m, variant, stripped);
                    break;
            }
        }

        private static void Cabinet(BlockMesh m, int variant)
        {
            float h = 1.02f + variant % 4 * .094f;
            var tint = (variant & 4) == 0 ? Slate : Grate;
            m.Box(Shadow, 0,.065f,0, .83f,.13f,.54f);
            m.Box(tint, 0,h/2+.13f,0, .77f,h,.47f);
            m.Box(Grate, 0,h+.15f,0, .84f,.054f,.55f);
            for (int sign = -1; sign <= 1; sign += 2)
            {
                float z = sign * .248f;
                m.Box(Shadow, 0,h/2+.13f,z, .71f,h-.074f,.032f);
                m.Box(tint, 0,h/2+.13f,z*1.04f, .69f,h-.095f,.026f);
                m.Box(Shadow, .26f,h*.58f,z*1.11f, .038f,.15f,.016f);
                m.Box(Yellow, -.17f,h*.82f,z*1.1f, .18f,.082f,.01f);
                for (int k = 0; k < 5; k++)
                    m.Box(Grate, -.085f,.26f+k*.047f,z*1.108f, .41f,.022f,.02f);
                for (int k = 0; k < 3; k++)
                    m.Box(Shadow, -.23f+.045f*k,h*.82f,z*1.13f, .018f,.072f,.005f, tilt:-22);
            }
        }

        private static void Cycle(BlockMesh m, int variant, bool stripped)
        {
            var enamel = (variant % 3) switch { 0 => Teal, 1 => Rust, _ => Yellow };
            bool stepThrough = (variant & 4) != 0;
            void Bar(Paint paint, Vector3 a, Vector3 b, float r) => m.Tube(paint, a, b, r, r);
            // A stand, lock and two laced wheels. Ring segments share their end sections.
            for (int i = -1; i <= 1; i += 2)
            {
                float x = i * .41f;
                m.Box(Grate,x,.013f,-.14f, .14f,.026f,.15f);
                Bar(Slate, new(x,0,-.14f), new(x,.72f,-.14f), .032f);
                Bar(Slate, new(x,.72f,-.14f), new(i*.34f,.79f,-.14f), .032f);
            }
            Bar(Slate, new(-.34f,.79f,-.14f), new(.34f,.79f,-.14f), .032f);
            Vector3 rear = new(-.55f,stripped ? .302f : .342f,0), front = new(.55f,.342f,0);
            for (int wheel = 0; wheel < (stripped ? 1 : 2); wheel++)
            {
                var hub = wheel == 0 ? rear : front;
                if (!stripped) Ring(hub, .32f, .022f, Shadow);
                Ring(hub, .293f, .009f, Slate);
                Bar(Grate, hub-Vector3.forward*.06f, hub+Vector3.forward*.06f, .028f);
                for (int i = 0; i < 14; i++)
                {
                    if (stripped && i % 3 == 1) continue;
                    float a = i * Mathf.PI / 7;
                    var rim = hub + new Vector3(Mathf.Cos(a),Mathf.Sin(a),0) * .293f;
                    m.Tube(Slate, hub + Vector3.forward * (i%2 == 0 ? .024f : -.024f), rim, .003f,.003f,3);
                }
            }
            var lockEnd = rear + new Vector3(.15f,.25f,.025f);
            Bar(Shadow,new(-.41f,.49f,-.14f),lockEnd,.015f);
            Bar(Shadow,new(-.41f,.68f,-.14f),lockEnd,.015f);
            if (stripped) return;
            Vector3 pedal = new(-.09f,.303f,0), seat = new(-.22f,.803f,0);
            Vector3 fork = new(.411f,.696f,0), head = new(.365f,.879f,0);
            Bar(enamel, pedal, seat, .024f);
            Bar(enamel, pedal, fork, .027f);
            Bar(enamel, stepThrough ? Vector3.Lerp(pedal,seat,.25f) : seat, head, .021f);
            Bar(enamel, fork, head, .026f);
            for (int i = -1; i <= 1; i += 2)
            {
                var offset = Vector3.forward * (.05f * i);
                Bar(enamel, rear + offset, seat, .013f);
                Bar(enamel, rear + offset, pedal + offset, .014f);
                Bar(enamel, front + offset, fork, .016f);
                var foot = pedal + new Vector3(i*.113f,-i*.096f,i*.076f);
                Bar(Slate, pedal + offset, foot, .012f);
                m.Box(Shadow,foot.x,foot.y,i*.112f, .076f,.02f,.089f);
            }
            Bar(Slate,seat,new(-.249f,.919f,0),.017f);
            m.Round(Shadow,new(-.235f,.919f,0),new(.132f,.036f,.083f));
            var stem = new Vector3(.375f,1.012f,0);
            Bar(Slate,head,stem,.015f);
            Bar(Slate,stem-Vector3.forward*.274f,stem+Vector3.forward*.274f,.014f);
            for (int i = -1; i <= 1; i+=2)
            {
                var grip = stem + Vector3.forward * (.274f * i);
                Bar(Shadow,grip,grip+new Vector3(-.126f,.037f,.024f*i),.021f);
            }
            Ring(pedal+Vector3.forward*.061f,.084f,.012f,Grate);
            for (int i = -1; i <= 1; i += 2)
                Bar(Grate,rear+new Vector3(0,i*.032f,.061f),pedal+new Vector3(0,i*.084f,.061f),.006f);
            if (stepThrough)
            {
                for (int s = -1; s <= 1; s+=2)
                    Bar(Slate,front + Vector3.forward * (.05f*s),new(.602f,.82f,.117f*s),.01f);
                Bar(Slate,head,new(.427f,.82f,0),.015f);
                m.Box(Grate,.553f,.82f,0,.29f,.026f,.33f);
                for (int j = 1; j <= 3; j++)
                {
                    float y = .818f+j*.052f;
                    for (int s = -1; s <= 1; s+=2)
                    {
                        m.Box(Slate,.553f,y,s*.16f,.29f,.012f,.012f);
                        m.Box(Slate,.553f+s*.14f,y,0,.012f,.012f,.33f);
                        if (j == 1)
                            for (int t = -1; t <= 1; t+=2)
                                m.Box(Slate,.553f+s*.14f,.897f,t*.16f,.012f,.17f,.012f);
                    }
                }
            }
            else
            {
                for (int s = -1; s <= 1; s+=2)
                {
                    var tail = new Vector3(-.69f,.728f,.069f*s);
                    Bar(Slate,tail,new(-.21f,.728f,tail.z),.011f);
                    Bar(Slate,tail,rear + Vector3.forward*tail.z,.009f);
                }
                m.Box(Rust,-.69f,.71f,0,.025f,.064f,.112f);
            }

            void Ring(Vector3 centre, float radius, float tube, Paint paint)
            {
                int count = radius < .1f ? 12 : 28;
                Vector3 At(int i, int k)
                {
                    float a = i * 2 * Mathf.PI / count, b = k * Mathf.PI / 3;
                    return centre + new Vector3(Mathf.Cos(a),Mathf.Sin(a),0) * (radius + tube * Mathf.Cos(b))
                        + Vector3.forward * (tube * Mathf.Sin(b));
                }
                for (int i = 0; i < count; i++)
                for (int k = 0; k < 6; k++)
                    m.Quad(paint,At(i,k),At(i+1,k),At(i+1,k+1),At(i,k+1));
            }
        }

        public static void LeaveBelongings(WorldSite site, int slot, Material[] palette, List<Mesh> owned)
        {
            // Both production seat meshes have their top at .49 m.
            var m = new BlockMesh();
            int seed = site.Placement.Variant;
            float x = (seed % 9 - 4) * .074f;
            if (site.Placement.Kind == SiteKind.Shelter || (seed & 1) == 0)
            {
                var bag = (seed & 2) == 0 ? Teal : Rust;
                m.Box(bag,x,.637f,0,.334f,.294f,.162f);
                m.Box(Shadow,x,.784f,0,.312f,.005f,.129f);
                m.Box(bag,x,.605f,.084f,.262f,.169f,.02f);
                m.Box(Grate,x,.674f,.098f,.267f,.017f,.01f);
                for (int s = -1; s <= 1; s+=2)
                {
                    Vector3 point = new(x+.115f,.777f,s*.058f);
                    for (int k = 1; k <= 10; k++)
                    {
                        float a = k * Mathf.PI * .1f;
                        var next = new Vector3(x+Mathf.Cos(a)*.115f,.777f+Mathf.Sin(a)*.145f,s*.058f);
                        m.Tube(Shadow,point,next,.012f,.012f,4);
                        point = next;
                    }
                }
            }
            else
            {
                m.Box(BodySand,x,.498f,0,.37f,.016f,.28f);
                m.Box(Ivory,x,.51f,0,.36f,.01f,.271f);
                m.Box(Grate,x,.517f,.09f,.314f,.004f,.034f);
                for (int i = 0; i < 5; i++)
                    m.Box(Slate,x-.072f,.517f,.041f-i*.028f,.161f,.004f,.008f);
                m.Box(Teal,x+.094f,.517f,-.02f,.116f,.004f,.14f);
            }
            float cup = x > 0 ? x - .34f : x + .34f;
            m.Tube(Ivory,new(cup,.49f,.079f),new(cup,.627f,.079f),.035f,.047f,12);
            m.Tube(Rust,new(cup,.527f,.079f),new(cup,.582f,.079f),.04f,.045f,12);
            m.Round(Shadow,new(cup,.628f,.079f),new(.052f,.011f,.052f));
            var go = new GameObject("Left behind") { hideFlags = HideFlags.DontSave };
            go.transform.SetParent(site.transform, false);
            var mesh = m.Finish(go.name, palette, slot, out var materials);
            owned.Add(mesh);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterials = materials;
            var group = site.GetComponent<LODGroup>();
            var levels = group.GetLODs();
            levels[0].renderers = new Renderer[] { site.GetComponent<MeshRenderer>(), renderer };
            group.SetLODs(levels);
            site.Belongings = go;
        }
    }
}
