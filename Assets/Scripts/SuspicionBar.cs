using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 손님의 의심도. 화면 테두리를 따라 차오르는 게이지로 보여준다. 손님이 앞을 보고 있을 때 컨닝 창을 열어 두면 점점 차오른다.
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
    [Tooltip("처음 오르는 빠르기. 1이면 처음부터 끝까지 일정하고, 작을수록 처음에 천천히 오르다가 점점 빨라진다. 끝까지 차는 시간은 그대로다.")]
    [SerializeField, Range(0.05f, 1f)] private float startRate = 0.4f;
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
    [Tooltip("화면 테두리를 따라 차오르는 게이지. EdgeGauge 셰이더를 쓰는 머티리얼이 필요하다")]
    [SerializeField] private Image gauge;
    [SerializeField] private Color lowColor = Color.yellow;
    [SerializeField] private Color highColor = Color.red;
    [Tooltip("의심도가 오르는 동안 깜빡이는 게이지 색")]
    [SerializeField] private Color alarmColor = Color.red;

    [Header("화면 테두리 경고")]
    [Tooltip("의심도가 오르는 동안 화면 가장자리에 번지는 붉은 빛. 색의 투명도가 가장 진할 때의 값이다")]
    [SerializeField] private Image dangerBorder;
    [Tooltip("의심도가 0일 때의 진하기 (가득 차면 1)")]
    [SerializeField, Range(0f, 1f)] private float minDanger = 0.3f;
    [Tooltip("나타나고 사라지는 빠르기")]
    [SerializeField, Min(0.1f)] private float dangerFadeSpeed = 3f;

    // 게이지가 의심도를 따라가는 빠르기 (1초에 차는 양)
    private const float GaugeSpeed = 1.6f;

    private static readonly int FillId = Shader.PropertyToID("_Fill");
    private static readonly int FillColorId = Shader.PropertyToID("_FillColor");
    private static readonly int AlarmId = Shader.PropertyToID("_Alarm");
    private static readonly int SizeId = Shader.PropertyToID("_Size");

    private Material gaugeMaterial;
    private float shown;
    private float dangerAlpha;
    private float danger;
    // 가득 찬 채로 지난 시간
    private float fullTime;
    // 직전까지 의심을 살 행동을 하고 있었는지 여부
    private bool wasExposed;
    // 이번에 쌓인 노출 시간(초). 오를수록 빨라지는 속도를 정한다. 멈추면 0이 된다.
    private float riseClock;
    // 지금 손님의 표정 그림. 의심이 쌓이면 앞으로 튀어나온다.
    private GuestExpression body;

    /// <summary>의심도 (0 ~ 1).</summary>
    public float Value { get; private set; }

    /// <summary>실수해서 의심을 산다.</summary>
    public void Slip() => Add(slipPenalty * Blessings.Amount(BlessingKind.SoftSlip, 1f));

    /// <summary>의심도가 amount보다 낮으면 그만큼까지 올린다.</summary>
    public void RaiseTo(float amount) => Add(Mathf.Max(0f, amount - Value));

    /// <summary>의심도를 한 번에 올리거나(양수) 내린다(음수). 튜토리얼 손님은 의심하지 않는다.</summary>
    public void Add(float amount)
    {
        if (amount > 0f && display.IsTutorial)
        {
            return;
        }
        Value = Mathf.Clamp01(Value + amount);
        if (amount > 0f)
        {
            danger = 1f;
        }
    }

    private void Awake()
    {
        gaugeMaterial = new Material(gauge.material);
        gauge.material = gaugeMaterial;
        dangerAlpha = dangerBorder.color.a;
        ShowDanger(false);
        display.TargetChanged += OnTargetChanged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        Destroy(gaugeMaterial);
    }

    private void OnTargetChanged(Target target)
    {
        gameObject.SetActive(target != null);
        Value = 0f;
        fullTime = 0f;
        wasExposed = false;
        riseClock = 0f;
        shown = 0f;
        body = target != null ? target.GetComponent<GuestExpression>() : null;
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
            // 속도는 노출 시간이 길수록 직선으로 빨라진다. 끝까지 차는 데 걸리는 시간은 fillDuration으로 같다.
            riseClock += attention * Time.deltaTime;
            float progress = riseClock / fillDuration;
            float rate = startRate + 2f * (1f - startRate) * progress;
            float speed = attention * rate * Blessings.Amount(BlessingKind.SlowSuspicion, 1f) / fillDuration;
            Value = Mathf.Min(1f, Value + speed * Time.deltaTime);
        }
        else if (!judge.IsReacting)
        {
            float change = talk.IsSilent ? talk.SilencePerSecond : -decayPerSecond * Blessings.Amount(BlessingKind.FastCalm, 1f);
            Value = Mathf.Clamp01(Value + change * Time.deltaTime);
        }
        if (!isFull)
        {
            fullTime = 0f;
        }
        if (!isRising)
        {
            riseClock = 0f;
        }
        wasExposed = isExposed;
        Refresh(isRising || isFull);
        ShowDanger(isRising || isFull);
        if (body != null)
        {
            body.Surge = Value;
        }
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
            if (Blessings.TryUse(BlessingKind.SecondLife))
            {
                Forgive();
            }
            else
            {
                judge.Caught();
            }
        }
    }

    // 축복 덕분에 들키지 않고 넘어간다. 물건을 내려놓고, 손님은 눈을 돌린다.
    private void Forgive()
    {
        Value = Blessings.Amount(BlessingKind.SecondLife, EscapedValue);
        fullTime = 0f;
        if (!desk.IsRevealing)
        {
            desk.PutDown();
        }
        SageAudio.Play("finale_comment_formed");
        if (gaze.Current == GuestGaze.State.Looking && !talk.IsBusy)
        {
            gaze.LookElsewhere();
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
        shown = Mathf.MoveTowards(shown, Value, GaugeSpeed * Time.deltaTime);
        float alarm = isRising ? Mathf.PingPong(Time.time * 6f, 1f) : 0f;
        Color color = Color.Lerp(lowColor, highColor, shown);
        gaugeMaterial.SetFloat(FillId, shown);
        gaugeMaterial.SetFloat(AlarmId, alarm);
        gaugeMaterial.SetColor(FillColorId, Color.Lerp(color, alarmColor, alarm * 0.5f));
        gaugeMaterial.SetVector(SizeId, gauge.rectTransform.rect.size);
    }
}
