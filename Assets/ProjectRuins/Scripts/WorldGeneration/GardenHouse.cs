using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    internal static class GardenHouse
    {
        // Standalone-only surroundings beyond the garden boundary.
        public static BlockMesh Horizon(int side, int seed)
        {
            var m = new BlockMesh();
            var rng = new System.Random(seed ^ (side * 7919));
            for (int row = -3; row <= 3; row++)
            {
                float rise = 4 + rng.Next(4) * 3;
                float x = side * (39 + rng.Next(5));
                float z = row * 14;
                m.Box(District, x, rise/2, z, 12, rise, 11);
                m.Box(Slate, x, rise, z, 12.6f, .25f, 11.6f);
                m.Box(Stone, x+2, rise+.6f, z-2, 4, 1.2f, 3);
                for (int floor=0;floor<rise/3-1;floor++)
                    for (int i=-1;i<=1;i++)
                        m.Box(Pane, x-side*6, 2+3*floor, z+i*3, .2f, 1.52f, 2);
            }
            m.Box(Moss,0,0,side*60,136,.21f,20);
            for (int i=-4; i<=4; i++)
            {
                float x=i*6;
                m.DistantTree(rng.Next(), new Vector3(x, .1f, side*(51+rng.Next(3))));
                float h = 6 + rng.Next(10);
                m.Box(District,x*1.8f,h/2,side*63,10,h,8);
                m.Box(Stone,x*1.8f,h,side*63,10.3f,.3f,8.2f);
            }
            return m;
        }

        // Front is -X. Rotate the entire parcel on the west side, including the gate and path.
        public static BlockMesh Build(GardenLot lot)
        {
            var m = new BlockMesh();
            float setback = Mathf.Abs(lot.X) - 11.25f;
            float height = .45f + lot.Floors * 3;
            Paint wall = (lot.Variant / 3 % 3) switch { 0 => Sand, 1 => Brick, _ => Limestone };
            Paint roof = (lot.Variant & 8) == 0 ? Slate : Rust;
            m.Box(Leaf, 20 - Mathf.Abs(lot.X), .025f, 0, 17.45f,.05f,14.95f);
            var rng = new System.Random(lot.Variant);
            for (int i=0; i<15; i++)
            {
                float z = (i % 2 == 0 ? 1 : -1) * (1.6f + (float)rng.NextDouble()*4.2f);
                float x = -setback + 1.6f + (float)rng.NextDouble()*(setback-6.35f);
                float size = .18f + .25f*(float)rng.NextDouble();
                m.Round(i%3 == 0 ? Olive : Moss,new Vector3(x,.08f,z),new Vector3(size,size*.73f,size));
            }
            m.Box(Stone, 0,.24f,0, 8.35f,.48f,9.85f);
            m.Box(wall, 0,.45f + (height-.45f)/2,0, 8,height-.45f,9.6f);

            // Pitched roof with gable ends, raised seams, rain gutters and a masonry chimney.
            for (int s = -1; s <= 1; s += 2)
            {
                float z = s * 4.8f;
                m.Triangle(wall, new Vector3(-4*s,height,z), new Vector3(4*s,height,z), new Vector3(0,height+2,z));
                m.Box(roof, s*2.21f,height+.895f,0,5.02f,.19f,10.55f,0,-s*26.565f);
                for (int k=-8;k<=8;k++)
                    m.Box(roof,s*2.21f,height+1,k*.62f,5.01f,.05f,.04f,0,-s*26.565f);
                m.Box(Grate,s*4.48f,height-.28f,0,.16f,.14f,10.56f);
                m.Box(Grate,s*4.12f,(height-.26f)/2,4.55f,.1f,height-.26f,.1f);
                for (int floor=0;floor<lot.Floors;floor++)
                {
                    float y = 2 + floor*3;
                    for (int i=-1; i<=1; i++)
                    {
                        if (s < 0 && i == 0 && floor == 0) continue;
                        float u = i*3.05f;
                        m.Box(Shadow,s*4.025f,y,u,.1f,1.66f,2.02f);
                        m.Box(Pane,s*4.08f,y,u,.048f,1.45f,1.83f);
                        m.Box(Cloud,s*4.12f,y,u,.05f,1.52f,.066f);
                        m.Box(Cloud,s*4.12f,y+.33f,u,.05f,.052f,1.88f);
                        m.Box(Stone,s*4.15f,y-.85f,u,.37f,.13f,2.13f);
                    }
                    for(int i=-1;i<=1;i+=2)
                    {
                        m.Box(Shadow,i*1.94f,y,z,1.69f,1.55f,.14f);
                        m.Box(SkyPane,i*1.94f,y,z+s*.08f,1.47f,1.33f,.06f);
                    }
                }

                m.Box(Timber,-5.56f,1.57f,s*1.16f,.15f,2.3f,.15f);
                m.Box(Moss,-setback+.54f,.48f,s*4.4f,.84f,.91f,5.88f);
                for (int j=0;j<10;j++)
                    m.Box(Timber,-setback,.59f,s*(1.22f+j*.655f),.13f,1.13f,.145f);
                for(int j=0;j<2;j++)
                    m.Box(Timber,-setback,.42f+j*.49f,s*4.3f,.1f,.1f,6.43f);
            }
            m.Box(Brick,1.8f,height+1.48f,2.81f,.85f,2.62f,.97f);
            m.Box(Stone,1.8f,height+2.81f,2.81f,1.02f,.18f,1.11f);
            m.Box(Shadow,-4.08f,1.55f,0,.2f,2.24f,1.54f);
            m.Box(Teal,-4.19f,1.51f,0,.085f,2.1f,1.31f);
            m.Box(Glass,-4.24f,1.98f,0,.06f,.78f,.86f);
            m.Box(Yellow,-4.27f,1.41f,.45f,.08f,.08f,.18f);
            m.Box(roof,-4.99f,2.8f,0,2.34f,.18f,3.15f,0,7);
            m.Box(Stone,-4.95f,.24f,0,1.96f,.48f,2.75f);
            for(int i=0;i<2;i++) m.Box(Concrete,-6.1f-i*.36f,.17f-i*.06f,0,.36f,.34f-i*.12f,2.15f);
            m.Box(Paving,-(setback+6.64f)/2,.065f,0,setback-6.64f,.13f,1.68f);
            m.Box(Slate,-setback,.58f,1.02f,.12f,1.16f,.12f);
            m.Box(Teal,-setback,1.21f,1.02f,.47f,.33f,.34f);
            m.Box(Shadow,-setback-.24f,1.26f,1.02f,.02f,.04f,.24f);
            return m;
        }
    }
}
