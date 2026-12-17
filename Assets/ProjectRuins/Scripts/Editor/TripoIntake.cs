using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ProjectRuins.Simulation;
using UnityEngine;

namespace ProjectRuins.Editor
{
    // Read-only checks for prepared EP.01 prefabs. No network access or importer changes.
    internal static class TripoIntake
    {
        public static void Check(AssetRecord card, AssetValidation report)
        {
            var errors = report.Errors;
            if (card.usage != AssetUse.Production || card.pivot != PivotPlacement.GroundCenter)
                errors.Add("EP.01에는 Production과 바닥 중앙 피벗이 필요해.");
            if (string.IsNullOrWhiteSpace(card.modelId) || string.IsNullOrWhiteSpace(card.creator))
                errors.Add("Tripo 원본 모델 ID와 제작자를 기록해 줘.");
            if (!DateTime.TryParseExact(card.createdOn, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                    DateTimeStyles.None, out _))
                errors.Add("생성일을 yyyy-MM-dd 형식으로 기록해 줘.");
            if (!card.videoRightsChecked || !card.buildRightsChecked)
                errors.Add("영상과 실행 파일 배포 권한을 각각 확인해 줘.");

            SiteKind kind;
            switch (card.tripoTarget)
            {
                case TripoTarget.Car: kind = SiteKind.Car; break;
                case TripoTarget.Tree: kind = SiteKind.Tree; break;
                case TripoTarget.Shop: kind = SiteKind.Shop; break;
                case TripoTarget.Apartment: kind = SiteKind.Apartment; break;
                default: errors.Add("알 수 없는 EP.01 배치 대상이야."); return;
            }

            // The vehicle faces +Z in the asset lab but +X in the placement plan.
            Site site = IntersectionPlan.Generate(IntersectionPlan.DefaultSeed).First(s => s.Kind == kind);
            float width = kind == SiteKind.Car ? site.Depth : site.Width;
            float depth = kind == SiteKind.Car ? site.Width : site.Depth;
            report.Details.Add($"배치 한도 X × Z   {width:F2} × {depth:F2} m");
            var b = report.Bounds;
            if (Mathf.Abs(b.center.x) + b.extents.x > width / 2 + .001f ||
                Mathf.Abs(b.center.z) + b.extents.z > depth / 2 + .001f)
                errors.Add("실측 모델이 EP.01 배치 한도를 벗어나.");
            bool building = site.Floors > 0;
            int minFloors = kind == SiteKind.Shop ? 3 : 5;
            if (building && (card.floors < minFloors || card.floors > minFloors + 2))
            {
                errors.Add($"층수는 {minFloors}~{minFloors + 2}층으로 지정해 줘.");
                return;
            }

            var root = card.model.transform;
            var group = card.model.GetComponent<LODGroup>();
            if (!group || !group.enabled || report.LodGroups != 1 || group.lodCount < 2)
            {
                errors.Add("반입용 프리팹 루트에 활성 LODGroup 하나와 최소 두 단계가 필요해.");
                return;
            }

            var assigned = new HashSet<Renderer>();
            long previous = long.MaxValue;
            var levels = group.GetLODs();
            for (int i = 0; i < levels.Length; i++)
            {
                long triangles = 0;
                var sections = new HashSet<Transform>();
                foreach (var renderer in levels[i].renderers)
                {
                    if (!renderer || !renderer.transform.IsChildOf(root)) continue;
                    if (!assigned.Add(renderer)) errors.Add($"LOD{i}에 렌더러가 중복됐어. {renderer.name}");
                    bool active = renderer.enabled;
                    for (var node = renderer.transform; node != null; node = node.parent)
                        active &= node.gameObject.activeSelf;
                    if (!active)
                        errors.Add($"LOD{i}에 비활성 렌더러가 있어. {renderer.name}");
                    if (!(renderer is MeshRenderer) || !renderer.TryGetComponent(out MeshFilter filter) || !filter.sharedMesh)
                    {
                        errors.Add($"LOD{i}의 {renderer.name}에 정적 메시가 필요해.");
                        continue;
                    }

                    var mesh = filter.sharedMesh;
                    for (int sub = 0; sub < mesh.subMeshCount; sub++)
                    {
                        if (mesh.GetTopology(sub) != MeshTopology.Triangles)
                            errors.Add($"{mesh.name}의 서브메시 {sub}가 삼각형이 아니야.");
                        else triangles += mesh.GetIndexCount(sub) / 3;
                    }
                    if (building)
                        for (var t = renderer.transform; t != root; t = t.parent) sections.Add(t);
                }
                report.Details.Add($"LOD{i}   {triangles:N0} tris   /   {levels[i].renderers.Length} renderers");
                if (triangles == 0 || triangles >= previous)
                    errors.Add($"LOD{i}의 삼각형 수가 0이거나 이전 단계보다 줄지 않았어.");
                previous = triangles;
                if (building) CheckSections(root, sections, site, card.floors, i, errors);
            }
            foreach (var r in card.model.GetComponentsInChildren<MeshRenderer>(true))
                if (!assigned.Contains(r)) errors.Add($"{r.name}이 어느 LOD에도 연결되지 않았어.");
        }

        private static void CheckSections(Transform root, HashSet<Transform> sections, Site site,
            int floors, int level, List<string> errors)
        {
            int bays = StructurePlan.Bays(site);
            float step = (site.Width - 1.4f) / bays;
            var missing = new List<string>();
            for (int floor = 1; floor < floors; floor++)
            for (int bay = 0; bay < bays; bay++)
            {
                string id = $"B{bay}_F{floor}";
                var matches = sections.Where(t => t.name == id).ToArray();
                if (matches.Length != 1)
                {
                    missing.Add(id);
                    continue;
                }
                var expected = new Vector3((bay + .5f - bays * .5f) * step, .6f + 3.2f * floor + 1.6f, 0);
                var pivot = root.InverseTransformPoint(matches[0].position);
                if (!(Vector3.Distance(pivot, expected) <= AssetValidation.Tolerance))
                    errors.Add($"LOD{level} {id} 피벗을 {expected:F3} m에 맞춰 줘.");
            }
            if (missing.Count > 0)
                errors.Add($"LOD{level}에서 구획이 누락되거나 중복됐어. {string.Join(", ", missing)}");
        }
    }
}
