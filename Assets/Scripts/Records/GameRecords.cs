using UnityEngine;

/// <summary>게임을 껐다 켜도 남는 기록. 첫 안내를 봤는지 여부를 저장한다.</summary>
public static class GameRecords
{
    private const string GuideSeenKey = "Records.GuideSeen";

    /// <summary>첫 플레이 안내를 이미 봤는지 여부.</summary>
    public static bool IsGuideSeen
    {
        get => PlayerPrefs.GetInt(GuideSeenKey) != 0;
        set
        {
            PlayerPrefs.SetInt(GuideSeenKey, value ? 1 : 0);
            PlayerPrefs.Save();
        }
    }
}
