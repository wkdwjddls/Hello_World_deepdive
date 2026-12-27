using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEngine;

// One CSV per Target. The game continues to read the original prefab.
internal static class GuestDialogueCsv
{
    const string Dir = "Assets/Dialogue";
    const string Menu = "Tools/방문객 대사/";
    static readonly string[] Header = "대사 ID|방문객|화제|구분|순번|화자|대사|오답 반응|대화 단계|시선|기본 시간(초)".Split('|');
    static readonly string[] Basic = "최초 질문|정답 조각 1|정답 조각 2|정답 조각 3|정답 조각 4|정답 조각 5|성공|시간 초과|발각".Split('|');

    [MenuItem(Menu + "1. 선택한 프리팹에서 CSV 생성")]
    static void Export() => Run(false);

    [MenuItem(Menu + "2. 선택한 프리팹에 CSV 적용")]
    static void Import() => Run(true);

    static void Require(bool ok, string msg)
    {
        if (!ok) throw new InvalidDataException(msg);
    }

    static void Run(bool apply)
    {
        try
        {
            Require(!EditorApplication.isPlayingOrWillChangePlaymode, "플레이 모드를 종료해 주세요.");
            var path = AssetDatabase.GetAssetPath(Selection.activeObject);
            Require(!string.IsNullOrEmpty(path) && path.EndsWith(".prefab"), "Project에서 방문객 프리팹 하나를 선택해 주세요.");
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            var target = asset.GetComponent<Target>();
            Require(target != null, "이 프리팹의 루트에 Target이 없습니다.");
            var stem = Path.GetFileNameWithoutExtension(path);
            var file = Dir + "/" + stem + ".csv";
            Directory.CreateDirectory(Dir);
            if (!apply)
            {
                if (File.Exists(file) && !EditorUtility.DisplayDialog("기존 CSV 덮어쓰기", file + "\nCSV에서 편집한 내용과 화제명이 사라집니다.", "프리팹에서 다시 생성", "취소")) return;
                var rows = ExportRows(target, stem);
                var content = string.Join("\r\n", rows.Select(row => string.Join(",", row.Select(Quote)))) + "\r\n";
                Require(Parse(content).Count == rows.Count, "CSV 생성 검사 실패");
                File.WriteAllText(file, content, new UTF8Encoding(true));
                AssetDatabase.Refresh();
                EditorGUIUtility.PingObject(AssetDatabase.LoadAssetAtPath<TextAsset>(file));
                Debug.Log("CSV 생성 완료 " + file);
                return;
            }

            Require(File.Exists(file), file + " 파일이 없습니다. 먼저 CSV를 생성하세요.");
            var data = Read(file, target.TargetName);
            var stage = UnityEditor.SceneManagement.PrefabStageUtility.GetCurrentPrefabStage();
            Require(stage == null || stage.assetPath != path, "편집 중인 프리팹을 저장한 뒤 프리팹 모드를 닫아 주세요.");
            string summary = $"{file}\n→ {path}\n화제 {target.Topics.Count}개 → {data.Topics.Count}개, 토로 {target.Topics.Sum(t => t.Confession.Count)}줄 → {data.Topics.Sum(t => t.Lines.Count)}줄\nCSV에 없는 기존 화제와 대사는 제거됩니다.";
            if (!EditorUtility.DisplayDialog("대사 교체", summary, "적용", "취소")) return;

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var so = new SerializedObject(root.GetComponent<Target>());
                so.FindProperty("question").stringValue = data.Base[0];
                Strings(so.FindProperty("answerPieces"), data.Base.Skip(1).Take(5).ToList());
                so.FindProperty("successLine").stringValue = data.Base[6];
                so.FindProperty("failLine").stringValue = data.Base[7];
                so.FindProperty("caughtLine").stringValue = data.Base[8];
                var topics = so.FindProperty("topics");
                topics.arraySize = data.Topics.Count;
                for (int i = 0; i < topics.arraySize; i++)
                {
                    var item = topics.GetArrayElementAtIndex(i);
                    var t = data.Topics[i];
                    item.FindPropertyRelative("rightQuestion").stringValue = t.Right;
                    var errors = item.FindPropertyRelative("mistakes");
                    errors.arraySize = t.Wrong.Count;
                    for (int j = 0; j < errors.arraySize; j++)
                    {
                        var m = errors.GetArrayElementAtIndex(j);
                        m.FindPropertyRelative("question").stringValue = t.Wrong[j].Item1;
                        m.FindPropertyRelative("reaction").stringValue = t.Wrong[j].Item2;
                    }
                    Strings(item.FindPropertyRelative("confession"), t.Lines.Values.ToList());
                }
                so.ApplyModifiedPropertiesWithoutUndo();
                string backup = "Library/DialogueBackup/" + stem + "-" + DateTime.Now.ToString("yyyyMMdd-HHmmss-fff") + ".prefab";
                Directory.CreateDirectory("Library/DialogueBackup");
                File.Copy(path, backup);
                PrefabUtility.SaveAsPrefabAsset(root, path, out bool ok);
                Require(ok, "프리팹 저장 실패. 백업 " + backup);
                Debug.Log("대사 적용 완료\n" + summary + "\n백업 " + backup);
            }
            finally { PrefabUtility.UnloadPrefabContents(root); }
        }
        catch (Exception ex)
        {
            Debug.LogException(ex);
            EditorUtility.DisplayDialog("대사 작업 중단", ex.Message, "확인");
        }
    }

    static void Strings(SerializedProperty p, IList<string> values)
    {
        p.arraySize = values.Count;
        for (int i = 0; i < values.Count; i++) p.GetArrayElementAtIndex(i).stringValue = values[i];
    }

    class Topic
    {
        public string Right;
        public readonly List<Tuple<string,string>> Wrong = new List<Tuple<string,string>>();
        public readonly SortedDictionary<int,string> Lines = new SortedDictionary<int,string>();
    }

    class Data
    {
        public readonly string[] Base = new string[9];
        public readonly List<Topic> Topics = new List<Topic>();
    }

    static Data Read(string file, string guest)
    {
        var rows = Parse(File.ReadAllText(file, new UTF8Encoding(false, true)));
        Require(rows.Count > 1, "빈 CSV입니다.");
        var h = rows[0];
        foreach (var key in new[]{"대사 ID","방문객","구분","대사","오답 반응"})
            Require(h.Count(v => v == key) == 1, "열이 없거나 중복됨 " + key);
        var result = new Data();
        var topics = new SortedDictionary<int,Topic>();
        var ids = new HashSet<string>();
        string prefix = null;
        foreach (var row in rows.Skip(1))
        {
            Require(row.Length == h.Length, "열 개수 오류 " + row[0]);
            string Get(string key) => row[Array.IndexOf(h,key)];
            string id = Get("대사 ID").Trim(), text = Get("대사"), kind = Get("구분").Trim(), reply = Get("오답 반응");
            Require(Get("방문객") == guest, id + " 방문객 불일치. 선택한 대상은 " + guest);
            Require(ids.Add(id) && !string.IsNullOrWhiteSpace(text), id + " ID 중복 또는 빈 대사");
            Require((kind == "오답") == !string.IsNullOrWhiteSpace(reply), id + " 오답에만 반응을 반드시 작성하세요.");
            var m = Regex.Match(id, @"^(?<prefix>.+)-(?:B0([1-9])|(0[1-9]|[1-9][0-9]+)-([QS])([1-9][0-9]*))$");
            Require(m.Success, "대사 ID 형식 오류 " + id);
            if (prefix == null) prefix = m.Groups["prefix"].Value;
            Require(prefix == m.Groups["prefix"].Value, id + " ID 접두사가 섞여 있습니다.");
            if (m.Groups[1].Success)
            {
                int b = int.Parse(m.Groups[1].Value)-1;
                Require(result.Base[b] == null && Basic[b] == kind, id + " 중복 또는 구분 오류. 기대값 " + Basic[b]);
                result.Base[b] = text;
                continue;
            }
            int n = int.Parse(m.Groups[2].Value), pos = int.Parse(m.Groups[4].Value);
            if (!topics.TryGetValue(n, out var t)) topics.Add(n, t = new Topic());
            if (m.Groups[3].Value == "S")
            {
                Require(kind == "사연" && !t.Lines.ContainsKey(pos), id + " 사연 번호 중복 또는 구분 오류");
                t.Lines.Add(pos, text);
            }
            else if (pos == 1)
            {
                Require(kind == "정답" && t.Right == null, id + " Q1은 정답 한 개여야 합니다.");
                t.Right = text;
            }
            else
            {
                Require(kind == "오답" && pos <= 3, id + " 오답은 Q2, Q3만 가능합니다.");
                t.Wrong.Add(Tuple.Create(text,reply));
            }
        }
        Require(result.Base.All(v => v != null), "기본 대사 B01~B09를 모두 채워 주세요.");
        Require(topics.Count > 0, "화제가 없습니다.");
        foreach (var pair in topics)
        {
            var t = pair.Value;
            string msg = pair.Key + "번 화제 ";
            Require(pair.Key == result.Topics.Count+1, msg + "앞 번호가 누락되었습니다.");
            Require(t.Right != null && t.Wrong.Count == 2 && t.Wrong.Select(x=>x.Item1.Trim()).Concat(new[]{t.Right.Trim()}).Distinct().Count()==3, msg + "서로 다른 정답 1개와 오답 2개가 필요합니다.");
            Require(t.Lines.Count > 0 && t.Lines.Keys.SequenceEqual(Enumerable.Range(1,t.Lines.Count)), msg + "사연은 S1부터 연속으로 작성하세요.");
            result.Topics.Add(t);
        }
        return result;
    }

    static List<string[]> ExportRows(Target g, string stem)
    {
        string id = stem == "Target_16_Lady" ? "LD" : stem;
        string who = g.TargetName;
        var rows = new List<string[]> {Header};
        Require(g.AnswerPieces.Count == 5, "정답 조각이 5개가 아닙니다.");
        var values = new List<string>{g.Question};
        values.AddRange(g.AnswerPieces);
        values.AddRange(new[]{g.SuccessLine,g.FailLine,g.CaughtLine});
        for (int j = 0; j < values.Count; j++)
            rows.Add(new[]{id+"-B"+(j+1).ToString("00"),who,j<6?"00 기본":"결과",Basic[j],(j+1).ToString(),j>=1 && j<=5?"현자":who,values[j],"","","",""});
        for (int i = 0; i < g.Topics.Count; i++)
        {
            var t = g.Topics[i];
            string tag = (i+1).ToString("00"), prefix = id+"-"+tag+"-", name = tag+" 화제";
            rows.Add(new[]{prefix+"Q1",who,name,"정답","1","현자",t.RightQuestion,"","","",""});
            for (int j = 0; j < t.Mistakes.Count; j++)
            {
                var m = t.Mistakes[j];
                rows.Add(new[]{prefix+"Q"+(j+2),who,name,"오답",(j+2).ToString(),"현자",m.question,m.reaction,"","",""});
            }
            for (int j = 0; j < t.Confession.Count; j++)
            {
                string phase = new[]{"Sigh","Thinking","Idle"}[j%3];
                rows.Add(new[]{prefix+"S"+(j+1),who,name,"사연",(j+1).ToString(),who,t.Confession[j],"",phase,j%3==2?"Looking":"Away",j%3==2?"1.5":"3"});
            }
        }
        return rows;
    }

    static string Quote(string s) => "\"" + (s ?? "").Replace("\"","\"\"") + "\"";

    // Excel CSV: quoted commas, escaped quotes, multi-line cells and CRLF.
    static List<string[]> Parse(string input)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        var cell = new StringBuilder();
        bool quoted = false, closed = false;
        for (int i = 0; i <= input.Length; i++)
        {
            char c = i == input.Length ? '\n' : input[i];
            if (quoted)
            {
                if (c != '"') cell.Append(c);
                else if (i+1 < input.Length && input[i+1] == '"') { cell.Append('"'); i++; }
                else { quoted = false; closed = true; }
                continue;
            }
            if (c == ',' || c == '\r' || c == '\n')
            {
                row.Add(cell.ToString());
                cell.Clear();
                closed = false;
                if (c == ',') continue;
                if (row.Any(v => v.Length > 0)) rows.Add(row.ToArray());
                row.Clear();
                if (c == '\r' && i+1 < input.Length && input[i+1] == '\n') i++;
                continue;
            }
            Require(!closed, "닫는 따옴표 뒤에 문자가 있습니다.");
            if (c == '"')
            {
                Require(cell.Length == 0, "CSV 따옴표 형식 오류");
                quoted = true;
            }
            else cell.Append(c);
        }
        Require(!quoted, "닫히지 않은 CSV 따옴표");
        return rows;
    }
}
