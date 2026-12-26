using UnityEngine;

/// <summary>손님 도감에 남는 기록. 손님 이름마다 만났는지, 답했는지, 어떤 표정과 이야기를 봤는지 저장한다.</summary>
public static class GuestRecords
{
    public static bool IsMet(string guest) => PlayerPrefs.GetInt(Key(guest, "Met")) != 0;

    public static bool IsAnswered(string guest) => PlayerPrefs.GetInt(Key(guest, "Answered")) != 0;

    public static bool HasSeen(string guest, Mood mood) => HasFlag(Key(guest, "Moods"), (int)mood);

    /// <summary>topic번째 이야기를 끌어냈는지 여부.</summary>
    public static bool HasHeard(string guest, int topic) => HasFlag(Key(guest, "Stories"), topic);

    public static void Meet(string guest) => PlayerPrefs.SetInt(Key(guest, "Met"), 1);

    public static void Answer(string guest) => PlayerPrefs.SetInt(Key(guest, "Answered"), 1);

    public static void See(string guest, Mood mood) => AddFlag(Key(guest, "Moods"), (int)mood);

    public static void Hear(string guest, int topic) => AddFlag(Key(guest, "Stories"), topic);

    private static string Key(string guest, string kind) => $"Album.{guest}.{kind}";

    private static bool HasFlag(string key, int index) => (PlayerPrefs.GetInt(key) & (1 << index)) != 0;

    private static void AddFlag(string key, int index) => PlayerPrefs.SetInt(key, PlayerPrefs.GetInt(key) | (1 << index));
}
