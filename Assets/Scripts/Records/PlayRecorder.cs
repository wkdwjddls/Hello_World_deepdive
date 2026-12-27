using UnityEngine;

/// <summary>플레이하는 동안 결과 화면에 보여줄 값을 잰다.</summary>
public class PlayRecorder : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private TimeBar timeBar;
    [SerializeField] private SuspicionBar suspicion;
    [SerializeField] private SentencePuzzle puzzle;

    private GuestExpression expression;
    private Sprite face;
    private int answeredCount;
    private float timeLeft;
    private float timeRatio;
    private float peakSuspicion;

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

    private void LateUpdate()
    {
        peakSuspicion = Mathf.Max(peakSuspicion, suspicion.Value);
    }

    private void OnTargetChanged(Target target)
    {
        if (target == null)
        {
            expression = null;
            Finish(null);
            return;
        }

        face = target.GetComponent<SpriteRenderer>().sprite;
        expression = target.GetComponent<GuestExpression>();
    }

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
