using TMPro;
using UnityEngine;

/// <summary>화면 아래에 나오는 주인공의 말풍선. 대상이 등장할 때와 판정할 때 대사를 보여준다.</summary>
public class PlayerSpeech : MonoBehaviour
{
    [Header("대사 (비워 두면 말풍선이 나오지 않는다)")]
    [Tooltip("대상이 등장했을 때")]
    [SerializeField, TextArea(2, 4)] private string greetLine = "[TEST - 심사 시작 시 주인공의 멘트]";
    [Tooltip("YES를 눌렀을 때")]
    [SerializeField, TextArea(2, 4)] private string acceptLine = "[TEST - 허가 시 주인공의 멘트]";
    [Tooltip("NO를 눌렀을 때")]
    [SerializeField, TextArea(2, 4)] private string rejectLine = "[TEST - 거부 시 주인공의 멘트]";
    [Tooltip("시간이 다 됐을 때")]
    [SerializeField, TextArea(2, 4)] private string timeUpLine = "[TEST - 시간 초과 시 주인공의 멘트]";

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private TargetJudge judge;
    [SerializeField] private TMP_Text speechText;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        judge.Decided += OnDecided;
        judge.TimedOut += OnTimedOut;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        judge.Decided -= OnDecided;
        judge.TimedOut -= OnTimedOut;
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

    private void OnDecided(bool accepted)
    {
        Say(accepted ? acceptLine : rejectLine);
    }

    private void OnTimedOut()
    {
        Say(timeUpLine);
    }
}
