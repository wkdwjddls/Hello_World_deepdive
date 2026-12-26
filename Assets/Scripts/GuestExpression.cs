using UnityEngine;

/// <summary>손님의 표정.</summary>
public enum Mood
{
    Neutral,
    Smile,
    EyesClosed,
    Sigh,
    Thinking,
    Sleepy,
    Sleep,
    Sad,
    Suspicious,
}

/// <summary>
/// 표정 그림이 여러 장인 손님에게 붙인다. 표정을 바꿔 보여주고, 숨쉬기와 뛰기 같은 몸짓을 한다.
/// 어떤 상황에 어떤 표정을 지을지는 GuestMood가 정한다. 모든 그림은 크기와 위치가 같아야 한다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class GuestExpression : MonoBehaviour
{
    private const float MaxStep = 1f / 30f;
    private const float Stiffness = 300f;
    private const float Damping = 12f;
    private const float ChangePunch = 0.25f;
    private const float HopDuration = 0.32f;

    [Header("표정 그림")]
    [SerializeField] private Sprite neutral;
    [Tooltip("답을 들었을 때")]
    [SerializeField] private Sprite smile;
    [Tooltip("현자를 보고 있지 않을 때, 눈을 깜빡일 때. 비워 두면 잠든 그림을 쓴다")]
    [SerializeField] private Sprite eyesClosed;
    [Tooltip("눈을 깜빡일지 여부. 눈 감은 그림에 입김처럼 다른 것이 그려져 있으면 끈다")]
    [SerializeField] private bool canBlink = true;
    [Tooltip("기다리다 한숨 쉴 때")]
    [SerializeField] private Sprite sigh;
    [Tooltip("털어놓다가 생각에 잠겼을 때. 비워 두면 눈 감은 그림을 쓴다")]
    [SerializeField] private Sprite thinking;
    [Tooltip("수면초에 취해 졸 때. 비워 두면 기본 얼굴로 눈을 떴다 감았다 한다")]
    [SerializeField] private Sprite sleepy;
    [Tooltip("잠들었을 때")]
    [SerializeField] private Sprite sleep;
    [Tooltip("시간이 얼마 남지 않았을 때, 답을 듣지 못했을 때")]
    [SerializeField] private Sprite sad;
    [Tooltip("의심도가 있거나 알아챘을 때")]
    [SerializeField] private Sprite suspicious;

    [Header("효과가 나타나는 위치 (그림 기준)")]
    [Tooltip("느낌표 같은 표시가 뜨는 머리 옆")]
    [SerializeField] private Vector2 markPoint = new Vector2(0.2f, 0.34f);
    [SerializeField] private Vector2 mouthPoint = new Vector2(0.03f, 0.14f);
    [SerializeField] private Vector2 leftEyePoint = new Vector2(-0.07f, 0.17f);
    [SerializeField] private Vector2 rightEyePoint = new Vector2(0.06f, 0.17f);

    [Header("몸짓")]
    [SerializeField, Min(0f)] private float breathAmount = 0.006f;
    [SerializeField, Min(0f)] private float hopHeight = 0.35f;
    [SerializeField, Min(0f)] private float shakeWidth = 0.09f;
    [Tooltip("졸거나 잘 때 고개와 몸이 처지는 거리")]
    [SerializeField, Min(0f)] private float sinkDepth = 0.22f;
    [Tooltip("잠들었을 때 기우는 각도")]
    [SerializeField] private float sleepTilt = 4f;
    [Tooltip("꾸벅꾸벅 조는 간격(초)")]
    [SerializeField, Min(0.1f)] private float nodInterval = 1.6f;

    private SpriteRenderer body;
    private Vector3 baseScale;
    private Sprite front;
    private Sprite back;
    private float squash;
    private float squashVelocity;
    private float hopTime = float.PositiveInfinity;
    private int hopCount;
    private float shakeLeft;
    private float moodTime;
    private float sink;

    public Mood Current { get; private set; }

    private Sprite ClosedSprite => eyesClosed != null ? eyesClosed : sleep;

    /// <summary>졸다가 고개가 많이 떨어졌는지 여부.</summary>
    public bool IsNodding => Current == Mood.Sleepy && sink > 0.45f;

    /// <summary>제자리에서 벗어난 거리 (뛰기, 떨기).</summary>
    public Vector3 Offset { get; private set; }

    /// <summary>돌아설 때 좌우로 납작해진 정도 (1이면 정면).</summary>
    public float Width { get; set; } = 1f;

    public Vector3 MarkPosition => transform.TransformPoint(markPoint);
    public Vector3 MouthPosition => transform.TransformPoint(mouthPoint);
    public Vector3 LeftEyePosition => transform.TransformPoint(leftEyePoint);
    public Vector3 RightEyePosition => transform.TransformPoint(rightEyePoint);

    /// <summary>머리를 사이에 두고 MarkPosition의 반대편.</summary>
    public Vector3 OtherSidePosition => transform.TransformPoint(new Vector2(-markPoint.x, markPoint.y));

    // 눈을 감은 채 나타났다가, 질문할 때 눈을 뜬다.
    private void Awake()
    {
        body = GetComponent<SpriteRenderer>();
        baseScale = transform.localScale;
        Current = Mood.EyesClosed;
        SetFront(ClosedSprite);
    }

    public void Show(Mood mood)
    {
        if (Current == mood)
        {
            return;
        }

        Current = mood;
        moodTime = 0f;
        SetFront(SpriteOf(mood));
        squashVelocity = ChangePunch;
    }

    /// <summary>표정은 그대로 두고 눈만 잠깐 감는다.</summary>
    public void SetBlink(bool isClosed)
    {
        SetFront(isClosed && canBlink ? ClosedSprite : SpriteOf(Current));
    }

    /// <summary>뒷모습으로 바꾼다. null이면 다시 앞을 본다.</summary>
    public void SetBack(Sprite sprite)
    {
        back = sprite;
        Refresh();
    }

    public void Hop(int count)
    {
        hopCount = count;
        hopTime = 0f;
    }

    public void Shake(float duration)
    {
        shakeLeft = duration;
    }

    private void Update()
    {
        float step = Mathf.Min(Time.deltaTime, MaxStep);
        squashVelocity -= (squash * Stiffness + squashVelocity * Damping) * step;
        squash += squashVelocity * step;

        moodTime += Time.deltaTime;
        UpdateSink();

        // 한숨 쉬거나 잘 때는 어깨가 더 크게 오르내린다.
        float depth = Current == Mood.Sigh || Current == Mood.Sleep ? 2.5f : 1f;
        float stretch = Mathf.Sin(Time.time * 1.9f) * breathAmount * depth - squash;
        transform.localScale = new Vector3(baseScale.x * Width * (1f - stretch * 0.5f), baseScale.y * (1f + stretch), baseScale.z);

        hopTime += Time.deltaTime;
        float hop = hopTime < HopDuration * hopCount ? Mathf.Abs(Mathf.Sin(hopTime / HopDuration * Mathf.PI)) * hopHeight : 0f;
        shakeLeft = Mathf.Max(0f, shakeLeft - Time.deltaTime);
        float shake = shakeLeft > 0f ? Mathf.Sin(Time.time * 55f) * shakeWidth * Mathf.Clamp01(shakeLeft * 3f) : 0f;
        Offset = new Vector3(shake, hop - sink * sinkDepth, 0f);
        transform.localRotation = Quaternion.Euler(0f, 0f, Current == Mood.Sleepy ? 0f : sink * sleepTilt);
    }

    // 졸 때는 천천히 처지다가 퍼뜩 고개를 들고, 잠들면 처진 채로 있는다.
    private void UpdateSink()
    {
        float goal = Current switch
        {
            Mood.Sleepy => Mathf.SmoothStep(0f, 1f, Mathf.Repeat(moodTime / nodInterval, 1f) * 1.2f),
            Mood.Sleep => 1f,
            _ => 0f,
        };
        float speed = goal < sink ? 7f : 1.5f;
        sink = Mathf.MoveTowards(sink, goal, speed * Time.deltaTime);
    }

    private void SetFront(Sprite sprite)
    {
        front = sprite;
        Refresh();
    }

    private void Refresh()
    {
        body.sprite = back != null ? back : front;
    }

    // 그림을 넣지 않은 표정은 기본 얼굴로 대신한다.
    private Sprite SpriteOf(Mood mood)
    {
        Sprite sprite = mood switch
        {
            Mood.Smile => smile,
            Mood.EyesClosed => ClosedSprite,
            Mood.Sigh => sigh,
            Mood.Thinking => thinking != null ? thinking : ClosedSprite,
            Mood.Sleepy => sleepy,
            Mood.Sleep => sleep,
            Mood.Sad => sad,
            Mood.Suspicious => suspicious,
            _ => neutral,
        };
        return sprite != null ? sprite : neutral;
    }
}
