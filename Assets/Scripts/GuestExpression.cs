using UnityEngine;

/// <summary>손님의 표정. 그림 파일 이름도 이 이름을 따른다. (예: lady_idle) Away만 따로 그림이 없어도 된다.</summary>
public enum Mood
{
    Idle,
    Suspicious,
    Sigh,
    Thinking,
    Sleepy,
    Sleep,
    Happy,
    Away,
}

/// <summary>
/// 표정 그림이 여러 장인 손님에게 붙인다. 표정을 바꿔 보여주고, 표정에 어울리는 자세와 몸짓을 한다.
/// 탁자에 가려진 그림의 아래쪽 끝을 축으로 움직여, 발을 디딘 채 상체가 흔들리는 것처럼 보이게 한다.
/// 어떤 상황에 어떤 표정을 지을지는 GuestMood가 정한다. 모든 그림은 크기와 위치가 같아야 한다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class GuestExpression : MonoBehaviour
{
    private const float MaxStep = 1f / 30f;
    private const float Stiffness = 300f;
    private const float Damping = 12f;
    private const float ChangePunch = 0.25f;

    // 자세를 바꿀 때는 살짝 지나쳤다가 돌아온다.
    private const float PoseStiffness = 60f;
    private const float PoseDamping = 10f;

    // 숨 한 번의 길이(초)와, 그중 들이쉬는 시간과 내쉬는 시간의 비율. 나머지는 잠시 멈춘다.
    private const float BreathDuration = 3.3f;
    private const float InhaleRatio = 0.4f;
    private const float ExhaleRatio = 0.5f;

    private const float HopDuration = 0.34f;
    private const float CrouchDuration = 0.1f;
    private const float CrouchDepth = 0.035f;
    private const float LandingPunch = 0.5f;
    // 이어서 뛸 때마다 낮아지는 비율
    private const float HopDecay = 0.75f;

    // 표정이 바뀔 때 앞의 그림이 옅어지는 시간(초)
    private const float CrossfadeDuration = 0.14f;

    // 인기척을 느껴 움찔하는 간격(초)
    private const float TwitchInterval = 0.38f;

    // 걸어 들어오거나 나가는 동안의 걸음 수
    private const int StepCount = 3;

    /// <summary>표정에 어울리는 자세.</summary>
    private struct Pose
    {
        /// <summary>기우는 각도. 양수면 화면 왼쪽으로 기운다.</summary>
        public float tilt;
        public float shift;
        public float lift;
        /// <summary>앞으로 다가온 정도 (0.02 = 2% 크게 보인다).</summary>
        public float lean;
        public float breathSpeed;
        public float breathDepth;
        /// <summary>가만히 있어도 조금씩 흔들리는 정도.</summary>
        public float sway;
    }

    /// <summary>목표를 향해 부드럽게 따라가는 값.</summary>
    private struct Follower
    {
        public float value;
        public float velocity;

        public void Step(float goal, float step)
        {
            velocity += ((goal - value) * PoseStiffness - velocity * PoseDamping) * step;
            value += velocity * step;
        }
    }

    [Header("표정 그림")]
    [Tooltip("평소")]
    [SerializeField] private Sprite idle;
    [Tooltip("현자를 보는데 의심도가 높거나(50% 초과) 수상한 짓을 봤을 때")]
    [SerializeField] private Sprite suspicious;
    [Tooltip("한숨 쉴 때, 답을 듣지 못했을 때")]
    [SerializeField] private Sprite sigh;
    [Tooltip("털어놓다가 생각에 잠겼을 때, 시간이 얼마 남지 않았을 때")]
    [SerializeField] private Sprite thinking;
    [Tooltip("수면초에 취해 졸 때")]
    [SerializeField] private Sprite sleepy;
    [Tooltip("잠들었을 때")]
    [SerializeField] private Sprite sleep;
    [Tooltip("답을 들었을 때, 고양이를 볼 때")]
    [SerializeField] private Sprite happy;

    [Header("들어오고 나갈 때")]
    [Tooltip("서서히 나타나고 사라지는 동안의 그림. 비워 두면 나타날 때는 시선을 돌린 그림을, 사라질 때는 짓고 있던 표정을 쓴다")]
    [SerializeField] private Sprite passing;

    [Header("시선을 돌렸을 때")]
    [Tooltip("현자를 보고 있지 않을 때. 비워 두면 잠든 그림을 쓴다")]
    [SerializeField] private Sprite away;
    [Tooltip("눈을 깜빡일 때의 그림. 비워 두면 시선을 돌린 그림을 쓴다")]
    [SerializeField] private Sprite blink;
    [Tooltip("눈을 깜빡일지 여부. 위의 그림이 눈만 감은 것이 아니면 끈다")]
    [SerializeField] private bool canBlink = true;

    [Header("효과가 나타나는 위치 (그림 기준)")]
    [Tooltip("느낌표 같은 표시가 뜨는 머리 옆")]
    [SerializeField] private Vector2 markPoint = new Vector2(0.2f, 0.34f);
    [SerializeField] private Vector2 mouthPoint = new Vector2(0.03f, 0.14f);
    [SerializeField] private Vector2 leftEyePoint = new Vector2(-0.07f, 0.17f);
    [SerializeField] private Vector2 rightEyePoint = new Vector2(0.06f, 0.17f);

    [Header("몸짓")]
    [SerializeField, Min(0f)] private float breathAmount = 0.004f;
    [SerializeField, Min(0f)] private float hopHeight = 0.35f;
    [SerializeField, Min(0f)] private float shakeWidth = 0.09f;
    [Tooltip("졸거나 잘 때 고개와 몸이 처지는 거리")]
    [SerializeField, Min(0f)] private float sinkDepth = 0.22f;
    [Tooltip("잠들었을 때 기우는 각도")]
    [SerializeField] private float sleepTilt = 4f;
    [Tooltip("꾸벅꾸벅 조는 간격(초)")]
    [SerializeField, Min(0.1f)] private float nodInterval = 1.6f;
    [Tooltip("꾸벅일 때 앞으로 기우는 각도")]
    [SerializeField] private float nodTilt = 3f;
    [Tooltip("가만히 서 있을 때 좌우로 흔들리는 각도")]
    [SerializeField, Min(0f)] private float swayAngle = 0.4f;
    [Tooltip("인기척을 느껴 움찔하는 거리")]
    [SerializeField, Min(0f)] private float twitchWidth = 0.08f;
    [Tooltip("나타날 때 이만큼 아래에서 걸어 올라온다")]
    [SerializeField, Min(0f)] private float approachDepth = 0.45f;

    private float presence = 1f;
    private SpriteRenderer body;
    private Vector3 baseScale;
    private Sprite front;
    private Sprite back;
    private float squash;
    private float squashVelocity;
    private SpriteRenderer previous;
    private float previousLeft;
    private Vector3 home;
    private Vector2 pivot;
    private float hopTime;
    private int hopsLeft;
    private float hopScale;
    private float shakeLeft;
    private float moodTime;
    private float sink;
    private float breathTime;
    private float breathSpeed = 1f;
    private float breathDepth = 1f;
    private float swayTime;
    private float swayAmount = 1f;
    private float twitchTime;
    // 시선을 돌리는 쪽 (1 또는 -1). 돌릴 때마다 달라진다.
    private float side = 1f;
    private Follower tilt;
    private Follower shift;
    private Follower lift;
    private Follower lean;

    public Mood Current { get; private set; }

    private Sprite AwaySprite => away != null ? away : sleep;
    private Sprite BlinkSprite => blink != null ? blink : AwaySprite;

    /// <summary>졸다가 고개가 많이 떨어졌는지 여부.</summary>
    public bool IsNodding => Current == Mood.Sleepy && sink > 0.45f;

    /// <summary>인기척을 느껴 돌아보려는 중인지 여부.</summary>
    public bool IsNoticing { get; set; }

    /// <summary>나타난 정도 (0이면 아직 멀리 있고, 1이면 앞에 다 왔다).</summary>
    public float Presence
    {
        get => presence;
        set
        {
            if (value < presence && passing != null && front != passing)
            {
                KeepPrevious();
                SetFront(passing);
            }
            presence = value;
        }
    }

    /// <summary>돌아설 때 좌우로 납작해진 정도 (1이면 정면).</summary>
    public float Width { get; set; } = 1f;

    /// <summary>의심을 받을수록 손님이 화면 앞으로 조금 튀어나온다. 0이면 평소, 1이면 가장 많이 다가온 모습.</summary>
    public float Surge { get; set; }

    // 튀어나올 때 커지는 정도와, 아래로 내려오는 정도
    private const float SurgeGrowth = 0.16f;
    private const float SurgeDrop = 0.05f;
    // 튀어나오는 빠르기. 값이 크고 덜 감쇠할수록 확 튀어나왔다가 한 번 출렁인다.
    private const float SurgeStiffness = 700f;
    private const float SurgeDamping = 22f;
    private float surgeShown;
    private float surgeVelocity;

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
        home = transform.position;
        pivot = new Vector2((leftEyePoint.x + rightEyePoint.x) * 0.5f, idle.bounds.min.y);
        previous = CreatePrevious();
        // 손님마다 다른 순간에 숨 쉬고 흔들린다.
        breathTime = Random.value;
        swayTime = Random.value * 100f;
        Current = Mood.Away;
        SetFront(passing != null ? passing : AwaySprite);
    }

    // 표정이 바뀔 때 앞의 그림을 위에 겹쳐 옅어지게 한다.
    private SpriteRenderer CreatePrevious()
    {
        var overlay = new GameObject("PreviousFace").AddComponent<SpriteRenderer>();
        overlay.transform.SetParent(transform, false);
        overlay.gameObject.layer = gameObject.layer;
        overlay.sharedMaterial = body.sharedMaterial;
        overlay.sortingLayerID = body.sortingLayerID;
        overlay.sortingOrder = body.sortingOrder + 1;
        overlay.enabled = false;
        return overlay;
    }

    public void Show(Mood mood)
    {
        if (Current == mood)
        {
            return;
        }

        // 한숨을 쉬는 동안에도 돌린 쪽을 계속 본다.
        if (mood == Mood.Away && Current != Mood.Sigh)
        {
            side = Random.value < 0.5f ? 1f : -1f;
        }
        Current = mood;
        moodTime = 0f;
        KeepPrevious();
        SetFront(PictureOf(mood));
        squashVelocity += ChangePunch;
    }

    // 지금 그림을 위에 남겨 옅어지게 한다.
    private void KeepPrevious()
    {
        previous.sprite = body.sprite;
        previousLeft = 1f;
    }

    /// <summary>표정은 그대로 두고 눈만 잠깐 감는다.</summary>
    public void SetBlink(bool isClosed)
    {
        SetFront(isClosed && canBlink ? BlinkSprite : PictureOf(Current));
    }

    /// <summary>뒷모습으로 바꾼다. null이면 다시 앞을 본다.</summary>
    public void SetBack(Sprite sprite)
    {
        back = sprite;
        Refresh();
    }

    /// <summary>웅크렸다가 뛴다. 여러 번 뛰면 점점 낮아진다.</summary>
    public void Hop(int count)
    {
        hopsLeft = count;
        hopScale = 1f;
        hopTime = -CrouchDuration;
    }

    /// <summary>흠칫 물러나며 몸을 떤다.</summary>
    public void Shake(float duration)
    {
        shakeLeft = duration;
        lift.velocity += 1.1f;
        lean.velocity -= 0.25f;
        tilt.velocity += side * 14f;
    }

    // 손님의 그림을 고른 뒤에 움직이도록 LateUpdate에서 한다.
    private void LateUpdate()
    {
        float step = Mathf.Min(Time.deltaTime, MaxStep);
        moodTime += Time.deltaTime;
        UpdateSink();
        UpdatePose(step);
        float hop = UpdateHop();
        float breath = UpdateBreath();

        float crouch = hopsLeft > 0 && hopTime < 0f ? CrouchDepth : 0f;
        squashVelocity -= ((squash - crouch) * Stiffness + squashVelocity * Damping) * step;
        squash += squashVelocity * step;

        // 의심이 오르면 스프링으로 확 튀어나온다. 목표값을 따라가며 살짝 출렁인다.
        surgeVelocity += ((Surge - surgeShown) * SurgeStiffness - surgeVelocity * SurgeDamping) * step;
        surgeShown += surgeVelocity * step;

        // 숨을 들이쉬면 가슴이 부풀고, 눌리면 옆으로 퍼진다.
        float size = 1f + lean.value + SurgeGrowth * surgeShown;
        float height = size * (1f + breath - squash);
        float width = size * (1f + breath * 0.35f + squash * 0.5f);
        transform.localScale = new Vector3(baseScale.x * Width * width, baseScale.y * height, baseScale.z);

        float angle = tilt.value + Sway(0f) * swayAngle;
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);

        var offset = new Vector3(shift.value + Sway(50f) * 0.015f + Tremble() + Twitch(), lift.value + hop + Approach() - SurgeDrop * surgeShown, 0f);
        transform.position = home + offset + PivotOffset();
        FadePrevious();
    }

    // 크기와 각도가 바뀌어도 축(그림의 아래쪽 끝)이 제자리에 있도록 옮길 거리
    private Vector3 PivotOffset()
    {
        // 돌아서느라 납작해질 때는 그림의 가운데로 모인다.
        Vector3 scale = transform.localScale;
        Vector3 moved = transform.localRotation * new Vector3(pivot.x * scale.x, pivot.y * scale.y, 0f);
        return new Vector3(pivot.x * baseScale.x * Width, pivot.y * baseScale.y, 0f) - moved;
    }

    private void UpdatePose(float step)
    {
        Pose pose = PoseOf(Current);
        // 졸 때는 고개가 떨어지는 만큼 기운다.
        float drowsy = Current == Mood.Sleep ? sleepTilt : nodTilt;
        tilt.Step(pose.tilt + sink * drowsy, step);
        shift.Step(pose.shift, step);
        // 인기척을 느끼면 몸을 살짝 세운다.
        lift.Step(pose.lift - sink * sinkDepth + (IsNoticing ? 0.07f : 0f), step);
        lean.Step(pose.lean, step);

        breathSpeed = Mathf.MoveTowards(breathSpeed, pose.breathSpeed, step);
        breathDepth = Mathf.MoveTowards(breathDepth, pose.breathDepth, step * 3f);
        swayAmount = Mathf.MoveTowards(swayAmount, pose.sway, step * 2f);
        swayTime += Time.deltaTime * 0.45f;
    }

    private Pose PoseOf(Mood mood) => mood switch
    {
        Mood.Suspicious => new Pose { tilt = -0.6f, lift = -0.02f, lean = 0.022f, breathSpeed = 1.3f, breathDepth = 1f, sway = 0.5f },
        Mood.Sigh => new Pose { tilt = side * 1.2f, shift = -side * 0.05f, lift = -0.12f, lean = -0.01f, breathSpeed = 0.8f, breathDepth = 2.4f, sway = 0.6f },
        Mood.Thinking => new Pose { tilt = side * 1.8f, lift = -0.02f, breathSpeed = 0.85f, breathDepth = 1f, sway = 1.2f },
        Mood.Sleepy => new Pose { breathSpeed = 0.7f, breathDepth = 1.6f, sway = 1.4f },
        Mood.Sleep => new Pose { breathSpeed = 0.6f, breathDepth = 2.8f, sway = 0.3f },
        Mood.Happy => new Pose { tilt = 0.8f, lift = 0.03f, lean = 0.01f, breathSpeed = 1.25f, breathDepth = 1.2f, sway = 1.3f },
        Mood.Away => new Pose { tilt = side * 1.3f, shift = -side * 0.08f, lean = -0.012f, breathSpeed = 0.95f, breathDepth = 1f, sway = 1f },
        _ => new Pose { breathSpeed = 1f, breathDepth = 1f, sway = 1f },
    };

    // 천천히 불규칙하게 오가는 -1 ~ 1 사이의 값
    private float Sway(float seed) => (Mathf.PerlinNoise(swayTime, seed) * 2f - 1f) * swayAmount;

    // 빨리 들이쉬고 천천히 내쉰 뒤 잠시 쉰다.
    private float UpdateBreath()
    {
        breathTime = Mathf.Repeat(breathTime + Time.deltaTime * breathSpeed / BreathDuration, 1f);
        float filled = breathTime < InhaleRatio
            ? Mathf.SmoothStep(0f, 1f, breathTime / InhaleRatio)
            : Mathf.SmoothStep(1f, 0f, (breathTime - InhaleRatio) / ExhaleRatio);
        return filled * breathAmount * 2f * breathDepth;
    }

    private float UpdateHop()
    {
        if (hopsLeft == 0)
        {
            return 0f;
        }

        hopTime += Time.deltaTime;
        // 낮게 뛸수록 빨리 떨어진다.
        float progress = hopTime / (HopDuration * Mathf.Sqrt(hopScale));
        if (progress >= 1f)
        {
            squashVelocity += LandingPunch * hopScale;
            hopScale *= HopDecay;
            hopsLeft--;
            hopTime = 0f;
            return 0f;
        }
        return progress > 0f ? 4f * progress * (1f - progress) * hopHeight * hopScale : 0f;
    }

    // 떨림이 규칙적으로 보이지 않도록 빠르기가 다른 두 흔들림을 섞는다.
    private float Tremble()
    {
        shakeLeft = Mathf.Max(0f, shakeLeft - Time.deltaTime);
        float strength = Mathf.Clamp01(shakeLeft * 2.5f);
        return (Mathf.Sin(Time.time * 47f) * 0.65f + Mathf.Sin(Time.time * 71f) * 0.35f) * shakeWidth * strength;
    }

    // 계속 떨지 않고 움찔, 움찔 끊어서 움직인다.
    private float Twitch()
    {
        twitchTime = IsNoticing ? twitchTime + Time.deltaTime : 0f;
        float elapsed = Mathf.Repeat(twitchTime, TwitchInterval);
        return Mathf.Sin(elapsed * 48f) * twitchWidth * Mathf.Exp(-9f * elapsed);
    }

    // 한 걸음마다 조금씩 오르내리며 다가온다.
    private float Approach()
    {
        float steps = Mathf.Abs(Mathf.Sin(Presence * StepCount * Mathf.PI)) * 0.07f;
        return steps - (1f - Presence) * approachDepth;
    }

    private void FadePrevious()
    {
        previousLeft = Mathf.Max(0f, previousLeft - Time.deltaTime / CrossfadeDuration);
        previous.enabled = previousLeft > 0f && back == null;
        Color color = body.color;
        color.a *= previousLeft;
        previous.color = color;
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

    /// <summary>표정에 맞는 그림. 그림을 넣지 않은 표정은 기본 얼굴로 대신한다.</summary>
    public Sprite PictureOf(Mood mood)
    {
        Sprite sprite = mood switch
        {
            Mood.Suspicious => suspicious,
            Mood.Sigh => sigh,
            Mood.Thinking => thinking,
            Mood.Sleepy => sleepy,
            Mood.Sleep => sleep,
            Mood.Happy => happy,
            Mood.Away => AwaySprite,
            _ => idle,
        };
        return sprite != null ? sprite : idle;
    }
}
