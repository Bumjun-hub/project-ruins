using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using ProjectRuins.Editor;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectRuins.Tests
{
    public class FractureTests
    {
        [UnityTest]
        public IEnumerator OnlyRemainingPanesShatterAndRewindRestoresTheirMesh()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            world.Generate(1716);
            yield return null;
            var shop = world.PilotShop;
            var impact = shop.transform.Find("Slab impacts").GetComponent<MeshFilter>().sharedMesh;
            var corners = new List<Vector4>();
            var pulses = new List<Vector4>();
            impact.GetUVs(0, corners);
            impact.GetUVs(1, pulses);
            var vertices = impact.vertices;
            var shards = Enumerable.Range(0, corners.Count).Where(i => corners[i].w == 2).ToList();
            var cracks = Enumerable.Range(0, corners.Count).Where(i => corners[i].w == 5).ToList();
            Assert.IsNotEmpty(cracks);
            Assert.IsNotEmpty(shards);
            var group = shop.transform.Find("Collapse");
            double start = shop.Structure.CollapseYear;
            world.Clock.Seek(start);
            int panes = 0;
            foreach (var part in group.GetComponentsInChildren<MeshFilter>())
            {
                var materials = part.GetComponent<MeshRenderer>().sharedMaterials;
                int index = System.Array.FindIndex(materials, m => m.name is "Pane" or "SkyPane");
                if (index < 0) continue;
                var id = part.name.Split(' ');
                int bay = int.Parse(id[1]), row = int.Parse(id[4]), floor = int.Parse(id[7]) - 1;
                double release = CollapseSequence.ForCell(shop.Placement, bay, row, floor).Release;
                var whole = part.sharedMesh;
                Assert.Greater(whole.GetIndexCount(index), 0);
                Assert.IsTrue(cracks.Any(i => pulses[i].x < release &&
                    Mathf.Abs(pulses[i].x + pulses[i].y - (float)release) < .00001f));
                bool side = part.name.EndsWith(" - Side");
                bool OnPane(int i)
                {
                    var delta = vertices[i] - part.transform.localPosition;
                    return pulses[i].x == (float)release && Mathf.Abs(side ? delta.x : delta.z) < .2f
                        && Mathf.Abs(side ? delta.z : delta.x) < 1.1f && delta.y > .7f && delta.y < 2.6f;
                }
                var cut = shards.Where(OnPane).ToArray();
                float area = 0;
                for (int i = 0; i < cut.Length; i += 3)
                {
                    Vector3 a = corners[cut[i]], b = corners[cut[i + 1]], c = corners[cut[i + 2]];
                    area += Vector3.Cross(b - a, c - a).magnitude * .5f;
                }
                float span = side ? (shop.Placement.Depth - 1.4f) / CollapseSequence.Rows(shop.Placement)
                                  : (shop.Placement.Width - 1.4f) / StructurePlan.Bays(shop.Placement);
                Assert.AreEqual(span * .68f * 1.86f, area, .001f, part.name);
                shards.RemoveAll(OnPane);
                world.Clock.Seek(start + release + .001);
                Assert.AreEqual(0, part.sharedMesh.GetIndexCount(index));
                world.Clock.Seek(1000);
                world.Clock.Seek(start + release - .001);
                Assert.AreSame(whole, part.sharedMesh);
                world.Clock.Seek(start);
                panes++;
            }
            Assert.Greater(panes, 0);
            Assert.IsEmpty(shards);
            foreach (var site in world.GetComponentsInChildren<WorldSite>().Where(s => s.Structure != null && s != shop))
            {
                site.transform.Find("Slab impacts").GetComponent<MeshFilter>().sharedMesh.GetUVs(0, corners);
                Assert.IsTrue(corners.All(c => c.w <= 1));
            }
        }

        [UnityTest]
        public IEnumerator ContactEffectsFollowTheLowCornerAndGiveWayToBentSteel()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            foreach (int seed in new[] { 1707, 1716, 471 })
            {
                world.Generate(seed);
                yield return null;
                var shop = world.PilotShop;
                var site = shop.Placement;
                var impact = shop.transform.Find("Slab impacts").GetComponent<MeshFilter>();
                var vertices = impact.sharedMesh.vertices;
                Assert.Less(vertices.Length, 65535);
                var corners = new List<Vector4>();
                var pulses = new List<Vector4>();
                impact.sharedMesh.GetUVs(0, corners);
                impact.sharedMesh.GetUVs(1, pulses);
                var jets = Enumerable.Range(0, vertices.Length).Where(i => corners[i].w == 4).ToList();
                var chips = Enumerable.Range(0, vertices.Length).Where(i => corners[i].w == 3).ToList();
                int rows = CollapseSequence.Rows(site), bays = StructurePlan.Bays(site);
                float x = (site.Width - 1.4f) / bays / 2, z = (site.Depth - 1.4f) / rows / 2;
                double start = shop.Structure.CollapseYear;
                for (int bay = 0; bay < bays; bay++)
                for (int row = 0; row < rows; row++)
                for (int floor = StructurePlan.RemainingFloors(site, bay); floor < site.Floors; floor++)
                {
                    var fall = CollapseSequence.ForCell(site, bay, row, floor);
                    world.Clock.Seek(start + fall.Impact);
                    string id = $"Bay {bay} - Row {row} - Floor {floor + 1}";
                    var slab = shop.transform.Find("Collapse/" + id);
                    bool top = floor == site.Floors - 1;
                    var low = (from sx in new[] { -x, x } from sz in new[] { -z, z }
                               let p = slab.localPosition + slab.localRotation * new Vector3(sx, top ? -.21f : 0, sz)
                               orderby p.y select p).First();
                    bool AtStrike(int i) => pulses[i].x == (float)fall.Impact && Vector3.Distance(vertices[i], low) < .001f;
                    Assert.AreEqual(12, jets.RemoveAll(AtStrike), id);
                    Assert.IsTrue(chips.Any(AtStrike), id);
                    if (!top) continue;
                    var pile = shop.transform.Find("Landings/" + id).GetComponent<MeshFilter>();
                    int steel = System.Array.FindIndex(pile.GetComponent<MeshRenderer>().sharedMaterials, m => m.name == "Rust");
                    Assert.GreaterOrEqual(steel, 0);
                    Assert.GreaterOrEqual(pile.sharedMesh.GetIndexCount(steel), 7 * 6 * 6);
                    Assert.LessOrEqual(pile.sharedMesh.bounds.extents.x + Mathf.Abs(pile.sharedMesh.bounds.center.x), x);
                    Assert.LessOrEqual(pile.sharedMesh.bounds.extents.z + Mathf.Abs(pile.sharedMesh.bounds.center.z), z);
                }
                Assert.IsEmpty(jets);
                world.Clock.Seek(start + CollapseSequence.Duration);
                Assert.IsFalse(impact.GetComponent<MeshRenderer>().enabled);
                Assert.IsTrue(shop.transform.Find("Landings").gameObject.activeInHierarchy);
            }
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
