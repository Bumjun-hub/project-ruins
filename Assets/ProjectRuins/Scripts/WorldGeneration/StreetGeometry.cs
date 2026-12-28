using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    internal static class StreetGeometry
    {
        public static void Build(BlockMesh m, Site site, bool strippedCycle = false)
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
                        m.RoadMarking(Stripe, -16, i, 3, .53f);
                    m.RoadMarking(Stripe, -13.8f, 4, .4f, 7.3f);
                    m.RoadMarking(Stripe, -8, 6, 3.2f, .2f);
                    for (int i = -1; i <= 1; i += 2)
                        m.RoadMarking(Stripe, -9, 6 + i * .34f, 1.35f, .19f, i * -30);
                    for (int side = -1; side <= 1; side += 2)
                    {
                        // Clear the white edge stripe and leave a small joint along the kerb.
                        Drain(m, -13.7f, side);
                        Drain(m, 1.5f, side);
                        Drain(m, 14.1f, side);
                        m.RoadMarking(CenterLine, 2, side * .14f, 32, .1f);
                        m.RoadMarking(Stripe, 2, side * 7.66f, 32, .11f);
                        for (int i = 0; i < 6; i++)
                            m.RoadMarking(Stripe, -11 + 5 * i, side * 4, 2.6f, .13f);
                    }
                    break;
                case SiteKind.Pavement:
                    float h = IntersectionPlan.CurbHeight;
                    m.Box(Paving, 0, h / 2 - .05f, 0, 36, h + .1f, 36);
                    m.Box(Curb, 0, h, -17.86f, 36, .024f, .28f);
                    m.Box(Curb, -17.86f, h, .14f, .28f, .024f, 35.72f);
                    foreach (var item in CornerPlan.Fixtures(site)) m.Fixture(item, strippedCycle);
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

        internal static void Drain(BlockMesh m, float x, int side)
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

        internal static Vector3 Pivot(Site site, int bay, int floor)
        {
            int count = StructurePlan.Bays(site);
            return new Vector3((bay + .5f - count * .5f) * ((site.Width - 1.4f) / count), 2.2f + floor * 3.2f, 0);
        }

        public static void Building(BlockMesh m, Site site, DamageStage stage = DamageStage.Intact,
            CollapseView collapse = null, bool distant = false)
        {
            bool shop = site.Kind == SiteKind.Shop;
            bool framed = site.Id == CollapseSequence.Pilot;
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
            if (framed) new ShopFrame(site).Standing(m, site, collapsed, distant);
            else if (collapsed)
            {
                RuinGeometry.Shell(m, site, wall);
            }
            else
            {
                // Closed wall cells keep a cut face when neighbouring floors are removed.
                int columns = StructurePlan.Bays(site);
                float cell = (w - 1.4f) / columns;
                m.Section(-1, 0);
                m.Box(wall, 0, 1.9f, 0, w - 1.4f, 3.8f, d - 1.4f);
                for (int column = 0; column < columns; column++)
                for (int floor = 1; floor < floors; floor++)
                {
                    m.Section(column, floor);
                    var pivot = Pivot(site, column, floor);
                    m.Box(wall, pivot.x, pivot.y, 0, cell, 3.2f, d - 1.4f);
                }
            }

            // Preserve the glass, fixtures and fascia present just before the first fracture.
            if (collapsed) stage = DamageStage.ExposedFacade;

            // Cut roof plates and equipment at the same seams as the occupied floors.
            // Each slice rides its own top floor or stays on the surviving shell.
            void RoofBox(Paint paint, float x, float y, float z, float width, float tall, float depth)
            {
                if (!collapsed)
                {
                    m.Box(paint, x, y, z, width, tall, depth);
                    return;
                }
                int count = StructurePlan.Bays(site);
                float span = w - 1.4f;
                for (int bay = 0; bay < count; bay++)
                {
                    float left = x - width * .5f, right = x + width * .5f;
                    if (bay > 0) left = Mathf.Max(left, bay * span / count - span * .5f);
                    if (bay + 1 < count) right = Mathf.Min(right, (bay + 1) * span / count - span * .5f);
                    if (right - left < .0001f) continue;
                    if (StructurePlan.RemainingFloors(site, bay) == floors)
                        m.Box(paint, (left + right) * .5f, y, z, right - left, tall, depth);
                    else
                        collapse.Roof(bay, paint, (left + right) * .5f, y, z, right - left, tall, depth);
                }
            }

            if (!collapsed) m.Section(-2, 0);
            RoofBox(Ivory, 0, height, 0, w - .86f, .42f, d - .86f);
            RoofBox(Slate, 0, height + .22f, 0, w - 1.5f, .08f, d - 1.5f);
            if (!collapsed) m.Section(-2, 1);
            RoofBox(Concrete, w * .14f, height + 1.37f, 2, 4.3f, 2.26f, 4.7f);
            RoofBox(Ivory, w * .14f, height + 2.5f, 2, 4.55f, .22f, 5);
            if (!distant)
            {
                // Service door, head flashing and return-air louvres on the stair enclosure.
                float x = w * .14f;
                RoofBox(Slate, x - 1, height + 1.32f, -.41f, 1.08f, 2.12f, .08f);
                RoofBox(Stone, x - 1, height + 2.39f, -.48f, 1.22f, .065f, .27f);
                RoofBox(Shadow, x + .84f, height + 1.53f, -.41f, 1.19f, .89f, .08f);
                for (int fin = -4; fin <= 4; fin++)
                    RoofBox(Slate, x + .84f, height + 1.53f + fin * .092f, -.48f, 1.15f, .035f, .11f);
            }
            for (int i = 0; i < 3; i++)
            {
                if (!collapsed) m.Section(-2, i + 2);
                RoofBox(Concrete, i * 2 - 2, height + .66f, -3, 1.5f, .8f, 1.9f);
                RoofBox(Shadow, i * 2 - 2, height + 1.08f, -3, 1.12f, .08f, 1.3f);
                if (!distant)
                    for (int bar = -4; bar <= 4; bar++)
                        RoofBox(Slate, i * 2 - 2 + bar * .12f, height + 1.13f, -3, .03f, .028f, 1.34f);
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
                void Panel(Paint paint, float x, float y, float width, float tall, float depth, float outwards)
                {
                    Vector3 p = rot * new Vector3(x, y, -edge - outwards);
                    m.Box(paint, p.x, y, p.z, width, tall, depth, face * 90);
                }

                if (!collapsed) m.Section(-1, 0);
                if (!framed) Panel(Slate, 0, 1.82f, span, 3.64f, .09f, .035f);
                Panel(Ivory, 0, 3.69f, span + .22f, .27f, .39f, .08f);
                int entrance = 1 + (v / 11 + face) % (bays - 2);
                for (int bay = 0; bay < bays; bay++)
                {
                    float x = (bay + .5f) * step - span / 2;
                    float width = step - .28f;
                    bool broken = stage >= DamageStage.BrokenGlass &&
                        (bay + face + v % 5) % 5 < (int)stage;
                    if (shop)
                    {
                        // Phase 05 frontage. The opening replaces only the original pane on damage.
                        if (framed) ShopFrame.Surround(m, rot, edge, x, step, width, 0, false, wall);
                        if (broken) RuinGeometry.Opening(m, rot, edge, x, 1.46f, width, 2.65f, false, framed);
                        else Panel(Pane, x, 1.46f, width, 2.65f, .09f, .11f);
                        Panel(Cloud, x, 2.52f, width, .32f, .06f, .17f);
                        Panel(Shadow, x, 1.42f, .08f, 2.68f, .06f, .17f);
                    }
                    else
                    {
                        bool door = bay == entrance;
                        float sill = door ? .035f : .34f;
                        if (broken)
                            RuinGeometry.Opening(m, rot, edge, x, (2.78f + sill) * .5f, width, 2.78f - sill, false);
                        else Panel(door ? EntryGlass : Pane, x, (2.78f + sill) * .5f, width, 2.78f - sill, .09f, .11f);
                        Panel(Stone, x, sill * .5f, width, sill, .19f, .116f);
                        Panel(Shadow, x, 2.32f, width, .072f, .067f, .175f);
                        Panel(Shadow, x, 1.42f, .063f, 2.68f, .061f, .17f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            Panel(Stone, x + side * (width * .5f + .07f), 1.39f, .138f, 2.78f, .165f, .139f);
                            if (!door || broken || distant) continue;
                            Panel(Slate, x + side * .95f, 1.16f, .054f, 2.31f, .082f, .189f);
                            Panel(Cloud, x + side * .146f, 1.08f, .031f, .71f, .053f, .223f);
                            Panel(Cloud, x + side * .146f, .76f, .033f, .034f, .079f, .18f);
                            Panel(Cloud, x + side * .146f, 1.40f, .033f, .034f, .079f, .18f);
                        }
                        if (door && !broken && !distant)
                        {
                            Panel(Cloud, x - .57f, 1.51f, .34f, .23f, .016f, .161f);
                            Panel(accent, x - .57f, 1.56f, .34f, .068f, .016f, .171f);
                            Panel(Shadow, x - .57f, 1.46f, .206f, .016f, .016f, .171f);
                            Panel(Slate, x, .118f, 1.92f, .16f, .036f, .176f);
                            Panel(Shadow, x, .014f, 2.01f, .025f, .433f, .431f);
                        }
                    }
                    int last = StructurePlan.Bays(site) - 1;
                    int column = face switch { 0 => bay, 1 => 0, 2 => last - bay, _ => last };
                    int top = collapsed ? StructurePlan.RemainingFloors(site, column) : floors;
                    // Mount the riser on a pier, cut off at the surviving roof line.
                    float pier = x - step * .5f + .14f;
                    bool pipe = bay == 1 + (v / 17 + face) % (bays - 1);
                    if (!shop && pipe)
                    {
                        if (!collapsed) m.Section(-3, face);
                        Vector3 bottom = rot * new Vector3(pier, 3.82f, -edge - .135f);
                        for (int level = 1; level < floors; level++)
                        {
                            m = level < top ? shell : collapse.Wall(column, level, face, bay);
                            var finish = new Vector3(bottom.x, (level + 1) * 3.2f + .6f, bottom.z);
                            if (level == floors - 1) finish += Vector3.up * .53f;
                            m.Tube(Slate, bottom, finish, .065f, .065f, 8);
                            if (level == floors - 1)
                                m.Tube(Slate, finish, finish + rot * Vector3.forward * .17f, .065f, .065f);
                            if (!distant) Panel(Stone, pier, level * 3.2f + 1.18f, .176f, .081f, .226f, .112f);
                            bottom = finish;
                        }
                    }
                    for (int floor = 1; floor < floors; floor++)
                    {
                        // Route the original windows, frames and equipment to their moving floor.
                        m = floor < top ? shell : collapse.Wall(column, floor, face, bay);
                        if (!collapsed) m.Section(column, floor);
                        float y = 2.25f + floor * 3.2f;
                        Paint pane = ((v >> (floor + bay)) & 3) == 0 ? SkyPane : Pane;
                        int damage = (v % 7 + floor * 3 + bay * 5 + face) % 7;
                        bool stripped = stage >= DamageStage.ExposedFacade && damage < (int)stage - 1;
                        if (framed && !stripped)
                            ShopFrame.Surround(m, rot, edge, x, step, step * .68f, floor, floor == floors - 1, wall);
                        if (stage >= DamageStage.BrokenGlass && damage < (int)stage * 2)
                        {
                            RuinGeometry.Opening(m, rot, edge, x, y, step * .68f, 1.86f, stripped, framed);
                            if (stripped) continue;
                        }
                        else Panel(pane, x, y, step * .68f, 1.86f, .08f, .03f);
                        Panel(Ivory, x, y - .94f, step * .74f, .13f, .24f, .09f);
                        if (!distant) Panel(Slate, x, y, .075f, 1.86f, .04f, .09f);
                        if (shop) continue;
                        if (distant)
                        {
                            if (bay % 2 == 0)
                                Panel(Stone, x, y - 1.08f, step * .88f, .49f, .65f, .32f);
                            else if ((v / 13 + bay * 3 + floor * 7 + face) % 5 < 2)
                                Panel(Stone, x + ((bay + face) % 2 == 0 ? .43f : -.43f), y - 1.34f, .91f, .55f, .4f, .22f);
                            continue;
                        }
                        float rim = step * .345f;
                        Panel(Slate, x - rim, y, .062f, 1.91f, .14f, .072f);
                        Panel(Slate, x + rim, y, .062f, 1.91f, .14f, .072f);
                        Panel(Stone, x, y + .956f, step * .723f, .098f, .21f, .093f);
                        if (((v >> (bay + face)) + floor) % 3 == 1)
                            Panel(Slate, x, y + .45f, step * .68f, .051f, .052f, .093f);
                        if (bay % 2 == 0)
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
                    if (!collapsed) m.Section(-1, 0);
                }
                if (shop)
                {
                    Panel(v % 2 == 0 ? Teal : Rust, 0, 3.12f, span - .1f, .64f, .62f, .36f);
                    Panel(Ivory, -span * .25f, 3.12f, span * .23f, .14f, .035f, .68f);
                }
                else Panel(Shadow, 0, 3.08f, step, .23f, .77f, .3f);
            }
        }
    }
}
