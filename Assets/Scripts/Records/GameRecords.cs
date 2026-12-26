using UnityEngine;

/// <summary>게임을 껐다 켜도 남는 기록. 최고 점수와 칭호, 첫 안내를 봤는지 여부를 저장한다.</summary>
public static class GameRecords
{
    private const string BestScoreKey = "Records.BestScore";
    private const string GuideSeenKey = "Records.GuideSeen";

    public static bool HasBest => PlayerPrefs.HasKey(BestScoreKey);

    public static int BestScore => PlayerPrefs.GetInt(BestScoreKey);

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

    /// <summary>최고 기록보다 높으면 저장한다.</summary>
    /// <returns>최고 기록을 새로 세웠으면 true.</returns>
    public static bool TrySetBest(int score)
    {
        if (score <= BestScore)
        {
            return false;
        }

        PlayerPrefs.SetInt(BestScoreKey, score);
        PlayerPrefs.Save();
        return true;
    }
}
