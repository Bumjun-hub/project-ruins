using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    internal static class YardDetails
    {
        // The sitting area occupies the strip between the wall and the planting bed.
        internal static void Build(GardenLot lot, BlockMesh yard, BlockMesh seat, BlockMesh loose, BlockMesh remains)
        {
            float side = -Mathf.Sign(lot.TreeZ);
            const float x = -5.28f;
            float z = side * 3.46f;
            Paint enamel = (lot.Variant & 32) == 0 ? Teal : Blue;
            for (int i=0;i<4;i++)
                for (int j=0;j<5;j++)
                    yard.Box(Stone,-4.68f-i*.6f,.054f,side*(1.86f+.6f*j),.589f,.032f,.589f);
            for (int i=-1; i<=1; i+=2)
            {
                for (int j=-1; j<=1; j+=2)
                {
                    yard.Box(Grate,x+i*.36f,.41f,z+j*.58f,.052f,.72f,.052f);
                    seat.Box(Timber,.24f+i*.22f,.2f,j*.215f,.045f,.42f,.045f);
                }
                yard.Box(Grate,x,.71f,z+i*.58f,.9f,.073f,.055f);
                seat.Box(enamel,.48f,.62f,i*.215f,.044f,.63f,.047f);
            }
            for (int i=0;i<7;i++)
                yard.Box(Timber,x,.795f,z+(i-3)*.2f,.98f,.08f,.188f);
            for (int i=0;i<4;i++)
            {
                seat.Box(enamel,.24f,.43f,(i-1.5f)*.126f,.51f,.05f,.116f);
                seat.Box(Timber,.48f,.76f,(i-1.5f)*.121f,.048f,.34f,.095f);
                remains.Box(Timber,-6.24f-i*.18f,.093f+i*.015f,side*(2.13f+i*.14f),.095f,.049f,.49f,17*i);
            }
            // Terracotta pots with rolled lips, dark soil and ceramic feet.
            for (int i=0;i<3;i++)
            {
                var foot = new Vector3(-4.71f-i*.44f,.05f,-side*(2.04f+.37f*i));
                float h = .28f + .092f*i, radius = h*.56f;
                var rim = foot+Vector3.up*h;
                yard.Tube(Brick,foot,rim,radius*.68f,radius,12);
                yard.Tube(Rust,rim-Vector3.up*.057f,rim,radius+.024f,radius+.024f,12);
                yard.Round(Shadow,rim-Vector3.up*.024f,new Vector3(radius,.031f,radius));
                for (int j=0;j<7;j++)
                {
                    var tip = rim+Quaternion.Euler(0,j*137,0)*new Vector3(radius,.11f+j*.024f,0);
                    loose.Tube(Moss,rim,tip,.013f,.006f,4);
                    loose.Round(j%3 == 0 ? Yellow : Olive,tip,new Vector3(.065f,.057f,.062f));
                }
            }

            // Different households leave a breakfast setting or watering can behind.
            var basePoint = new Vector3(x,.835f,z);
            if ((lot.Variant & 2) == 0)
            {
                loose.Box(Ivory,x,.852f,z-.19f,.47f,.033f,.33f,-11);
                for (int j=0;j<3;j++)
                    loose.Box(Slate,x-.05f,.87f,z-.26f+j*.053f,.29f,.005f,.015f,-11);
                var cup = basePoint + Vector3.forward*.26f;
                loose.Tube(Cloud,cup,cup+Vector3.up*.175f,.085f,.11f,12);
                loose.Round(Shadow,cup+Vector3.up*.16f,new Vector3(.105f,.014f,.105f));
                Handle(cup+Vector3.up*.091f,.087f,.061f,Cloud);
            }
            else
            {
                loose.Tube(enamel,basePoint,basePoint+Vector3.up*.31f,.205f,.17f,14);
                loose.Round(Grate,basePoint+Vector3.up*.297f,new Vector3(.17f,.021f,.17f));
                var spout = basePoint + new Vector3(0,.39f,-.51f);
                loose.Tube(enamel,basePoint+new Vector3(0,.08f,-.13f),spout,.065f,.03f);
                loose.Tube(Cloud,spout,spout+new Vector3(0,.062f,-.085f),.03f,.084f,9);
                Handle(basePoint+Vector3.up*.16f,.155f,.142f,enamel);
            }

            void Handle(Vector3 center, float offset, float r, Paint paint)
            {
                var last = center + new Vector3(0,r,offset);
                for (int j=1;j<=8;j++)
                {
                    float t = j*Mathf.PI/8;
                    var next = center+new Vector3(0,r*Mathf.Cos(t),offset+r*Mathf.Sin(t));
                    loose.Tube(paint,last,next,.016f,.016f);
                    last = next;
                }
            }
        }
    }
}
