using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    internal static class StreetGeometry
    {
        public static void Build(BlockMesh m, Site site)
        {
            int v = site.Variant;
            switch (site.Kind)
            {
                case SiteKind.Junction:
                    m.Box(Asphalt, 0, -.1f, 0, 16, .2f, 16);
                    break;
                case SiteKind.Road:
                    m.Box(Asphalt, 0, -.1f, 0, 36, .2f, 16);
                    for (int i = -7; i <= 7; i++)
                        m.Box(Ivory, -16, .008f, i, 3, .016f, .53f);
                    m.Box(Ivory, -13.8f, .008f, 4, .4f, .016f, 7.3f);
                    m.Box(Ivory, -8, .008f, 6, 3.2f, .016f, .2f);
                    for (int i = -1; i <= 1; i += 2)
                        m.Box(Ivory, -9, .008f, 6 + i * .34f, 1.35f, .016f, .19f, i * -30);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        m.Box(Yellow, 2, .009f, side * .14f, 32, .018f, .1f);
                        m.Box(Ivory, 2, .009f, side * 7.66f, 32, .018f, .11f);
                        for (int i = 0; i < 6; i++)
                            m.Box(Ivory, -11 + 5 * i, .009f, side * 4, 2.6f, .018f, .13f);
                    }
                    break;
                case SiteKind.Pavement:
                    float h = IntersectionPlan.CurbHeight;
                    m.Box(Concrete, 0, h / 2 - .05f, 0, 36, h + .1f, 36);
                    m.Box(Ivory, 0, h, -17.86f, 36, .024f, .28f);
                    m.Box(Ivory, -17.86f, h, .14f, .28f, .024f, 35.72f);
                    for (int i = 1; i < 18; i++)
                    {
                        m.Box(Slate, 2 * i - 18, h, -14.78f, .016f, .006f, 5.85f);
                        if (i > 3) m.Box(Slate, -14.78f, h, 2 * i - 18, 5.85f, .006f, .016f);
                    }
                    break;
                case SiteKind.Shop:
                case SiteKind.Apartment:
                    Building(m, site);
                    break;
                case SiteKind.Car:
                    Car(m, v);
                    break;
                case SiteKind.Signal:
                    m.Box(Shadow, 0, 2.15f, 0, .14f, 4.3f, .14f);
                    m.Box(Shadow, 0, 3.8f, 0, .44f, 1.32f, .48f);
                    for (int i = 0; i < 3; i++)
                        m.Box(i == (site.Turn % 2 == 0 ? 0 : 2) ? (i == 0 ? Red : Green) : Slate,
                            .24f, 4.2f - i * .4f, 0, .08f, .27f, .28f);
                    m.Box(Yellow, 0, 1.25f, 0, .17f, .4f, .17f);
                    break;
                case SiteKind.Lamp:
                    m.Box(Slate, 0, 3.55f, .38f, .15f, 7.1f, .15f);
                    m.Box(Shadow, 0, .44f, .38f, .26f, .88f, .26f);
                    m.Box(Slate, 0, 7, -.1f, .33f, .18f, 1.12f);
                    m.Box(Ivory, 0, 6.88f, -.31f, .29f, .07f, .65f);
                    break;
                case SiteKind.Shelter:
                    m.Box(Teal, 0, 2.69f, 0, 5.4f, .23f, 2.1f);
                    m.Box(Cloud, 0, 1.44f, .86f, 5.1f, 2.27f, .06f);
                    for (int i = -1; i <= 1; i++)
                        m.Box(Shadow, i * 2.5f, 1.3f, .79f, .11f, 2.6f, .14f);
                    m.Box(Ivory, 1.9f, 1.59f, .78f, .85f, 1.26f, .06f);
                    m.Box(Rust, 1.9f, 2.03f, .73f, .8f, .26f, .05f);
                    m.Box(Yellow, -1.9f, 2.69f, -1.03f, 1, .18f, .04f);
                    Bench(m);
                    break;
                case SiteKind.Bench:
                    Bench(m);
                    break;
                case SiteKind.Bin:
                    m.Box(Slate, 0, .5f, 0, .58f, 1, .58f);
                    m.Box(Shadow, 0, 1, 0, .66f, .14f, .66f);
                    m.Box(Yellow, 0, .84f, 0, .6f, .07f, .6f);
                    break;
                case SiteKind.Tree:
                    float y = 3.65f + v % 13 * .1f;
                    Paint leaf = v % 3 == 0 ? Olive : v % 3 == 1 ? Leaf : Moss;
                    m.Box(Slate, 0, .016f, 0, 1.45f, .032f, 1.45f);
                    m.Box(Bark, 0, y / 2, 0, .25f, y, .25f);
                    m.Box(Bark, .33f, y - 1.25f, 0, .13f, 1.5f, .13f, 0, -35);
                    m.Round(leaf, new Vector3(0, y, 0), new Vector3(1.51f, 1.55f, 1.48f));
                    m.Round(leaf, new Vector3(.26f, y + 1, -.12f), new Vector3(1.23f, 1.32f, 1.26f));
                    m.Round(leaf, new Vector3(-.71f, y + .17f, .71f), new Vector3(.94f, 1.12f, .94f));
                    break;
            }
        }

        private static void Bench(BlockMesh m)
        {
            for (int i = -1; i <= 1; i += 2)
                m.Box(Shadow, .83f * i, .22f, 0, .1f, .44f, .62f);
            m.Box(Brick, 0, .48f, 0, 2.2f, .12f, .66f);
            m.Box(Brick, 0, .76f, .32f, 2.2f, .38f, .1f);
        }

        private static void Car(BlockMesh m, int variant)
        {
            Paint body = (variant % 6) switch { 0 => Rust, 1 => Teal, 2 => Sand, 3 => Blue, 4 => Slate, _ => Ivory };
            float height = variant % 2 == 0 ? 1.52f : 1.72f;
            m.Box(body, 0, .72f, 0, 4.45f, .72f, 1.82f);
            m.Box(Glass, -.16f, (height + 1) / 2, 0, 2.58f, height - 1, 1.65f);
            m.Box(body, -.18f, height, 0, 2.56f, .1f, 1.72f);
            m.Box(body, -.32f, 1.32f, 0, .13f, .54f, 1.69f);
            for (int i = -1; i <= 1; i += 2)
            {
                m.Box(Ivory, 2.24f, .87f, .61f * i, .06f, .19f, .41f);
                m.Box(Red, -2.24f, .85f, .61f * i, .06f, .19f, .4f);
                for (int j = -1; j <= 1; j += 2)
                {
                    m.Round(Shadow, new Vector3(1.45f * j, .36f, .84f * i), new Vector3(.36f, .36f, .11f), true);
                    m.Round(Concrete, new Vector3(1.45f * j, .36f, .957f * i), new Vector3(.19f, .19f, .013f), true);
                }
            }
        }

        private static void Building(BlockMesh m, Site site)
        {
            bool shop = site.Kind == SiteKind.Shop;
            int v = site.Variant;
            int floors = (shop ? 3 : 5) + v % 3;
            float height = floors * 3.2f + .6f;
            float w = site.Width, d = site.Depth;
            Paint wall = ((v / 7) % 4) switch { 0 => Brick, 1 => Ivory, 2 => Sand, _ => Concrete };
            Paint accent = v % 2 == 0 ? Teal : Rust;
            m.Box(wall, 0, height / 2, 0, w - 1.4f, height, d - 1.4f);
            m.Box(Ivory, 0, height, 0, w - .86f, .42f, d - .86f);
            m.Box(Slate, 0, height + .22f, 0, w - 1.5f, .08f, d - 1.5f);
            m.Box(Concrete, w * .14f, height + 1.37f, 2, 4.3f, 2.26f, 4.7f);
            m.Box(Ivory, w * .14f, height + 2.5f, 2, 4.55f, .22f, 5);
            for (int i = 0; i < 3; i++)
            {
                m.Box(Concrete, i * 2 - 2, height + .66f, -3, 1.5f, .8f, 1.9f);
                m.Box(Shadow, i * 2 - 2, height + 1.08f, -3, 1.12f, .08f, 1.3f);
            }

            // Use a common facade coordinate system. Negative local Z faces the street.
            for (int face = 0; face < 4; face++)
            {
                float span = (face % 2 == 0 ? w : d) - 1.4f;
                float edge = (face % 2 == 0 ? d : w) / 2 - .7f;
                int bays = Mathf.FloorToInt(span / 2.85f);
                float step = span / bays;
                Quaternion rot = Quaternion.Euler(0, 90 * face, 0);
                void Panel(Paint paint, float x, float y, float width, float tall, float depth, float outwards)
                {
                    Vector3 p = rot * new Vector3(x, y, -edge - outwards);
                    m.Box(paint, p.x, y, p.z, width, tall, depth, face * 90);
                }

                Panel(Slate, 0, 1.82f, span, 3.64f, .09f, .035f);
                Panel(Ivory, 0, 3.69f, span + .22f, .27f, .39f, .08f);
                for (int bay = 0; bay < bays; bay++)
                {
                    float x = (bay + .5f) * step - span / 2;
                    Panel(Glass, x, 1.46f, step - .28f, 2.65f, .09f, .11f);
                    Panel(Cloud, x, 2.52f, step - .28f, .32f, .06f, .17f);
                    Panel(Shadow, x, 1.42f, .08f, 2.68f, .06f, .17f);
                    for (int floor = 1; floor < floors; floor++)
                    {
                        float y = 2.25f + floor * 3.2f;
                        Paint pane = ((v >> (floor + bay)) & 3) == 0 ? Blue : Glass;
                        Panel(pane, x, y, step * .68f, 1.86f, .08f, .03f);
                        Panel(Ivory, x, y - .94f, step * .74f, .13f, .24f, .09f);
                        Panel(Slate, x, y, .075f, 1.86f, .04f, .09f);
                        if (!shop && bay % 2 == 0)
                        {
                            Panel(Concrete, x, y - 1.24f, step * .88f, .21f, .65f, .32f);
                            Panel(Slate, x, y - .81f, step * .88f, .7f, .1f, .6f);
                        }
                    }
                }
                if (shop)
                {
                    Panel(accent, 0, 3.12f, span - .1f, .64f, .62f, .36f);
                    Panel(Ivory, -span * .25f, 3.12f, span * .23f, .14f, .035f, .68f);
                }
                else Panel(Shadow, 0, 3.08f, step, .23f, .77f, .3f);
            }
        }
    }
}
