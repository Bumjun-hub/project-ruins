using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace ProjectRuins.Editor
{
    public static class AssetCatalog
    {
        public const string Root = "Assets/ProjectRuins";
        public const string Records = Root + "/Editor/Records";
        public const string TestModels = Root + "/Prefabs/Test";
        private const string RegisterMenu = "Assets/Project Ruins/Register Model";

        public static bool IsModel(GameObject model) =>
            model && PrefabUtility.IsPartOfPrefabAsset(model) &&
            AssetDatabase.IsMainAsset(model) && model.transform.parent == null;

        public static bool IsTestModel(GameObject model) =>
            AssetDatabase.GetAssetPath(model).StartsWith(TestModels + "/", StringComparison.OrdinalIgnoreCase);

        internal static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            int split = path.LastIndexOf('/');
            string parent = path.Substring(0, split);
            EnsureFolder(parent);
            if (string.IsNullOrEmpty(AssetDatabase.CreateFolder(parent, path.Substring(split + 1))))
                throw new IOException("Cannot create " + path);
        }

        private static IEnumerable<AssetRecord> All()
        {
            foreach (string guid in AssetDatabase.FindAssets("t:AssetRecord", new[] { "Assets" }))
            {
                var record = AssetDatabase.LoadAssetAtPath<AssetRecord>(AssetDatabase.GUIDToAssetPath(guid));
                if (record) yield return record;
            }
        }

        [MenuItem(RegisterMenu, true)]
        private static bool CanRegister() => IsModel(Selection.activeObject as GameObject);

        [MenuItem(RegisterMenu)]
        private static void RegisterSelection()
        {
            Selection.activeObject = Register((GameObject)Selection.activeObject);
            EditorGUIUtility.PingObject(Selection.activeObject);
        }

        public static AssetRecord Register(GameObject model)
        {
            if (!IsModel(model))
                throw new ArgumentException("Select a model or prefab asset root.", nameof(model));
            foreach (var existing in All())
                if (existing.model == model) return existing;

            EnsureFolder(Records);
            var record = ScriptableObject.CreateInstance<AssetRecord>();
            record.model = model;
            record.usage = IsTestModel(model) ? AssetUse.Test : AssetUse.Production;
            string name = Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(model));
            AssetDatabase.CreateAsset(record, AssetDatabase.GenerateUniqueAssetPath($"{Records}/{name}.asset"));
            return record;
        }

        [MenuItem("Tools/Project Ruins/Validate Asset Records")]
        public static void ValidateAll()
        {
            int count = 0, failed = 0;
            var seen = new HashSet<GameObject>();
            foreach (var record in All())
            {
                count++;
                var report = AssetValidation.Check(record);
                if (record.model && !seen.Add(record.model))
                    report.Errors.Add("같은 모델을 참조하는 등록 카드가 두 개 이상이야.");
                if (report.Errors.Count == 0) continue;
                failed++;
                Debug.LogError($"{AssetDatabase.GetAssetPath(record)}\n{string.Join("\n", report.Errors)}", record);
            }
            Debug.Log($"[Ruins] Asset records: {count}, failed: {failed}");
            if (Application.isBatchMode && (count == 0 || failed > 0))
                throw new InvalidOperationException("Asset validation failed or no records found.");
        }
    }

    [CustomEditor(typeof(AssetRecord))]
    public sealed class AssetRecordInspector : UnityEditor.Editor
    {
        private AssetValidation report;

        public override void OnInspectorGUI()
        {
            var record = (AssetRecord)target;
            if (DrawDefaultInspector()) report = null;
            if (record.tripoTarget != TripoTarget.None)
            {
                serializedObject.Update();
                EditorGUILayout.PropertyField(serializedObject.FindProperty("modelId"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("creator"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("createdOn"), new GUIContent("생성일 (yyyy-MM-dd)"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("videoRightsChecked"), new GUIContent("영상 사용 확인"));
                EditorGUILayout.PropertyField(serializedObject.FindProperty("buildRightsChecked"), new GUIContent("실행 파일 배포 확인"));
                if (record.tripoTarget is TripoTarget.Shop or TripoTarget.Apartment)
                    EditorGUILayout.PropertyField(serializedObject.FindProperty("floors"));
                if (serializedObject.ApplyModifiedProperties()) report = null;
            }
            EditorGUILayout.Space();
            EditorGUILayout.SelectableLabel(AssetDatabase.AssetPathToGUID(AssetDatabase.GetAssetPath(record)),
                EditorStyles.miniLabel, GUILayout.Height(18));
            if (GUILayout.Button("Validate Record")) report = AssetValidation.Check(record);
            if (report != null)
            {
                EditorGUILayout.LabelField("Measured X / Y / Z", report.HasGeometry ? $"{report.Bounds.size:F3} m" : "—");
                EditorGUILayout.LabelField($"Renderers {report.Renderers}   Colliders {report.Colliders}   LOD Groups {report.LodGroups}");
                foreach (string detail in report.Details) EditorGUILayout.LabelField(detail);
                if (report.Errors.Count == 0)
                    EditorGUILayout.HelpBox("검사 통과. 실제 정면과 사용 권한은 직접 확인해 줘.", MessageType.Info);
                foreach (string error in report.Errors) EditorGUILayout.HelpBox(error, MessageType.Error);
            }
            using (new EditorGUI.DisabledScope(!AssetCatalog.IsModel(record.model) || EditorApplication.isPlayingOrWillChangePlaymode))
                if (GUILayout.Button("Preview in Asset Lab")) AssetLabScene.Preview(record.model);
        }
    }
}
