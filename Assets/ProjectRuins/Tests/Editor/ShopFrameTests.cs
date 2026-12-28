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
    public class ShopFrameTests
    {
        [UnityTest]
        public IEnumerator RoomsAreConnectedAndBrokenWindowsOpenIntoTheShop()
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
                var collider = shop.GetComponent<MeshCollider>();
                var filter = shop.GetComponent<MeshFilter>();
                world.Clock.Seek(0);
                Physics.SyncTransforms();

                float Distance(Vector3 origin, Vector3 direction)
                {
                    var ray = new Ray(shop.transform.TransformPoint(origin), shop.transform.TransformDirection(direction));
                    return collider.Raycast(ray, out var hit, 30) ? hit.distance : float.PositiveInfinity;
                }

                // The centre of a room has clear space between the finished floor and ceiling.
                for (int floor = 0; floor < site.Floors; floor++)
                {
                    float bottom = floor == 0 ? .135f : .84f + floor * 3.2f;
                    float ceiling = 3.8f + floor * 3.2f - (floor == site.Floors - 1 ? .21f : 0);
                    var origin = new Vector3(.4f, bottom + 1, -4);
                    Assert.AreEqual(1, Distance(origin, Vector3.down), .002f);
                    Assert.AreEqual(ceiling - origin.y, Distance(origin, Vector3.up), .002f);
                    // Underside of a beam, then the column supporting its end.
                    Assert.AreEqual(ceiling - origin.y - .29f,
                        Distance(new Vector3(1.46f, origin.y, -4), Vector3.up), .002f);
                    Assert.AreEqual(1.30f, Distance(new Vector3(0, origin.y, -4.68f), Vector3.right), .002f);
                }
                Assert.Greater(Distance(new Vector3(0, 5.4f, -3), Vector3.forward), 5);
                Assert.AreEqual(1.38f, Distance(new Vector3(.9f, 5.4f, -3), Vector3.forward), .002f);
                Assert.Greater(Distance(new Vector3(.9f, 1.5f, -3), Vector3.forward), 6);

                // Probe beside the mullion, away from the shards along the sill and head.
                int broken = Enumerable.Range(0, 5).Single(i => (i + site.Variant % 5) % 5 == 0);
                var outside = new Vector3((broken - 2) * 2.92f + .4f, 1.7f, -9);
                float intact = Distance(outside, Vector3.forward);
                Assert.AreEqual(1.045f, intact, .002f);
                world.Clock.Seek(shop.Structure.GlassYear);
                Assert.Greater(Distance(outside, Vector3.forward), 5);
                world.Clock.Seek(1000);
                // This joint survives either cut. Its top, including exposed
                // reinforcement, must still be above the 30 cm foundation.
                Assert.Less(Distance(new Vector3(1.46f, 6, -1.56f), Vector3.down), 5.21f);
                world.Clock.Seek(0);
                Assert.AreSame(filter.sharedMesh, collider.sharedMesh);
                Assert.AreEqual(intact, Distance(outside, Vector3.forward), .002f);
            }
        }

        [UnityTest]
        public IEnumerator BothCollapseDirectionsPreserveTheStructureAtHandoff()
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
                var root = shop.GetComponent<MeshFilter>();
                double start = shop.Structure.CollapseYear;
                world.Clock.Seek(start - .001);
                var intact = root.sharedMesh;
                Assert.Less(intact.vertexCount, 65535);
                var before = Members(root, site.FacadeHeight);
                world.Clock.Seek(start);
                var combined = Members(root, site.FacadeHeight);
                foreach (var piece in shop.transform.Find("Collapse").GetComponentsInChildren<MeshFilter>())
                    combined.AddRange(Members(piece, site.FacadeHeight));
                Assert.That(before.Count, Is.GreaterThan(1000));
                Assert.AreEqual(before.Count, combined.Count);
                var remaining = before.GroupBy(p => p).ToDictionary(g => g.Key, g => g.Count());
                foreach (var point in combined)
                    if (!remaining.ContainsKey(point) || --remaining[point] < 0)
                        Assert.Fail($"Seed {seed}: unexpected or duplicate member at {point}");
                world.Clock.Seek(start + CollapseSequence.Duration);

                // A pile sits directly on the surviving slab, including at stepped cuts.
                var collider = shop.GetComponent<MeshCollider>();
                foreach (Transform pile in shop.transform.Find("Landings"))
                {
                    var p = pile.localPosition;
                    var origin = shop.transform.TransformPoint(p + Vector3.up * 5);
                    Assert.IsTrue(collider.Raycast(new Ray(origin, Vector3.down), out var hit, 15));
                    int bay = Mathf.FloorToInt(p.x / 2.92f + 2.5f);
                    float deck = .84f + StructurePlan.RemainingFloors(site, bay) * 3.2f;
                    Assert.AreEqual(deck, shop.transform.InverseTransformPoint(hit.point).y, .001f);
                    Assert.That(p.y, Is.GreaterThanOrEqualTo(deck - .001f));
                }
                world.Clock.Seek(start - .001);
                Assert.AreSame(intact, root.sharedMesh);
            }
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }

        // Compare positions and materials in shop space. Roof equipment is cut
        // into smaller boxes at handoff, so exclude the roof plate and above.
        private static List<(string, Vector3Int)> Members(MeshFilter piece, float top)
        {
            var result = new List<(string, Vector3Int)>();
            var mesh = piece.sharedMesh;
            var v = mesh.vertices;
            var materials = piece.GetComponent<MeshRenderer>().sharedMaterials;
            var offset = piece.GetComponent<WorldSite>() ? Vector3.zero : piece.transform.localPosition;
            for (int i = 0; i < materials.Length; i++)
            {
                if (materials[i].name is not ("Concrete" or "Stone" or "Plaster" or "Brick" or "Limestone" or "Sand")) continue;
                foreach (int index in mesh.GetIndices(i).Distinct())
                {
                    var p = v[index] + offset;
                    if (p.y < top - .211f)
                        result.Add((materials[i].name, Vector3Int.RoundToInt(p * 1000)));
                }
            }
            return result;
        }
    }
}
