using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEngine;

// 프리팹 원본(도감)과 생성된 인스턴스(플레이)가 같은 데이터를 읽는다.
public sealed class DialogueTable
{
    private static readonly Dictionary<(string, string), DialogueTable> Cache =
        new Dictionary<(string, string), DialogueTable>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    public static void ClearCache() => Cache.Clear();

    public static DialogueTable ForGuest(string stem, string guest)
    {
        var key = (stem, guest);
        if (Cache.TryGetValue(key, out var table)) return table;
        string path = "Dialogue/" + stem;
        var asset = Resources.Load<TextAsset>(path);
        if (asset == null)
        {
            Debug.LogWarning($"Assets/Resources/{path}.csv 누락 ({guest}). 프리팹 대사를 사용합니다.");
            Cache[key] = null;
            return null;
        }
        try
        {
            table = ParseCsv(asset.text, guest);
#if UNITY_EDITOR
            Debug.Log($"[대사 CSV] {guest} / {path}.csv / 화제 {table.Topics.Length}개 / {table.Question}", asset);
#endif
        }
        catch (Exception ex) when (ex is InvalidDataException || ex is OverflowException)
        {
            Debug.LogError($"{path}.csv ({guest}) 오류: {ex.Message} 프리팹 대사를 사용합니다.", asset);
            table = null;
        }
        Cache[key] = table;
        return table;
    }

    public sealed class Visit
    {
        public int Order;
        public string[] Intro, Keywords, Tools, Hints;
        public readonly int[] Sources = new int[5];
    }
    public Visit Story { get; }
    public string[] Reactions { get; }
    public string CatReaction { get; }
    public static Visit GetVisit(Target t) =>
        t == null ? null : ForGuest(t.DialogueKey, t.TargetName)?.Story;

    public string Question { get; }
    public string[] Pieces { get; }
    public string Success { get; }
    public string Failure { get; }
    public string Caught { get; }
    public string Silence { get; }
    public TalkTopic[] Topics { get; }

    public static DialogueTable ParseCsv(string source, string guest) =>
        new DialogueTable(Read(source, guest));

    private DialogueTable(Data data)
    {
        Story = data.Story;
        Reactions = data.Reactions;
        CatReaction = data.CatReaction;
        Question = data.Base[0];
        Pieces = data.Base.Skip(1).Take(5).ToArray();
        Success = data.Base[6];
        Failure = data.Base[7];
        Caught = data.Base[8];
        Silence = data.Silence;
        Topics = data.Topics.Select(t => TalkTopic.FromCsv(t.Right,
            t.Wrong.Values.ToArray(), t.Lines.Values.ToArray())).ToArray();
    }

    static readonly string[] Basic = "최초 질문|정답 조각 1|정답 조각 2|정답 조각 3|정답 조각 4|정답 조각 5|성공|시간 초과|발각".Split('|');
    static void Require(bool ok, string msg)
    {
        if (!ok) throw new InvalidDataException(msg);
    }

    class Topic
    {
        public string Right;
        public readonly SortedDictionary<int,TalkTopic.Mistake> Wrong = new SortedDictionary<int,TalkTopic.Mistake>();
        public readonly SortedDictionary<int,string> Lines = new SortedDictionary<int,string>();
    }

    class Data
    {
        public Visit Story;
        public string[] Reactions;
        public string CatReaction;
        public string Silence;
        public readonly string[] Base = new string[9];
        public readonly List<Topic> Topics = new List<Topic>();
    }

    // 대사 ID로 연결하므로 시트 정렬과 무관하다. 기존 CSV는 그대로 읽는다.
    static void ExpandDialogue(List<string[]> rows, string guest, Data result)
    {
        var header = rows[0];
        if (header.Contains("오답 반응")) return;
        foreach (var field in new[]{"대사 ID","방문객","대사","구분","방문 순서","출처 번호"})
            Require(header.Count(x => x == field) == 1, "통합 대사 열 확인: " + field);
        int idCol = Array.IndexOf(header,"대사 ID"), nameCol = Array.IndexOf(header,"방문객");
        int lineCol = Array.IndexOf(header,"대사"), kindCol = Array.IndexOf(header,"구분");
        var lines = new Dictionary<string,string>();
        var ids = new HashSet<string>();
        var normal = new List<string[]>();
        string stem = null;
        foreach (var row in rows.Skip(1))
        {
            Require(row.Length == header.Length, "통합 대사 열 개수 오류");
            string id = row[idCol].Trim();
            Require(row[nameCol] == guest && ids.Add(id) && !string.IsNullOrWhiteSpace(row[lineCol]),
                id + " 방문객, 중복 ID 또는 빈 대사 확인");
            if (id.EndsWith("-B01")) stem = id.Substring(0,id.Length-4);
            if (Regex.IsMatch(id, @"-(I[123]|H[12]|X[1-5]|R[23])$"))
                lines.Add(id,row[lineCol]);
            else normal.Add(row);
        }
        Require(!string.IsNullOrEmpty(stem), "최초 질문 B01 누락");
        string Take(string id)
        {
            Require(lines.TryGetValue(id, out var value), id + " 대사 누락");
            lines.Remove(id);
            return value;
        }
        result.Reactions = new[]{Take(stem+"-X1"), Take(stem+"-X2"), Take(stem+"-X3"), Take(stem+"-X4")};
        // X5가 없는 기존 통합 대사 파일도 읽는다.
        if (lines.ContainsKey(stem+"-X5")) result.CatReaction = Take(stem+"-X5");
        rows.Clear();
        rows.Add(header.Concat(new[]{"오답 반응","방문객 인사","현자 인사","도입","단서 1","단서 2"}).ToArray());
        foreach (var row in normal)
        {
            string id = row[idCol].Trim();
            var extra = new[]{"","","","","",""};
            if (row[kindCol].Trim() == "오답")
            {
                Require(Regex.IsMatch(id, @"-Q[23]$"), id + " 오답 ID 확인");
                extra[0] = Take(id.Substring(0,id.Length-2) + "R" + id[id.Length-1]);
            }
            if (id == stem+"-B01")
            {
                extra[1] = Take(stem+"-I1");
                extra[2] = Take(stem+"-I2");
                extra[3] = Take(stem+"-I3");
                extra[4] = Take(stem+"-H1");
                extra[5] = Take(stem+"-H2");
            }
            rows.Add(row.Concat(extra).ToArray());
        }
        Require(lines.Count == 0, "연결되지 않은 대사 " + string.Join(", ",lines.Keys));
    }

    static Data Read(string source, string guest)
    {
        var rows = Parse(source.TrimStart('\uFEFF'));
        Require(rows.Count > 1, "빈 CSV입니다.");
        var result = new Data();
        ExpandDialogue(rows, guest, result);
        var h = rows[0];
        foreach (var key in new[]{"대사 ID","방문객","구분","대사","오답 반응"})
            Require(h.Count(v => v == key) == 1, "열이 없거나 중복됨 " + key);

        var fields = "방문 순서|방문객 인사|현자 인사|도입|핵심 키워드 1|도구 1|단서 1|핵심 키워드 2|도구 2|단서 2|출처 번호".Split('|');
        if (fields.Any(key => h.Contains(key)))
        {
            foreach (var key in fields)
                Require(h.Count(x => x == key) == 1, "열이 없거나 중복됨 " + key);
            result.Story = new Visit();
        }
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
            var m = Regex.Match(id, @"^(?<prefix>.+)-(?:B(0[1-9]|10)|(0[1-9]|[1-9][0-9]+)-([QS])([1-9][0-9]*))$");
            Require(m.Success, "대사 ID 형식 오류 " + id);
            if (prefix == null) prefix = m.Groups["prefix"].Value;
            Require(prefix == m.Groups["prefix"].Value, id + " ID 접두사가 섞여 있습니다.");
            if (m.Groups[1].Success)
            {
                int b = int.Parse(m.Groups[1].Value)-1;
                Visit visit = result.Story;
                if (visit != null && b == 0)
                {
                    foreach (string key in fields.Take(10))
                        Require(!string.IsNullOrWhiteSpace(Get(key)), id + " 빈 값 " + key);
                    Require(int.TryParse(Get("방문 순서"), out visit.Order) && visit.Order > 0, id + " 방문 순서 오류");
                    visit.Intro = new[]{Get("방문객 인사"), Get("현자 인사"), Get("도입")};
                    visit.Keywords = new[]{Get("핵심 키워드 1").Trim(), Get("핵심 키워드 2").Trim()};
                    visit.Tools = new[]{Get("도구 1").Trim(), Get("도구 2").Trim()};
                    visit.Hints = new[]{Get("단서 1"), Get("단서 2")};
                    var allowed = new[]{"고서","별자리","지구본","촛불","수정구슬"};
                    Require(visit.Tools.Distinct().Count() == 2 && visit.Tools.All(x => allowed.Contains(x)), id + " 도구 오류");
                    Require(visit.Keywords.Distinct().Count() == 2 && visit.Keywords.All(x => text.Contains(x)), id + " 본 질문의 키워드 오류");
                }
                if (visit != null && b >= 1 && b <= 5)
                {
                    string src = Get("출처 번호").Trim();
                    Require(src == "1" || src == "2", id + " 출처 번호 오류");
                    visit.Sources[b-1] = src == "1" ? 0 : 1;
                }
                if (b == 9)
                {
                    Require(kind == "침묵" && result.Silence == null, id + " B10은 침묵 대사입니다.");
                    result.Silence = text;
                    continue;
                }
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
                Require(!t.Wrong.ContainsKey(pos), id + " 오답 번호 중복");
                t.Wrong.Add(pos, new TalkTopic.Mistake { question = text, reaction = reply });
            }
        }
        Require(result.Base.All(v => v != null), "기본 대사 B01~B09를 모두 채워 주세요.");
        if (result.Story != null)
        {
            int count = result.Story.Sources.Count(x => x == 0);
            Require(count == 2 || count == 3, "정답 조각을 2개와 3개로 나눠 주세요.");
        }
        Require(topics.Count > 0, "화제가 없습니다.");
        foreach (var pair in topics)
        {
            var t = pair.Value;
            string msg = pair.Key + "번 화제 ";
            Require(pair.Key == result.Topics.Count+1, msg + "앞 번호가 누락되었습니다.");
            Require(t.Right != null && t.Wrong.Count == 2 && t.Wrong.Values.Select(x => x.question.Trim()).Concat(new[]{t.Right.Trim()}).Distinct().Count()==3, msg + "서로 다른 정답 1개와 오답 2개가 필요합니다.");
            Require(t.Lines.Count > 0 && t.Lines.Keys.SequenceEqual(Enumerable.Range(1,t.Lines.Count)), msg + "사연은 S1부터 연속으로 작성하세요.");
            result.Topics.Add(t);
        }
        return result;
    }

    // Excel CSV: quoted commas, escaped quotes, multi-line cells and CRLF.
    internal static List<string[]> Parse(string input)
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
