using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    internal sealed class GardenHouse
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
        public readonly BlockMesh Shell = new();
        public readonly BlockMesh[] Panes = new BlockMesh[4];
        public readonly BlockMesh[] Shards = new BlockMesh[4];

        public GardenHouse(GardenLot lot)
        {
            var m = Shell;
            for (int i = 0; i < Panes.Length; i++)
            {
                Panes[i] = new BlockMesh();
                Shards[i] = new BlockMesh();
            }
            float setback = Mathf.Abs(lot.X) - GardenLot.Fence;
            float height = lot.Eaves;
            Paint wall = (lot.Variant / 3 % 3) switch { 0 => Sand, 1 => Brick, _ => Limestone };
            m.Box(Leaf, 20 - Mathf.Abs(lot.X), .025f, 0, 17.45f,.05f,14.95f);
            var rng = new System.Random(lot.Variant);
            for (int i=0; i<15; i++)
            {
                float z = (i % 2 == 0 ? 1 : -1) * (1.6f + (float)rng.NextDouble()*4.2f);
                float x = -setback + 1.6f + (float)rng.NextDouble()*(setback-6.35f);
                float size = .18f + .25f*(float)rng.NextDouble();
                if (lot.OnPatio(x,z,size) || (x > -5.7f-size && Mathf.Abs(z) < 3.25f+size)) continue;
                m.Round(i%3 == 0 ? Olive : Moss,new Vector3(x,.08f,z),new Vector3(size,size*.73f,size));
            }
            m.Box(Stone, 0,.24f,0, 8.35f,.48f,9.85f);
            m.Box(Interior,0,height/2,0,6.4f,height-.25f,8.26f);
            m.Box(Shadow,0,height-.15f,0,7.95f,.12f,9.55f);
            int window = lot.Variant % 4;
            for (int s = -1; s <= 1; s += 2)
            {
                float z = s*4.8f;
                m.Triangle(wall, new Vector3(-4*s,height,z), new Vector3(4*s,height,z), new Vector3(0,height+2,z));
                m.Triangle(Interior, new Vector3(4*s,height,z), new Vector3(-4*s,height,z), new Vector3(0,height+2,z));
                m.Box(Grate,s*4.48f,height-.28f,0,.16f,.14f,10.56f);
                m.Box(Grate,s*4.12f,(height-.26f)/2,4.55f,.1f,height-.26f,.1f);
                // The gable ends and chimney footing remain above the central roof failure.
                for (int end = -1; end <= 1; end += 2)
                {
                    m.Box(RoofPaint(lot),s*2.21f,height+.895f,end*3.84f,5.02f,.19f,2.88f,0,-s*26.565f);
                    for (int k=4; k<=8; k++)
                        m.Box(RoofPaint(lot),s*2.21f,height+1,end*k*.62f,5.01f,.05f,.04f,0,-s*26.565f);
                }
                for (int i=-2; i<=2; i++)
                {
                    m.Box(Timber,s*2.0f,height+.79f,i*1.17f,4.5f,.16f,.13f,0,-s*26.565f);
                    m.Box(Grate,s*3.95f,height+.04f,i*1.17f,.25f,.13f,.25f);
                }
                for (int floor=0;floor<lot.Floors;floor++)
                {
                    float y = 2 + floor*3;
                    for (int i=-1; i<=1; i++)
                        Opening(s, false, i*3.2f, y, 3.2f, s < 0 && i == 0 && floor == 0);
                    for (int i=-1; i<=1; i+=2) Opening(s, true, i*1.88f, y, 3.76f, false);
                }

                m.Box(Moss,-setback+.54f,.48f,s*4.4f,.84f,.91f,5.88f);
                // Retain the deep posts that carry the garden vines.
                for (int j=0;j<10;j+=2)
                    m.Box(Timber,-setback,.59f,s*(1.22f+j*.655f),.13f,1.13f,.145f);
            }
            m.Box(Brick,1.8f,height+1.48f,2.81f,.85f,2.62f,.97f);
            m.Box(Stone,1.8f,height+2.81f,2.81f,1.02f,.18f,1.11f);
            m.Box(Stone,-4.95f,.24f,0,1.96f,.48f,2.75f);
            for(int i=0;i<2;i++) m.Box(Concrete,-6.1f-i*.36f,.17f-i*.06f,0,.36f,.34f-i*.12f,2.15f);
            m.Box(Paving,-(setback+6.64f)/2,.065f,0,setback-6.64f,.13f,1.68f);
            m.Box(Slate,-setback,.58f,1.02f,.12f,1.16f,.12f);
            m.Box(Teal,-setback,1.21f,1.02f,.47f,.33f,.34f);
            m.Box(Shadow,-setback-.24f,1.26f,1.02f,.02f,.04f,.24f);
            void Opening(int side, bool end, float u, float y, float span, bool door)
            {
                // Positive depth faces outdoors. Keep the recess behind the glass.
                float edge = end ? 4.8f : 4;
                float width = door ? 1.44f : end ? 1.56f : 1.9f;
                float bottom = y - 1.55f, top = bottom + 3;
                float sill = door ? bottom : y - .78f;
                float head = door ? bottom + 2.21f : y + .78f;
                Vector3 At(float along, float up, float depth) => end
                    ? new Vector3(u + along, up, side*(edge+depth))
                    : new Vector3(side*(edge+depth), up, u+along);
                void Panel(BlockMesh mesh, Paint paint, float along, float up, float depth, float w, float h, float d)
                {
                    var p = At(along, up, depth);
                    mesh.Box(paint,p.x,p.y,p.z,end ? w : d,h,end ? d : w);
                }
                for (int k=-1; k<=1; k+=2)
                {
                    Panel(m,wall,k*(span+width)/4,bottom+1.5f,-.12f,(span-width)/2,3,.24f);
                    Panel(m,Shadow,k*width/2,(sill+head)/2,.01f,.094f,head-sill,.14f);
                }
                Panel(m,wall,0,(top+head)/2,-.12f,width,top-head,.24f);
                Panel(m,Shadow,0,head,.02f,width,.09f,.14f);
                if (door) return;
                Panel(m,wall,0,(sill+bottom)/2,-.12f,width,sill-bottom,.24f);
                Panel(m,Stone,0,sill,.06f,width+.22f,.13f,.34f);
                Panel(m,Cloud,0,y,.06f,.052f,1.5f,.07f);
                Panel(m,Cloud,0,y+.33f,.06f,width,.052f,.07f);
                int group = window++ % 4;
                Panel(Panes[group],end ? SkyPane : Pane,0,y,0,width,1.54f,.042f);
                var broken = Shards[group];
                Panel(broken,Glass,width*.25f,y+.55f,0,width*.46f,.39f,.035f);
                // Keep irregular wedges of glass at the jambs and one torn edge on the sill.
                for (int k=-1;k<=1;k+=2)
                {
                    float corner = k*(width*.5f-.04f);
                    float reach = .08f + .19f*(float)rng.NextDouble();
                    float rise = .23f + .53f*(float)rng.NextDouble();
                    Shard(corner,sill,corner-k*reach,sill,corner,sill+rise);
                    Shard(corner,sill+rise*.5f,corner-k*reach*1.45f,sill+.17f,corner,sill+.08f);
                    if (k < 0) Shard(corner,head,corner+.29f,head,corner,head-rise*.63f);
                }
                float point = -.5f + .85f*(float)rng.NextDouble();
                Shard(point,sill,point+.25f,sill,point+.075f,sill+.11f+.17f*(float)rng.NextDouble());

                void Shard(float ax, float ay, float bx, float by, float cx, float cy)
                {
                    var p = At(ax,ay,.018f);
                    var q = At(bx,by,.018f);
                    var r = At(cx,cy,.018f);
                    broken.Triangle(Frosted,p,q,r);
                    broken.Triangle(Frosted,r,q,p);
                }
            }
        }

        internal static Paint RoofPaint(GardenLot lot) => (lot.Variant & 8) == 0 ? Slate : Rust;
    }
}
