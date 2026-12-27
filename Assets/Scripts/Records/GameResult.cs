using UnityEngine;

/// <summary>가장 최근 판의 결과. 씬이 바뀌어도 남아 있어 실패 화면에서도 볼 수 있다.</summary>
public static class GameResult
{
    // 100점 만점. 손님에게 답한 것이 가장 중요하고, 빠르고 들키지 않았을수록 높다.
    private const float AnswerPoints = 60f;
    private const float TimePoints = 20f;
    private const float StealthPoints = 20f;

    public static int GuestCount { get; private set; }
    public static int AnsweredCount { get; private set; }

    /// <summary>답한 손님들의 남은 시간을 더한 값(초). 점수에 쓴다.</summary>
    public static float TimeLeft { get; private set; }

    /// <summary>이번 판에 걸린 전체 시간(초). 결과 화면에 보여준다.</summary>
    public static float Elapsed { get; private set; }

    /// <summary>가장 높았던 의심도 (0 ~ 1).</summary>
    public static float PeakSuspicion { get; private set; }

    public static int Score { get; private set; }
    public static bool IsNewBest { get; private set; }

    /// <summary>실패한 이유와 그때의 손님. 모든 손님에게 답했으면 null.</summary>
    public static FailureReport Failure { get; private set; }

    /// <summary>한 판의 결과를 남기고, 최고 기록이면 저장한다.</summary>
    /// <param name="timeRatio">답한 손님들의 남은 시간 비율을 더한 값. 손님마다 0 ~ 1이다.</param>
    /// <param name="elapsed">판이 시작된 뒤 걸린 전체 시간(초).</param>
    /// <param name="failure">실패한 이유. 모든 손님에게 답했으면 null.</param>
    public static void Record(int guestCount, int answeredCount, float timeLeft, float timeRatio, float elapsed, float peakSuspicion, FailureReport failure)
    {
        Failure = failure;
        GuestCount = guestCount;
        AnsweredCount = answeredCount;
        TimeLeft = timeLeft;
        Elapsed = elapsed;
        PeakSuspicion = peakSuspicion;

        float answered = guestCount > 0 ? (float)answeredCount / guestCount : 0f;
        float time = guestCount > 0 ? timeRatio / guestCount : 0f;
        Score = Mathf.RoundToInt(answered * AnswerPoints + time * TimePoints + answered * (1f - peakSuspicion) * StealthPoints);
        IsNewBest = GameRecords.TrySetBest(Score);
    }

    /// <summary>점수에 어울리는 칭호.</summary>
    public static string TitleOf(int score)
    {
        if (score >= 80)
        {
            return "대현자";
        }
        if (score >= 60)
        {
            return "현자";
        }
        return score >= 20 ? "견습 현자" : "떠돌이 이야기꾼";
    }
}
