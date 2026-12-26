using UnityEngine;

/// <summary>플레이하는 동안 결과 화면에 보여줄 값을 재고, 만난 손님을 도감에 기록한다.</summary>
public class PlayRecorder : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private TimeBar timeBar;
    [SerializeField] private SuspicionBar suspicion;
    [SerializeField] private GuestTalk talk;

    private GuestExpression expression;
    private string guest;
    private Mood lastMood;
    private int answeredCount;
    private float timeLeft;
    private float timeRatio;
    private float peakSuspicion;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        judge.Judged += OnJudged;
        talk.Confessed += OnConfessed;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        judge.Judged -= OnJudged;
        talk.Confessed -= OnConfessed;
        PlayerPrefs.Save();
    }

    private void LateUpdate()
    {
        peakSuspicion = Mathf.Max(peakSuspicion, suspicion.Value);
        if (expression != null && expression.Current != lastMood)
        {
            SeeMood();
        }
    }

    private void OnTargetChanged(Target target)
    {
        if (target == null)
        {
            expression = null;
            Finish();
            return;
        }

        guest = target.TargetName;
        GuestRecords.Meet(guest);
        expression = target.GetComponent<GuestExpression>();
        if (expression != null)
        {
            SeeMood();
        }
    }

    private void SeeMood()
    {
        lastMood = expression.Current;
        GuestRecords.See(guest, lastMood);
    }

    private void OnConfessed(int topic) => GuestRecords.Hear(guest, topic);

    private void OnJudged(bool isSuccess)
    {
        peakSuspicion = Mathf.Max(peakSuspicion, suspicion.Value);
        if (!isSuccess)
        {
            Finish();
            return;
        }

        answeredCount++;
        timeLeft += timeBar.Remaining;
        timeRatio += timeBar.Ratio;
        GuestRecords.Answer(guest);
    }

    private void Finish()
    {
        GameResult.Record(display.GuestCount, answeredCount, timeLeft, timeRatio, peakSuspicion);
    }
}
