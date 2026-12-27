using UnityEngine;

/// <summary>플레이하는 동안 결과 화면에 보여줄 값을 재고, 만난 손님을 도감에 기록한다.</summary>
public class PlayRecorder : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private TimeBar timeBar;
    [SerializeField] private SuspicionBar suspicion;
    [SerializeField] private GuestTalk talk;
    [SerializeField] private SentencePuzzle puzzle;

    private GuestExpression expression;
    private string guest;
    private Sprite face;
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
            Finish(null);
            return;
        }

        guest = target.TargetName;
        face = target.GetComponent<SpriteRenderer>().sprite;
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
            Finish(new FailureReport(judge.WasCaught, display.Current, FailedFace(), puzzle.FoundCount));
            return;
        }

        answeredCount++;
        timeLeft += timeBar.Remaining;
        timeRatio += timeBar.Ratio;
        GuestRecords.Answer(guest);
    }

    // 표정 그림이 없는 손님은 처음 나타났을 때의 앞모습을 쓴다.
    private Sprite FailedFace()
    {
        return expression != null ? expression.PictureOf(judge.WasCaught ? Mood.Suspicious : Mood.Sigh) : face;
    }

    private void Finish(FailureReport failure)
    {
        GameResult.Record(display.GuestCount, answeredCount, timeLeft, timeRatio, peakSuspicion, failure);
    }
}
