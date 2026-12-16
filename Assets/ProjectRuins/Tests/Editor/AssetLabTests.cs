using System;
using System.Linq;
using NUnit.Framework;
using ProjectRuins.Editor;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ProjectRuins.Tests
{
    public sealed class AssetLabTests
    {
        private AssetRecord record;
        private GameObject sample;
        private Scene preview;

        [SetUp]
        public void SetUp()
        {
            sample = AssetDatabase.LoadAssetAtPath<GameObject>(AssetLabScene.SamplePath);
            Assert.That(sample, Is.Not.Null);
            var saved = AssetDatabase.LoadAssetAtPath<AssetRecord>(AssetCatalog.Records + "/MetricCase.asset");
            Assert.That(saved, Is.Not.Null);
            record = Object.Instantiate(saved);
        }

        [TearDown]
        public void TearDown()
        {
            if (preview.IsValid()) EditorSceneManager.ClosePreviewScene(preview);
            if (record) Object.DestroyImmediate(record);
        }

        [Test]
        public void SampleUsesSeparateTestFolderAndRegistrationIsIdempotent()
        {
            Assert.That(record.model, Is.EqualTo(sample));
            Assert.That(record.usage, Is.EqualTo(AssetUse.Test));
            var saved = AssetCatalog.Register(sample);
            Assert.That(AssetDatabase.GetAssetPath(saved), Is.EqualTo(AssetCatalog.Records + "/MetricCase.asset"));
            var report = AssetValidation.Check(record);
            Assert.That(report.Errors, Is.Empty);
            Assert.That(Vector3.Distance(report.Bounds.size, new Vector3(2, 1.2f, 1)),
                Is.LessThan(0.00001f), $"Measured {report.Bounds.size:F8} m");
            Assert.That(report.Colliders, Is.EqualTo(1));
            Assert.That(report.Renderers, Is.EqualTo(8));
        }

        [Test]
        public void SavedLabReferencesSampleAtOrigin()
        {
            preview = EditorSceneManager.OpenPreviewScene(AssetLabScene.ScenePath);
            var roots = preview.GetRootGameObjects();
            var instance = roots.Single(go => PrefabUtility.GetCorrespondingObjectFromSource(go) == sample);
            Assert.That(instance.transform.position, Is.EqualTo(Vector3.zero));
            Assert.That(roots.Single(go => go.name == "Metric references [TEST]").transform
                .Find("Reference 1 m").localScale, Is.EqualTo(Vector3.one));
            Assert.That(roots.Any(go => go.GetComponent<Camera>()), Is.True);
        }

        [Test]
        public void TestModelCannotBeMarkedProduction()
        {
            record.usage = AssetUse.Production;
            ExpectError("테스트 폴더");
        }

        [Test]
        public void RequiresProvenanceAndModel()
        {
            record.source = " ";
            record.rights = "";
            record.model = null;
            var errors = AssetValidation.Check(record).Errors;
            Assert.That(errors.Count, Is.EqualTo(3));
            Assert.That(errors.Any(s => s.Contains("참조")), Is.True);
        }

        [TestCase(0f)]
        [TestCase(-1f)]
        [TestCase(float.NaN)]
        [TestCase(float.PositiveInfinity)]
        public void InvalidDimensions(float value)
        {
            record.expectedSize = new Vector3(value, 1, 1);
            ExpectError("양수");
        }

        [Test]
        public void DetectsDimensionMismatchAndWrongPivot()
        {
            record.expectedSize += new Vector3(0, 0, .005f);
            Assert.That(AssetValidation.Check(record).Errors, Is.Empty);
            record.expectedSize += new Vector3(.02f, 0, 0);
            record.pivot = PivotPlacement.Center;
            ExpectError("크기 불일치");
            ExpectError("피벗 불일치");
        }

        [Test]
        public void RejectsSceneObjectAndDetectsScaleAndRotation()
        {
            var instance = CloneForFaultInjection();
            Assert.Throws<ArgumentException>(() => AssetCatalog.Register(instance));
            instance.transform.localScale = Vector3.one * .01f;
            instance.transform.localRotation = Quaternion.Euler(0, 90, 0);
            ExpectError("루트 스케일");
            ExpectError("루트 회전");
            ExpectError("크기 불일치");
        }

        [Test]
        public void DetectsMissingMeshAndMaterialOnInactiveChildren()
        {
            var instance = CloneForFaultInjection();
            var body = instance.transform.Find("Body");
            body.gameObject.SetActive(false);
            body.GetComponent<MeshFilter>().sharedMesh = null;
            instance.transform.Find("Lid").GetComponent<MeshRenderer>().sharedMaterial = null;
            ExpectError("Body의 메시");
            ExpectError("Lid 슬롯 0");
        }

        [Test]
        public void DetectsSlotCountAndIncompatibleShader()
        {
            var instance = CloneForFaultInjection();
            var material = new Material(Shader.Find("Standard"));
            try
            {
                instance.transform.Find("Body").GetComponent<MeshRenderer>().sharedMaterials =
                    new[] { material, material };
                ExpectError("서브메시");
                ExpectError("URP 태그");
            }
            finally { Object.DestroyImmediate(material); }
        }

        private GameObject CloneForFaultInjection()
        {
            preview = EditorSceneManager.NewPreviewScene();
            record.model = (GameObject)PrefabUtility.InstantiatePrefab(sample, preview);
            return record.model;
        }

        private void ExpectError(string fragment)
        {
            var errors = AssetValidation.Check(record).Errors;
            Assert.That(errors.Any(s => s.Contains(fragment)), Is.True, string.Join("\n", errors));
        }
    }
}
