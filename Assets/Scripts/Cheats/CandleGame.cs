using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 촛불 컨닝. 높이가 다른 초 세 자루 위로 불씨가 하나씩 좌우로 흔들리며 내려온다. 출발하는 곳과 빠르기가 조금씩 다르고 크게 돌아서 오기도 하지만, 끝은 언제나 심지이다. 불씨가 심지에 닿는 순간 그 초를 클릭하거나 키(왼쪽부터 A, W, D)를 누르면 불꽃이 자라고,
/// 정해진 횟수만큼 성공하면 불빛 사이에서 글자가 희미하게 떠오른다. 자란 불꽃은 초를 내려놓아도 남아 있다.
/// 아무 때나 마구 누르지 못하도록, 불씨가 없을 때 누르면 그 초는 잠시 눌리지 않는다.
/// 저주에 걸리면 초가 좌우로 움직이거나, 받으면 의심을 사는 가짜 불씨가 진짜와 짝을 지어 다른 초로 내려온다.
/// </summary>
public class CandleGame : CheatGame
{
    // 불꽃이 다 자랄 때까지 한 자루에 필요한 불씨의 수
    private const int FullFlameHits = 4;

    // 같은 줄에 이어서 내려올 수 있는 불씨의 수
    private const int MaxRepeat = 2;

    // 불씨가 하늘에서 또렷해지는 거리
    private const float FadeInDistance = 160f;

    // 심지에 닿은 불씨가 밝아지는 정도
    private const float TouchScale = 1.45f;

    // 튜토리얼에서 불씨가 심지에 이만큼(초) 가까워지면 누르라고 알려 준다.
    private const float TouchTime = 0.03f;

    private const float TrailInterval = 0.08f;

    // 심지까지 이만큼(초) 남으면 옆으로 벗어난 만큼이 줄어들기 시작해 정확히 심지로 모인다.
    private const float SettleTime = 0.5f;

    // 심지에 닿은 불씨가 다 사그라졌을 때의 진하기
    private const float SpentAlpha = 0.25f;

    // 불씨의 꼬리가 기우는 정도 (1이면 움직이는 방향 그대로)
    private const float LeanRatio = 0.4f;

    // 저주에 걸린 초가 좌우로 오가는 빠르기와, 이웃한 초끼리 어긋나는 정도. 많이 어긋나면 초가 서로 부딪힌다.
    private const float SlideSpeed = 1.1f;
    private const float SlidePhase = 0.6f;

    // 성공할 때마다 한 음씩 올라가는 음계 (도 레 미 솔 라 도 ...)
    private static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21 };

    private class Ember
    {
        public CanvasGroup view;
        public int lane;
        // 심지에 닿을 때까지 남은 시간(초). 지나쳤으면 음수이다.
        public float timeLeft;
        public float nextTrail;
        // 출발하는 자리. 심지에서 옆으로 벗어난 거리와 높이이다.
        public Vector2 start;
        public float speed;
        public float swayWidth;
        public float swaySpeed;
        public float swayPhase;
        // 심지 위를 크게 벗어나 돌아오는 거리(음수면 왼쪽)와 그 사이에 방향을 바꾸는 횟수. 곧게 오는 불씨는 거리가 0이다.
        public float detour;
        public int detourTurns;
        public float size;
        public bool isFalse;
    }

    [Header("초")]
    [Tooltip("왼쪽부터 차례로")]
    [SerializeField] private Candle[] candles;
    [Tooltip("클릭 대신 누를 수 있는 키. 초와 순서가 같다")]
    [SerializeField] private Key[] keys = { Key.A, Key.W, Key.D };
    [Tooltip("글자가 나타날 때까지 성공해야 하는 횟수")]
    [SerializeField, Min(1)] private int goal = 8;

    [Header("불씨")]
    [Tooltip("복제해서 사용할 불씨 (비활성 상태로 둔다)")]
    [SerializeField] private CanvasGroup emberTemplate;
    [Tooltip("불씨가 나타나는 높이")]
    [SerializeField] private RectTransform sky;
    [Tooltip("1초에 떨어지는 거리 (최소, 최대). 불씨마다 다르다")]
    [SerializeField] private Vector2 fallSpeed = new Vector2(330f, 470f);
    [Tooltip("출발하는 자리가 심지의 바로 위에서 좌우로 벗어날 수 있는 거리")]
    [SerializeField, Min(0f)] private float startSpread = 80f;
    [Tooltip("출발하는 높이가 낮아질 수 있는 거리")]
    [SerializeField, Min(0f)] private float startDrop = 90f;
    [Tooltip("좌우로 흔들리는 폭 (최소, 최대)")]
    [SerializeField] private Vector2 swayWidth = new Vector2(22f, 46f);
    [Tooltip("흔들리는 빠르기 (최소, 최대)")]
    [SerializeField] private Vector2 swaySpeed = new Vector2(3.2f, 5f);
    [Tooltip("옆으로 크게 돌아서 오는 불씨의 비율")]
    [SerializeField, Range(0f, 1f)] private float detourChance = 0.5f;
    [Tooltip("크게 돌아올 때 옆으로 벗어나는 거리 (최소, 최대)")]
    [SerializeField] private Vector2 detourWidth = new Vector2(120f, 210f);
    [Tooltip("불씨가 심지에 닿는 간격 (초: 최소, 최대)")]
    [SerializeField] private Vector2 interval = new Vector2(0.65f, 1.05f);
    [Tooltip("초를 집어 든 뒤 첫 불씨가 심지에 닿기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float firstDelay = 1.8f;
    [Tooltip("닿는 순간에서 이만큼(초) 빠르거나 늦어도 성공으로 본다")]
    [SerializeField, Min(0.01f)] private float hitWindow = 0.24f;
    [Tooltip("잘못 누른 초가 눌리지 않는 시간(초)")]
    [SerializeField, Min(0f)] private float lockDuration = 0.5f;

    [Header("저주")]
    [Tooltip("가짜 불씨의 머티리얼. 진짜와 색이 다르다")]
    [SerializeField] private Material falseEmber;
    [SerializeField] private Color falseTrailColor = new Color(0.6f, 0.62f, 1f, 0.55f);

    [Header("촛불의 효과")]
    [SerializeField] private ParticleStyle trail;
    [SerializeField] private ParticleStyle hitSparks;
    [Tooltip("놓친 불씨가 흩어질 때")]
    [SerializeField] private ParticleStyle ash;
    [Tooltip("잘못 눌렀을 때 심지에서 나는 연기")]
    [SerializeField] private ParticleStyle smoke;
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip missSound;

    [Header("글자가 나타나는 연출")]
    [SerializeField] private TMP_Text wordText;
    [Tooltip("글자를 한 글자씩 떼어 일렁이게 한다")]
    [SerializeField] private LooseLetters letters;
    [Tooltip("모든 불꽃이 타오른 뒤 글자가 떠오르기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float wordDelay = 0.4f;
    [SerializeField, Min(0.1f)] private float wordDuration = 1.6f;
    [Tooltip("다 떠올랐을 때의 진하기")]
    [SerializeField, Range(0f, 1f)] private float wordAlpha = 0.8f;

    [Header("튜토리얼 안내")]
    [Tooltip("{0}에는 눌러야 하는 키가 들어간다")]
    [SerializeField] private string pressGuide = "지금 초를 클릭!\n또는 {0} 키";

    private readonly List<Ember> embers = new List<Ember>();
    private readonly Stack<CanvasGroup> pool = new Stack<CanvasGroup>();
    private int[] hits;
    private int hitCount;
    private int lastLane = -1;
    private int repeatCount;
    // 마지막으로 예약한 불씨가 닿을 때까지 남은 시간
    private float lastArrival;
    private bool isSolved;
    private Material trueEmber;
    private float[] homes;
    // 초가 움직이는 정도 (0 ~ 1). 다 풀면 제자리로 돌아온다.
    private float slide;

    // 불이 다 붙어 글자가 떠오르는 동안에는 이미 답을 얻은 것으로 본다.
    public override bool IsPlaying => base.IsPlaying && !isSolved;

    public override TutorialStep? Step
    {
        get
        {
            // 잠긴 초에 멈추면 잠금이 풀리지 않으므로 그 불씨는 그냥 보낸다.
            Ember ember = isSolved ? null : embers.Find(each =>
                !each.isFalse && !candles[each.lane].IsLocked && each.timeLeft <= TouchTime && each.timeLeft >= -hitWindow);
            if (ember == null)
            {
                return null;
            }
            Vector3 tip = candles[ember.lane].TipPosition;
            string text = $"{string.Format(pressGuide, keys[ember.lane])} ({hitCount + 1}/{goal})";
            return TutorialStep.Line(hitCount, text, tip, candles[ember.lane].transform.position, 84f, 0.1f);
        }
    }

    protected override Vector3 Center => wordText.transform.position;

    private void Awake()
    {
        for (int i = 0; i < candles.Length; i++)
        {
            candles[i].Pressed += OnCandlePressed;
            candles[i].Engrave(keys[i].ToString());
        }
        homes = System.Array.ConvertAll(candles, candle => ((RectTransform)candle.transform).anchoredPosition.x);
        trueEmber = emberTemplate.GetComponent<Image>().material;
    }

    private void OnEnable()
    {
        lastArrival = firstDelay - interval.x;
    }

    private void OnDisable()
    {
        ClearEmbers();
    }

    protected override void OnPrepare()
    {
        isSolved = false;
        hits = new int[candles.Length];
        hitCount = 0;
        wordText.alpha = 0f;
        foreach (Candle candle in candles)
        {
            candle.PutOut();
        }
        ClearEmbers();
    }

    protected override void OnPieceChanged() => wordText.text = Piece;

    private void Update()
    {
        SlideCandles();
        if (!IsPlaying)
        {
            return;
        }

        Schedule();
        PressKeys();
        for (int i = embers.Count - 1; i >= 0; i--)
        {
            Ember ember = embers[i];
            ember.timeLeft -= Time.deltaTime;
            Place(ember);
            if (ember.timeLeft < -hitWindow)
            {
                particles.Emit(ember.view.transform.position, ash);
                Remove(ember);
            }
        }
    }

    // 불씨는 심지를 기준으로 움직이므로 초를 따라간다.
    private void SlideCandles()
    {
        slide = Mathf.MoveTowards(slide, IsPlaying ? 1f : 0f, Time.deltaTime);
        float distance = Debuffs.Amount(DebuffKind.MovingCandles, 0f) * Mathf.SmoothStep(0f, 1f, slide);
        for (int i = 0; i < candles.Length; i++)
        {
            var rect = (RectTransform)candles[i].transform;
            float offset = Mathf.Sin(Time.time * SlideSpeed + i * SlidePhase) * distance;
            rect.anchoredPosition = new Vector2(homes[i] + offset, rect.anchoredPosition.y);
        }
    }

    private void PressKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null || GameClock.IsPaused)
        {
            return;
        }
        for (int i = 0; i < candles.Length; i++)
        {
            if (keyboard[keys[i]].wasPressedThisFrame)
            {
                OnCandlePressed(candles[i]);
            }
        }
    }

    // 초마다 높이가 달라 떨어지는 시간도 다르므로, 심지에 닿는 때를 기준으로 미리 예약한다.
    private void Schedule()
    {
        lastArrival -= Time.deltaTime;
        while (lastArrival < LongestFall)
        {
            lastArrival += Random.Range(interval.x, interval.y);
            Ember ember = CreateEmber(PickLane(), lastArrival);
            Release(ember);
            if (Random.value < Debuffs.Amount(DebuffKind.FalseEmbers, 0f))
            {
                Release(CreateFalseTwin(ember));
            }
        }
    }

    private void Release(Ember ember)
    {
        ember.view.GetComponent<Image>().material = ember.isFalse ? falseEmber : trueEmber;
        Place(ember);
        ember.view.gameObject.SetActive(true);
        embers.Add(ember);
    }

    // 진짜와 같은 순간에 나타나 같은 순간에 닿지만, 다른 초로 내려오는 가짜
    private Ember CreateFalseTwin(Ember real)
    {
        int lane = (real.lane + Random.Range(1, candles.Length)) % candles.Length;
        Ember twin = CreateEmber(lane, real.timeLeft);
        twin.isFalse = true;
        // 둘이 겹쳐 보이지 않도록 진짜의 반대쪽에서 출발하고, 돌아올 때는 진짜와 같은 쪽으로 휜다.
        twin.start.x = Mathf.Abs(twin.start.x) * Mathf.Sign(lane - real.lane);
        twin.detour = real.detour;
        twin.detourTurns = real.detourTurns;
        // 초마다 높이가 다르므로, 떨어지는 시간이 진짜와 같아지는 빠르기로 맞춘다.
        twin.speed = twin.start.y * real.speed / real.start.y;
        return twin;
    }

    private Ember CreateEmber(int lane, float timeLeft)
    {
        CanvasGroup view = pool.Count > 0 ? pool.Pop() : Instantiate(emberTemplate, emberTemplate.transform.parent);
        float height = sky.anchoredPosition.y - TipOf(lane).y - Random.Range(0f, startDrop);
        float detour = Random.value < detourChance ? Random.Range(detourWidth.x, detourWidth.y) : 0f;
        return new Ember
        {
            view = view,
            lane = lane,
            timeLeft = timeLeft,
            start = new Vector2(Random.Range(-startSpread, startSpread), height),
            speed = Random.Range(fallSpeed.x, fallSpeed.y),
            swayWidth = Random.Range(swayWidth.x, swayWidth.y),
            swaySpeed = Random.Range(swaySpeed.x, swaySpeed.y),
            swayPhase = Random.Range(0f, Mathf.PI * 2f),
            detour = Random.value < 0.5f ? detour : -detour,
            detourTurns = Random.Range(1, 3),
            size = Random.Range(0.88f, 1.12f),
        };
    }

    private float LongestFall
    {
        get
        {
            float longest = 0f;
            for (int i = 0; i < candles.Length; i++)
            {
                longest = Mathf.Max(longest, (sky.anchoredPosition.y - TipOf(i).y) / fallSpeed.x);
            }
            return longest;
        }
    }

    private int PickLane()
    {
        int lane = Random.Range(0, candles.Length);
        if (lane == lastLane && repeatCount >= MaxRepeat)
        {
            lane = (lane + Random.Range(1, candles.Length)) % candles.Length;
        }
        repeatCount = lane == lastLane ? repeatCount + 1 : 1;
        lastLane = lane;
        return lane;
    }

    private Vector2 TipOf(int lane)
    {
        return emberTemplate.transform.parent.InverseTransformPoint(candles[lane].TipPosition);
    }

    private void Place(Ember ember)
    {
        Vector2 offset = OffsetAt(ember, ember.timeLeft);
        ((RectTransform)ember.view.transform).anchoredPosition = TipOf(ember.lane) + offset;

        // 꼬리는 지나온 쪽을 향한다.
        Vector2 way = OffsetAt(ember, ember.timeLeft + 0.05f) - offset;
        float lean = Mathf.Atan2(-way.x, way.y) * Mathf.Rad2Deg;
        ember.view.transform.localRotation = Quaternion.Euler(0f, 0f, lean * LeanRatio);

        float shown = Mathf.Clamp01((ember.start.y - offset.y) / FadeInDistance);
        // 심지에 닿은 뒤에는 그 자리에서 사그라진다.
        shown *= Mathf.Lerp(1f, SpentAlpha, -ember.timeLeft / hitWindow);
        bool isTouching = Mathf.Abs(ember.timeLeft) <= hitWindow;
        ember.view.alpha = shown;
        ember.view.transform.localScale = Vector3.one * (ember.size * (isTouching ? TouchScale : 1f));
        ember.nextTrail -= Time.deltaTime;
        if (shown > 0.3f && ember.nextTrail <= 0f)
        {
            ember.nextTrail = TrailInterval;
            particles.Emit(ember.view.transform.position, trail, ember.isFalse ? falseTrailColor : trail.color);
        }
    }

    // 심지에서 떨어진 거리. 출발할 때 벗어난 만큼은 내려오면서 줄고, 흔들림과 돌아오는 길은 심지 바로 앞에서야 모인다.
    private static Vector2 OffsetAt(Ember ember, float timeLeft)
    {
        float height = Mathf.Max(0f, timeLeft) * ember.speed;
        float way = height / ember.start.y;
        float drift = ember.start.x * Mathf.SmoothStep(0f, 1f, way);
        float detour = Mathf.Sin(Mathf.Clamp01(way) * Mathf.PI * ember.detourTurns) * ember.detour;
        float sway = Mathf.Sin(timeLeft * ember.swaySpeed + ember.swayPhase) * ember.swayWidth;
        return new Vector2(drift + (sway + detour) * Mathf.SmoothStep(0f, 1f, timeLeft / SettleTime), height);
    }

    private void OnCandlePressed(Candle candle)
    {
        if (!IsPlaying)
        {
            return;
        }
        if (candle.IsLocked)
        {
            // 잠긴 초를 계속 누르면 잠금이 늘어나, 마구 눌러서는 성공할 수 없다.
            candle.Lock(lockDuration);
            return;
        }

        int lane = System.Array.IndexOf(candles, candle);
        Ember ember = FindTouching(lane);
        if (ember == null)
        {
            candle.Lock(lockDuration);
            particles.Emit(candle.TipPosition, smoke);
            PlaySound(missSound);
            return;
        }

        Remove(ember);
        if (ember.isFalse)
        {
            candle.Lock(lockDuration);
            particles.Emit(candle.TipPosition, hitSparks, falseTrailColor);
            particles.Emit(candle.TipPosition, smoke);
            Slip(missSound);
            return;
        }

        hits[lane]++;
        candle.Feed(Mathf.Clamp01((hits[lane] - 1f) / (FullFlameHits - 1f)));
        particles.Emit(candle.TipPosition, hitSparks);
        PlaySound(hitSound, Mathf.Pow(2f, Scale[hitCount % Scale.Length] / 12f));
        spring.Punch(0.4f);
        hitCount++;
        if (hitCount >= goal)
        {
            isSolved = true;
            StartCoroutine(RevealWord());
        }
    }

    // 닿고 있는 불씨 가운데 심지에 가장 가까운 것. 없으면 null.
    private Ember FindTouching(int lane)
    {
        Ember nearest = null;
        foreach (Ember ember in embers)
        {
            float error = Mathf.Abs(ember.timeLeft);
            if (ember.lane == lane && error <= hitWindow && (nearest == null || error < Mathf.Abs(nearest.timeLeft)))
            {
                nearest = ember;
            }
        }
        return nearest;
    }

    // 세 불꽃이 모두 크게 타오르고, 그 빛 속에서 글자가 하나씩 아지랑이처럼 일렁이며 떠오른다.
    private IEnumerator RevealWord()
    {
        ClearEmbers();
        foreach (Candle candle in candles)
        {
            candle.Feed(1f);
        }
        yield return new WaitForSeconds(wordDelay);

        wordText.alpha = wordAlpha;
        for (float t = 0f; t < 1f; t += Time.deltaTime / wordDuration)
        {
            letters.Reveal = t;
            yield return null;
        }
        letters.Reveal = 1f;
        Complete();
    }

    private void Remove(Ember ember)
    {
        ember.view.gameObject.SetActive(false);
        pool.Push(ember.view);
        embers.Remove(ember);
    }

    private void ClearEmbers()
    {
        for (int i = embers.Count - 1; i >= 0; i--)
        {
            Remove(embers[i]);
        }
    }
}
