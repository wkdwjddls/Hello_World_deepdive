using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

internal static class GuestDialogueCsv
{
    const string Old = "Assets/Dialogue";
    const string Folder = "Assets/Resources/Dialogue";
    const string Menu = "Tools/방문객 대사/";

    [MenuItem(Menu + "1. CSV 폴더 이전 및 검사")]
    static void Move()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        AssetDatabase.Refresh();
        if (AssetDatabase.IsValidFolder(Old))
        {
            if (AssetDatabase.IsValidFolder(Folder) || Directory.Exists(Folder))
            {
                EditorUtility.DisplayDialog("폴더 중복", Old + " 및 " + Folder +
                    " 폴더가 모두 있습니다. 자동으로 덮어쓰지 않았습니다. 사용할 CSV를 Resources 쪽에 모아 주세요.", "확인");
                return;
            }
            if (!AssetDatabase.IsValidFolder("Assets/Resources"))
                AssetDatabase.CreateFolder("Assets", "Resources");
            string error = AssetDatabase.MoveAsset(Old, Folder);
            if (!string.IsNullOrEmpty(error))
            {
                EditorUtility.DisplayDialog("이전 실패", error, "확인");
                return;
            }
        }
        Check();
    }

    [MenuItem(Menu + "2. CSV 자동 로드 검사")]
    static void Check()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) return;
        AssetDatabase.Refresh();
        DialogueTable.ClearCache();
        var report = new StringBuilder();
        int count = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:Prefab", new[] {"Assets/Prefebs/targets"}))
        {
            string path = AssetDatabase.GUIDToAssetPath(guid);
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (root == null || !root.TryGetComponent<Target>(out var guest)) continue;
            string stem = guest.DialogueKey;
            string file = Folder + "/" + stem + ".csv";
            if (!File.Exists(file))
            {
                report.AppendLine(stem + " · CSV 없음 (기존 프리팹 사용)");
                continue;
            }
            var table = DialogueTable.ForGuest(stem, guest.TargetName);
            if (table == null)
            {
                report.AppendLine(stem + " · 오류 (Console 확인)");
                continue;
            }
            report.AppendLine(guest.TargetName + " · " + table.Topics.Length + "개 · " + table.Question);
            count++;
        }
        EditorUtility.DisplayDialog("CSV 자동 로드 성공 " + count + "명", report.ToString(), "확인");
    }
}
