using TMPro;
using UnityEngine;

/// <summary>가장 최근 판의 칭호와 점수, 답한 손님 수, 걸린 시간, 최고 의심도를 보여준다. 비워 둔 칸은 건너뛴다.</summary>
public class ResultPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text answeredText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text suspicionText;

    private void OnEnable() => Show(1f);

    // 1분 미만이면 "45초", 넘으면 "3분 05초"로 보여준다.
    private static string FormatTime(float seconds)
    {
        int total = Mathf.FloorToInt(seconds);
        return total < 60 ? $"{total}초" : $"{total / 60}분 {total % 60:00}초";
    }

    /// <summary>숫자가 0부터 올라가는 중간 모습을 보여준다. 1이면 최종 결과이다.</summary>
    public void Show(float ratio)
    {
        Set(titleText, GameResult.TitleOf(GameResult.Score));
        Set(scoreText, $"{Mathf.RoundToInt(GameResult.Score * ratio)}점");
        Set(answeredText, $"{GameResult.AnsweredCount} / {GameResult.GuestCount}명");
        Set(timeText, FormatTime(GameResult.Elapsed * ratio));
        Set(suspicionText, $"{Mathf.RoundToInt(GameResult.PeakSuspicion * ratio * 100f)}%");
    }

    private static void Set(TMP_Text text, string value)
    {
        if (text != null)
        {
            text.text = value;
        }
    }
}
