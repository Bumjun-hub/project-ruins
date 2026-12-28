using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    // E-corner only. The same grid feeds the intact mesh, the surviving shell and
    // each falling room. All dimensions are in the building's local space.
    internal readonly struct ShopFrame
    {
        public const float Post = .32f;
        private const float Slab = .24f, Skin = .18f, Beam = .29f;
        private readonly int bays, rows, floors, side;
        private readonly float width, length;
        private readonly Paint facade;

        public ShopFrame(Site site)
        {
            bays = StructurePlan.Bays(site);
            rows = CollapseSequence.Rows(site);
            floors = site.Floors;
            side = (site.Variant & 1) == 0 ? -1 : 1;
            width = (site.Width - 1.4f) / bays;
            length = (site.Depth - 1.4f) / rows;
            facade = StreetGeometry.Wall(site.Variant);
        }

        public void Standing(BlockMesh mesh, Site site, bool collapsed, bool distant)
        {
            mesh.Section(-1, 0);
            mesh.Box(Stone, 0, .0675f, 0, width * bays, .135f, length * rows);
            for (int bay = 0; bay < bays; bay++)
            {
                int count = collapsed ? StructurePlan.RemainingFloors(site, bay) : floors;
                for (int floor = 0; floor < count; floor++)
                {
                    mesh.Section(floor == 0 ? -1 : bay, floor);
                    for (int row = 0; row < rows; row++)
                        Room(mesh, mesh, bay, row, floor, distant);
                }
            }
        }

        // Horizontal members follow the ceiling. Uprights and partitions hinge at
        // their feet. Shared posts belong to the bay towards the surviving wing.
        public void Room(BlockMesh deck, BlockMesh upright, int bay, int row, int floor, bool distant)
        {
            float x = (bay + .5f - bays * .5f) * width;
            float z = (row + .5f - rows * .5f) * length;
            float datum = .6f + floor * 3.2f;
            float bottom = floor == 0 ? .135f : datum + Slab;
            bool roof = floor == floors - 1;
            float ceiling = datum + 3.2f - (roof ? .21f : 0);
            // The existing cornice is the roof plate. Intermediate decks finish
            // exactly at the seating height used by the landing animation.
            if (!roof) deck.Box(facade, x, ceiling + Slab / 2, z, width, Slab, length);
            float left = Axis(bay, bays, width), right = Axis(bay + 1, bays, width);
            float front = Axis(row, rows, length), back = Axis(row + 1, rows, length);
            float near = side < 0 ? left : right, far = side < 0 ? right : left;
            bool oppositeEdge = side < 0 ? bay == bays - 1 : bay == 0;
            bool lastRow = row == rows - 1;
            float h = ceiling - bottom;
            void Column(float cx, float cz) =>
                upright.Box(Concrete, cx, bottom + h / 2, cz, Post, h, Post);
            void Across(float cz) =>
                deck.Box(Stone, (left + right) / 2, ceiling - Beam / 2, cz, right - left - Post, Beam, .26f);
            void Along(float cx) =>
                deck.Box(Stone, cx, ceiling - Beam / 2, (front + back) / 2, .26f, Beam, back - front - Post);

            if (!distant)
            {
                Column(near, front);
                Across(front);
                Along(near);
                if (oppositeEdge) { Column(far, front); Along(far); }
                if (lastRow) { Column(near, back); Across(back); }
                if (lastRow && oppositeEdge) Column(far, back);
            }

            // Leave the shop floor open except for a rear service strip. Upstairs,
            // a central corridor connects pairs of rooms through real doorways.
            bool shop = floor == 0;
            bool corridor = row == rows / 2;
            int joint = side < 0 ? bay : bay + 1;
            float gap = distant ? 0 : Post;
            float clear = distant ? h : h - Beam;
            if ((joint == 2 || joint == 4) && (shop ? lastRow : !corridor))
                Partition(upright, near, bottom, (front + back) / 2, back - front - gap, clear, false, false, distant);
            if (shop ? lastRow : row == rows / 2 || row == rows / 2 + 1)
                Partition(upright, (left + right) / 2, bottom, front, right - left - gap, clear,
                    true, bay % 2 == 0, distant);
        }

        // Keep fifteen column stumps on the original grid. Omit the failed
        // outer line and the rear line occupied by the last standing wall.
        public Vector2 Stump(int column, int row) =>
            new(Axis(column + (side < 0 ? 1 : 0), bays, width), Axis(row * 2, rows, length));

        private static float Axis(int index, int count, float pitch)
        {
            float inset = Skin + Post / 2;
            return (index - count * .5f) * pitch + (index == 0 ? inset : index == count ? -inset : 0);
        }

        private static void Partition(BlockMesh wall, float x, float y, float z, float span, float height,
            bool across, bool door, bool distant)
        {
            const float opening = 1.04f, head = 2.12f;
            void Panel(Paint finish, float offset, float bottom, float w, float h, float thickness)
            {
                if (across) wall.Box(finish, x + offset, y + bottom + h / 2, z, w, h, thickness);
                else wall.Box(finish, x, y + bottom + h / 2, z + offset, thickness, h, w);
            }
            void Run(float offset, float w)
            {
                if (distant) { Panel(Plaster, offset, 0, w, height, .12f); return; }
                Panel(Plaster, offset, .12f, w, height - .12f, .12f);
                Panel(Stone, offset, 0, w, .12f, .145f);
            }
            if (!door) { Run(0, span); return; }
            float flank = (span - opening) / 2;
            for (int s = -1; s <= 1; s += 2)
            {
                Run(s * (opening + flank) / 2, flank);
                if (!distant) Panel(Slate, s * (opening - .055f) / 2, 0, .055f, head, .155f);
            }
            Panel(Plaster, 0, head, opening, height - head, .12f);
            if (!distant) Panel(Slate, 0, head - .06f, opening - .11f, .06f, .155f);
        }

        // Build the wall around the pane rather than covering a solid backing.
        public static void Surround(BlockMesh mesh, Quaternion rotation, float edge, float x, float step,
            float width, int floor, bool top, Paint finish)
        {
            bool ground = floor == 0;
            float bottom = ground ? 0 : .6f + floor * 3.2f + Slab;
            float ceiling = ground ? 3.64f : .6f + (floor + 1) * 3.2f - (top ? .21f : 0);
            float sill = ground ? .135f : 1.32f + floor * 3.2f;
            float head = ground ? 2.785f : 3.18f + floor * 3.2f;
            float offset = ground ? .08f : 0;
            void Strip(float centre, float low, float high, float w)
            {
                var p = rotation * new Vector3(centre, (low + high) / 2, -edge + (Skin - offset) / 2);
                mesh.Box(ground ? Slate : finish, p.x, p.y, p.z, w, high - low, Skin + offset, rotation.eulerAngles.y);
            }
            float jamb = (step - width) / 2;
            Strip(x - (width + jamb) / 2, bottom, ceiling, jamb);
            Strip(x + (width + jamb) / 2, bottom, ceiling, jamb);
            Strip(x, bottom, sill, width);
            Strip(x, head, ceiling, width);
        }
    }
}
