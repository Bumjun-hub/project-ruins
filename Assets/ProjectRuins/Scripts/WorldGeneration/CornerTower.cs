using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    // E-corner uses the existing five structural bays on both street elevations.
    internal static class CornerTower
    {
        public const float Ceiling = 3.56f;
        private const float HalfWidth = 7.3f, HalfDepth = 7.8f;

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

            public void Panel(Paint paint, float x, float y, float w, float h, float d, float offset)
            {
                Vector3 p = Point(x, y, offset);
                mesh.Box(paint, p.x, p.y, p.z, w, h, d, yaw);
            }
        }

        public static void Build(BlockMesh m, Site site, Paint wall, DamageStage stage, CollapseView collapse)
        {
            float height = site.FacadeHeight;
            bool falling = stage == DamageStage.PartialCollapse;
            if (falling) RuinGeometry.Shell(m, site, wall);
            else
            {
                m.Box(wall, 0, (height + Ceiling) / 2, 0, 14.6f, height - Ceiling, 15.6f);
                m.Box(Ivory, 0, height, 0, 15.14f, .42f, 16.14f);
                m.Box(Slate, 0, height + .22f, 0, 14.5f, .08f, 15.5f);
                m.Box(Stone, 2.24f, height + 1.37f, 2, 4.3f, 2.26f, 4.7f);
                m.Box(Ivory, 2.24f, height + 2.5f, 2, 4.55f, .22f, 5);
                for (int i = -1; i <= 1; i++)
                {
                    m.Box(Concrete, i * 2, height + .66f, -3, 1.5f, .8f, 1.9f);
                    m.Box(Shadow, i * 2, height + 1.08f, -3, 1.12f, .08f, 1.3f);
                }
                Roof(m, height);
            }
            Lobby(m);
            int bays = StructurePlan.Bays(site);
            for (int face = 0; face < 4; face++)
            {
                float half = face % 2 == 0 ? HalfWidth : HalfDepth;
                float edge = face % 2 == 0 ? HalfDepth : HalfWidth;
                float step = half * 2 / bays;
                var ground = new Facade(m, face, edge);
                ground.Panel(Stone, 0, 3.48f, 2 * half, .48f, .58f, .04f);
                ground.Panel(Shadow, 0, 3.73f, 2 * half + .68f, .09f, .66f, .06f);
                if (face == 0 && !falling)
                {
                    ground.Panel(Slate, 0, 2.91f, 7.64f, .19f, 1.1f, .126f);
                    ground.Panel(BodySand, 0, 2.93f, 7.65f, .055f, .033f, .664f);
                    ground.Panel(Stone, 0, .06f, 5.16f, .12f, .86f, .23f);
                }
                for (int bay = 0; bay < bays; bay++)
                {
                    float x = (bay - 2) * step;
                    LobbyBay(m, ground, face, bay, x, step, stage);
                    int column = face switch { 0 => bay, 1 => 0, 2 => bays - 1 - bay, _ => bays - 1 };
                    int top = falling ? StructurePlan.RemainingFloors(site, column) : site.Floors;
                    for (int floor = 1; floor < site.Floors; floor++)
                    {
                        if (floor >= top && collapse == null) break;
                        var part = floor < top ? m : collapse.Part(column, floor);
                        var damage = floor < top ? stage : DamageStage.ExposedFacade;
                        float y = 2.2f + floor * 3.2f;
                        var f = new Facade(part, face, edge);
                        int sample = (site.Variant % 11 + face + bay * 7 + floor * 3) % 11;
                        bool stripped = damage >= DamageStage.ExposedFacade && sample < (int)damage - 1;
                        if (sample < (int)damage * 3)
                            RuinGeometry.Opening(part, Quaternion.Euler(0, 90 * face, 0), edge, x, y,
                                stripped ? step * .68f : step - .24f, 2.52f, stripped);
                        else
                            f.Panel(sample % 4 == 0 ? SkyPane : Pane, x, y, step - .24f, 2.52f, .08f, .045f);

                        // Individual spandrels and vertical fins follow their own moving floor.
                        f.Panel(Slate, x, y - 1.43f, step - .26f, .34f, .24f, .08f);
                        if (stripped) continue;
                        f.Panel(Slate, x, y + 1.43f, step - .26f, .34f, .24f, .08f);
                        f.Panel(Shadow, x, y, .059f, 2.53f, .07f, .12f);
                        f.Panel(Shadow, x, y + .81f, step - .24f, .043f, .07f, .122f);
                        if (floor == 1 || floor == site.Floors - 1 || floor == 5)
                            f.Panel(Ivory, x, y - 1.48f, step - .26f, .22f, .5f, .16f);
                        for (int side = -1; side <= 1; side += 2)
                        {
                            float pier = x + side * (step / 2 - .07f);
                            bool outer = bay == 0 && side < 0 || bay == bays - 1 && side > 0;
                            if (outer) pier += side * .019f;
                            f.Panel(outer ? Stone : Limestone, pier, y, .14f, 3.2f, .48f, .23f);
                            f.Panel(BodySand, pier, y, .106f, 3.2f, .06f, .493f);
                        }
                    }
                }
            }
        }

        private static void Lobby(BlockMesh m)
        {
            m.Box(Stone, 0, .055f, 0, 14.6f, .11f, 15.6f);
            m.Box(Interior, 0, 3.48f, 0, 14.6f, .16f, 15.6f);
            m.Box(Limestone, 1.59f, 1.76f, 1.8f, 10.54f, 3.52f, 11.14f);
            // Lift doors and a single reception desk behind the continuous glass lobby.
            for (int i = -1; i <= 1; i++)
            {
                float x = i * 2.38f;
                m.Box(Shadow, x, 1.38f, -3.82f, 1.86f, 2.56f, .14f);
                m.Box(Slate, x, 1.33f, -3.91f, 1.61f, 2.44f, .05f);
                m.Box(Shadow, x, 1.33f, -3.95f, .022f, 2.44f, .05f);
                m.Box(BodySand, x, 2.82f, -3.81f, .36f, .105f, .1f);
                m.Box(Cloud, x + .99f, 1.27f, -3.81f, .11f, .36f, .12f);
            }
            m.Box(Slate, -2.6f, .62f, -5.54f, 3.63f, 1.02f, .86f);
            m.Box(Limestone, -2.6f, 1.17f, -5.54f, 3.82f, .08f, .94f);
            for (int i = 0; i < 20; i++)
                m.Box(BodySand, -4.31f + i * .18f, .62f, -5.99f, .052f, .96f, .045f);
            for (int i = -2; i <= 2; i++)
            {
                m.Box(Cloud, i * 2.6f, 3.38f, -5.76f, .11f, .045f, 3.38f);
                m.Box(Stone, -5.68f, .38f, i * 2.7f, .91f, .54f, 1.84f);
            }
        }

        private static void LobbyBay(BlockMesh m, Facade f, int face, int bay, float x, float step, DamageStage stage)
        {
            bool door = face == 0 && bay == 2;
            for (int side = -1; side <= 1; side += 2)
                f.Panel(Limestone, x + side * (step / 2 - .13f), 1.68f, .26f, 3.36f, .73f, -.08f);
            float width = step - .52f;
            f.Panel(Shadow, x, 1.68f, .064f, 3.18f, .13f, -.21f);
            f.Panel(Shadow, x, 2.61f, width, .065f, .13f, -.21f);
            if (face >= 2)
            {
                if (bay < (int)stage) f.Panel(Interior, x, 1.68f, width, 3.18f, .07f, -.25f);
                else f.Panel(bay == 2 ? EntryGlass : Pane, x, 1.68f, width, 3.18f, .07f, -.25f);
                return;
            }
            for (int side = 0; side < 2; side++)
            {
                float a = x + (side - 1) * width / 2;
                float b = a + width / 2;
                Vector3 Pane(float u, float y) => f.Point(u, y, -.235f);
                if ((bay * 2 + side + face * 3) % 5 < (int)stage)
                {
                    for (int k = 0; k < 5; k++)
                    {
                        float left = a + k * width / 10;
                        m.Triangle(Glass, Pane(left, 3.25f), Pane(left + width / 10, 3.25f),
                            Pane(left + .09f, 3.13f - (k * 3 + bay) % 5 * .09f));
                    }
                    continue;
                }
                m.Quad(DisplayPane, Pane(a, .11f), Pane(a, 3.25f), Pane(b, 3.25f), Pane(b, .11f));
                if (door) f.Panel(Cloud, x + (side * 2 - 1) * .15f, 1.29f, .04f, 1.17f, .12f, -.16f);
                else f.Panel(Cloud, (a + b) / 2, 1.1f, b - a, .026f, .014f, -.222f);
            }
        }

        private static void Roof(BlockMesh m, float h)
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
