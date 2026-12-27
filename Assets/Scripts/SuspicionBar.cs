using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 손님의 의심도. 손님이 앞을 보고 있을 때 컨닝 창을 열어 두면 점점 차오른다.
/// 가득 차도 바로 들키지는 않고 잠시 여유가 있다. 그 안에 들킬 행동을 멈추면 넘어가고, 멈추지 않거나 멈출 행동이 없으면 들킨다.
/// 들킬 행동을 멈추면 아주 서서히 줄어들지만, 오래 말을 걸지 않으면 오히려 오른다. (GuestTalk)
/// 손님이 바뀌면 처음부터 다시 시작한다.
/// </summary>
public class SuspicionBar : MonoBehaviour
{
    // 가득 찼다가 아슬아슬하게 넘어갔을 때의 의심도
    private const float EscapedValue = 0.99f;

    [Header("의심도 설정")]
    [Tooltip("손님이 보는 앞에서 이만큼(초) 컨닝하면 가득 찬다")]
    [SerializeField, Min(0.1f)] private float fillDuration = 2.5f;
    [Tooltip("손님이 졸고 있을 때 컨닝하면 차오르는 빠르기 (보고 있을 때를 1로 본 비율)")]
    [SerializeField, Range(0f, 1f)] private float sleepyRate = 0.25f;
    [Tooltip("의심받지 않는 동안 1초에 줄어드는 양 (0.01 = 1%)")]
    [SerializeField, Range(0f, 1f)] private float decayPerSecond = 0.01f;

    [Tooltip("가득 찬 뒤 들키기까지의 여유 시간(초)")]
    [SerializeField, Min(0f)] private float graceDuration = 0.5f;

    [Tooltip("조각을 잘못 누르거나, 결정적인 행동을 손님에게 들켰을 때 오르는 양 (0.2 = 20%)")]
    [SerializeField, Range(0f, 1f)] private float slipPenalty = 0.2f;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private CheatDesk desk;
    [SerializeField] private GuestGaze gaze;
    [SerializeField] private GuestTalk talk;

    [Header("UI")]
    [SerializeField] private Image frame;
    [SerializeField] private Image fill;
    [SerializeField] private Color lowColor = Color.yellow;
    [SerializeField] private Color highColor = Color.red;
    [Tooltip("의심도가 오르는 동안 깜빡이는 패널 색")]
    [SerializeField] private Color alarmColor = Color.red;

    [Header("화면 테두리 경고")]
    [Tooltip("의심도가 오르는 동안 붉어지는 테두리. 색의 투명도가 가장 진할 때의 값이다")]
    [SerializeField] private Image dangerBorder;
    [Tooltip("의심도가 0일 때의 진하기 (가득 차면 1)")]
    [SerializeField, Range(0f, 1f)] private float minDanger = 0.3f;
    [Tooltip("나타나고 사라지는 빠르기")]
    [SerializeField, Min(0.1f)] private float dangerFadeSpeed = 3f;

    [Header("손님의 시선 표시")]
    [SerializeField] private Image eyeIcon;
    [SerializeField] private Sprite closedEye;
    [SerializeField] private Sprite openEye;
    [SerializeField] private TMP_Text gazeText;
    [SerializeField] private Color awayColor = Color.gray;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color lookingColor = Color.red;

    private Color normalFrameColor;
    private float dangerAlpha;
    private float danger;
    // 가득 찬 채로 지난 시간
    private float fullTime;
    // 직전까지 의심을 살 행동을 하고 있었는지 여부
    private bool wasExposed;

    /// <summary>의심도 (0 ~ 1).</summary>
    public float Value { get; private set; }

    /// <summary>실수해서 의심을 산다.</summary>
    public void Slip() => Add(slipPenalty * Debuffs.Amount(DebuffKind.HarshSlip, 1f));

    /// <summary>손님이 보고 있을 때만 의심을 산다.</summary>
    public void SlipIfSeen()
    {
        if (gaze.Current == GuestGaze.State.Looking)
        {
            Slip();
        }
    }

    /// <summary>의심도가 amount보다 낮으면 그만큼까지 올린다.</summary>
    public void RaiseTo(float amount) => Add(Mathf.Max(0f, amount - Value));

    /// <summary>의심도를 한 번에 올리거나(양수) 내린다(음수).</summary>
    public void Add(float amount)
    {
        Value = Mathf.Clamp01(Value + amount);
        if (amount > 0f)
        {
            danger = 1f;
        }
    }

    private void Awake()
    {
        normalFrameColor = frame.color;
        dangerAlpha = dangerBorder.color.a;
        ShowDanger(false);
        display.TargetChanged += OnTargetChanged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
    }

    private void OnTargetChanged(Target target)
    {
        gameObject.SetActive(target != null);
        Value = Debuffs.Amount(DebuffKind.HighSuspicion, 0f);
        fullTime = 0f;
        wasExposed = false;
    }

    private void Update()
    {
        float attention = !judge.IsReacting && desk.IsCheating ? Attention() : 0f;
        bool isRising = attention > 0f;
        bool isExposed = isRising || talk.IsSilent;
        // 줄어들기 전에 먼저 확인해야, 한 번에 가득 찼을 때도 들킨다.
        bool isFull = Value >= 1f && !judge.IsReacting;
        if (isFull)
        {
            WaitForEscape(isExposed);
        }
        else if (isRising)
        {
            float speed = attention * Debuffs.Amount(DebuffKind.FastSuspicion, 1f) / fillDuration;
            Value = Mathf.Min(1f, Value + speed * Time.deltaTime);
        }
        else if (!judge.IsReacting)
        {
            float change = talk.IsSilent ? talk.SilencePerSecond : -decayPerSecond;
            Value = Mathf.Clamp01(Value + change * Time.deltaTime);
        }
        if (!isFull)
        {
            fullTime = 0f;
        }
        wasExposed = isExposed;
        Refresh(isRising || isFull);
        ShowDanger(isRising || isFull);
    }

    // 가득 찬 동안에는 줄어들지 않는다. 하던 행동을 멈추면 넘어가고, 여유 시간이 다 지나면 들킨다.
    private void WaitForEscape(bool isExposed)
    {
        fullTime += Time.deltaTime;
        if (wasExposed && !isExposed)
        {
            Value = EscapedValue;
        }
        else if (fullTime >= graceDuration)
        {
            judge.Caught();
        }
    }

    // 손님이 컨닝을 얼마나 잘 알아채는지 (0 ~ 1)
    private float Attention() => gaze.Current switch
    {
        GuestGaze.State.Looking => 1f,
        GuestGaze.State.Sleepy => sleepyRate,
        _ => 0f,
    };

    // 의심도가 높을수록 진해지고, 오르는 동안 심장 박동처럼 일렁인다.
    private void ShowDanger(bool isRising)
    {
        danger = Mathf.MoveTowards(danger, isRising ? 1f : 0f, dangerFadeSpeed * Time.deltaTime);
        float beat = 0.85f + 0.15f * Mathf.Sin(Time.time * 9f);
        Color color = dangerBorder.color;
        color.a = dangerAlpha * danger * beat * Mathf.Lerp(minDanger, 1f, Value);
        dangerBorder.color = color;
    }

    private void Refresh(bool isRising)
    {
        fill.rectTransform.anchorMax = new Vector2(Value, 1f);
        fill.color = Color.Lerp(lowColor, highColor, Value);
        frame.color = isRising
            ? Color.Lerp(normalFrameColor, alarmColor, Mathf.PingPong(Time.time * 6f, 1f))
            : normalFrameColor;

        switch (gaze.Current)
        {
            case GuestGaze.State.Looking:
                ShowGaze(openEye, "보고 있다!", lookingColor);
                break;
            case GuestGaze.State.Warning:
                ShowGaze(openEye, gaze.ClosesEyes ? "눈을 뜬다..." : "돌아본다...", warningColor);
                break;
            case GuestGaze.State.Sleepy:
                ShowGaze(openEye, "졸고 있다", warningColor);
                break;
            case GuestGaze.State.Sleeping:
                ShowGaze(closedEye, "자는 중", awayColor);
                break;
            case GuestGaze.State.Distracted:
                ShowGaze(closedEye, "고양이 본다", awayColor);
                break;
            default:
                ShowGaze(closedEye, AwayText(), awayColor);
                break;
        }
    }

    private string AwayText() => talk.Current switch
    {
        GuestTalk.Phase.Sigh => "한숨 쉰다",
        GuestTalk.Phase.Thinking => "생각 중",
        _ => "안 보는 중",
    };

    private void ShowGaze(Sprite eye, string text, Color color)
    {
        eyeIcon.sprite = eye;
        eyeIcon.color = color;
        gazeText.text = text;
        gazeText.color = color;
    }
}
