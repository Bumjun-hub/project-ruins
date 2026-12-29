using System;
using ProjectRuins.Simulation;
using UnityEngine;
using static ProjectRuins.WorldGeneration.Paint;

namespace ProjectRuins.WorldGeneration
{
    // Every moving part has a local hinge. The owner releases all meshes with the region.
    internal sealed class HouseDamageView
    {
        private readonly GardenLot lot;
        private readonly Transform[] glass = new Transform[4], shards = new Transform[4];
        private readonly Transform[] roof = new Transform[8], posts = new Transform[2], rails = new Transform[2];
        private readonly Transform door, porch, porchCover, chair, loose, wreckage;
        private readonly Transform[] torn = new Transform[8];
        private bool initialized;
        public HouseDamage State { get; private set; }

        public HouseDamageView(GardenLot lot, GardenHouse house, Func<BlockMesh, string, Transform> attach)
        {
            this.lot = lot;
            for (int i = 0; i < glass.Length; i++)
            {
                glass[i] = attach(house.Panes[i], "Glazing " + i);
                shards[i] = attach(house.Shards[i], "Broken glass " + i);
            }

            var finish = GardenHouse.RoofPaint(lot);
            for (int i = 0; i < roof.Length; i++)
            {
                int s = i < 4 ? -1 : 1;
                var sheet = new BlockMesh();
                sheet.Box(finish,-s*1.95f,0,0,4.925f,.18f,1.19f);
                for (int seam=-1;seam<=1;seam+=2)
                    sheet.Box(finish,-s*1.95f,.11f,seam*.29f,4.925f,.045f,.041f);
                sheet.Box(Timber,-s*1.95f,-.125f,0,4.46f,.12f,.14f);
                roof[i] = attach(sheet, "Roof bay " + i);
                roof[i].localPosition = new Vector3(s*3.95f,lot.Eaves+.025f,(i%4-1.5f)*1.2f);
                // Three bays tear on impact. Their remaining timbers settle onto the attic floor.
                if (Order(i) < 3)
                {
                    var debris = new BlockMesh();
                    for (int j=0; j<5; j++)
                    {
                        float length = 1.05f + ((lot.Variant >> (j*3+i)) & 7)*.19f;
                        debris.Box(j%2 == 0 ? finish : Timber,-s*(.94f+j*.39f),.075f+j*.052f,
                            (j%3-1)*.26f,length,.095f,.24f,j*13-25,j*3-8);
                    }
                    debris.Box(Timber,-s*2.16f,.25f,.11f,3.28f,.15f,.14f,6,s*9);
                    torn[i] = attach(debris,"Fractured bay " + i);
                    torn[i].localPosition = roof[i].localPosition;
                }
            }

            var entry = new BlockMesh();
            entry.Box(Teal,0,1.065f,-.69f,.095f,2.13f,1.38f);
            entry.Box(Glass,-.054f,1.47f,-.69f,.036f,.79f,.86f);
            entry.Box(Yellow,-.086f,1,-1.18f,.09f,.07f,.19f);
            for (int i=0;i<2;i++) entry.Box(Shadow,-.05f,.54f,-.69f,.018f,.035f,1.06f);
            door = attach(entry,"Door");
            door.localPosition = new Vector3(-4.04f,.48f,.69f);
            var awning = new BlockMesh();
            awning.Box(finish,-1.09f,0,1.09f,2.18f,.16f,.97f);
            awning.Box(finish,-1.09f,0,-1.09f,2.18f,.16f,.97f);
            var cover = new BlockMesh();
            cover.Box(finish,-1.09f,0,0,2.18f,.16f,1.21f);
            awning.Box(Cloud,-2.14f,-.06f,0,.14f,.22f,3.26f);
            for (int k=-2;k<=2;k++) awning.Box(Timber,-1.07f,-.12f,k*.62f,2.13f,.11f,.095f);
            porch = attach(awning,"Porch");
            porch.localPosition = new Vector3(-4,2.94f,0);
            porchCover = attach(cover,"Porch cover");
            porchCover.SetParent(porch,false);
            for (int i=0; i<2; i++)
            {
                int s = 2*i-1;
                var post = new BlockMesh();
                post.Box(Timber,0,1.08f,0,.15f,2.16f,.15f);
                post.Box(Grate,0,.11f,0,.18f,.22f,.18f);
                posts[i] = attach(post, "Porch post " + i);
                posts[i].localPosition = new Vector3(-5.56f,.48f,s*1.16f);
                var fence = new BlockMesh();
                for (int j=1;j<10;j+=2)
                    fence.Box(Timber,0,.55f,s*(1.22f+j*.655f),.12f,1.1f,.13f);
                for (int j=0;j<2;j++)
                    fence.Box(Timber,-.06f,.39f+j*.49f,s*4.3f,.1f,.1f,6.43f);
                rails[i] = attach(fence,"Fence rails " + i);
                rails[i].localPosition = new Vector3(GardenLot.Fence-Mathf.Abs(lot.X),.095f,0);
            }
            var yard = new BlockMesh();
            var seat = new BlockMesh();
            var belongings = new BlockMesh();
            var remnants = new BlockMesh();
            YardDetails.Build(lot, yard, seat, belongings, remnants);
            attach(yard,"Garden table and pots");
            loose = attach(belongings,"Personal items");
            wreckage = attach(remnants,"Fallen slats");
            chair = attach(seat,"Chair");
            chair.localPosition = new Vector3(-5.97f,.08f,-Mathf.Sign(lot.TreeZ)*2.36f);
        }

        private int Order(int i) => (i*5 + lot.Variant%8)%8;

        public void Evaluate(double year, DecayEnvironment climate)
        {
            var next = HouseDamage.Evaluate(lot, year, climate);
            if (!initialized || State.BrokenGroups != next.BrokenGroups)
                for (int i=0;i<glass.Length;i++)
                {
                    glass[i].gameObject.SetActive(i >= next.BrokenGroups);
                    shards[i].gameObject.SetActive(i < next.BrokenGroups);
                }
            if (!initialized || State.Roof != next.Roof)
                for (int i=0;i<roof.Length;i++)
                {
                    int order = Order(i);
                    float t = Mathf.Clamp01((next.Roof - order*.083f)/.41f);
                    if (torn[i] != null)
                    {
                        bool failed = t > .94f;
                        if (torn[i].gameObject.activeSelf != failed || !initialized)
                        {
                            torn[i].gameObject.SetActive(failed);
                            roof[i].gameObject.SetActive(!failed);
                        }
                    }
                    float drop = .22f*t + .78f*t*t*t;
                    float angle = Mathf.Lerp(26.565f, 1.5f + order*1.12f, drop);
                    roof[i].localRotation = Quaternion.Euler(0,0,i<4 ? angle : -angle);
                    // Keep the ridge ends from crossing as the pitch flattens.
                    roof[i].localScale = new Vector3(.8944272f / Mathf.Cos(angle*Mathf.Deg2Rad),1,1);
                }
            if (!initialized || State.Door != next.Door)
                door.localRotation = Quaternion.Euler(0,-31*next.Door,0);
            if (!initialized || State.Porch != next.Porch)
            {
                float drop = Mathf.Clamp01((next.Porch-.18f)/.82f);
                porch.localRotation = Quaternion.Euler(0,0,7+66*drop*drop);
                porchCover.gameObject.SetActive(drop < .71f);
                for (int i=0;i<2;i++)
                    posts[i].localRotation = Quaternion.Euler(0,0,99*Mathf.Clamp01((next.Porch-.12f*i)*1.28f));
            }
            if (!initialized || State.Fence != next.Fence)
                for (int i=0;i<2;i++)
                    rails[i].localRotation = Quaternion.Euler(0,0,85*Mathf.Clamp01((next.Fence-.28f*i)*1.4f));
            if (!initialized || State.Furniture != next.Furniture)
                chair.localRotation = Quaternion.Euler(0,0,87*next.Furniture*next.Furniture);
            if (!initialized || State.Abandoned != next.Abandoned)
            {
                loose.gameObject.SetActive(!next.Abandoned);
                chair.gameObject.SetActive(!next.Abandoned);
                wreckage.gameObject.SetActive(next.Abandoned);
            }
            State = next;
            initialized = true;
        }
    }
}
