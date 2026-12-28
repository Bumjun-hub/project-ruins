using System.IO;
using ProjectRuins.WorldGeneration;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace ProjectRuins.Editor
{
    // Settings are serialized into LastIntersection by the scene generator.
    public static class IntersectionLighting
    {
        private const string Root = AssetCatalog.Root;
        public const string ProfilePath = Root + "/Settings/IntersectionMorning.asset";
        public const string SkyPath = Root + "/Materials/Morning Sky.mat";

        private static Shader LoadShader(string name)
        {
            string path = Root + "/Shaders/" + name + ".shader";
            var shader = AssetDatabase.LoadAssetAtPath<Shader>(path);
            if (!shader || ShaderUtil.ShaderHasError(shader))
                throw new InvalidDataException("Check shader compilation: " + path);
            return shader;
        }

        private static VolumeProfile Profile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(ProfilePath);
            if (profile) return profile;
            if (File.Exists(ProfilePath)) throw new IOException(ProfilePath);
            profile = ScriptableObject.CreateInstance<VolumeProfile>();
            AssetCatalog.EnsureFolder(Root + "/Settings");
            AssetDatabase.CreateAsset(profile, ProfilePath);
            T Add<T>() where T : VolumeComponent
            {
                T component = profile.Add<T>();
                AssetDatabase.AddObjectToAsset(component, profile);
                return component;
            }
            Add<Tonemapping>().mode.Override(TonemappingMode.ACES);
            var grade = Add<ColorAdjustments>();
            grade.postExposure.Override(.23f);
            grade.contrast.Override(1);
            grade.saturation.Override(-12);
            var bloom = Add<Bloom>();
            bloom.threshold.Override(1.05f);
            bloom.intensity.Override(.10f);
            bloom.scatter.Override(.62f);
            var vignette = Add<Vignette>();
            vignette.intensity.Override(.12f);
            vignette.smoothness.Override(.48f);
            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssetIfDirty(profile);
            return profile;
        }

        public static void Apply(IntersectionWorld world, Camera camera, Light sun)
        {
            var surface = LoadShader("StreetSurface");
            var data = new SerializedObject(world);
            data.FindProperty("streetShader").objectReferenceValue = surface;
            data.ApplyModifiedPropertiesWithoutUndo();
            world.Generate(world.Seed);
            Morning(camera, sun);
        }

        internal static void Morning(Camera camera, Light sun)
        {
            var shader = LoadShader("MorningSky");
            var sky = AssetDatabase.LoadAssetAtPath<Material>(SkyPath);
            if (!sky)
            {
                if (File.Exists(SkyPath)) throw new IOException(SkyPath);
                sky = new Material(shader);
                AssetDatabase.CreateAsset(sky, SkyPath);
            }
            sun.type = LightType.Directional;
            sun.transform.rotation = Quaternion.Euler(11.5f, 174, 0);
            sun.color = new Color32(255, 201, 142, 255);
            sun.intensity = 3.6f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = .9f;
            RenderSettings.sun = sun;
            RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color32(161, 186, 211, 255);
            RenderSettings.ambientEquatorColor = new Color32(143, 151, 163, 255);
            RenderSettings.ambientGroundColor = new Color32(109, 94, 78, 255);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.ExponentialSquared;
            RenderSettings.fogDensity = .009f;
            RenderSettings.fogColor = new Color32(175, 181, 185, 255);

            camera.clearFlags = CameraClearFlags.Skybox;
            camera.allowHDR = true;
            var urp = camera.GetUniversalAdditionalCameraData();
            urp.renderPostProcessing = true;
            urp.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urp.antialiasingQuality = AntialiasingQuality.High;
            if (!camera.TryGetComponent(out Volume volume))
                volume = camera.gameObject.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 10;
            volume.sharedProfile = Profile();
        }
    }
}
