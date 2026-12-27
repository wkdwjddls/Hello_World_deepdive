using System.Collections;
using UnityEngine;

/// <summary>
/// 수면초로 손님을 재운다. 잠깐 졸다가 잠들고, 시간이 지나면 깨어나 다시 앞을 본다.
/// 졸 때는 일부 컨닝을 할 수 없고, 실수하면 남은 수면 시간이 즉시 사라진다.
/// </summary>
public class GuestSleep : MonoBehaviour
{
    [Header("시간 (초)")]
    [Tooltip("완전히 잠들기 전에 조는 시간")]
    [SerializeField, Min(0f)] private float sleepyDuration = 2.5f;
    [SerializeField, Min(0f)] private float sleepDuration = 10f;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private GuestGaze gaze;
    [SerializeField] private GuestTalk talk;
    [SerializeField] private CheatDesk desk;

    private bool isAffected;

    /// <summary>지금 손님을 재울 수 있는지 여부. 이미 졸거나 자고 있으면 재울 수 없다.</summary>
    public bool CanSleep => display.Current != null && !judge.IsReacting && !isAffected;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        judge.Judged += OnJudged;
        talk.Startled += Cancel;
        desk.Mistake += WakeOnMistake;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        judge.Judged -= OnJudged;
        talk.Startled -= Cancel;
        desk.Mistake -= WakeOnMistake;
    }

    /// <summary>하던 이야기와 시선을 멈추고 졸기 시작한다.</summary>
    public void FallAsleep()
    {
        talk.Interrupt();
        isAffected = true;
        desk.SetGuestSleepy(true);
        StartCoroutine(Sleep());
    }

    private IEnumerator Sleep()
    {
        yield return gaze.FaceFront();
        gaze.Doze(GuestGaze.State.Sleepy);
        yield return new WaitForSeconds(sleepyDuration);

        desk.SetGuestSleepy(false);
        gaze.Doze(GuestGaze.State.Sleeping);
        yield return new WaitForSeconds(sleepDuration * Blessings.Amount(BlessingKind.DeepSleep, 1f));

        isAffected = false;
        gaze.Wake();
    }

    private void OnTargetChanged(Target target) => Cancel();

    private void OnJudged(bool isSuccess) => Cancel();

    private void WakeOnMistake()
    {
        if (!isAffected || judge.IsReacting || display.Current == null) return;
        Cancel();
        gaze.WakeImmediately();
    }

    private void Cancel()
    {
        StopAllCoroutines();
        isAffected = false;
        desk.SetGuestSleepy(false);
    }
}
