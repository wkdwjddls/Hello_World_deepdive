using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 촛불 컨닝. 높이가 다른 초 세 자루 위로 불씨가 내려온다. 불씨가 심지에 닿는 순간 그 초를 클릭하거나 키(왼쪽부터 A, W, D)를 누르면 불꽃이 자라고,
/// 불빛 사이에 아주 희미하게 일렁이는 빛이 성공할 때마다 선명해지고, 정해진 횟수를 채우면 비로소 글자가 떠오른다. 자란 불꽃은 초를 내려놓아도 남아 있다.
/// 아무 때나 마구 누르지 못하도록, 불씨가 없을 때 누르면 그 초는 잠시 눌리지 않는다.
/// 1단계는 곧고 느리게, 2단계는 곧게 떨어지고, 3단계부터는 좌우로 흔들리며 돌아서 오기도 한다. 4단계부터는 떨어지는 빠르기가 제멋대로 바뀐다.
/// 5단계는 진짜와 짝을 지어 내려오다가 도중에 사라지는 푸른 가짜 불씨가 섞인다. 6단계는 불씨 하나가 둘로 갈라져 두 초를 함께 눌러야 하고,
/// 7단계는 셋으로 갈라지거나 여럿이 하나로 합쳐지기도 한다. 8단계는 거기에 가짜 불씨가 섞이고, 9단계는 갈라진 불씨 가운데에도 가짜가 있다.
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

    // 불씨 하나를 모은 뒤 빛이 그만큼 선명해지는 빠르기 (1초에 바뀌는 진하기)
    private const float ClearSpeed = 0.4f;

    private const int SwayStage = 3;
    private const int UnevenStage = 4;
    private const int FalseStage = 5;
    private const int SplitStage = 6;
    private const int MergeStage = 7;
    private const int FalseMergeStage = 8;
    private const int FalseSplitStage = 9;

    // 떨어지는 빠르기가 바뀌는 정도(0.7이면 0.3배에서 1.7배 사이)와, 바뀌는 빠르기
    private const float UnevenDepth = 0.7f;
    private const float UnevenRate = 4f;

    // 가짜 불씨가 흐려지기 시작해 다 사라질 때까지의 시간(초)
    private const float VanishDuration = 0.3f;

    // 갈라지기 전이나 합쳐진 뒤의 불씨는 이만큼 크다.
    private const float JoinedScale = 1.4f;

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
        // 빠르기가 제멋대로 바뀌는 박자. 함께 오는 불씨끼리는 같다.
        public float flowPhase;
        public float swayWidth;
        public float swaySpeed;
        public float swayPhase;
        // 심지 위를 크게 벗어나 돌아오는 거리(음수면 왼쪽)와 그 사이에 방향을 바꾸는 횟수. 곧게 오는 불씨는 거리가 0이다.
        public float detour;
        public int detourTurns;
        public float size;
        // 가짜 불씨일 때, 심지까지 이만큼(초) 남으면 사라진다.
        public bool isFalse;
        public float vanishTime;
        // 갈라지거나 합쳐지는 불씨가 아니면 null.
        public Joint joint;
        // 갈라지거나 합쳐지는 불씨가 하늘에서 나타나는 자리
        public Vector2 source;
        // 한 덩어리로 보이는 동안 숨겨 두는 불씨인지 여부
        public bool isExtra;
        // 초를 집어 들자마자 보이도록, 서서히 나타나지 않는 첫 불씨인지 여부
        public bool isFirst;
    }

    // 여러 불씨가 한 덩어리로 있다가 갈라지거나, 따로 오다가 한 덩어리가 되는 곳
    private class Joint
    {
        public Vector2 point;
        public bool isMerge;
    }

    [Header("초")]
    [Tooltip("왼쪽부터 차례로")]
    [SerializeField] private Candle[] candles;
    [Tooltip("클릭 대신 누를 수 있는 키. 초와 순서가 같다")]
    [SerializeField] private Key[] keys = { Key.A, Key.W, Key.D };
    [Tooltip("1단계부터 차례로, 글자가 드러날 때까지 성공해야 하는 횟수")]
    [SerializeField] private int[] goals = { 5, 8, 8, 8, 8, 8, 8, 8, 8 };

    [Header("불씨")]
    [Tooltip("복제해서 사용할 불씨 (비활성 상태로 둔다)")]
    [SerializeField] private CanvasGroup emberTemplate;
    [Tooltip("불씨가 나타나는 높이")]
    [SerializeField] private RectTransform sky;
    [Tooltip("1초에 떨어지는 거리 (최소, 최대). 불씨마다 다르다")]
    [SerializeField] private Vector2 fallSpeed = new Vector2(330f, 470f);
    [Tooltip("1단계에서 불씨가 내려오는 빠르기의 배율 (0.6 = 40% 느리게). 그만큼 드물게 온다")]
    [SerializeField, Range(0.1f, 1f)] private float firstFallPace = 0.6f;
    [Tooltip("6단계부터 불씨가 내려오는 빠르기의 배율 (1.3 = 30% 빠르게). 심지에 닿는 간격과 판정 시간은 그대로다")]
    [SerializeField, Min(1f)] private float lateFallBoost = 1.3f;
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
    [Tooltip("초를 집어 들자마자 나타난 첫 불씨가 심지에 닿기까지의 시간(초). 1단계에서는 느린 만큼 더 걸린다")]
    [SerializeField, Min(0.5f)] private float firstDelay = 1.8f;
    [Tooltip("닿는 순간에서 이만큼(초) 빠르거나 늦어도 성공으로 본다")]
    [SerializeField, Min(0.01f)] private float hitWindow = 0.24f;
    [Tooltip("잘못 누른 초가 눌리지 않는 시간(초)")]
    [SerializeField, Min(0f)] private float lockDuration = 0.5f;

    [Header("가짜 불씨 (5, 8, 9단계)")]
    [Tooltip("진짜와 함께 가짜가 내려올 확률. 9단계에서는 갈라진 불씨 하나가 가짜일 확률이기도 하다")]
    [SerializeField, Range(0f, 1f)] private float falseChance = 0.4f;
    [Tooltip("심지까지 이만큼(초: 최소, 최대) 남으면 사라진다. 판정 시간보다 길어야 한다")]
    [SerializeField] private Vector2 vanishTime = new Vector2(0.5f, 0.75f);
    [Tooltip("가짜 불씨의 머티리얼. 진짜와 색이 다르다")]
    [SerializeField] private Material falseEmber;
    [SerializeField] private Color falseTrailColor = new Color(0.6f, 0.62f, 1f, 0.55f);

    [Header("갈라지고 합쳐지는 불씨 (6단계부터)")]
    [Tooltip("6단계에서 둘로 갈라지는 불씨의 비율")]
    [SerializeField, Range(0f, 1f)] private float splitChance = 0.6f;
    [Tooltip("7단계부터 셋으로 갈라지는 불씨, 둘로 갈라지는 불씨, 합쳐지는 불씨의 비율. 나머지는 하나씩 온다")]
    [SerializeField] private Vector3 lastStageChances = new Vector3(0.3f, 0.2f, 0.3f);
    [Tooltip("갈라지거나 합쳐진 뒤 심지에 닿을 때까지의 시간(초)")]
    [SerializeField, Min(0.5f)] private float jointTime = 0.9f;
    [Tooltip("갈라지거나 합쳐지는 곳이 가장 높은 심지에서 떨어진 높이")]
    [SerializeField, Min(0f)] private float jointHeight = 215f;
    [Tooltip("갈라지거나 합쳐지기 전에 1초에 떨어지는 거리")]
    [SerializeField, Min(1f)] private float jointSpeed = 260f;
    [Tooltip("합쳐지는 불씨끼리 처음에 벌어진 거리")]
    [SerializeField, Min(0f)] private float mergeSpread = 130f;
    [Tooltip("여러 불씨가 함께 올 때 앞뒤로 더 띄우는 시간(초)")]
    [SerializeField, Min(0f)] private float jointGap = 0.4f;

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
    [Tooltip("첫 불씨를 모았을 때 일렁이는 빛의 진하기. 불씨를 모을수록 아래의 진하기에 가까워진다")]
    [SerializeField, Range(0f, 1f)] private float faintAlpha = 0.06f;
    [Tooltip("클수록 처음에는 천천히, 끝에 가서 빠르게 선명해진다 (1 = 고르게)")]
    [SerializeField, Min(0.1f)] private float clearCurve = 1.5f;
    [Tooltip("모든 불꽃이 타오른 뒤 글자가 떠오르기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float wordDelay = 0.4f;
    [SerializeField, Min(0.1f)] private float wordDuration = 1.6f;
    [Tooltip("불씨를 다 모았을 때의 진하기")]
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
    private bool isFirstReleased;
    private bool isSolved;
    private Material trueEmber;
    private LooseLetters letters;
    // 답을 읽을 수 없도록, 다 모으기 전에 글자 대신 보여주는 빛
    private LightWisps wisps;

    // 불이 다 붙어 글자가 떠오르는 동안에는 이미 답을 얻은 것으로 본다.
    public override bool IsPlaying => base.IsPlaying && !isSolved;

    public override TutorialStep? Step
    {
        get
        {
            // 잠긴 초에 멈추면 잠금이 풀리지 않으므로 그 불씨는 그냥 보낸다.
            Ember ember = isSolved ? null : embers.Find(each =>
                !each.isFalse && !candles[each.lane].IsLocked && each.timeLeft <= TouchTime && each.timeLeft >= -HitWindow);
            if (ember == null)
            {
                return null;
            }
            Vector3 tip = candles[ember.lane].TipPosition;
            string text = $"{string.Format(pressGuide, keys[ember.lane])} ({hitCount + 1}/{Goal})";
            return TutorialStep.Line(hitCount, text, tip, candles[ember.lane].transform.position, 84f, 0.1f);
        }
    }

    protected override Vector3 Center => wordText.transform.position;

    protected override int Goal => Mathf.Max(1, goals[Mathf.Min(Stage, goals.Length) - 1] - Mathf.RoundToInt(Blessings.Amount(BlessingKind.FewerEmbers, 0f)));

    private LooseLetters Letters => letters != null ? letters : letters = wordText.GetComponent<LooseLetters>();

    // 지금까지 모은 불씨만큼 빛이 선명해진 진하기
    private float WispAlpha => hitCount == 0 ? 0f
        : Mathf.Lerp(faintAlpha, wordAlpha, Mathf.Pow(Mathf.InverseLerp(1f, Goal, hitCount), clearCurve));

    private bool HasFalse => Stage == FalseStage || Stage >= FalseMergeStage;
    private float FallPace => Stage <= 1 ? firstFallPace : Stage >= SplitStage ? lateFallBoost : 1f;
    private float JointTime => jointTime / FallPace;
    private float JointSpeed => jointSpeed * FallPace;

    private float HitWindow => hitWindow * Blessings.Amount(BlessingKind.LongTouch, 1f);

    private void Awake()
    {
        for (int i = 0; i < candles.Length; i++)
        {
            candles[i].Pressed += OnCandlePressed;
            candles[i].Engrave(keys[i].ToString());
        }
        trueEmber = emberTemplate.GetComponent<Image>().material;
        // 글자가 떨어지는 불씨를 가리지 않도록 불씨보다 뒤에 둔다.
        wordText.transform.SetSiblingIndex(emberTemplate.transform.parent.GetSiblingIndex());
        wisps = new GameObject("WordWisps", typeof(RectTransform)).AddComponent<LightWisps>();
        wisps.transform.SetParent(wordText.transform.parent, false);
        wisps.transform.SetSiblingIndex(wordText.transform.GetSiblingIndex());
        wisps.transform.position = wordText.transform.position;
        wisps.color = new Color(wordText.color.r, wordText.color.g, wordText.color.b);
        wisps.raycastTarget = false;
    }

    private void OnEnable()
    {
        isFirstReleased = false;
    }

    private void OnDisable()
    {
        ClearEmbers();
    }

    protected override void OnPrepare()
    {
        pressGuide = SageTutorialLines.Read("CandleGame", "pressGuide", pressGuide);
        isSolved = false;
        hits = new int[candles.Length];
        hitCount = 0;
        wordText.alpha = 0f;
        // 물건을 처음 집기 전에는 아직 빛을 만들지 않았다.
        if (wisps != null)
        {
            wisps.Strength = 0f;
        }
        foreach (Candle candle in candles)
        {
            candle.PutOut();
        }
        ClearEmbers();
    }

    protected override void OnPieceChanged() => wordText.text = Piece;

    private void Update()
    {
        if (!IsPlaying)
        {
            return;
        }

        wisps.Strength = Mathf.MoveTowards(wisps.Strength, WispAlpha, ClearSpeed * Time.deltaTime);
        Schedule();
        PressKeys();
        for (int i = embers.Count - 1; i >= 0; i--)
        {
            Ember ember = embers[i];
            bool wasBefore = Flow(ember, ember.timeLeft) > JointTime;
            ember.timeLeft -= Time.deltaTime;
            Place(ember);
            if (ember.isFalse && ember.timeLeft <= ember.vanishTime)
            {
                Remove(ember);
                continue;
            }
            if (ember.joint != null && wasBefore && Flow(ember, ember.timeLeft) <= JointTime)
            {
                PassJoint(ember);
                continue;
            }
            if (ember.timeLeft < -HitWindow)
            {
                particles.Emit(ember.view.transform.position, ash);
                Remove(ember);
            }
        }
    }

    // 갈라지는 순간에는 불꽃이 튀고, 합쳐지는 순간에는 하나만 남는다.
    private void PassJoint(Ember ember)
    {
        if (!ember.isExtra)
        {
            particles.Emit(ember.view.transform.position, hitSparks);
        }
        else if (ember.joint.isMerge)
        {
            Remove(ember);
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
        if (!isFirstReleased)
        {
            isFirstReleased = true;
            ReleaseFirst();
        }
        while (lastArrival < LongestFall)
        {
            lastArrival += Random.Range(interval.x, interval.y) / Mathf.Min(1f, FallPace);
            int joined = PickJoined(out bool isMerge);
            if (joined > 1)
            {
                lastArrival += jointGap;
                ReleaseJoined(joined, isMerge);
                lastArrival += jointGap;
                continue;
            }
            Ember ember = CreateEmber(PickLane(), lastArrival);
            Release(ember);
            if (HasFalse && Random.value < falseChance)
            {
                Release(CreateFalseTwin(ember));
            }
        }
    }

    // 첫 불씨는 기다리지 않도록 곧바로 하늘에 또렷하게 나타나, 정해진 때에 심지에 닿는 빠르기로 내려온다.
    private void ReleaseFirst()
    {
        lastArrival = firstDelay / Mathf.Min(1f, FallPace);
        Ember ember = CreateEmber(PickLane(), lastArrival);
        ember.isFirst = true;
        ember.start.y = sky.anchoredPosition.y - TipOf(ember.lane).y;
        ember.speed = ember.start.y / Flow(ember, lastArrival);
        Release(ember);
    }

    // 한 덩어리가 될 불씨의 수를 정한다. 하나씩 오는 불씨면 1.
    private int PickJoined(out bool isMerge)
    {
        isMerge = false;
        float value = Random.value;
        if (Stage < MergeStage)
        {
            return Stage == SplitStage && value < splitChance ? 2 : 1;
        }
        if (value < lastStageChances.x)
        {
            return 3;
        }
        if (value < lastStageChances.x + lastStageChances.y)
        {
            return 2;
        }
        isMerge = value < lastStageChances.x + lastStageChances.y + lastStageChances.z;
        return isMerge ? Random.Range(2, 4) : 1;
    }

    // 갈라지는 불씨는 같은 곳에서 함께 나타나 서로 다른 초에 동시에 닿고, 합쳐지는 불씨는 따로 나타나 한 초에 닿는다.
    private void ReleaseJoined(int count, bool isMerge)
    {
        int first = isMerge ? PickLane() : Random.Range(0, candles.Length);
        if (!isMerge)
        {
            lastLane = -1;
        }
        // 갈라질 때는 닿을 초들의 가운데, 합쳐질 때는 닿을 초의 바로 위가 만나는 곳이다.
        var point = new Vector2(0f, HighestTip + jointHeight);
        int landings = isMerge ? 1 : count;
        for (int i = 0; i < landings; i++)
        {
            point.x += TipOf((first + i) % candles.Length).x / landings;
        }
        var joint = new Joint { point = point, isMerge = isMerge };
        bool hasFalse = Stage >= FalseSplitStage && !isMerge && Random.value < falseChance;
        // 가짜가 섞이면, 갈라진 뒤 알아볼 틈이 있도록 심지 가까이에서 느려지는 박자를 쓴다.
        float flowPhase = hasFalse ? Random.Range(1.4f, 2.1f) : Random.Range(0f, Mathf.PI * 2f);
        for (int i = 0; i < count; i++)
        {
            Ember ember = CreateEmber(isMerge ? first : (first + i) % candles.Length, lastArrival);
            float side = isMerge ? (i - (count - 1) * 0.5f) * mergeSpread * 2f / (count - 1) : 0f;
            ember.joint = joint;
            ember.source = new Vector2(point.x + side, sky.anchoredPosition.y);
            ember.isExtra = i > 0;
            ember.size = 1f;
            ember.flowPhase = flowPhase;
            if (hasFalse && i == count - 1)
            {
                ember.isFalse = true;
                ember.vanishTime = HitWindow + Random.Range(0.1f, 0.2f);
            }
            Release(ember);
        }
    }

    private float HighestTip
    {
        get
        {
            float highest = float.MinValue;
            for (int i = 0; i < candles.Length; i++)
            {
                highest = Mathf.Max(highest, TipOf(i).y);
            }
            return highest;
        }
    }

    private void Release(Ember ember)
    {
        ember.view.GetComponent<Image>().material = ember.isFalse ? falseEmber : trueEmber;
        Place(ember);
        ember.view.gameObject.SetActive(true);
        embers.Add(ember);
    }

    // 진짜와 같은 순간에 나타나 같은 빠르기로 내려오지만, 다른 초로 향하다가 도중에 사라지는 가짜
    private Ember CreateFalseTwin(Ember real)
    {
        int lane = (real.lane + Random.Range(1, candles.Length)) % candles.Length;
        Ember twin = CreateEmber(lane, real.timeLeft);
        twin.isFalse = true;
        // 누를 수 있는 순간에 가짜가 남아 있으면 억울하므로, 판정 시간보다 먼저 사라지게 한다.
        twin.vanishTime = Mathf.Max(HitWindow + 0.1f, Random.Range(vanishTime.x, vanishTime.y));
        // 둘이 겹쳐 보이지 않도록 진짜의 반대쪽에서 출발하고, 돌아올 때는 진짜와 같은 쪽으로 휜다.
        twin.start.x = Mathf.Abs(twin.start.x) * Mathf.Sign(lane - real.lane);
        twin.detour = real.detour;
        twin.detourTurns = real.detourTurns;
        twin.flowPhase = real.flowPhase;
        // 초마다 높이가 다르므로, 떨어지는 시간이 진짜와 같아지는 빠르기로 맞춘다.
        twin.speed = twin.start.y * real.speed / real.start.y;
        return twin;
    }

    private Ember CreateEmber(int lane, float timeLeft)
    {
        CanvasGroup view = pool.Count > 0 ? pool.Pop() : Instantiate(emberTemplate, emberTemplate.transform.parent);
        float height = sky.anchoredPosition.y - TipOf(lane).y - Random.Range(0f, startDrop);
        bool isStraight = Stage < SwayStage;
        float detour = !isStraight && Random.value < detourChance ? Random.Range(detourWidth.x, detourWidth.y) : 0f;
        return new Ember
        {
            view = view,
            lane = lane,
            timeLeft = timeLeft,
            start = new Vector2(isStraight ? 0f : Random.Range(-startSpread, startSpread), height),
            speed = Random.Range(fallSpeed.x, fallSpeed.y) * FallPace,
            flowPhase = Random.Range(0f, Mathf.PI * 2f),
            swayWidth = isStraight ? 0f : Random.Range(swayWidth.x, swayWidth.y),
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
            float longest = Stage >= SplitStage ? JointTime + (sky.anchoredPosition.y - HighestTip - jointHeight) / JointSpeed : 0f;
            for (int i = 0; i < candles.Length; i++)
            {
                longest = Mathf.Max(longest, (sky.anchoredPosition.y - TipOf(i).y) / (fallSpeed.x * FallPace));
            }
            // 빠르기가 바뀌면 그만큼 늦게 닿을 수 있다.
            return Stage >= UnevenStage ? longest + 2f * UnevenDepth / UnevenRate : longest;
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
        Vector2 position = PositionAt(ember, ember.timeLeft);
        ((RectTransform)ember.view.transform).anchoredPosition = position;

        // 꼬리는 지나온 쪽을 향한다.
        Vector2 way = PositionAt(ember, ember.timeLeft + 0.05f) - position;
        float lean = Mathf.Atan2(-way.x, way.y) * Mathf.Rad2Deg;
        ember.view.transform.localRotation = Quaternion.Euler(0f, 0f, lean * LeanRatio);

        float top = ember.joint != null ? ember.source.y : TipOf(ember.lane).y + ember.start.y;
        float shown = ember.isFirst ? 1f : Mathf.Clamp01((top - position.y) / FadeInDistance);
        // 심지에 닿은 뒤에는 그 자리에서 사그라진다.
        shown *= Mathf.Lerp(1f, SpentAlpha, -ember.timeLeft / HitWindow);
        if (ember.isFalse)
        {
            shown *= Mathf.Clamp01((ember.timeLeft - ember.vanishTime) / VanishDuration);
        }
        float scale = Mathf.Abs(ember.timeLeft) <= HitWindow ? TouchScale : 1f;
        if (ember.joint != null && ember.joint.isMerge != Flow(ember, ember.timeLeft) > JointTime)
        {
            // 한 덩어리로 보이는 동안
            shown = ember.isExtra ? 0f : shown;
            scale = Mathf.Max(scale, JoinedScale);
        }
        ember.view.alpha = shown;
        ember.view.transform.localScale = Vector3.one * (ember.size * scale);
        ember.nextTrail -= Time.deltaTime;
        if (shown > 0.3f && ember.nextTrail <= 0f)
        {
            ember.nextTrail = TrailInterval;
            particles.Emit(ember.view.transform.position, trail, ember.isFalse ? falseTrailColor : trail.color);
        }
    }

    // 빠르기가 제멋대로 바뀌는 단계에서, 고르게 떨어졌다면 남았을 시간(초). 심지에 닿는 때는 바뀌지 않고, 거꾸로 올라가지도 않는다.
    private float Flow(Ember ember, float timeLeft)
    {
        if (Stage < UnevenStage || timeLeft <= 0f)
        {
            return timeLeft;
        }
        return timeLeft + UnevenDepth / UnevenRate * (Mathf.Sin(timeLeft * UnevenRate + ember.flowPhase) - Mathf.Sin(ember.flowPhase));
    }

    private Vector2 PositionAt(Ember ember, float timeLeft)
    {
        timeLeft = Flow(ember, timeLeft);
        Vector2 tip = TipOf(ember.lane);
        if (ember.joint == null)
        {
            return tip + OffsetAt(ember, timeLeft);
        }
        Vector2 point = ember.joint.point;
        if (timeLeft <= JointTime)
        {
            float left = Mathf.Clamp01(timeLeft / JointTime);
            // 옆으로 먼저 벌어진 뒤 심지로 곧게 떨어진다.
            return new Vector2(Mathf.Lerp(tip.x, point.x, left * left), Mathf.Lerp(tip.y, point.y, left));
        }
        float height = (timeLeft - JointTime) * JointSpeed;
        float way = height / (ember.source.y - point.y);
        float sway = Mathf.Sin(height * 0.03f) * swayWidth.x * Mathf.Clamp01(way * 4f);
        return new Vector2(Mathf.LerpUnclamped(point.x, ember.source.x, Mathf.Min(1f, way)) + sway, point.y + height);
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
            PlaySound(SageAudio.Clip("fire_put_out", missSound));
            return;
        }

        Remove(ember);
        hits[lane]++;
        candle.Feed(Mathf.Clamp01((hits[lane] - 1f) / (FullFlameHits - 1f)));
        particles.Emit(candle.TipPosition, hitSparks);
        PlaySound(hitSound, Mathf.Pow(2f, Scale[hitCount % Scale.Length] / 12f));
        spring.Punch(0.4f);
        hitCount++;
        if (hitCount >= Goal)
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
            if (ember.lane == lane && !ember.isFalse && error <= HitWindow && (nearest == null || error < Mathf.Abs(nearest.timeLeft)))
            {
                nearest = ember;
            }
        }
        return nearest;
    }

    // 세 불꽃이 모두 크게 타오르고, 일렁이던 빛이 사그라지는 자리에서 글자가 하나씩 떠오른다.
    private IEnumerator RevealWord()
    {
        ClearEmbers();
        foreach (Candle candle in candles)
        {
            candle.Feed(1f);
        }
        yield return new WaitForSeconds(wordDelay);

        float from = wisps.Strength;
        Letters.Reveal = 0f;
        wordText.alpha = wordAlpha;
        for (float t = 0f; t < 1f; t += Time.deltaTime / wordDuration)
        {
            Letters.Reveal = t;
            wisps.Strength = from * (1f - Mathf.SmoothStep(0f, 1f, t));
            yield return null;
        }
        Letters.Reveal = 1f;
        wisps.Strength = 0f;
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
