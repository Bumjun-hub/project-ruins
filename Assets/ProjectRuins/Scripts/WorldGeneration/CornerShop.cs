using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    // E-corner has two street elevations. Local +X on the west elevation points south.
    internal static class CornerShop
    {
        public const float Ceiling = 3.56f;
        private const float HalfWidth = 7.3f, HalfDepth = 7.8f;

        public static void Ground(BlockMesh m, DamageStage stage)
        {
            // Recessed L-shaped trading floor with a service core, not a painted shop window.
            m.Box(Stone, 0, .045f, 0, 14.6f, .09f, 15.6f);
            m.Box(Stone, 2, Ceiling / 2, 2, 10.6f, Ceiling, 11.6f);
            m.Box(Sand, 1.46f, 1.82f, -5.8f, .17f, 3.48f, 4);
            m.Box(Sand, -5.3f, 1.82f, -1.56f, 4, 3.48f, .17f);
            m.Box(Brick, -5.3f, 1.82f, 7.71f, 4, 3.48f, .18f);
            m.Box(Brick, 7.21f, 1.82f, -5.8f, .18f, 3.48f, 4);
            m.Box(Sand, -1, 1.82f, -3.85f, 8.7f, 3.48f, .12f);
            m.Box(Timber, -3.38f, 1.82f, 3.08f, .16f, 3.48f, 9.25f);
            m.Box(Stone, -4.34f, 1.82f, -2.7f, .24f, 3.48f, 2.25f);

            // Window tables, low stools and pendant shades.
            for (int i = 0; i < 4; i++)
            {
                float x = i == 3 ? -6.26f : -5.9f + i * 2.92f;
                float z = i == 3 ? -3.3f : -6.72f;
                Pendant(m, x, z);
                if (i == 1) continue;
                m.Box(Timber, x, .84f, z, 1.05f, .078f, .69f);
                m.Box(Shadow, x, .45f, z, .1f, .72f, .1f);
                m.Box(Slate, x, .115f, z, .54f, .05f, .43f);
                for (int side = -1; side <= 1; side += 2)
                {
                    float seat = x + side * .72f;
                    m.Box(Timber, seat, .55f, z, .37f, .065f, .38f);
                    m.Box(Shadow, seat, .31f, z, .085f, .45f, .085f);
                    m.Box(Teal, seat + side * .18f, .74f, z, .05f, .43f, .36f);
                }
            }
            m.Box(Timber, -1.62f, .57f, -4.84f, 4.68f, .96f, .68f);
            m.Box(Ivory, -1.62f, 1.08f, -4.84f, 4.81f, .06f, .77f);
            for (int i = 0; i < 15; i++)
                m.Box(Sand, -3.78f + i * .31f, .57f, -5.19f, .024f, .96f, .04f);
            for (int i = 0; i < 4; i++)
            {
                var bottom = new Vector3(-1.44f + i * .18f, 1.11f, -4.95f);
                m.Tube(Ivory, bottom, bottom + Vector3.up * .16f, .05f, .073f, 10);
            }
            m.Box(Slate, -2.6f, 1.36f, -4.84f, .92f, .5f, .48f);
            m.Box(Teal, -1.55f, 2.16f, -3.95f, 3.4f, 1.23f, .09f);
            for (int i = 0; i < 6; i++)
                m.Box(Ivory, -1.8f, 2.57f - .16f * i, -4, 2.23f - i % 3 * .19f, .034f, .02f);

            // Books at two depths so they move against the window mullions during a tracking shot.
            for (int i = 0; i < 3; i++)
            {
                float x = i == 2 ? 5.77f : 3.05f + i * 2.65f;
                float z = i == 2 ? -6.97f : -4.24f;
                int rows = i == 2 ? 3 : 6;
                for (int row = 0; row <= rows; row++)
                {
                    float y = .125f + row * .365f;
                    m.Box(Timber, x, y, z, 2.46f, .065f, .43f);
                    if (row == rows) continue;
                    for (int book = 0; book < 15; book++)
                    {
                        int key = (row * 11 + book * 7 + i) % 13;
                        float h = .19f + key * .008f;
                        Paint jacket = (key % 5) switch { 0 => Teal, 1 => Rust, 2 => Ivory, 3 => Sand, _ => Slate };
                        m.Box(jacket, x - 1.12f + book * .16f, y + .032f + h / 2, z, .15f, h, .31f);
                    }
                }
                for (int side = -1; side <= 1; side += 2)
                    m.Box(Slate, x + side * 1.23f, .125f + rows * .1825f, z, .05f, rows * .365f + .07f, .43f);
            }
            // Noodle bar on the west side.
            m.Box(Rust, -5.18f, .6f, 3.1f, .67f, 1.02f, 6.85f);
            m.Box(Timber, -5.18f, 1.15f, 3.1f, .92f, .08f, 6.98f);
            for (int i = 0; i < 7; i++)
            {
                float z = .22f + .95f * i;
                m.Box(Shadow, -6, .42f, z, .085f, .66f, .085f);
                m.Box(Timber, -6, .78f, z, .38f, .072f, .39f);
                if (i % 2 == 0) Pendant(m, -5.2f, z);
            }
            Elevation(m, 0, HalfWidth, HalfDepth, stage);
            Elevation(m, 1, HalfDepth, HalfWidth, stage);
            if (stage < DamageStage.ExposedFacade)
            {
                // Mitre the two sloping awnings around the common corner.
                Vector3 inner = new Vector3(-HalfWidth, 2.78f, -HalfDepth);
                Vector3 outer = inner + new Vector3(-.65f, -.30f, -.65f);
                m.Triangle(Teal, inner, outer + Vector3.right * .65f, outer);
                m.Triangle(Teal, inner, outer, outer + Vector3.forward * .65f);
                m.Box(Teal, outer.x, 2.405f, outer.z + .325f, .038f, .15f, .65f);
                m.Box(Teal, outer.x + .325f, 2.405f, outer.z, .65f, .15f, .038f);
            }
            if (stage != DamageStage.PartialCollapse)
                m.Box(Teal, -HalfWidth - .14f, 3.16f, -HalfDepth - .14f, .33f, .77f, .33f);
        }

        private static void Pendant(BlockMesh m, float x, float z)
        {
            m.Box(Shadow, x, 2.99f, z, .02f, 1.14f, .02f);
            m.Tube(Timber, new Vector3(x, 2.24f, z), new Vector3(x, 2.45f, z), .23f, .075f, 12);
            m.Box(Ivory, x, 2.23f, z, .29f, .033f, .29f);
        }

        private readonly struct Facade
        {
            private readonly BlockMesh mesh;
            private readonly float edge, yaw;
            private readonly Quaternion rotation;

            public Facade(BlockMesh mesh, int face, float edge)
            {
                this.mesh = mesh;
                this.edge = edge;
                yaw = face * 90;
                rotation = Quaternion.Euler(0, yaw, 0);
            }

            public Vector3 Point(float x, float y, float depth) => rotation * new Vector3(x, y, -edge - depth);

            public void Panel(Paint paint, float x, float y, float w, float h, float d, float offset, float tilt = 0)
            {
                Vector3 p = Point(x, y, offset);
                mesh.Box(paint, p.x, p.y, p.z, w, h, d, yaw, tilt);
            }
        }

        private static void Elevation(BlockMesh m, int face, float half, float edge, DamageStage stage)
        {
            var f = new Facade(m, face, edge);
            float step = half * 2 / 5;
            for (int bay = 0; bay < 5; bay++)
            {
                float x = (bay - 2) * step;
                bool cafe = face == 0 ? bay < 3 : bay >= 3;
                bool entrance = face == 0 ? bay == 1 || bay == 3 : bay == 1;
                Paint frame = cafe ? Teal : face == 0 ? Shadow : Rust;
                f.Panel(Stone, x, 3.14f, step, .84f, .34f, -.07f);
                f.Panel(frame, x, 2.68f, step, .12f, .24f, -.01f);
                f.Panel(Shadow, x, 2.22f, step, .057f, .14f, -.012f);
                f.Panel(Stone, x, .105f, step, .21f, .46f, -.01f);
                for (int side = -1; side <= 1; side += 2)
                    f.Panel(Stone, x + side * (step / 2 - .09f), 1.42f, .18f, 2.84f, .43f, -.05f);
                float halfPane = (step - .36f) / 2;
                f.Panel(frame, x, 1.41f, .066f, 2.46f, .16f, -.025f);
                for (int side = 0; side < 2; side++)
                {
                    float left = x + (side - 1) * halfPane;
                    float right = left + halfPane;
                    float sill = entrance ? .21f : .47f;
                    if (!entrance) f.Panel(frame, (left + right) / 2, .34f, halfPane, .28f, .17f, -.02f);
                    bool broken = (bay * 2 + side + face * 3) % 5 < (int)stage;
                    Vector3 Pane(float u, float y) => f.Point(u, y, -.063f);
                    if (!broken)
                    {
                        m.Quad(DisplayPane, Pane(left, sill), Pane(left, 2.64f), Pane(right, 2.64f), Pane(right, sill));
                        if (entrance)
                            f.Panel(Cloud, x + (side * 2 - 1) * .14f, 1.18f, .032f, .74f, .11f, -.009f);
                    }
                    else
                    {
                        for (int k = 0; k < 5; k++)
                        {
                            float a = left + halfPane * k / 5;
                            m.Triangle(Glass, Pane(a, 2.64f), Pane(a + halfPane / 5, 2.64f),
                                Pane(a + .08f, 2.53f - (k * 3 + bay) % 5 * .086f));
                        }
                    }
                }
                if (entrance) f.Panel(Stone, x, .062f, step - .3f, .124f, .4f, .41f);
                if (stage >= DamageStage.ExposedFacade && (bay + face) % 3 == 0) continue;

                // Short sloped fabric awning under each fascia, within the 70 cm plot setback.
                int stripes = cafe ? 1 : 9;
                for (int i = 0; i < stripes; i++)
                {
                    float a = x - step / 2 + step * i / stripes;
                    float b = a + step / stripes;
                    Paint cloth = i % 2 == 0 ? frame : Ivory;
                    m.Quad(cloth, f.Point(a, 2.48f, .65f), f.Point(a, 2.78f, .06f),
                        f.Point(b, 2.78f, .06f), f.Point(b, 2.48f, .65f));
                    f.Panel(cloth, (a + b) / 2, 2.405f, b - a, .15f, .038f, .65f);
                }
            }
            if (stage == DamageStage.PartialCollapse) return;
            Sign(f, face == 0 ? -step : step * 1.5f, step * (face == 0 ? 3 : 2), Teal);
            if (face == 0) Sign(f, step * 1.5f, step * 2, Ivory);
            else Sign(f, -step, step * 3, Rust);
        }

        // Raised strokes spell 커피, 서점 and 국수. No runtime font or external sign textures.
        private static void Sign(Facade f, float x, float width, Paint background)
        {
            f.Panel(background, x, 3.16f, width - .025f, .77f, .23f, .19f);
            f.Panel(Shadow, x, 3.55f, width, .045f, .39f, .23f);
            Paint ink = background == Ivory ? Shadow : Ivory;
            void Line(float a, float b, float c, float d)
            {
                float dx = c - a, dy = d - b;
                f.Panel(ink, x + (a + c) * .5f, 3.16f + (b + d) * .5f,
                    Mathf.Sqrt(dx * dx + dy * dy) + .038f, .056f, .052f, .325f, Mathf.Atan2(dy, dx) * Mathf.Rad2Deg);
            }
            if (background == Teal)
            {
                // Cup and saucer to the left of the raised name.
                Line(-1.43f,.07f,-1.05f,.07f);
                Line(-1.43f,.07f,-1.37f,-.13f);
                Line(-1.37f,-.13f,-1.12f,-.13f);
                Line(-1.12f,-.13f,-1.05f,.07f);
                Line(-1.47f,-.225f,-1,-.225f);
                Line(-1.05f,.05f,-.96f,.05f);
                Line(-.96f,.05f,-.96f,-.045f);
                Line(-.96f,-.045f,-1.08f,-.045f);
                Line(-1.31f,.18f,-1.34f,.25f);
                Line(-1.17f,.18f,-1.20f,.25f);
                Line(-.6f,.2f,-.34f,.2f); Line(-.34f,.2f,-.34f,-.18f); Line(-.6f,.012f,-.34f,.012f);
                Line(-.22f,0,-.12f,0); Line(-.12f,.25f,-.12f,-.25f);
                Line(.1f,.18f,.43f,.18f); Line(.1f,-.17f,.43f,-.17f);
                Line(.16f,.18f,.16f,-.17f); Line(.37f,.18f,.37f,-.17f); Line(.57f,.25f,.57f,-.25f);
            }
            else if (background == Ivory)
            {
                Line(-.46f,.19f,-.62f,-.17f); Line(-.46f,.13f,-.3f,-.16f);
                Line(-.27f,.04f,-.13f,.04f); Line(-.13f,.25f,-.13f,-.25f);
                Line(.1f,.23f,.39f,.23f); Line(.245f,.23f,.09f,.02f); Line(.245f,.22f,.4f,.02f);
                Line(.4f,.14f,.55f,.14f); Line(.55f,.26f,.55f,.01f);
                Line(.17f,-.07f,.55f,-.07f); Line(.17f,-.23f,.55f,-.23f);
                Line(.17f,-.07f,.17f,-.23f); Line(.55f,-.07f,.55f,-.23f);
            }
            else
            {
                Line(-.54f,.25f,-.2f,.25f); Line(-.2f,.25f,-.2f,.11f); Line(-.61f,.055f,-.13f,.055f);
                Line(-.37f,.055f,-.37f,-.07f); Line(-.54f,-.07f,-.2f,-.07f); Line(-.2f,-.07f,-.2f,-.25f);
                Line(.35f,.25f,.14f,.03f); Line(.35f,.25f,.56f,.03f);
                Line(.11f,-.05f,.59f,-.05f); Line(.35f,-.05f,.35f,-.26f);
            }
        }

        // Called with the mesh belonging to this column and storey, including moving pieces.
        public static void Upper(BlockMesh m, int face, float edge, float x, float step, float y, DamageStage stage)
        {
            var f = new Facade(m, face, edge);
            f.Panel(Stone, x, y - 1.56f, step, .16f, .39f, .135f);
            if (stage >= DamageStage.ExposedFacade) return;
            for (int side = -1; side <= 1; side += 2)
            {
                float pier = x + side * (step * .5f - .115f);
                f.Panel(Brick, pier, y + .04f, .22f, 3.04f, .31f, .092f);
                f.Panel(Sand, pier - side * .103f, y + .04f, .042f, 3.04f, .38f, .136f);
            }
            f.Panel(Shadow, x, y + 1.07f, step * .77f, .08f, .44f, .18f);
            f.Panel(Ivory, x, y + 1.13f, step * .77f, .065f, .46f, .18f);
        }

        public static void Roof(BlockMesh m, float h)
        {
            for (int side = -1; side <= 1; side += 2)
            {
                m.Box(Stone, 0, h + .45f, side * 7.58f, 14.5f, .46f, .22f);
                m.Box(Stone, side * 7.14f, h + .45f, 0, .22f, .46f, 14.94f);
                for (int i = -4; i <= 4; i++)
                {
                    m.Box(Slate, i * 1.75f, h + .93f, side * 7.58f, .055f, .58f, .055f);
                    m.Box(Slate, side * 7.14f, h + .93f, i * 1.86f, .055f, .58f, .055f);
                }
                for (int rail = 0; rail < 2; rail++)
                {
                    float y = h + .91f + rail * .31f;
                    m.Box(Slate, 0, y, side * 7.58f, 14.32f, .053f, .053f);
                    m.Box(Slate, side * 7.14f, y, 0, .053f, .053f, 15.17f);
                }
            }
            m.Box(Shadow, 1.14f, h + 1.29f, -.39f, 1.07f, 2.06f, .1f);
            m.Box(Teal, 1.14f, h + 1.26f, -.46f, .94f, 1.96f, .06f);
            m.Box(Ivory, 1.14f, h + 2.36f, -.63f, 1.38f, .08f, .64f);
            for (int i = 0; i < 3; i++)
            {
                float x = (i - 1) * 2;
                m.Box(Cloud, x, h + .65f, -1.7f, .46f, .43f, .88f);
                for (int j = -4; j <= 4; j++)
                    m.Box(Slate, x, h + .66f + j * .066f, -3.96f, 1.29f, .029f, .055f);
            }
            m.Box(Cloud, 0, h + .65f, -1.17f, 4.45f, .43f, .44f);
        }
    }
}
