using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>부모 영역 안을 떠다니는 방울 모양의 문장 조각 하나. 책상 위 물건에서 점으로 생겨나 떠오르며 서서히 커진다. 가장자리에 닿으면 튕기고, 순서에 맞게 누르면 제자리로 날아가 멈춘다.</summary>
public class FloatingPiece : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
{
    private const float ShakeDuration = 0.4f;
    private const float ShakeAngle = 8f;
    private const float SettleSharpness = 12f;
    private const float ScaleSharpness = 14f;
    private const float SwayAngle = 3f;
    private const float WobbleAmount = 0.035f;
    private const float HoverScale = 1.12f;
    private const float ReadyPulse = 0.04f;
    // 다음에 누를 방울임을 알려 줄 때 두근거리는 정도와 금빛으로 물드는 정도
    private const float HintPulse = 0.1f;
    private const float HintGold = 0.75f;
    /// <summary>문장이 완성되어 한 번 뛰어오르는 시간(초).</summary>
    public const float CheerDuration = 0.45f;
    private const float CheerHeight = 45f;

    // 부딪히거나 내려앉아 눌렸다가 출렁이며 돌아온다.
    private const float SquashStiffness = 260f;
    private const float SquashDamping = 9f;
    private const float BouncePunch = 2.4f;
    private const float LandPunch = 3f;
    private const float LandDistance = 12f;

    private const float GlowSharpness = 7f;
    private const float GoldSharpness = 6f;
    // 문장으로 날아가는 동안 빛 가루를 흘리는 간격(초)
    private const float FlightTrailInterval = 0.025f;

    // 갓 생겨난 점의 크기 (다 자랐을 때가 1)
    private const float DotScale = 0.05f;

    // 글자가 들어갈 원의 크기 (방울의 반지름이 1). 막이 출렁여도 가장자리에 닿지 않게 여유를 둔다.
    private const float TextRadius = 0.86f;

    private static readonly int PhaseId = Shader.PropertyToID("_Phase");
    private static readonly int GlowId = Shader.PropertyToID("_Glow");
    private static readonly int GlowColorId = Shader.PropertyToID("_GlowColor");
    private static readonly int TintColorId = Shader.PropertyToID("_TintColor");
    private static readonly int GoldId = Shader.PropertyToID("_Gold");

    [Tooltip("떠다니는 속도 (최소, 최대)")]
    [SerializeField] private Vector2 speedRange = new Vector2(90f, 155f);
    [Tooltip("점에서 다 자랄 때까지의 시간(초)")]
    [SerializeField, Min(0.1f)] private float growDuration = 1.6f;
    [Tooltip("방울의 막. Bubble 셰이더를 쓰는 머티리얼이 필요하다")]
    [SerializeField] private Image frame;
    [SerializeField] private TMP_Text label;
    [Tooltip("순서가 틀렸을 때 잠시 바뀌는 색")]
    [SerializeField] private Color wrongColor = Color.red;

    [Header("효과")]
    [SerializeField] private UiParticles particles;
    [Tooltip("생겨날 때, 누를 수 있게 될 때, 문장에 내려앉을 때 퍼지는 고리")]
    [SerializeField] private UiRipple ripple;
    [Tooltip("떠다니는 동안 흘리는 잔방울")]
    [SerializeField] private ParticleStyle trail;
    [Tooltip("잔방울을 흘리는 간격 (초: 최소, 최대)")]
    [SerializeField] private Vector2 trailInterval = new Vector2(0.25f, 0.6f);
    [Tooltip("벽에 부딪힌 곳에서 튀는 물방울")]
    [SerializeField] private ParticleStyle splash;
    [Tooltip("다 자랐을 때와 터질 때 사방으로 튀는 물방울")]
    [SerializeField] private ParticleStyle droplets;
    [Tooltip("문장으로 날아가며 흘리는 빛 가루")]
    [SerializeField] private ParticleStyle flightTrail;
    [Tooltip("문장에 내려앉을 때와 문장이 완성되어 뛰어오를 때 터지는 빛")]
    [SerializeField] private ParticleStyle sparkle;

    private RectTransform rect;
    private Vector2 velocity;
    private Color normalColor;
    private float shakeLeft;
    private bool isSettled;
    private Vector3 settledPosition;
    private float phase;
    private float scale;
    // 점에서 자란 정도 (0 ~ 1)
    private float growth;
    private bool isRisen;
    // 생겨난 곳이 떠다니는 영역의 밖이면, 그만큼 벗어난 거리. 자라는 동안 줄어든다.
    private Vector2 outside;
    private Vector2 spot;
    private bool isHovered;
    private float cheerTime = float.PositiveInfinity;
    private bool hasCheered = true;
    private bool hasLanded;
    private Material film;
    private Color glowColor;
    private float glow;
    private float gold;
    // 양수면 가로로 눌려 세로로 길어진 상태
    private float squash;
    private float squashVelocity;
    private float trailLeft;

    public string Text { get; private set; }

    /// <summary>다 자랐는지 여부.</summary>
    public bool IsGrown => growth >= 1f;

    /// <summary>지금 누를 수 있는지 여부. 문장에 놓이면 더는 누를 수 없다.</summary>
    public bool IsClickable => frame.raycastTarget;

    /// <summary>다음에 누를 방울임을 금빛으로 알려 줄지 여부.</summary>
    public bool IsHinted { get; set; }

    public event Action<FloatingPiece> Clicked;

    /// <summary>글자와 색을 정하고 숨어서 기다린다. Rise()를 부르면 나타난다.</summary>
    /// <param name="from">생겨날 위치 (월드 좌표). 떠다니는 영역의 밖이어도 된다.</param>
    /// <param name="tint">막에 감도는 색. 알파가 클수록 짙다.</param>
    public void Launch(string text, Vector3 from, Color tint)
    {
        rect = (RectTransform)transform;
        normalColor = frame.color;
        Text = text;
        RoundText.Fit(label, text, rect.rect.width * 0.5f * TextRadius, label.fontSizeMax);

        // 방울마다 다르게 일렁이고 빛나도록 머티리얼을 따로 쓴다.
        film = new Material(frame.material);
        frame.material = film;
        film.SetColor(TintColorId, tint);
        glowColor = film.GetColor(GlowColorId);
        glow = 1.6f;

        phase = Random.value * 10f;
        scale = 1f;
        rect.localScale = Vector3.zero;
        rect.position = from;
        spot = Clamp(rect.anchoredPosition, Limit());
        outside = rect.anchoredPosition - spot;
        // 가로나 세로로만 움직이면 단조로우므로 대각선에 가깝게 띄운다.
        float angle = (Random.Range(0, 4) * 90f + Random.Range(25f, 65f)) * Mathf.Deg2Rad;
        velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(speedRange.x, speedRange.y);
        // 책상에서 떠오르므로 처음에는 위로 간다.
        velocity.y = Mathf.Abs(velocity.y);
        film.SetFloat(PhaseId, phase);
    }

    /// <summary>점으로 생겨나 서서히 커지며 떠다니기 시작한다.</summary>
    public void Rise()
    {
        if (!isRisen)
        {
            isRisen = true;
            glow = 1.6f;
            ripple.Play(rect.position);
        }
    }

    private void OnDestroy()
    {
        Destroy(film);
    }

    public void SetClickable(bool isClickable)
    {
        if (isClickable && !frame.raycastTarget && isRisen)
        {
            glow = 2f;
            ripple.Play(rect.position);
        }
        frame.raycastTarget = isClickable;
    }

    /// <summary>터지면서 사라진다.</summary>
    public void Pop()
    {
        if (isRisen)
        {
            particles.Emit(rect.position, droplets);
        }
        Destroy(gameObject);
    }

    /// <summary>떠다니기를 멈추고 문장 속 자기 자리로 날아간다.</summary>
    public void Settle(Vector3 position)
    {
        isSettled = true;
        settledPosition = position;
        glow = 2f;
        trailLeft = 0f;
        SetClickable(false);
    }

    /// <summary>문장이 완성되면 기다렸다가 한 번 뛰어오른다. 조각마다 다르게 기다리면 물결처럼 보인다.</summary>
    public void Cheer(float delay)
    {
        cheerTime = -delay;
        hasCheered = false;
    }

    /// <summary>순서가 틀렸음을 흔들림과 색으로 알린다.</summary>
    public void Refuse()
    {
        shakeLeft = ShakeDuration;
        squashVelocity += BouncePunch;
        particles.Emit(rect.position, droplets, wrongColor);
    }

    // 움직이는 조각을 놓치지 않도록 떼는 순간이 아니라 누르는 순간에 반응한다.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isSettled && eventData.button == PointerEventData.InputButton.Left)
        {
            Clicked?.Invoke(this);
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData) => isHovered = false;

    private void Update()
    {
        if (!isRisen)
        {
            return;
        }

        Grow();
        if (isSettled)
        {
            cheerTime += Time.deltaTime;
            float cheer = Mathf.Sin(Mathf.Clamp01(cheerTime / CheerDuration) * Mathf.PI) * CheerHeight;
            Vector3 goal = settledPosition + rect.parent.TransformVector(new Vector3(0f, cheer));
            rect.position = Vector3.Lerp(rect.position, goal, 1f - Mathf.Exp(-SettleSharpness * Time.deltaTime));
            UpdateLanding();
        }
        else
        {
            Drift();
            LeaveTrail(trail, Random.Range(trailInterval.x, trailInterval.y));
        }

        shakeLeft = Mathf.Max(0f, shakeLeft - Time.deltaTime);
        float strength = shakeLeft / ShakeDuration;
        frame.color = Color.Lerp(normalColor, wrongColor, strength);
        UpdateFilm(strength);
        float sway = isSettled ? 0f : Mathf.Sin(Time.time * 1.6f + phase) * SwayAngle;
        rect.localRotation = Quaternion.Euler(0f, 0f, sway + Mathf.Sin(shakeLeft * 50f) * ShakeAngle * strength);

        // 누를 수 있게 되면 두근거려서 알린다.
        bool isReady = frame.raycastTarget;
        float goalScale = isReady && isHovered ? HoverScale : 1f;
        scale = Mathf.Lerp(scale, goalScale, 1f - Mathf.Exp(-ScaleSharpness * Time.deltaTime));
        float pulse = isReady ? Mathf.Sin(Time.time * 5f + phase) * (IsHinted ? HintPulse : ReadyPulse) : 0f;

        // 물방울처럼 가로세로로 번갈아 늘어난다.
        float wobble = Mathf.Sin(Time.time * 3.2f + phase) * WobbleAmount;
        float size = scale * Mathf.Lerp(DotScale, 1f, Grown) * (1f + pulse);
        float stretch = wobble - UpdateSquash();
        rect.localScale = new Vector3(size * (1f + stretch), size * (1f - stretch), 1f);
    }

    private float Grown => Mathf.SmoothStep(0f, 1f, growth);

    private void Grow()
    {
        if (growth >= 1f)
        {
            return;
        }
        growth = Mathf.Min(1f, growth + Time.deltaTime / growDuration);
        if (growth >= 1f && !isSettled)
        {
            squashVelocity += BouncePunch;
            particles.Emit(rect.position, droplets);
        }
    }

    private void UpdateLanding()
    {
        if (!hasLanded)
        {
            LeaveTrail(flightTrail, FlightTrailInterval);
            if (rect.parent.InverseTransformVector(settledPosition - rect.position).magnitude < LandDistance)
            {
                hasLanded = true;
                squashVelocity -= LandPunch;
                ripple.Play(settledPosition);
                particles.Emit(settledPosition, sparkle);
            }
        }

        if (!hasCheered && cheerTime >= 0f)
        {
            hasCheered = true;
            glow = 2f;
            particles.Emit(settledPosition, sparkle);
        }
    }

    private void LeaveTrail(ParticleStyle style, float interval)
    {
        trailLeft -= Time.deltaTime;
        if (trailLeft <= 0f)
        {
            trailLeft = interval;
            // 방울의 아래쪽 여기저기에서 떨어져 나온다.
            Vector2 offset = Random.insideUnitCircle * rect.rect.width * 0.35f;
            particles.Emit(rect.TransformPoint(offset), style);
        }
    }

    // 누를 수 있으면 둘레가 빛나고, 문장에 들어맞으면 금빛으로 물든다.
    private void UpdateFilm(float wrongness)
    {
        bool isReady = frame.raycastTarget;
        float goal = 0.12f;
        if (isSettled)
        {
            goal = 0.45f;
        }
        else if (isReady)
        {
            goal = isHovered || IsHinted ? 1.4f : 0.7f + 0.2f * Mathf.Sin(Time.time * 5f + phase);
        }
        glow = Mathf.Lerp(glow, goal, 1f - Mathf.Exp(-GlowSharpness * Time.deltaTime));
        gold = Mathf.Lerp(gold, isSettled ? 1f : isReady && IsHinted ? HintGold : 0f, 1f - Mathf.Exp(-GoldSharpness * Time.deltaTime));
        film.SetFloat(GlowId, Mathf.Max(glow, wrongness * 1.5f));
        film.SetColor(GlowColorId, Color.Lerp(glowColor, wrongColor, wrongness));
        film.SetFloat(GoldId, gold);
    }

    private float UpdateSquash()
    {
        float step = Mathf.Min(Time.deltaTime, 1f / 30f);
        squashVelocity -= (squash * SquashStiffness + squashVelocity * SquashDamping) * step;
        squash += squashVelocity * step;
        return squash;
    }

    private void Drift()
    {
        Vector2 limit = Limit();
        // 작을 때는 천천히 움직이고, 자랄수록 제 빠르기가 된다.
        Vector2 position = spot + velocity * (Grown * Time.deltaTime);
        Vector2 before = velocity;
        velocity.x = Bounce(position.x, velocity.x, limit.x);
        velocity.y = Bounce(position.y, velocity.y, limit.y);
        spot = Clamp(position, limit);
        rect.anchoredPosition = spot + outside * (1f - Grown);

        if (velocity.x != before.x)
        {
            Hit(new Vector2(before.x, 0f), BouncePunch);
        }
        if (velocity.y != before.y)
        {
            Hit(new Vector2(0f, before.y), -BouncePunch);
        }
    }

    // 부딪힌 쪽이 눌리며 물방울이 튄다.
    private void Hit(Vector2 direction, float punch)
    {
        squashVelocity += punch;
        Vector2 contact = rect.anchoredPosition + direction.normalized * rect.rect.width * 0.47f;
        particles.Emit(rect.position + rect.parent.TransformVector(contact - rect.anchoredPosition), splash);
    }

    // 조각이 부모 영역을 벗어나지 않는 중심 위치의 한계
    private Vector2 Limit()
    {
        Vector2 area = ((RectTransform)rect.parent).rect.size;
        return Vector2.Max(Vector2.zero, (area - rect.rect.size) * 0.5f);
    }

    private static Vector2 Clamp(Vector2 position, Vector2 limit)
    {
        return new Vector2(Mathf.Clamp(position.x, -limit.x, limit.x), Mathf.Clamp(position.y, -limit.y, limit.y));
    }

    private static float Bounce(float position, float speed, float limit)
    {
        if (position > limit)
        {
            return -Mathf.Abs(speed);
        }
        return position < -limit ? Mathf.Abs(speed) : speed;
    }
}
