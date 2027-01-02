using System;
using System.Collections.Generic;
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
    // 판이 시작된 뒤 걸린 시간. 멈춘 동안(고르기, 일시정지)과 첫 손님이 오기 전 물건을 익히는 동안에는 흐르지 않는다.
    private float playTime;

    // 프리팹과 카드 에셋, 누적 기록만 보관한다. 실패한 씬의 인스턴스는 보관하지 않는다.
    private sealed class Checkpoint
    {
        internal Target[] order;
        internal int index, answered;
        internal bool story, tutorial;
        internal float left, ratio, peak, elapsed;
        internal readonly Blessings.Snapshot cards = new Blessings.Snapshot();
        // 손님이 오기 직전 컨닝마다의 단계. 몇 번을 실패해도 그 손님은 이 단계부터 다시 시작한다.
        internal readonly Dictionary<Type, int> stages = new Dictionary<Type, int>();
    }

    private Checkpoint roundStart;
    private static Checkpoint failedRound;
    private static bool retryRequested;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetRetry() => SelectRetry(false);

    internal static void SelectRetry(bool retry)
    {
        retryRequested = retry && failedRound != null;
        if (!retryRequested) failedRound = null;
    }

    private void RestoreIfRequested()
    {
        var saved = retryRequested ? failedRound : null;
        ResetRetry();
        if (saved == null) return;
        display.ResumeVisit(saved.order, saved.index, saved.story, saved.tutorial);
        answeredCount = saved.answered;
        timeLeft = saved.left;
        timeRatio = saved.ratio;
        peakSuspicion = saved.peak;
        playTime = saved.elapsed;
        saved.cards.Restore();
        foreach (CheatGame game in FindGames())
        {
            if (saved.stages.TryGetValue(game.GetType(), out int stage)) game.StartAt(stage);
        }
    }

    // 눈앞에 없는 컨닝은 꺼져 있으므로 꺼진 것까지 찾는다.
    private static CheatGame[] FindGames() => FindObjectsByType<CheatGame>(FindObjectsInactive.Include, FindObjectsSortMode.None);

    private void SaveRoundStart(Target[] order, int index, bool story, bool tutorial)
    {
        roundStart = new Checkpoint
        {
            order = (Target[])order.Clone(), index = index, story = story, tutorial = tutorial,
            answered = answeredCount, left = timeLeft, ratio = timeRatio,
            peak = peakSuspicion, elapsed = playTime
        };
        foreach (CheatGame game in FindGames()) roundStart.stages[game.GetType()] = game.NextStage;
    }

    private void Awake()
    {
        display.PreparingRun += RestoreIfRequested;
        display.VisitStarting += SaveRoundStart;
        display.TargetChanged += OnTargetChanged;
        judge.Judged += OnJudged;
    }

    private void OnDestroy()
    {
        display.PreparingRun -= RestoreIfRequested;
        display.VisitStarting -= SaveRoundStart;
        display.TargetChanged -= OnTargetChanged;
        judge.Judged -= OnJudged;
    }

    private void Update()
    {
        if (!display.IsPracticing) playTime += Time.deltaTime;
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
            failedRound = roundStart;
            retryRequested = false;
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
        GameResult.Record(display.GuestCount, answeredCount, timeLeft, timeRatio, playTime, peakSuspicion, failure);
    }
}
