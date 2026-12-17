using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace ProjectRuins.Editor
{
    public sealed class AssetValidation
    {
        public const float Tolerance = 0.01f;
        public readonly List<string> Errors = new List<string>();
        public readonly List<string> Details = new List<string>();
        public Bounds Bounds { get; private set; }
        public bool HasGeometry { get; private set; }
        public int Renderers { get; private set; }
        public int Colliders { get; private set; }
        public int LodGroups { get; private set; }

        public static AssetValidation Check(AssetRecord record)
        {
            var report = new AssetValidation();
            if (string.IsNullOrWhiteSpace(record.purpose)) report.Errors.Add("사용 목적을 입력해 줘.");
            if (string.IsNullOrWhiteSpace(record.source)) report.Errors.Add("제작자와 출처를 기록해 줘.");
            if (string.IsNullOrWhiteSpace(record.rights)) report.Errors.Add("사용 권한과 근거를 기록해 줘.");

            Vector3 size = record.expectedSize;
            bool validSize = Finite(size) && size.x > 0 && size.y > 0 && size.z > 0;
            if (!validSize) report.Errors.Add("기준 크기 X, Y, Z에 양수(m)를 입력해 줘.");
            if (!record.model)
            {
                report.Errors.Add("모델 또는 프리팹 참조가 없어.");
                return report;
            }

            GameObject model = record.model;
            if (!AssetCatalog.IsModel(model))
                report.Errors.Add("Project 창의 모델 또는 프리팹 루트를 지정해 줘.");
            if (AssetCatalog.IsTestModel(model) && record.usage == AssetUse.Production)
                report.Errors.Add("테스트 폴더 모델은 제작용으로 등록할 수 없어.");

            Transform root = model.transform;
            if ((root.localScale - Vector3.one).sqrMagnitude > 0.000001f)
                report.Errors.Add($"루트 스케일 {root.localScale}을 (1, 1, 1)로 적용해 줘.");
            if (Quaternion.Angle(root.localRotation, Quaternion.identity) > 0.1f)
                report.Errors.Add("루트 회전을 초기화하고 +Y 위, +Z 정면을 확인해 줘.");

            report.Colliders = model.GetComponentsInChildren<Collider>(true).Length;
            report.LodGroups = model.GetComponentsInChildren<LODGroup>(true).Length;
            if (record.usage == AssetUse.Production)
            {
                foreach (var group in model.GetComponentsInChildren<LODGroup>(true))
                {
                    float previous = float.PositiveInfinity;
                    foreach (var level in group.GetLODs())
                    {
                        if (!(level.screenRelativeTransitionHeight >= 0 && level.screenRelativeTransitionHeight < previous))
                            report.Errors.Add($"{group.name} LOD 전환 순서를 확인해 줘.");
                        previous = level.screenRelativeTransitionHeight;
                        if (level.renderers.Length == 0 || System.Array.Exists(level.renderers,
                            r => !r || !r.transform.IsChildOf(root)))
                            report.Errors.Add($"{group.name} LOD 렌더러가 비었거나 모델 외부를 참조해.");
                    }
                }
            }
            foreach (Transform t in model.GetComponentsInChildren<Transform>(true))
            {
                if (GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(t.gameObject) > 0)
                    report.Errors.Add($"{t.name}에 누락된 스크립트가 있어.");
                if (t.TryGetComponent(out MeshCollider collider) && !collider.sharedMesh)
                    report.Errors.Add($"{t.name}의 MeshCollider 메시가 없어.");
                if (t.TryGetComponent(out MeshRenderer renderer))
                {
                    Mesh mesh = t.TryGetComponent(out MeshFilter filter) ? filter.sharedMesh : null;
                    report.Inspect(renderer, mesh, root, record.usage);
                }
                if (t.TryGetComponent(out SkinnedMeshRenderer skin))
                    report.Inspect(skin, skin.sharedMesh, root, record.usage);
            }

            if (!report.HasGeometry)
                report.Errors.Add("측정할 메시가 없어.");
            else if (validSize)
            {
                Bounds bounds = report.Bounds;
                if (!Near(bounds.size, size))
                    report.Errors.Add($"크기 불일치. 기준 {size:F3} m, 측정 {bounds.size:F3} m.");
                Vector3 pivot = bounds.center;
                if (record.pivot == PivotPlacement.GroundCenter) pivot.y = bounds.min.y;
                if (!Near(pivot, Vector3.zero))
                    report.Errors.Add($"피벗 불일치. 루트에서 기준점까지 {pivot:F3} m.");
            }
            if (record.tripoTarget != TripoTarget.None) TripoIntake.Check(record, report);
            return report;
        }

        private void Inspect(Renderer renderer, Mesh mesh, Transform root, AssetUse usage)
        {
            Renderers++;
            string label = renderer.name;
            if (!mesh || mesh.vertexCount == 0)
            {
                Errors.Add($"{label}의 메시가 없거나 비어 있어.");
                return;
            }

            if (usage == AssetUse.Production && !mesh.HasVertexAttribute(UnityEngine.Rendering.VertexAttribute.TexCoord0))
                Errors.Add($"{label}에 UV0가 없어.");
            Material[] materials = renderer.sharedMaterials;
            if (materials.Length != mesh.subMeshCount || materials.Length == 0)
                Errors.Add($"{label}의 머티리얼 슬롯 {materials.Length}개와 서브메시 {mesh.subMeshCount}개를 확인해 줘.");
            for (int i = 0; i < materials.Length; i++)
            {
                Material mat = materials[i];
                if (!mat || !mat.shader || mat.shader.name == "Hidden/InternalErrorShader")
                    Errors.Add($"{label} 슬롯 {i}의 머티리얼 또는 셰이더가 누락됐어.");
                else if (mat.GetTag("RenderPipeline", false, "") != "UniversalPipeline")
                    Errors.Add($"{label} 슬롯 {i}의 {mat.name}에서 URP 태그를 확인할 수 없어.");
            }

            // Project all eight local bounds corners into the frame used when placing the prefab.
            // Ignore root translation, preserve scale and rotation, never read mesh vertex buffers.
            Matrix4x4 matrix = Matrix4x4.Translate(-root.position) * renderer.transform.localToWorldMatrix;
            Bounds box = mesh.bounds;
            Bounds combined = Bounds;
            for (int i = 0; i < 8; i++)
            {
                Vector3 point = matrix.MultiplyPoint3x4(new Vector3(
                    (i & 1) == 0 ? box.min.x : box.max.x,
                    (i & 2) == 0 ? box.min.y : box.max.y,
                    (i & 4) == 0 ? box.min.z : box.max.z));
                if (!Finite(point))
                {
                    Errors.Add($"{label}의 좌표가 유효하지 않아.");
                    return;
                }
                if (HasGeometry) combined.Encapsulate(point);
                else combined = new Bounds(point, Vector3.zero);
                HasGeometry = true;
            }
            Bounds = combined;
        }

        private static bool Finite(Vector3 v) =>
            float.IsFinite(v.x) && float.IsFinite(v.y) && float.IsFinite(v.z);

        private static bool Near(Vector3 a, Vector3 b) =>
            Mathf.Abs(a.x - b.x) <= Tolerance && Mathf.Abs(a.y - b.y) <= Tolerance &&
            Mathf.Abs(a.z - b.z) <= Tolerance;
    }
}
