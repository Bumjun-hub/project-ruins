using System.Collections;
using System.Linq;
using NUnit.Framework;
using ProjectRuins.Editor;
using ProjectRuins.Simulation;
using ProjectRuins.WorldGeneration;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

namespace ProjectRuins.Tests
{
    public sealed class IntersectionLightingTests
    {
        [TestCase("MorningSky")]
        [TestCase("StreetSurface")]
        [TestCase("Resources/RuinsVegetation")]
        [TestCase("Resources/RuinsImpact")]
        public void ShaderImportsWithoutErrors(string file)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>($"Assets/ProjectRuins/Shaders/{file}.shader");
            Assert.That(shader, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
        }

        [Test]
        public void SurfaceGrainRepeatsAtBothTileEdgesAndKeepsLinearChannels()
        {
            var map = AssetDatabase.LoadAssetAtPath<Texture2D>(SurfaceGrain.Path);
            Assert.AreSame(Resources.Load<Texture2D>("RuinsSurface"), map);
            Assert.IsNotNull(map);
            Assert.AreEqual(1024, map.width);
            Assert.AreEqual(map.width, map.height);
            Assert.AreEqual(11, map.mipmapCount);
            Assert.AreEqual(TextureWrapMode.Repeat, map.wrapMode);
            Assert.AreEqual(FilterMode.Trilinear, map.filterMode);
            Assert.IsFalse(map.isReadable);
            var settings = (TextureImporter)AssetImporter.GetAtPath(SurfaceGrain.Path);
            Assert.IsFalse(settings.sRGBTexture);
            Assert.IsFalse(settings.alphaIsTransparency);
            Assert.AreEqual(TextureImporterCompression.Uncompressed, settings.textureCompression);
            for (int i = 0; i <= 128; i++)
            {
                float t = i / 128f;
                Assert.AreEqual(SurfaceGrain.Grain(0,t), SurfaceGrain.Grain(1,t));
                Assert.AreEqual(SurfaceGrain.Grain(t,0), SurfaceGrain.Grain(t,1));
            }
        }

        [Test]
        public void SavedProfileHasRestrainedMorningGrade()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(IntersectionLighting.ProfilePath);
            Assert.That(profile, Is.Not.Null);
            Assert.That(profile.TryGet(out Tonemapping tone), Is.True);
            Assert.That(tone.mode.overrideState, Is.True);
            Assert.That(tone.mode.value, Is.EqualTo(TonemappingMode.ACES));
            Assert.That(profile.TryGet(out Bloom bloom) && bloom.IsActive(), Is.True);
            Assert.That(bloom.intensity.value, Is.LessThan(.4f));
            Assert.That(profile.TryGet(out ColorAdjustments grade) && grade.IsActive(), Is.True);
            Assert.That(profile.TryGet(out Vignette vignette) && vignette.IsActive(), Is.True);
            Assert.That(grade.postExposure.value, Is.EqualTo(.23f));
            Assert.That(grade.contrast.value, Is.EqualTo(1));
            Assert.That(grade.saturation.value, Is.EqualTo(-12));
            Assert.That(bloom.intensity.value, Is.EqualTo(.1f));
            Assert.That(vignette.intensity.value, Is.EqualTo(.12f));
        }

        [UnityTest]
        public IEnumerator SavedSceneKeepsLightingAndSurfaceBindingsAfterRegeneration()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            Camera camera = Camera.main;
            var urp = camera.GetComponent<UniversalAdditionalCameraData>();
            Assert.That(urp.renderPostProcessing && camera.allowHDR, Is.True);
            Assert.That(urp.antialiasing, Is.EqualTo(AntialiasingMode.SubpixelMorphologicalAntiAliasing));
            Assert.That(camera.GetComponent<Volume>().sharedProfile,
                Is.EqualTo(AssetDatabase.LoadAssetAtPath<VolumeProfile>(IntersectionLighting.ProfilePath)));
            Assert.That(camera.clearFlags, Is.EqualTo(CameraClearFlags.Skybox));
            Assert.That(RenderSettings.skybox.shader.name, Is.EqualTo("Project Ruins/Morning Sky"));
            Assert.That(RenderSettings.fog, Is.True);
            Assert.That(RenderSettings.sun.shadows, Is.EqualTo(LightShadows.Soft));
            Assert.That(RenderSettings.ambientMode, Is.EqualTo(AmbientMode.Trilight));

            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            world.Generate(471);
            yield return null;
            var sites = world.GetComponentsInChildren<WorldSite>();
            var road = sites.First(x => x.Placement.Kind == SiteKind.Road);
            var center = sites.Single(x => x.Placement.Kind == SiteKind.Junction);
            var asphalt = center.GetComponent<MeshRenderer>().sharedMaterial;
            Assert.That(asphalt.shader.name, Is.EqualTo("Project Ruins/Street Surface"));
            Assert.That(road.GetComponent<MeshRenderer>().sharedMaterials, Does.Contain(asphalt));
            var shop = sites.First(x => x.Placement.Kind == SiteKind.Shop);
            Assert.That(shop.GetComponent<MeshFilter>().sharedMesh.HasVertexAttribute(VertexAttribute.TexCoord0), Is.True);
            Assert.That(sites.SelectMany(x => x.GetComponent<MeshRenderer>().sharedMaterials)
                .Where(m => m.shader == asphalt.shader).Select(m => m.GetFloat("_Finish")).Distinct(),
                Is.EquivalentTo(new float[] { 0, 1, 2, 3, 4, 5, 6, 7, 8, 9 }));
        }

        [UnityTest]
        public IEnumerator WorldClockRestoresSurfaceMapWithoutReplacingMaterials()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            var sites = world.GetComponentsInChildren<WorldSite>();
            var renderers = sites.Select(x => x.GetComponent<MeshRenderer>()).ToArray();
            var original = renderers.Select(r => r.sharedMaterials).ToArray();
            var map = (Texture2D)original[0][0].GetTexture("_DecayMap");
            var grain = Resources.Load<Texture2D>("RuinsSurface");
            Assert.IsNotNull(grain);
            Assert.That(map.GetPixels().All(c => c == Color.clear), Is.True);
            var slots = renderers.Select(r => (int)r.GetComponent<MeshFilter>().sharedMesh.uv2[0].x).ToArray();
            Assert.That(slots.Distinct().Count(), Is.EqualTo(58));
            foreach (var m in original.SelectMany(a => a).Where(m => m.HasProperty("_Finish")))
            {
                Assert.That(m.GetTexture("_DecayMap"), Is.SameAs(map));
                Assert.That(m.GetTexture("_SurfaceGrain"), Is.SameAs(grain), m.name);
            }
            world.Clock.Seek(50);
            var middle = map.GetPixels();
            Assert.That(middle[0], Is.EqualTo(Color.clear));
            for (int i = 0; i < sites.Length; i++)
            {
                var site = sites[i];
                var material = DecayModel.PrimaryMaterial(site.Placement.Kind);
                if (!material.HasValue)
                {
                    Assert.That(slots[i], Is.Zero);
                    continue;
                }
                var expected = new DecayModel(world.Seed, site.Id, material.Value).Evaluate(50);
                Assert.That(site.State, Is.EqualTo(expected), site.Id);
                Assert.That(middle[slots[i]].r, Is.EqualTo((float)expected.Wear), site.Id);
                if (site.Placement.Kind == SiteKind.Car)
                {
                    Assert.That(middle[slots[i]].g, Is.EqualTo((float)expected.Corrosion));
                    Assert.That(middle[slots[i]].b, Is.GreaterThan(0));
                    Assert.That(original[i].Any(m => m.HasProperty("_Finish") && m.GetFloat("_Finish") == 6), Is.True);
                }
                if (site.Placement.Kind == SiteKind.Road)
                {
                    var grate = new DecayModel(world.Seed, site.Id + "/grate", DecayMaterial.Steel);
                    Assert.That(site.State.Corrosion, Is.Zero, "Asphalt cannot rust");
                    Assert.That(middle[slots[i]].g, Is.EqualTo((float)grate.Evaluate(50).Corrosion));
                }
                if (site.Placement.Kind == SiteKind.Junction) Assert.That(middle[slots[i]].g, Is.Zero);
            }

            world.Clock.Seek(1000);
            Assert.That(map.GetPixel(slots[0], 0).r, Is.GreaterThan(middle[slots[0]].r));
            world.Clock.SetRate(-25);
            world.Clock.Play();
            world.Clock.Advance(38);
            world.Clock.Pause();
            Assert.That(world.Clock.Year, Is.EqualTo(50));
            Assert.That(map.GetPixels(), Is.EqualTo(middle));
            world.Clock.Seek(0);
            Assert.That(map.GetPixels().All(c => c == Color.clear), Is.True);
            for (int i = 0; i < sites.Length; i++)
            {
                Assert.That(renderers[i].HasPropertyBlock(), Is.False);
                Assert.That(renderers[i].sharedMaterials, Is.EqualTo(original[i]));
            }
        }

        [UnityTest]
        public IEnumerator RegenerationRebindsSurfacesAtCurrentYear()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            world.Clock.Seek(10);
            foreach (int seed in new[] { 471, 1707 })
            {
                world.Generate(seed);
                yield return null;
                var car = world.GetComponentsInChildren<WorldSite>().Single(x => x.Id == "E-inner-car");
                var expected = new DecayModel(seed, car.Id, DecayMaterial.PaintedSteel).Evaluate(10);
                Assert.That(car.State, Is.EqualTo(expected));
                var map = (Texture2D)car.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_DecayMap");
                Assert.AreSame(Resources.Load<Texture2D>("RuinsSurface"),
                    car.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_SurfaceGrain"));
                int slot = (int)car.GetComponent<MeshFilter>().sharedMesh.uv2[0].x;
                Assert.That(map.GetPixel(slot, 0).g, Is.EqualTo((float)expected.Corrosion));
            }
            world.enabled = false;
            world.Clock.Seek(80);
            world.enabled = true;
            yield return null;
            var center = world.GetComponentsInChildren<WorldSite>().Single(x => x.Id == "center");
            Assert.That(center.State, Is.EqualTo(new DecayModel(1707, "center", DecayMaterial.Asphalt).Evaluate(80)));
            world.Clock.Seek(0);
            Assert.That(center.State, Is.EqualTo(default(DecayState)));
        }

        [UnityTest]
        public IEnumerator RoadDetailsStayInBoundsAndAllFourShopsUseOriginalFacades()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            foreach (int seed in new[] { 1707, 471 })
            {
                world.Generate(seed);
                yield return null;
                var sites = world.GetComponentsInChildren<WorldSite>();
                Assert.That(sites.Length, Is.EqualTo(89));
                var roads = sites.Where(x => x.Placement.Kind == SiteKind.Road).ToArray();
                Assert.That(roads.Length, Is.EqualTo(4));
                foreach (var road in roads)
                {
                    var mats = road.GetComponent<MeshRenderer>().sharedMaterials;
                    int grate = System.Array.FindIndex(mats, m => m.name == "Grate");
                    Assert.That(grate, Is.GreaterThanOrEqualTo(0));
                    Assert.That(mats[grate].GetFloat("_Finish"), Is.EqualTo(6));
                    var mesh = road.GetComponent<MeshFilter>().sharedMesh;
                    var vertices = mesh.vertices;
                    var points = mesh.GetIndices(grate).Select(i => vertices[i]).ToArray();
                    foreach (var name in new[] { "Stripe", "CenterLine" })
                    {
                        int index = System.Array.FindIndex(mats, m => m.name == name);
                        Assert.GreaterOrEqual(index, 0);
                        Assert.AreEqual(.003f, mesh.GetIndices(index).Max(i => vertices[i].y), .00001f);
                    }
                    Assert.That(points.All(p => Mathf.Abs(p.z) > 7.715f && Mathf.Abs(p.z) < 8 &&
                        Mathf.Abs(p.x) < 18 && p.y > 0 && p.y < IntersectionPlan.CurbHeight), Is.True);
                    foreach (int side in new[] { -1, 1 })
                        foreach (float x in new[] { -13.7f, 1.5f, 14.1f })
                            Assert.That(points.Any(p => p.z * side > 0 && Mathf.Abs(p.x - x) < .45f), Is.True);
                }
                var shops = sites.Where(x => x.Placement.Kind == SiteKind.Shop).ToArray();
                Assert.That(shops.Length, Is.EqualTo(4));
                foreach (var shop in shops)
                {
                    var mats = shop.GetComponent<MeshRenderer>().sharedMaterials;
                    Assert.That(shop.Placement.Floors, Is.InRange(3, 5));
                    Assert.IsFalse(mats.Any(m => m.name is "ShopGlass" or "EntryGlass"));
                    Assert.AreEqual(0, mats.Single(m => m.name == "Pane").GetFloat("_Detail"));
                    var mesh = shop.GetComponent<MeshFilter>().sharedMesh;
                    var vertices = mesh.vertices;
                    // One blank band per face and a single horizontal ivory insert, no raised type.
                    var band = System.Array.FindIndex(mats, m =>
                        m.name == (shop.Placement.Variant % 2 == 0 ? "Teal" : "Rust"));
                    Assert.GreaterOrEqual(band, 0);
                    Assert.AreEqual(4 * 36, mesh.GetIndexCount(band));
                    int ivory = System.Array.FindIndex(mats, m => m.name == "Ivory");
                    int inserts = mesh.GetIndices(ivory).Count(index => Mathf.Abs(vertices[index].y - 3.12f) < .08f);
                    Assert.AreEqual(4 * 36, inserts);
                    int cloud = System.Array.FindIndex(mats, m => m.name == "Cloud");
                    Assert.AreEqual(4 * 5 * 36, mesh.GetIndexCount(cloud));
                }
                foreach (var apartment in sites.Where(x => x.Placement.Kind == SiteKind.Apartment))
                {
                    var mats = apartment.GetComponent<MeshRenderer>().sharedMaterials;
                    Assert.AreEqual(6, mats.Single(m => m.name == "EntryGlass").GetFloat("_Detail"));
                    Assert.AreEqual(2, mats.Single(m => m.name == "Stone").GetFloat("_Detail"));
                }
            }
        }

        [UnityTest]
        public IEnumerator StreetEdgesContinueWithoutExpandingTheSimulation()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            world.Generate(1707);
            world.Clock.Seek(0);
            yield return null;
            var sites = world.GetComponentsInChildren<WorldSite>();
            Assert.AreEqual(IntersectionPlan.Generate(1707).Count, sites.Length);
            var centre = sites.Single(s => s.Id == "center");
            var contact = (Texture2D)centre.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_GroundContact");
            Assert.AreEqual(TextureFormat.R8, contact.format);
            Assert.AreEqual(1024, contact.width);
            Assert.IsFalse(contact.isReadable);
            foreach (var site in sites)
            {
                var plan = site.Placement;
                if (plan.Kind == SiteKind.Junction) continue;
                if (plan.Surface)
                {
                    var strip = site.transform.parent.Find(site.Id + " - backdrop");
                    Assert.IsNotNull(strip);
                    Assert.IsNull(strip.GetComponent<Collider>());
                    Assert.IsNull(strip.GetComponent<WorldSite>());
                    var surface = strip.GetComponent<MeshRenderer>().sharedMaterials[0];
                    Assert.AreSame(contact, surface.GetTexture("_GroundContact"));
                    Assert.AreSame(site.GetComponent<MeshRenderer>().sharedMaterial, surface);
                    Assert.AreEqual(site.transform.localRotation, strip.localRotation);
                    if (plan.Kind == SiteKind.Road)
                    {
                        var bounds = strip.GetComponent<MeshFilter>().sharedMesh.bounds;
                        Assert.AreEqual(IntersectionPlan.Radius, bounds.min.x, .001f);
                        Assert.AreEqual(16, bounds.size.z, .001f);
                    }
                    continue;
                }
                var group = site.GetComponent<LODGroup>();
                Assert.AreEqual(LODFadeMode.CrossFade, group.fadeMode, site.Id);
                Assert.IsFalse(group.animateCrossFading);
                var levels = group.GetLODs();
                Assert.Greater(levels[0].fadeTransitionWidth, 0);
                if (plan.Kind != SiteKind.Car && plan.Floors == 0) continue;
                foreach (var level in levels)
                {
                    var bounds = level.renderers.Single().bounds;
                    Assert.AreEqual(plan.Floors > 0 ? IntersectionPlan.CurbHeight : 0, bounds.min.y, .025f, site.Id);
                    if (plan.Kind == SiteKind.Car)
                    {
                        Assert.That(bounds.size.y, Is.InRange(1.44f, 1.78f));
                        Assert.That(Mathf.Max(bounds.size.x, bounds.size.z), Is.InRange(4.45f, 4.6f));
                    }
                }
            }
            world.Clock.Seek(1000);
            world.Clock.Seek(0);
            Assert.AreSame(contact, centre.GetComponent<MeshRenderer>().sharedMaterial.GetTexture("_GroundContact"));
            world.Generate(1716);
            yield return null;
            Assert.IsTrue(contact == null);
        }

        [UnityTest]
        public IEnumerator GlassAndStreetShareTheCurrentRoofLineAcrossTimeAndClimate()
        {
            yield return new EnterPlayMode();
            yield return EditorSceneManager.LoadSceneAsyncInPlayMode(IntersectionScene.ScenePath,
                new LoadSceneParameters(LoadSceneMode.Single));
            yield return null;
            var world = Object.FindAnyObjectByType<IntersectionWorld>();
            world.Generate(1707);
            yield return null;
            var sites = world.GetComponentsInChildren<WorldSite>();
            var map = (Texture2D)sites.Single(s => s.Id == "center").GetComponent<MeshRenderer>()
                .sharedMaterial.GetTexture("_StreetLightMap");
            Assert.AreEqual(8, map.width);
            foreach (var site in sites.Where(s => s.Id is "E-corner" or "E-inner-car" or "E-stop"))
            foreach (var mat in site.GetComponent<MeshRenderer>().sharedMaterials)
                if (mat.HasProperty("_Finish")) Assert.AreSame(map, mat.GetTexture("_StreetLightMap"), mat.name);

            var original = map.GetPixels();
            var buildings = sites.Where(s => s.Placement.Floors > 0).ToArray();
            foreach (var building in buildings)
            {
                var site = building.Placement;
                int index = site.Turn * 2 + (site.Kind == SiteKind.Shop ? 0 : 1);
                var bounds = map.GetPixel(index, 0);
                Assert.AreEqual(site.X, bounds.r);
                Assert.AreEqual(site.Z, bounds.g);
                Assert.AreEqual(site.HalfX - .7f, bounds.b);
                Assert.AreEqual(site.HalfZ - .7f, bounds.a);
                var axis = map.GetPixel(index, 1);
                Assert.AreEqual(StructurePlan.Bays(site), axis.a);
                Assert.Less(Vector3.Distance(new Vector3(axis.r, 0, axis.g), building.transform.right), .0001f);
                for (int bay = 0; bay < axis.a; bay++)
                    Assert.AreEqual(site.FacadeHeight + IntersectionPlan.CurbHeight, map.GetPixel(index, bay + 2).r, .001f);
            }

            var pilot = world.PilotShop;
            double after = pilot.Structure.CollapseYear + CollapseSequence.Duration;
            world.Clock.Seek(after);
            var partial = map.GetPixels();
            for (int bay = 0; bay < StructurePlan.Bays(pilot.Placement); bay++)
                Assert.AreEqual(StructurePlan.RemainingFloors(pilot.Placement, bay) * 3.2f + .6f +
                    IntersectionPlan.CurbHeight, map.GetPixel(0, bay + 2).r, .001f);
            world.Clock.Seek(1000);
            Assert.IsTrue(map.GetPixels().Skip(2 * map.width).All(c => c.r == 0));
            world.Clock.Seek(after);
            Assert.AreEqual(partial, map.GetPixels());
            world.SetClimate(ClimateModel.Preset(ClimatePreset.Arid));
            Assert.AreNotEqual(partial, map.GetPixels());
            world.SetClimate(DecayEnvironment.Baseline);
            Assert.AreEqual(partial, map.GetPixels());
            world.Clock.Seek(0);
            Assert.AreEqual(original, map.GetPixels());
            world.Generate(1716);
            yield return null;
            Assert.IsTrue(map == null);
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
