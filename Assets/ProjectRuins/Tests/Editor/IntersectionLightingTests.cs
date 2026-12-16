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
        public void ShaderImportsWithoutErrors(string file)
        {
            var shader = AssetDatabase.LoadAssetAtPath<Shader>($"Assets/ProjectRuins/Shaders/{file}.shader");
            Assert.That(shader, Is.Not.Null);
            Assert.That(ShaderUtil.ShaderHasError(shader), Is.False);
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
                Is.EquivalentTo(new float[] { 0, 1, 2, 3, 4, 5 }));
        }

        [UnityTearDown]
        public IEnumerator Exit()
        {
            if (Application.isPlaying) yield return new ExitPlayMode();
        }
    }
}
