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

    private void OnEnable()
    {
        titleText.text = GameResult.TitleOf(GameResult.Score);
        scoreText.text = $"{GameResult.Score}점";
        answeredText.text = $"{GameResult.AnsweredCount} / {GameResult.GuestCount}명";
        timeText.text = $"{Mathf.FloorToInt(GameResult.TimeLeft)}초";
        suspicionText.text = $"{Mathf.RoundToInt(GameResult.PeakSuspicion * 100f)}%";
        newBestMark.SetActive(GameResult.IsNewBest);
    }
}
