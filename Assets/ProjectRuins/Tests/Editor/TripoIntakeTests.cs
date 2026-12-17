using System.Linq;
using NUnit.Framework;
using ProjectRuins.Editor;
using UnityEditor;
using UnityEngine;

namespace ProjectRuins.Tests
{
    public sealed class TripoIntakeTests
    {
        private AssetRecord record;

        [SetUp]
        public void Fixture()
        {
            // Exercise the inspector checks on an in-memory copy, never relabel the saved asset.
            record = Object.Instantiate(AssetDatabase.LoadAssetAtPath<AssetRecord>(AssetCatalog.Records + "/Bench.asset"));
        }

        [TearDown]
        public void Clear() => Object.DestroyImmediate(record);

        [Test]
        public void ExistingLocalModelsDoNotRequireExternalRightsFields()
        {
            Assert.IsEmpty(AssetValidation.Check(record).Errors);
            record.tripoTarget = TripoTarget.Tree;
            record.createdOn = "2026-02-30";
            var report = AssetValidation.Check(record);
            foreach (var message in new[] { "원본 모델 ID", "생성일", "배포 권한" })
                Assert.IsTrue(report.Errors.Any(e => e.Contains(message)));
            Assert.IsTrue(report.Details.Any(s => s.Contains("LOD1")));
        }

        [Test]
        public void CarWidthIsAcrossTheLaneAndBuildingsMustHaveSeparateSections()
        {
            record.tripoTarget = TripoTarget.Car;
            var report = AssetValidation.Check(record);
            Assert.IsTrue(report.Errors.Any(e => e.Contains("배치 한도")));
            record.tripoTarget = TripoTarget.Shop;
            record.floors = 2;
            Assert.IsTrue(AssetValidation.Check(record).Errors.Any(e => e.Contains("층수")));
            record.floors = 3;
            report = AssetValidation.Check(record);
            Assert.IsTrue(report.Errors.Any(e => e.Contains("LOD0") && e.Contains("B0_F1")));
            Assert.IsTrue(report.Errors.Any(e => e.Contains("LOD1") && e.Contains("B4_F2")));
        }
    }
}
