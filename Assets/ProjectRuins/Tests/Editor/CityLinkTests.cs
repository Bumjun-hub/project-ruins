using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectRuins.Cinematics;
using ProjectRuins.Editor;
using ProjectRuins.Simulation;
using ProjectRuins.UI;
using ProjectRuins.WorldGeneration;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;

namespace ProjectRuins.Tests
{
    public sealed class CityLinkTests
    {
        [Test]
        public void BothEndsAlignAfterRotationAndTranslation()
        {
            var plan = CityPlan.Intersection;
            var north = plan[Heading.North];
            Assert.AreEqual("EP01/E-corner", plan.Qualify("E-corner"));
            Assert.AreEqual(74, CityPlan.NeighborhoodCentre);
            Assert.AreEqual("EP01.N", plan.PortId(Heading.North));
            Assert.AreEqual("EP02.S", CityPlan.Neighborhood.PortId(Heading.South));
            Assert.IsTrue(CityPlan.InsideNeighborhood(10.5f, 44));
            Assert.IsFalse(CityPlan.InsideNeighborhood(0, 104.1f));
            Assert.IsTrue(CityPlan.InsideNeighborhood(22, 46));
            Assert.IsFalse(CityPlan.InsideNeighborhood(29.1f, 46));
            for (int i = 0; i < 4; i++)
            {
                var end = plan[(Heading)i];
                var road = IntersectionPlan.Generate(1707).Single(s => s.Id == end.RoadId);
                Assert.AreEqual(road.X * 44 / 26, end.X);
                Assert.AreEqual(road.Z * 44 / 26, end.Z);
                Assert.AreEqual(road.Depth, end.Width);
                Assert.AreEqual(4, end.Lanes);
                Assert.AreEqual(0, end.Y);
                Assert.AreEqual(.15f, end.Curb);
                var other = CityPlan.Neighborhood[Heading.South].Placed(0, 0, CityPlan.NeighborhoodCentre, 0);
                north.Placed(12, 3, -19, i).RequireMate(other.Placed(12, 3, -19, i));
            }
            foreach (var seed in new[] { 1707, 1716 })
            {
                Assert.AreEqual(seed, plan.SeedFor(seed));
                int derived = CityPlan.Neighborhood.SeedFor(seed);
                CityPlan.Validate(CityPlan.Neighborhood, plan);
                Assert.AreNotEqual(seed, derived);
                Assert.AreEqual(derived, CityPlan.Neighborhood.SeedFor(seed));
            }
        }

        [Test]
        public void InvalidSeamsAndDuplicateIdsAreRejected()
        {
            var plan = CityPlan.Intersection;
            var north = plan[Heading.North];
            Assert.Throws<System.ArgumentException>(() => CityPlan.Validate(plan, new RegionPlan("EP01", 2, north)));
            Assert.Throws<System.ArgumentException>(() => new RegionPlan("test", 1, north, north));
            foreach (var other in new[]
            {
                north, new RoadPort("a", Heading.South, .1f, 44),
                new RoadPort("a", Heading.South, 0, 44, y: .1f),
                new RoadPort("a", Heading.South, 0, 44, width: 14),
                new RoadPort("a", Heading.South, 0, 44, lanes: 2),
                new RoadPort("a", Heading.South, 0, 44, walkWidth: 2),
                new RoadPort("a", Heading.South, 0, 44, curb: .2f),
                new RoadPort("a", Heading.South, 0, 44, grade: .04f)
            }) Assert.Throws<System.ArgumentException>(() => north.RequireMate(other));
        }

        [UnityTest]
        public IEnumerator CrossingUsesOneClockAndRestoresTheBackdrop()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            var clock = world.Clock;
            var eye = Camera.main;
            var director = new CinematicCamera(world, eye);
            foreach (var seed in new[] { 1707, 1716 })
            {
                world.Generate(seed);
                world.SetClimate(DecayEnvironment.Baseline);
                clock.Seek(50);
                yield return null;
                var parent = world.PilotShop.transform.parent;
                var cap = parent.Find("N-road - backdrop");
                var ids = world.GetComponentsInChildren<WorldSite>().Select(v => v.Id).ToArray();
                var times = ids.Where(id => world.Building(id)).Select(id => world.Building(id).Structure.CollapseYear).ToArray();
                int count = world.ActivePlants;
                var fixedPose = new Pose(eye.transform.position, eye.transform.rotation);
                world.ObserveNorth(new Vector3(0, 2, 31));
                Assert.IsNull(world.NorthRoad);
                world.ObserveNorth(new Vector3(0, 2, 32));
                Assert.AreEqual(fixedPose, new Pose(eye.transform.position, eye.transform.rotation));
                director.SelectNorth();
                var region = world.NorthRoad;
                var mesh = region.Root.Find("approach").GetComponent<MeshFilter>().sharedMesh;
                Assert.IsFalse(cap.gameObject.activeSelf);
                Assert.AreEqual(60, mesh.bounds.size.x, .001f);
                Assert.AreEqual(16, mesh.bounds.size.z, .001f);
                var capSlot = cap.GetComponent<MeshFilter>().sharedMesh.uv2[0].x;
                var uv = new System.Collections.Generic.List<Vector3>();
                mesh.GetUVs(0, uv);
                Assert.AreEqual(mesh.vertexCount, uv.Count);
                Assert.IsTrue(uv.All(p => p.z == capSlot && p.y == 30));
                Assert.AreEqual(6, region.Root.GetComponents<BoxCollider>().Length);
                Assert.IsTrue(parent.Find("S-road - backdrop").gameObject.activeSelf);
                Assert.AreEqual(1, world.GetComponentsInChildren<IntersectionHud>().Length);
                Assert.AreEqual(1, world.GetComponentsInChildren<UIDocument>().Length);
                Assert.AreEqual(count, world.ActivePlants);
                CollectionAssert.AreEqual(ids, world.GetComponentsInChildren<WorldSite>().Select(v => v.Id));
                CollectionAssert.AreEqual(times, ids.Where(id => world.Building(id)).Select(id => world.Building(id).Structure.CollapseYear));

                director.Move(Vector3.forward, Vector2.zero, 16);
                for (int i = 0; i < 3; i++)
                {
                    director.Move(Vector3.back, Vector2.zero, 10);
                    Assert.AreEqual(39, eye.transform.position.z, .001f);
                    director.Move(Vector3.forward, Vector2.zero, 10);
                    Assert.AreEqual(49, eye.transform.position.z, .001f);
                    Assert.AreSame(region, world.NorthRoad);
                }
                var model = new DecayModel(region.Seed, "approach", DecayMaterial.Asphalt);
                void CheckSurface()
                {
                    var value = model.Evaluate(clock.Year, world.Climate);
                    Assert.AreEqual(value, world.NorthRoad.State);
                    var pavement = world.NorthRoad.Root.Find("approach").GetComponent<MeshRenderer>().sharedMaterial;
                    var map = (Texture2D)pavement.GetTexture("_DecayMap");
                    Assert.AreEqual((float)value.Wear, map.GetPixel(map.width - 1, 0).r);
                    Assert.AreEqual((float)ClimateModel.Moisture(world.Climate), pavement.GetFloat("_Moisture"));
                }
                foreach (var year in new[] { 0, 100, 1000, 0, 50 }) { clock.Seek(year); CheckSurface(); }
                clock.SetRate(-5);
                clock.Play();
                yield return null;
                clock.Pause();
                Assert.AreEqual(50 - 5d * Time.unscaledDeltaTime, clock.Year, .0001);
                world.SetClimate(ClimateModel.Preset(ClimatePreset.Tropical));
                CheckSurface();
                director.Move(Vector3.back, Vector2.zero, 26);
                Assert.IsNull(world.NorthRoad);
                Assert.IsTrue(cap.gameObject.activeSelf);
                yield return null;
                Assert.IsTrue(region.Root == null && mesh == null);
                world.SetClimate(ClimateModel.Preset(ClimatePreset.Arid));
                clock.Seek(29);
                director.Move(Vector3.forward, Vector2.zero, 30);
                CheckSurface();
                director.Select(NavigationMode.Fixed);
                Assert.IsNull(world.NorthRoad);
            }
        }

        [UnityTest]
        public IEnumerator RotatedRegionHasOneContinuousRoadAndLocalCamera()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            var root = world.transform;
            root.SetPositionAndRotation(new Vector3(103, 3, -72), Quaternion.Euler(0, 90, 0));
            var director = new CinematicCamera(world, Camera.main);
            director.SelectNorth();
            director.Move(Vector3.forward, Vector2.zero, 21);
            yield return null;
            var local = root.InverseTransformPoint(Camera.main.transform.position);
            Assert.Less(Vector3.Distance(local, new Vector3(2, 1.68f, 54)), .001f);
            var strip = world.NorthRoad.Root.Find("approach");
            Assert.IsTrue(strip.GetComponent<MeshRenderer>().sharedMaterial.IsKeywordEnabled("_REGION_SPACE"));
            var verts = strip.GetComponent<MeshFilter>().sharedMesh.vertices
                .Select(v => root.InverseTransformPoint(strip.TransformPoint(v))).ToArray();
            Assert.AreEqual(44, verts.Min(v => v.z), .001f);
            Assert.AreEqual(104, verts.Max(v => v.z), .001f);
            foreach (float stripe in new[] { .14f, 4, 7.66f })
            foreach (int side in new[] { -1, 1 })
                Assert.IsTrue(verts.Any(v => Mathf.Abs(v.z - 44) < .001f &&
                    Mathf.Abs(v.x - side * stripe) < .07f && Mathf.Abs(v.y - .003f) < .00001f),
                    $"Missing 3 mm marking at x={side * stripe} on the north seam");
            Physics.SyncTransforms();
            foreach (float z in new[] { 43.98f, 44.02f, 63.9f })
            foreach (float x in new[] { -9.5f, 0, 9.5f })
            {
                var hits = Physics.RaycastAll(root.TransformPoint(x, 2, z), Vector3.down, 3);
                Assert.AreEqual(1, hits.Length);
                Assert.AreEqual(x == 0 ? 2 : 1.85f, hits[0].distance, .001f);
            }
            var shot = new TimelapseShot(ShotPath.Approach, ShotYears.Century, 1);
            director.Begin(shot, false);
            director.Tick(.01);
            Assert.Less(Vector3.Distance(Camera.main.transform.position, root.TransformPoint(-3, 2.4f, -29)), .001f);
            Assert.IsNull(world.NorthRoad);
            director.Stop();
            Assert.NotNull(world.NorthRoad);
            world.Generate(1707);
            yield return null;
            Assert.AreEqual(6, world.NorthRoad.Root.GetComponents<BoxCollider>().Length);
            Assert.AreEqual(1, root.GetComponentsInChildren<Transform>().Count(t => t.name == CityPlan.Neighborhood.Id));
        }

        [Test]
        public void EightLotsHaveStableIdentitiesAndClimateResponsiveGardens()
        {
            var seed = CityPlan.Neighborhood.SeedFor(1707);
            var lots = NeighborhoodPlan.Generate(seed);
            Assert.AreEqual(8, lots.Select(l => l.Id).Distinct().Count());
            CollectionAssert.AreEqual(lots, NeighborhoodPlan.Generate(seed));
            CollectionAssert.AreNotEqual(lots, NeighborhoodPlan.Generate(CityPlan.Neighborhood.SeedFor(1716)));
            foreach (var lot in lots)
            {
                Assert.AreEqual(0, lot.Growth(0, DecayEnvironment.Baseline));
                Assert.Greater(lot.Growth(50, ClimateModel.Preset(ClimatePreset.Tropical)),
                    lot.Growth(50, ClimateModel.Preset(ClimatePreset.Arid)));
                Assert.Throws<System.ArgumentOutOfRangeException>(() => lot.Growth(double.NaN, DecayEnvironment.Baseline));
            }
        }

        [TestCase(1707)]
        [TestCase(1716)]
        public void GardenSpreadFollowsTheBedsAndRespectsTheRegionBoundary(int seed)
        {
            var lots = NeighborhoodPlan.Generate(CityPlan.Neighborhood.SeedFor(seed));
            var plants = GardenVegetation.Build(lots);
            Assert.Throws<System.ArgumentException>(() => GardenVegetation.Build(new[] { lots[0], lots[0] }));
            Assert.AreEqual(plants.Count, plants.Select(p => p.Id).Distinct().Count());
            CollectionAssert.AreEqual(plants.OrderBy(p => p.Id),
                GardenVegetation.Build(lots.Reverse().ToArray()).OrderBy(p => p.Id));
            Assert.IsTrue(plants.All(p => System.Math.Abs(p.X) > 3.8f && System.Math.Abs(p.X) < CityPlan.NeighborhoodHalfWidth
                && System.Math.Abs(p.Z) < CityPlan.NeighborhoodLength / 2));
            var edge = plants.Where(p => System.Math.Abs(p.X) < 8).ToArray();
            Assert.IsNotEmpty(edge);
            Assert.IsTrue(edge.All(p => p.Kind == PlantKind.Weed && p.Y == 0 &&
                p.Growth(50, DecayEnvironment.Baseline) == 0));
            Assert.IsTrue(edge.Any(p => p.Growth(250, DecayEnvironment.Baseline) > 0));
            var port = CityPlan.Neighborhood[Heading.South];
            float sidewalk = port.Width / 2 + port.WalkWidth;
            var normal = DecayEnvironment.Baseline;
            var dry = ClimateModel.Preset(ClimatePreset.Arid);
            var wet = ClimateModel.Preset(ClimatePreset.Tropical);
            foreach (var lot in lots)
            {
                var patch = plants.Where(p => p.Id.StartsWith(lot.Id + "/")).ToArray();
                Assert.IsTrue(patch.All(p => p.Growth(0, wet) == 0));
                Assert.IsTrue(patch.Any(p => p.Kind == PlantKind.Weed && p.Growth(10, normal) > 0));
                Assert.IsFalse(patch.Any(p => System.Math.Abs(p.X) <= sidewalk && p.Growth(10, normal) > 0));
                Assert.IsTrue(patch.Any(p => p.Kind == PlantKind.Sapling && System.Math.Abs(p.X) <= sidewalk
                    && p.Growth(250, wet) > 0));
                foreach (var kind in new[] { PlantKind.Weed, PlantKind.Vine, PlantKind.Sapling })
                {
                    var group = patch.Where(p => p.Kind == kind).ToArray();
                    Assert.Greater(group.Sum(p => p.Growth(100, wet)), group.Sum(p => p.Growth(100, dry)));
                }
            }
        }

        [Test]
        public void GardenVinesStayRootedAndGrowFromTheBottomUp()
        {
            var lots = NeighborhoodPlan.Generate(CityPlan.Neighborhood.SeedFor(1707));
            var vines = GardenVegetation.Build(lots).Where(p => p.Kind == PlantKind.Vine)
                .GroupBy(p => p.Id.Substring(0, p.Id.LastIndexOf('/'))).ToArray();
            foreach (string zone in new[] { "/fence/", "/front/", "/gable/" })
                Assert.IsTrue(vines.Any(v => v.Key.Contains(zone)));
            var byId = vines.SelectMany(v => v).ToDictionary(p => p.Id);
            foreach (var vine in vines)
            {
                if (vine.Key.Contains("/fork-"))
                {
                    var node = byId[vine.Key.Replace("/fork-", "/")];
                    var shoot = vine.Single();
                    Assert.AreEqual((node.X, node.Y, node.Z), (shoot.X, shoot.Y, shoot.Z));
                    foreach (int year in new[] { 10, 20, 35, 50, 100 })
                        if (shoot.Growth(year, DecayEnvironment.Baseline) > 0)
                            Assert.Greater(node.Growth(year, DecayEnvironment.Baseline), 0);
                    continue;
                }
                var chain = vine.OrderBy(p => p.Y).ToArray();
                Assert.That(chain[0].Y, Is.InRange(.15f, .201f));
                for (int i = 1; i < chain.Length; i++)
                {
                    var lower = chain[i-1];
                    var upper = chain[i];
                    Assert.AreEqual(lower.X + lower.LeanX, upper.X, .0001f);
                    Assert.AreEqual(lower.Z + lower.LeanZ, upper.Z, .0001f);
                    Assert.AreEqual(lower.Y + lower.Height, upper.Y, .0001f);
                    foreach (int year in new[] { 10, 20, 35, 50, 100, 1000 })
                        if (upper.Growth(year, DecayEnvironment.Baseline) > 0)
                            Assert.AreEqual(1, lower.Growth(year, DecayEnvironment.Baseline), .0001f);
                }
            }
        }

        [TestCase(1707)]
        [TestCase(1716)]
        public void HousesAgeByClimateAndLotAndRejectInvalidYears(int seed)
        {
            var lots = NeighborhoodPlan.Generate(CityPlan.Neighborhood.SeedFor(seed));
            var normal = DecayEnvironment.Baseline;
            var dry = ClimateModel.Preset(ClimatePreset.Arid);
            var tropical = ClimateModel.Preset(ClimatePreset.Tropical);
            Assert.Throws<System.ArgumentException>(() => HouseDamage.Evaluate(default, 20, normal));
            foreach (double year in new[] { -1d, double.NaN, double.PositiveInfinity, 1001 })
                Assert.Throws<System.ArgumentOutOfRangeException>(() => HouseDamage.Evaluate(lots[0], year, normal));
            foreach (var lot in lots)
            {
                var saplings = GardenVegetation.Build(new[] { lot }).Where(p => p.Kind == PlantKind.Sapling);
                foreach (var tree in saplings)
                {
                    float side = Mathf.Sign(lot.X);
                    Assert.IsFalse(lot.OnPatio(side*(tree.X-lot.X),side*(tree.Z-lot.Z),.25f),tree.Id);
                }
                Assert.AreEqual(default(HouseDamage), HouseDamage.Evaluate(lot, 0, normal));
                Assert.AreEqual(0, HouseDamage.Evaluate(lot, 65, dry).Roof);
                Assert.Greater(HouseDamage.Evaluate(lot, 65, tropical).Roof, 0);
                var previous = default(HouseDamage);
                foreach (int year in new[] { 10, 20, 35, 45, 65, 90, 100, 1000 })
                {
                    var next = HouseDamage.Evaluate(lot, year, normal);
                    Assert.GreaterOrEqual(next.BrokenGroups, previous.BrokenGroups);
                    Assert.GreaterOrEqual(next.Roof, previous.Roof);
                    Assert.GreaterOrEqual(next.Porch, previous.Porch);
                    if (next.Roof > 0) Assert.AreEqual(1, next.Door);
                    previous = next;
                }
                Assert.AreEqual(4, previous.BrokenGroups);
                Assert.AreEqual(1, previous.Roof);
                Assert.IsTrue(previous.Abandoned);
            }
            Assert.Greater(lots.Select(l => HouseDamage.Evaluate(l,65,normal).Roof).Distinct().Count(), 1);
        }

        [UnityTest]
        public IEnumerator HousePartsRestoreInPlaceWithTheGarden()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(NeighborhoodScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var stand = Object.FindAnyObjectByType<NeighborhoodWorld>();
            var view = stand.View;
            var home = view.Root.Find("E-2");
            var parts = home.GetComponentsInChildren<MeshFilter>(true);
            var meshes = parts.Select(p => p.sharedMesh).ToArray();
            var initial = parts.Select(p => (p.transform.localPosition, p.transform.localRotation,
                p.transform.localScale, p.gameObject.activeSelf)).ToArray();
            stand.InspectHouse(false);
            var entry = Camera.main.transform.position;
            stand.InspectHouse(true);
            Assert.Greater(Camera.main.transform.position.y, entry.y);
            stand.InspectYard();
            Assert.Less(Camera.main.transform.position.y, entry.y);
            stand.Clock.Seek(65);
            var roof = home.Find("Roof bay 0");
            stand.SetClimate(ClimateModel.Preset(ClimatePreset.Tropical));
            var damaged = roof.localRotation;
            stand.SetClimate(ClimateModel.Preset(ClimatePreset.Arid));
            Assert.Greater(Quaternion.Angle(damaged, roof.localRotation), 5);
            stand.SetClimate(DecayEnvironment.Baseline);
            stand.Clock.Seek(1000);
            foreach (var lot in view.Lots)
            {
                var parcel = view.Root.Find(lot.Id);
                Assert.AreEqual(3, parcel.Cast<Transform>().Count(t => t.name.StartsWith("Fractured bay") && t.gameObject.activeSelf));
                Assert.IsFalse(parcel.Find("Porch/Porch cover").gameObject.activeSelf);
                Assert.IsTrue(parcel.Find("Fallen slats").gameObject.activeSelf);
                Assert.IsFalse(parcel.Find("Personal items").gameObject.activeSelf);
                Assert.Greater(Quaternion.Angle(Quaternion.identity,parcel.Find("Porch").localRotation), 60);
                Assert.Greater(Quaternion.Angle(Quaternion.identity,parcel.Find("Fence rails 0").localRotation), 60);
                for (int i=0;i<4;i++)
                {
                    Assert.IsFalse(parcel.Find("Glazing " + i).gameObject.activeSelf);
                    Assert.IsTrue(parcel.Find("Broken glass " + i).gameObject.activeSelf);
                }
            }
            stand.Clock.Seek(0);
            CollectionAssert.AreEqual(initial, parts.Select(p => (p.transform.localPosition, p.transform.localRotation,
                p.transform.localScale, p.gameObject.activeSelf)).ToArray());
            CollectionAssert.AreEqual(meshes, home.GetComponentsInChildren<MeshFilter>(true).Select(p => p.sharedMesh));
            Assert.AreEqual(0, view.VineSections + view.Herbs + view.Saplings);
        }

        [UnityTest]
        public IEnumerator StandaloneAndConnectedGardensAgreeAfterSeekingAndReturning()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(NeighborhoodScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var stand = Object.FindAnyObjectByType<NeighborhoodWorld>();
            Assert.IsNull(Object.FindAnyObjectByType<IntersectionWorld>());
            Assert.IsNotNull(stand.View);
            Assert.AreEqual(Vector3.zero, stand.View.Root.position);
            var tropical = ClimateModel.Preset(ClimatePreset.Tropical);
            stand.Generate(1716);
            stand.SetClimate(tropical);
            stand.Clock.Seek(50);
            var expected = stand.View.Lots.ToArray();
            var wear = stand.View.State;
            HouseDamage[] Damage(NorthRoadView area) =>
                Enumerable.Range(0,area.Lots.Count).Select(area.DamageAt).ToArray();
            var houses = Damage(stand.View);
            Vector3[] Scales(NorthRoadView area) => expected.Select(l =>
                area.Root.Find(l.Id + "/" + l.Id + " garden").localScale).ToArray();
            (int herbs, int vines, int trees) Counts(NorthRoadView view) =>
                (view.Herbs, view.VineSections, view.Saplings);
            var counts = Counts(stand.View);
            Assert.IsTrue(counts.herbs > 0 && counts.vines > 0 && counts.trees > 0);
            var sizes = Scales(stand.View);
            stand.Clock.Seek(0);
            Assert.AreEqual((0, 0, 0), Counts(stand.View));
            stand.Clock.Seek(1000);
            CollectionAssert.AreNotEqual(sizes, Scales(stand.View));
            stand.Clock.Seek(50);
            CollectionAssert.AreEqual(sizes, Scales(stand.View));
            Assert.AreEqual(counts, Counts(stand.View));
            stand.SetClimate(ClimateModel.Preset(ClimatePreset.Arid));
            Assert.Less(stand.View.Herbs, counts.herbs);
            stand.SetClimate(tropical);
            Assert.AreEqual(counts, Counts(stand.View));

            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var city = Object.FindAnyObjectByType<IntersectionWorld>();
            city.Generate(1716);
            city.Clock.Seek(50);
            city.SetClimate(tropical);
            var director = new CinematicCamera(city, Camera.main);
            director.SelectNorth();
            director.Move(Vector3.forward, Vector2.zero, 80);
            Assert.AreEqual(103.75f, Camera.main.transform.position.z, .001f);
            Assert.AreEqual(74, city.NorthRoad.Root.localPosition.z);
            Assert.AreEqual(wear, city.NorthRoad.State);
            CollectionAssert.AreEqual(expected, city.NorthRoad.Lots);
            CollectionAssert.AreEqual(sizes, Scales(city.NorthRoad));
            Assert.AreEqual(counts, Counts(city.NorthRoad));
            CollectionAssert.AreEqual(houses, Damage(city.NorthRoad));
            var activeRoot = city.NorthRoad.Root.parent;
            var horizon = activeRoot.Find("E-block - backdrop/North skyline");
            Assert.IsTrue(activeRoot.gameObject.activeInHierarchy);
            Assert.IsFalse(horizon.gameObject.activeSelf);
            director.Move(Vector3.right, Vector2.zero, 20);
            Assert.IsNotNull(city.NorthRoad);
            director.Move(Vector3.back, Vector2.zero, 65);
            Assert.AreEqual(44.25f, Camera.main.transform.position.z, .001f);
            director.Move(Vector3.left, Vector2.zero, 20);
            director.Move(Vector3.back, Vector2.zero, 26);
            Assert.AreEqual(18.25f, Camera.main.transform.position.z, .001f);
            Assert.IsNull(city.NorthRoad);
            Assert.IsTrue(horizon.gameObject.activeInHierarchy);
            city.Clock.Seek(1000);
            director.Move(Vector3.forward, Vector2.zero, 60);
            Assert.NotNull(city.NorthRoad);
            Assert.AreEqual(78.25f, Camera.main.transform.position.z, .001f);
            city.Clock.Seek(50);
            CollectionAssert.AreEqual(sizes, Scales(city.NorthRoad));
            Assert.AreEqual(counts, Counts(city.NorthRoad));
            CollectionAssert.AreEqual(houses, Damage(city.NorthRoad));
        }

        [TestCase(false, 900)]
        [TestCase(true, 450)]
        public void NeighborhoodFilmReturnsToTheSameStreet(bool portrait, int count)
        {
            var lot = NeighborhoodPlan.Generate(CityPlan.Neighborhood.SeedFor(1707))[3];
            var shot = new NeighborhoodShot(lot, portrait);
            Assert.AreEqual(count, shot.Frames);
            Assert.Throws<System.ArgumentOutOfRangeException>(() => shot.Sample(-1));
            Assert.Throws<System.ArgumentOutOfRangeException>(() => shot.Sample(count));
            double previous = 0;
            for (int frame = 0; frame < count; frame++)
            {
                var (year, pose) = shot.Sample(frame);
                Assert.That(year, Is.InRange(previous, 1000d));
                Assert.Less(Mathf.Abs(pose.position.z), CityPlan.NeighborhoodLength/2);
                Assert.Less(Mathf.Abs(pose.position.x), CityPlan.NeighborhoodHalfWidth);
                Assert.Greater(pose.position.y, 0);
                previous = year;
            }
            Assert.AreEqual(0, shot.Sample(0).year);
            Assert.AreEqual(1000, previous);
            Assert.AreEqual(shot.Sample(0).pose, shot.Sample(count-1).pose);
        }

        [UnityTest]
        public IEnumerator GardenPreviewRestoresTransportAndCamera()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(NeighborhoodScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<NeighborhoodWorld>();
            var eye = Camera.main;
            var root = world.GetComponentInChildren<UIDocument>().rootVisualElement;
            void Click(string id)
            {
                var button = root.Q<Button>(id);
                using var evt = NavigationSubmitEvent.GetPooled();
                evt.target = button;
                button.SendEvent(evt);
            }
            Click("climates2");
            Assert.AreEqual(ClimateModel.Preset(ClimatePreset.Tropical), world.Climate);
            root.Q<Slider>("timeline").value = 35;
            Assert.AreEqual(35, world.Clock.Year);
            Click("jumps3");
            Assert.AreEqual(65, world.Clock.Year);
            Assert.AreEqual("65년", root.Q<Label>("year").text);
            Click("roof");
            var start = eye.transform.position;
            var rotation = eye.transform.rotation;
            var rect = eye.rect;
            float fov = eye.fieldOfView;
            Click("rates1");
            Click("reverse");
            Assert.AreEqual(-10, world.Clock.YearsPerSecond);
            foreach (string id in new[] { "vertical", "landscape" })
            {
                Click(id);
                Assert.AreEqual(0, world.Clock.Year);
                Assert.IsFalse(world.Clock.IsPlaying);
                Assert.AreEqual(DisplayStyle.None, root.Q("hud").style.display.value);
                Assert.AreEqual(id == "vertical" ? 76 : 54, eye.fieldOfView, .001f);
                yield return null;
                world.SetClimate(DecayEnvironment.Baseline);
                Assert.AreEqual(65, world.Clock.Year);
                Assert.IsTrue(world.Clock.IsPlaying);
                Assert.AreEqual(-10, world.Clock.YearsPerSecond);
                Assert.AreEqual(DisplayStyle.Flex, root.Q("hud").style.display.value);
                Assert.AreEqual(start, eye.transform.position);
                Assert.Less(Quaternion.Angle(rotation, eye.transform.rotation), .05f);
                Assert.AreEqual(rect, eye.rect);
                Assert.AreEqual(fov, eye.fieldOfView, .001f);
            }
            Click("play");
            Assert.IsFalse(world.Clock.IsPlaying);
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
