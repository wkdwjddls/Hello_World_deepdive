using TMPro;
using UnityEngine;

/// <summary>가장 최근 판의 칭호와 점수, 답한 손님 수, 남은 시간, 최고 의심도를 보여준다.</summary>
public class ResultPanel : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;
    [SerializeField] private TMP_Text answeredText;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private TMP_Text suspicionText;
    [Tooltip("최고 기록을 새로 세웠을 때만 나타나는 표시")]
    [SerializeField] private GameObject newBestMark;
    [Tooltip("새 기록이 아닐 때 보여줄 최고 점수. 없어도 된다")]
    [SerializeField] private TMP_Text bestText;

    private void OnEnable() => Show(1f);

    /// <summary>숫자가 0부터 올라가는 중간 모습을 보여준다. 1이면 최종 결과이다.</summary>
    public void Show(float ratio)
    {
        bool isDone = ratio >= 1f;
        titleText.text = GameResult.TitleOf(GameResult.Score);
        scoreText.text = $"{Mathf.RoundToInt(GameResult.Score * ratio)}점";
        answeredText.text = $"{GameResult.AnsweredCount} / {GameResult.GuestCount}명";
        timeText.text = $"{Mathf.FloorToInt(GameResult.TimeLeft * ratio)}초";
        suspicionText.text = $"{Mathf.RoundToInt(GameResult.PeakSuspicion * ratio * 100f)}%";
        newBestMark.SetActive(isDone && GameResult.IsNewBest);
        if (bestText != null)
        {
            bestText.gameObject.SetActive(isDone && !GameResult.IsNewBest && GameRecords.HasBest);
            bestText.text = $"최고 {GameRecords.BestScore}점";
        }
    }
}
