using TMPro;
using UnityEngine;

/// <summary>화면 아래에 나오는 주인공(현자)의 말풍선. 질문을 받을 때와 판정이 끝났을 때 대사를 보여준다.</summary>
public class PlayerSpeech : MonoBehaviour
{
    [Header("대사 (비워 두면 말풍선이 나오지 않는다)")]
    [Tooltip("방문객이 등장했을 때")]
    [SerializeField, TextArea(2, 4)] private string greetLine = "[TEST - 질문을 받았을 때 현자의 멘트]";
    [Tooltip("시간이 다 됐을 때. 성공하면 방문객 프리팹의 대답 전체를 말한다")]
    [SerializeField, TextArea(2, 4)] private string timeUpLine = "[TEST - 시간 초과 시 현자의 멘트]";
    [Tooltip("컨닝을 들켰을 때")]
    [SerializeField, TextArea(2, 4)] private string caughtLine = "[TEST - 컨닝을 들켰을 때 현자의 멘트]";

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private TMP_Text speechText;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        judge.Judged += OnJudged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        judge.Judged -= OnJudged;
    }

    /// <summary>말풍선에 대사를 표시한다. 내용이 없으면 말풍선을 숨긴다.</summary>
    public void Say(string line)
    {
        bool hasLine = !string.IsNullOrWhiteSpace(line);
        gameObject.SetActive(hasLine);
        if (hasLine)
        {
            speechText.text = line;
        }
    }

    private void OnTargetChanged(Target target)
    {
        Say(target != null ? greetLine : null);
    }

    private void OnJudged(bool isSuccess)
    {
        string failLine = judge.WasCaught ? caughtLine : timeUpLine;
        Say(isSuccess ? display.Current.Answer : failLine);
    }
}
