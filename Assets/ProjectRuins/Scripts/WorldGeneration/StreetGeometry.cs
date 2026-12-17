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
                        m.Box(Stripe, -16, .008f, i, 3, .016f, .53f);
                    m.Box(Stripe, -13.8f, .008f, 4, .4f, .016f, 7.3f);
                    m.Box(Stripe, -8, .008f, 6, 3.2f, .016f, .2f);
                    for (int i = -1; i <= 1; i += 2)
                        m.Box(Stripe, -9, .008f, 6 + i * .34f, 1.35f, .016f, .19f, i * -30);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // Clear the white edge stripe and leave a small joint along the kerb.
                        Drain(m, -13.7f, side);
                        Drain(m, 1.5f, side);
                        Drain(m, 14.1f, side);
                        m.Box(CenterLine, 2, .009f, side * .14f, 32, .018f, .1f);
                        m.Box(Stripe, 2, .009f, side * 7.66f, 32, .018f, .11f);
                        for (int i = 0; i < 6; i++)
                            m.Box(Stripe, -11 + 5 * i, .009f, side * 4, 2.6f, .018f, .13f);
                    }
                    break;
                case SiteKind.Pavement:
                    float h = IntersectionPlan.CurbHeight;
                    m.Box(Paving, 0, h / 2 - .05f, 0, 36, h + .1f, 36);
                    m.Box(Curb, 0, h, -17.86f, 36, .024f, .28f);
                    m.Box(Curb, -17.86f, h, .14f, .28f, .024f, 35.72f);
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
                    StreetTree.Build(m, v);
                    break;
            }
        }

        private static void Drain(BlockMesh m, float x, int side)
        {
            float z = side * 7.86f;
            m.Box(Shadow, x, .002f, z, .86f, .006f, .255f);
            for (int sign = -1; sign <= 1; sign += 2)
                m.Box(Grate, x, .008f, z + sign * .112f, .86f, .01f, .032f);
            for (int i = -7; i <= 7; i++)
                m.Box(Grate, x + i * .058f, .008f, z, i == 0 ? .046f : .029f, .01f, .192f);
        }

        private static void Bench(BlockMesh m)
        {
            for (int i = -1; i <= 1; i += 2)
                m.Box(Shadow, .83f * i, .22f, 0, .1f, .44f, .62f);
            m.Box(Timber, 0, .48f, 0, 2.2f, .12f, .66f);
            m.Box(Timber, 0, .76f, .32f, 2.2f, .38f, .1f);
        }

        private static void Car(BlockMesh m, int variant)
        {
            Paint body = (variant % 6) switch { 0 => Rust, 1 => Teal, 2 => BodySand, 3 => Blue, 4 => Slate, _ => Ivory };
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
                    m.Round(Tire, new Vector3(1.45f * j, .36f, .84f * i), new Vector3(.36f, .36f, .11f), true);
                    m.Round(Concrete, new Vector3(1.45f * j, .36f, .957f * i), new Vector3(.19f, .19f, .013f), true);
                }
            }
        }

        internal static Paint Wall(int variant) => ((variant / 7) % 4) switch
        {
            0 => Brick, 1 => Limestone, 2 => Sand, _ => Concrete
        };

        public static void Building(BlockMesh m, Site site, DamageStage stage = DamageStage.Intact,
            CollapseView collapse = null)
        {
            bool shop = site.Kind == SiteKind.Shop;
            int v = site.Variant;
            int floors = site.Floors;
            float height = site.FacadeHeight;
            float w = site.Width, d = site.Depth;
            Paint wall = Wall(v);
            Paint accent = site.Turn % 2 == 0 ? Rust : Teal;
            bool collapsed = stage == DamageStage.PartialCollapse;
            if (stage == DamageStage.Ruins)
            {
                RuinGeometry.Foundation(m, site, wall);
                return;
            }
            bool corner = site.Id == CollapseSequence.Pilot;
            if (corner) CornerShop.Ground(m, stage);
            if (collapsed) RuinGeometry.Shell(m, site, wall);
            else
            {
                float bottom = corner ? CornerShop.Ceiling : 0;
                m.Box(wall, 0, (height + bottom) / 2, 0, w - 1.4f, height - bottom, d - 1.4f);
                if (corner) CornerShop.Roof(m, height);
                m.Box(Ivory, 0, height, 0, w - .86f, .42f, d - .86f);
                m.Box(Slate, 0, height + .22f, 0, w - 1.5f, .08f, d - 1.5f);
                m.Box(Concrete, w * .14f, height + 1.37f, 2, 4.3f, 2.26f, 4.7f);
                m.Box(Ivory, w * .14f, height + 2.5f, 2, 4.55f, .22f, 5);
                for (int i = 0; i < 3; i++)
                {
                    m.Box(Concrete, i * 2 - 2, height + .66f, -3, 1.5f, .8f, 1.9f);
                    m.Box(Shadow, i * 2 - 2, height + 1.08f, -3, 1.12f, .08f, 1.3f);
                }
            }

            var shell = m;
            // Use a common facade coordinate system. Negative local Z faces the street.
            for (int face = 0; face < 4; face++)
            {
                float span = (face % 2 == 0 ? w : d) - 1.4f;
                float edge = (face % 2 == 0 ? d : w) / 2 - .7f;
                int bays = Mathf.FloorToInt(span / 2.85f);
                float step = span / bays;
                Quaternion rot = Quaternion.Euler(0, 90 * face, 0);
                void Panel(Paint paint, float x, float y, float width, float tall, float depth, float outwards, float tilt = 0)
                {
                    Vector3 p = rot * new Vector3(x, y, -edge - outwards);
                    m.Box(paint, p.x, y, p.z, width, tall, depth, face * 90, tilt);
                }

                bool storefront = corner && face < 2;
                if (!storefront) Panel(Slate, 0, 1.82f, span, 3.64f, .09f, .035f);
                Panel(Ivory, 0, 3.69f, span + .22f, .27f, .39f, .08f);
                int entrance = 1 + (v / 11 + face) % (bays - 2);
                for (int bay = 0; bay < bays; bay++)
                {
                    float x = (bay + .5f) * step - span / 2;
                    if (!storefront)
                    {
                        bool door = bay == entrance;
                        float width = step - .28f;
                        float sill = door ? .035f : .34f;
                        Paint glazing = door ? EntryGlass : shop ? ShopGlass : Pane;
                        bool broken = stage >= DamageStage.BrokenGlass &&
                            (bay + face + v % 5) % 5 < (int)stage;
                        if (broken)
                            RuinGeometry.Opening(m, rot, edge, x, (2.78f + sill) * .5f, width, 2.78f - sill, false);
                        else Panel(glazing, x, (2.78f + sill) * .5f, width, 2.78f - sill, .09f, .11f);
                        Panel(Stone, x, sill * .5f, width, sill, .19f, .116f);
                        Panel(Shadow, x, 2.32f, width, .072f, .067f, .175f);
                        Panel(Shadow, x, 1.42f, .063f, 2.68f, .061f, .17f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Panel(Stone, x + side * (width * .5f + .07f), 1.39f, .138f, 2.78f, .165f, .139f);
                            if (!door || broken) continue;
                            Panel(Slate, x + side * .95f, 1.16f, .054f, 2.31f, .082f, .189f);
                            Panel(Cloud, x + side * .146f, 1.08f, .031f, .71f, .053f, .223f);
                            Panel(Cloud, x + side * .146f, .76f, .033f, .034f, .079f, .18f);
                            Panel(Cloud, x + side * .146f, 1.40f, .033f, .034f, .079f, .18f);
                        }
                        if (door && !broken)
                        {
                            Panel(Cloud, x - .57f, 1.51f, .34f, .23f, .016f, .161f);
                            Panel(accent, x - .57f, 1.56f, .34f, .068f, .016f, .171f);
                            Panel(Shadow, x - .57f, 1.46f, .206f, .016f, .016f, .171f);
                            Panel(Slate, x, .118f, 1.92f, .16f, .036f, .176f);
                            Panel(Shadow, x, .014f, 2.01f, .025f, .433f, .431f);
                        }
                        else if (shop && !broken)
                        {
                            Panel(Shadow, x, .34f, width, .048f, .19f, .161f);
                            Panel(Cloud, x, 1.07f, width, .024f, .012f, .157f);
                        }
                    }
                    int last = StructurePlan.Bays(site) - 1;
                    int column = face switch { 0 => bay, 1 => 0, 2 => last - bay, _ => last };
                    int top = collapsed ? StructurePlan.RemainingFloors(site, column) : floors;
                    // Mount the riser on a pier, cut off at the surviving roof line.
                    float pier = x - step * .5f + .14f;
                    bool pipe = bay == 1 + (v / 17 + face) % (bays - 1);
                    if (pipe && top > 1)
                    {
                        Vector3 bottom = rot * new Vector3(pier, 3.82f, -edge - .135f);
                        Vector3 finish = bottom + Vector3.up * (top * 3.2f - 3.29f);
                        m.Tube(Slate, bottom, finish, .065f, .065f, 8);
                        m.Tube(Slate, finish, finish + rot * Vector3.forward * .17f, .065f, .065f);
                        for (int level = 1; level < top; level++)
                            Panel(Stone, pier, level * 3.2f + 1.18f, .176f, .081f, .226f, .112f);
                    }
                    for (int floor = 1; floor < (collapse == null ? top : floors); floor++)
                    {
                        // Route the original windows, frames and equipment to their moving floor.
                        m = floor < top ? shell : collapse.Part(column, floor);
                        var damageStage = floor < top ? stage : DamageStage.ExposedFacade;
                        float y = 2.25f + floor * 3.2f;
                        if (storefront) CornerShop.Upper(m, face, edge, x, step, y, damageStage);
                        Paint pane = ((v >> (floor + bay)) & 3) == 0 ? SkyPane : Pane;
                        int damage = (v % 7 + floor * 3 + bay * 5 + face) % 7;
                        bool stripped = damageStage >= DamageStage.ExposedFacade && damage < (int)damageStage - 1;
                        if (damageStage >= DamageStage.BrokenGlass && damage < (int)damageStage * 2)
                        {
                            RuinGeometry.Opening(m, rot, edge, x, y, step * .68f, 1.86f, stripped);
                            if (stripped) continue;
                        }
                        else Panel(pane, x, y, step * .68f, 1.86f, .08f, .03f);
                        Panel(Ivory, x, y - .94f, step * .74f, .13f, .24f, .09f);
                        Panel(Slate, x, y, .075f, 1.86f, .04f, .09f);
                        float rim = step * .345f;
                        Panel(Slate, x - rim, y, .062f, 1.91f, .14f, .072f);
                        Panel(Slate, x + rim, y, .062f, 1.91f, .14f, .072f);
                        Panel(Stone, x, y + .956f, step * .723f, .098f, .21f, .093f);
                        if (((v >> (bay + face)) + floor) % 3 == 1)
                            Panel(Slate, x, y + .45f, step * .68f, .051f, .052f, .093f);
                        if (!shop && bay % 2 == 0)
                        {
                            Panel(Concrete, x, y - 1.24f, step * .88f, .21f, .65f, .32f);
                            Panel(Stone, x, y - 1, step * .88f, .35f, .10f, .60f);
                            Panel(Slate, x, y - .45f, step * .88f, .049f, .056f, .60f);
                            for (int post = -3; post <= 3; post++)
                                Panel(Slate, x + step * .143f * post, y - .64f, .031f, .39f, .035f, .60f);
                        }
                        else if ((v / 13 + bay * 3 + floor * 7 + face) % 5 < 2)
                        {
                            float unit = x + ((bay + face) % 2 == 0 ? .43f : -.43f);
                            float cy = y - 1.34f;
                            Panel(Stone, unit, cy, .91f, .55f, .38f, .218f);
                            Panel(Ivory, unit, cy + .27f, .95f, .052f, .42f, .213f);
                            Panel(Shadow, unit - .145f, cy, .48f, .458f, .02f, .416f);
                            for (int fin = -4; fin <= 4; fin++)
                                Panel(Slate, unit - .145f, cy + .05f * fin, .466f, .024f, .035f, .44f);
                            for (int side = -1; side <= 1; side += 2)
                                Panel(Slate, unit + side * .32f, cy - .298f, .06f, .057f, .45f, .22f);
                            Panel(Cloud, unit + .27f, cy + .11f, .18f, .064f, .02f, .415f);
                            Panel(Slate, unit + .51f, cy, .043f, .45f, .042f, .09f);
                            Panel(Slate, unit + .483f, cy - .21f, .083f, .045f, .042f, .09f);
                            Panel(Slate, unit + .51f, cy + .21f, .043f, .045f, .12f, .048f);
                        }
                    }
                    m = shell;
                }
                if (collapsed || storefront) continue;
                if (shop)
                {
                    Panel(accent, 0, 3.12f, span - .1f, .64f, .48f, .32f);
                    Panel(Shadow, 0, 3.46f, span, .055f, .61f, .36f);
                    Panel(Shadow, 0, 2.8f, span, .045f, .61f, .36f);
                    for (int k = 1; k < bays; k++)
                        Panel(Shadow, k * step - span / 2, 3.12f, .014f, .6f, .01f, .561f);
                    // Raised geometric lettering above the entrance. Each stroke stays in the trim submesh.
                    float shopX = (entrance + .5f) * step - span / 2;
                    void Stroke(float dx, float dy, float length, float angle)
                        => Panel(Ivory, shopX + dx, 3.12f + dy, length, .046f, .044f, .58f, angle);
                    void Ring(float x)
                    {
                        for (int i = 0; i < 12; i++)
                        {
                            float angle = i * 30;
                            Stroke(x + .18f * Mathf.Cos(angle * Mathf.Deg2Rad),
                                .18f * Mathf.Sin(angle * Mathf.Deg2Rad), .104f, angle + 90);
                        }
                    }
                    void N(float x)
                    {
                        Stroke(x - .143f, 0, .38f, 90);
                        Stroke(x + .143f, 0, .38f, 90);
                        Stroke(x, 0, .44f, -51);
                    }
                    Ring(-.252f);
                    if (accent == Rust)
                    {
                        N(-.76f);
                        Stroke(.18f, 0, .399f, -69);
                        Stroke(.322f, 0, .399f, 69);
                        Stroke(.63f, 0, .40f, 68);
                        Stroke(.78f, 0, .40f, -68);
                        Stroke(.705f, -.047f, .168f, 0);
                    }
                    else
                    {
                        Stroke(-.94f, 0, .38f, 90);
                        Stroke(-.58f, 0, .38f, 90);
                        Stroke(-.85f, .052f, .30f, -55);
                        Stroke(-.67f, .052f, .30f, 55);
                        N(.247f);
                        Ring(.75f);
                    }
                }
                else Panel(Shadow, 0, 3.08f, step, .23f, .77f, .3f);
            }
        }
    }
}
