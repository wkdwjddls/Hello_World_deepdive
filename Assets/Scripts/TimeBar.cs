using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 질문 하나에 답해야 하는 제한 시간을 손님 머리 위의 계기판으로 보여준다. 바늘이 파란 쪽에서 빨간 쪽으로 넘어가면 시간이 다 된 것이다.
/// 손님이 질문할 때 나타나고, 방문객이 바뀌면 처음부터 다시 흐른다.
/// </summary>
public class TimeBar : MonoBehaviour
{
    [Header("시간 설정")]
    [Tooltip("질문 하나당 기본 시간(초). 실제 제한 시간은 이 값의 1.5배에 축복을 적용합니다.")]
    [SerializeField, Min(1f)] private float timeLimit = 100f;
    private float RoundSeconds => timeLimit * 1.5f;
    [Tooltip("남은 시간이 이 비율 이하이면 바늘이 떨린다")]
    [SerializeField, Range(0f, 1f)] private float warningRatio = 0.3f;
    [Tooltip("시간이 다 됐을 때 실행할 동작")]
    [SerializeField] private UnityEvent onTimeUp;

    [Header("UI")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private GuestTalk talk;
    [SerializeField] private CanvasGroup group;
    [SerializeField] private RectTransform needle;
    [Tooltip("바늘이 가운데에서 양쪽으로 기우는 가장 큰 각도")]
    [SerializeField, Range(0f, 90f)] private float sweepAngle = 62f;
    [Tooltip("시간이 얼마 없을 때 바늘이 떨리는 각도")]
    [SerializeField, Min(0f)] private float trembleAngle = 1.8f;

    // 축복까지 셈한, 이번 손님의 제한 시간
    private float limit;

    // 튜토리얼 손님은 이만큼 남으면 더 줄어들지 않는다.
    private const float TutorialFloor = 1f;

    // 손님이 오갈 때 나타나고 사라지는 시간(초)
    private const float FadeDuration = 0.3f;

    /// <summary>남은 시간(초).</summary>
    public float Remaining { get; private set; }

    /// <summary>남은 시간의 비율 (0 ~ 1).</summary>
    public float Ratio => Mathf.Clamp01(Remaining / limit);

    /// <summary>남은 시간이 얼마 없는지 여부.</summary>
    public bool IsWarning => Remaining <= limit * warningRatio;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        talk.Asked += OnAsked;
        Remaining = limit = RoundSeconds;
        group.alpha = 0f;
        Refresh();
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        talk.Asked -= OnAsked;
    }

    private void Update()
    {
        group.alpha = Mathf.MoveTowards(group.alpha, display.Current != null ? 1f : 0f, Time.deltaTime / FadeDuration);
        if (Remaining <= 0f || judge.IsReacting || display.Current == null)
        {
            return;
        }

        Remaining = Mathf.Max(display.IsTutorial ? TutorialFloor : 0f, Remaining - Time.deltaTime);
        Refresh();
        if (Remaining <= 0f)
        {
            onTimeUp.Invoke();
        }
    }

    private void OnTargetChanged(Target target)
    {
        gameObject.SetActive(target != null);
        limit = RoundSeconds * Blessings.Amount(BlessingKind.LongTime, 1f);
        Remaining = target != null ? limit : 0f;
        Refresh();
    }

    // 축복을 받으면 올바른 질문을 할 때마다 시간이 늘어난다.
    private void OnAsked(bool isRight)
    {
        if (isRight)
        {
            Remaining += Blessings.Amount(BlessingKind.WiseQuestion, 0f);
            Refresh();
        }
    }

    private void Refresh()
    {
        float angle = Mathf.Lerp(-sweepAngle, sweepAngle, Ratio);
        if (IsWarning && Remaining > 0f)
        {
            angle += Mathf.Sin(Time.time * 40f) * trembleAngle;
        }
        needle.localRotation = Quaternion.Euler(0f, 0f, angle);
    }
}
