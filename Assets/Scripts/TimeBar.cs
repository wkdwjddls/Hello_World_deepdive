using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// 질문 하나에 답해야 하는 제한 시간을 바로 보여준다. 방문객이 바뀌면 처음부터 다시 흐른다.
/// </summary>
public class TimeBar : MonoBehaviour
{
    [Header("시간 설정")]
    [Tooltip("질문 하나당 제한 시간(초)")]
    [SerializeField, Min(1f)] private float timeLimit = 120f;
    [Tooltip("남은 시간이 이 비율 이하이면 경고 색으로 바뀐다")]
    [SerializeField, Range(0f, 1f)] private float warningRatio = 0.3f;
    [Tooltip("시간이 다 됐을 때 실행할 동작")]
    [SerializeField] private UnityEvent onTimeUp;

    [Header("UI")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text timeText;
    [SerializeField] private Color normalColor = Color.white;
    [SerializeField] private Color warningColor = Color.red;

    // 저주까지 셈한, 이번 손님의 제한 시간
    private float limit;

    // 튜토리얼 손님은 이만큼 남으면 더 줄어들지 않는다.
    private const float TutorialFloor = 1f;

    /// <summary>남은 시간(초).</summary>
    public float Remaining { get; private set; }

    /// <summary>남은 시간의 비율 (0 ~ 1).</summary>
    public float Ratio => Mathf.Clamp01(Remaining / limit);

    /// <summary>남은 시간이 얼마 없는지 여부.</summary>
    public bool IsWarning => Remaining <= limit * warningRatio;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        Remaining = limit = timeLimit;
        Refresh();
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
    }

    private void Update()
    {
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
        limit = timeLimit * Debuffs.Amount(DebuffKind.ShortTime, 1f);
        Remaining = target != null ? limit : 0f;
        Refresh();
    }

    private void Refresh()
    {
        fill.rectTransform.anchorMax = new Vector2(Ratio, 1f);
        fill.color = Ratio <= warningRatio ? warningColor : normalColor;
        timeText.text = $"{Mathf.CeilToInt(Remaining)}초";
    }
}
