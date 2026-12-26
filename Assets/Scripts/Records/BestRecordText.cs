using TMPro;
using UnityEngine;

/// <summary>메인 화면에 최고 칭호와 점수를 보여준다. 기록이 없으면 나타나지 않는다.</summary>
public class BestRecordText : MonoBehaviour
{
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text scoreText;

    private void Awake()
    {
        gameObject.SetActive(GameRecords.HasBest);
        titleText.text = GameResult.TitleOf(GameRecords.BestScore);
        scoreText.text = $"{GameRecords.BestScore}점";
    }
}
