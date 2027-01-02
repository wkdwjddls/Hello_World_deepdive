using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 망원경 컨닝. 창문 밖 밤하늘의 별자리를 한붓그리기로 이으면, 별들이 흩어졌다 모여 단어 모양의 별자리가 된다.
/// 손을 떼거나 더 이을 선이 없으면 처음부터 다시 그린다.
/// 1단계는 별 모양, 2단계는 시작할 별이 반짝이는 작은 별자리, 3단계는 작은 별자리, 4단계는 두 줄로 이어져 두 번 지나가야 하는 별자리, 5단계는 아주 큰 별자리이다.
/// 6, 7, 8단계는 작은 별자리, 두 줄 별자리, 아주 큰 별자리의 별이 움직이고, 9단계는 움직이는 아주 큰 별자리를 구름까지 가린다.
/// </summary>
public class TelescopeGame : CheatGame, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float LineWidth = 7f;
    private const float WrongDuration = 0.45f;
    private const float FlashDuration = 0.35f;

    // 튜토리얼에서 별 둘레로 밝게 남기는 크기
    private const float HighlightRadius = 44f;

    // 별이 맴도는 빠르기
    private const float DriftSpeed = 1.3f;

    // 두 별을 잇는 선이 여러 줄일 때 선 사이의 간격
    private const float LineGap = 16f;

    private const int StartHintStage = 2;
    private const int MovingStage = 6;
    private const int CloudStage = 9;
    private const int SkippedStage = 6;

    // 이웃한 별까지의 거리 가운데 한 별이 차지하는 비율
    private const float NeighborRatio = 0.45f;

    // 별빛의 진하기: 가만히 있을 때, 이어진 별, 지금 별에서 이을 수 있는 별
    private const float RestingHalo = 0.16f;
    private const float LitHalo = 0.42f;
    private const float NextHalo = 0.75f;

    // 글자를 이루는 별은 몇 개마다 하나씩 크게 빛난다.
    private const int BigStarStep = 6;
    private const float BigStarScale = 1.6f;

    // 글자와 하늘 가장자리 사이에 비워 두는 거리. 글자를 이루는 별의 빛이 번질 자리이다.
    private const float WordMargin = 15f;

    // 별들이 모이는 동안의 크기. 다 모이면 제 크기로 환하게 켜진다.
    private const float GatheringScale = 0.55f;

    // 별을 이을 때마다 한 음씩 올라가는 음계 (도 레 미 솔 라 도 ...)
    private static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 };

    /// <summary>한 번에 이을 수 있는 별자리. (이어진 선이 홀수 개인 별이 없거나 둘이어야 한다)</summary>
    [Serializable]
    private class Constellation
    {
        public string name;
        [Tooltip("별의 위치. 하늘 가운데가 (0, 0), 끝이 -1과 1이다")]
        public Vector2[] stars;
        [Tooltip("이어야 하는 선. 양 끝 별의 번호 (0부터)")]
        public Vector2Int[] lines;
    }

    [Tooltip("임시. 켜 두면 6단계 대신 마지막 단계(9단계)가 나온다. 지금 손님들로는 망원경이 6단계에서 끝나기 때문이다")]
    [SerializeField] private bool skipsToLastStage = true;
    [Tooltip("1단계에서 나오는 별 모양")]
    [SerializeField] private Constellation[] starShapes;
    [Tooltip("2, 3, 6단계에서 나오는 작은 별자리")]
    [SerializeField] private Constellation[] constellations;
    [Tooltip("5, 8, 9단계에서 나오는 아주 큰 별자리")]
    [SerializeField] private Constellation[] largeConstellations;
    [Tooltip("4, 7단계에서 나오는 별자리. 같은 선을 두 번 넣으면 두 줄로 보이고, 두 번 지나가야 한다")]
    [SerializeField] private Constellation[] doubleConstellations;
    [Tooltip("6단계부터 별이 제자리에서 벗어나는 거리")]
    [SerializeField, Min(0f)] private float driftDistance = 22f;
    [Tooltip("9단계에서 별을 가리며 지나가는 구름")]
    [SerializeField] private DriftingClouds clouds;
    [Tooltip("별자리가 놓이는 영역")]
    [SerializeField] private RectTransform sky;
    [Tooltip("별에 닿은 것으로 보는 거리")]
    [SerializeField, Min(1f)] private float touchRadius = 48f;

    [Header("모습")]
    [Tooltip("복제해서 사용할 별 (비활성 상태로 둔다)")]
    [SerializeField] private Image starTemplate;
    [Tooltip("복제해서 사용할 선 (비활성 상태로 둔다). Pivot X는 0으로 둔다")]
    [SerializeField] private Image lineTemplate;
    [Tooltip("마지막 별에서 손끝까지 따라오는 선")]
    [SerializeField] private Image cursorLine;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private Color guideColor = new Color(1f, 1f, 1f, 0.2f);
    [SerializeField] private Color drawnColor = Color.yellow;
    [SerializeField] private Color wrongColor = Color.red;
    [Tooltip("별을 이을 때 튀는 반짝임")]
    [SerializeField] private ParticleStyle linkSparks;
    [Tooltip("복제해서 별 뒤에 둘 빛 (비활성 상태로 둔다)")]
    [SerializeField] private Image haloTemplate;
    [Tooltip("복제해서 이은 선 뒤에 둘 빛 (비활성 상태로 둔다). Pivot X는 0으로 둔다")]
    [SerializeField] private Image lineGlowTemplate;
    [Tooltip("이은 선 뒤의 빛의 진하기")]
    [SerializeField, Range(0f, 1f)] private float lineGlowAlpha = 0.5f;

    [Header("별자리의 소리")]
    [Tooltip("별을 이을 때 나는 소리. 이을수록 높아진다")]
    [SerializeField] private AudioClip starSound;
    [SerializeField] private AudioClip wrongSound;

    [Header("글자로 변하는 연출")]
    [SerializeField] private TMP_Text wordText;
    [Tooltip("글자를 이루는 별. 작아도 또렷하도록 가운데가 밝고 둥근 그림을 쓴다")]
    [SerializeField] private Sprite wordStar;
    [Tooltip("획을 따라 늘어선 별 사이의 간격. 좁을수록 글자가 또렷하다")]
    [SerializeField, Min(2f)] private float starSpacing = 7f;
    [Tooltip("글자를 이루는 별빛의 두 번째 색. 별마다 두 색 사이에서 정해지며, 첫 번째 색에 가까운 별이 많다")]
    [SerializeField] private Color coolStarColor = new Color(0.78f, 0.87f, 1f);
    [Tooltip("글자를 이루는 별의 크기 (둘레의 빛 포함)")]
    [SerializeField, Min(1f)] private float wordStarSize = 26f;
    [Tooltip("별들이 글자 자리로 날아가는 시간(초)")]
    [SerializeField, Min(0.1f)] private float gatherDuration = 1f;
    [Tooltip("다 모인 별들이 환하게 켜지는 시간(초)")]
    [SerializeField, Min(0.1f)] private float revealDuration = 0.45f;

    [Header("튜토리얼 안내")]
    [SerializeField] private string startGuide = "이 별을 꾹 누르세요";
    [SerializeField] private string drawGuide = "떼지 말고 다음 별로!";
    [SerializeField] private string lostGuide = "길이 막혔습니다. 손을 떼고 다시 시작하세요";

    private readonly List<Image> stars = new List<Image>();
    private readonly List<Image> lines = new List<Image>();
    private readonly List<Image> dusts = new List<Image>();
    private readonly List<Image> halos = new List<Image>();
    private readonly List<Image> lineGlows = new List<Image>();
    // 글자를 이루는 별마다 다른 크기
    private float[] dustScales = Array.Empty<float>();
    private Constellation constellation;
    // 글자의 원래 크기
    private float wordSize;
    // 바로 앞에 나온 별자리의 이름. 실패하고 다시 해도 이어서 나오지 않도록 씬이 바뀌어도 남겨 둔다.
    private static string lastName;
    private bool[] isDrawn;
    private bool[] isLit;
    // 두 별을 잇는 선이 여러 줄일 때, 선마다 옆으로 비켜난 거리
    private float[] lineShifts;
    // 방금 이은 선이 번쩍이는 정도 (1에서 0으로)
    private float[] flashes;
    private int drawnCount;
    private int current = -1;
    // 축복을 받아 손을 뗀 채 이어서 그리기를 기다리는지 여부
    private bool isResting;
    // 축복을 받았을 때 알려 줄 다음 별. 없으면 -1.
    private int guided = -1;
    private Vector2 lastPointer;
    private float wrongLeft;
    private bool isSolved;

    // 별자리를 완성한 뒤 글자로 변하는 동안에는 이미 답을 얻은 것으로 본다.
    public override bool IsPlaying => base.IsPlaying && !isSolved;

    public override int NextStage => skipsToLastStage && base.NextStage == SkippedStage ? LastStage : base.NextStage;

    public override TutorialStep? Step
    {
        get
        {
            if (isSolved || wrongLeft > 0f)
            {
                return null;
            }
            if (current < 0)
            {
                return TutorialStep.Circle(0, startGuide, stars[FirstStart()].transform.position, HighlightRadius, 0.3f);
            }
            Vector3 from = stars[current].transform.position;
            int next = FindNextStar(current, (bool[])isDrawn.Clone(), drawnCount);
            return next < 0
                ? TutorialStep.Circle(-1, lostGuide, from, HighlightRadius, 0.15f)
                : TutorialStep.Line(1 + drawnCount, $"{drawGuide} ({drawnCount}/{lines.Count})", from, stars[next].transform.position, HighlightRadius, 0.15f);
        }
    }

    protected override void OnPrepare()
    {
        startGuide = SageTutorialLines.Read("TelescopeGame", "startGuide", startGuide);
        drawGuide = SageTutorialLines.Read("TelescopeGame", "drawGuide", drawGuide);
        lostGuide = SageTutorialLines.Read("TelescopeGame", "lostGuide", lostGuide);
        Clear(stars);
        Clear(lines);
        Clear(dusts);
        Clear(halos);
        Clear(lineGlows);
        isSolved = false;
        wordText.alpha = 0f;

        Constellation[] choices = Stage switch
        {
            1 => starShapes,
            2 or 3 or 6 => constellations,
            4 or 7 => doubleConstellations,
            _ => largeConstellations,
        };
        Constellation[] fresh = choices.Where(each => each.name != lastName).ToArray();
        if (fresh.Length > 0)
        {
            choices = fresh;
        }
        constellation = choices[Random.Range(0, choices.Length)];
        lastName = constellation.name;
        nameText.text = constellation.name;
        nameText.alpha = 1f;
        isDrawn = new bool[constellation.lines.Length];
        flashes = new float[constellation.lines.Length];
        isLit = new bool[constellation.stars.Length];
        lineShifts = Enumerable.Range(0, constellation.lines.Length).Select(ShiftOf).ToArray();
        foreach (Vector2Int line in constellation.lines)
        {
            Spawn(lineTemplate, lines);
            Spawn(lineGlowTemplate, lineGlows);
        }
        for (int i = 0; i < constellation.stars.Length; i++)
        {
            Spawn(haloTemplate, halos);
            Spawn(starTemplate, stars);
        }
        if (Stage >= CloudStage)
        {
            clouds.Gather();
        }
        else
        {
            clouds.Hide();
        }
        Place();
        ResetDrawing();
    }

    protected override void OnPieceChanged() => wordText.text = Piece;

    private void OnDisable()
    {
        if (!isSolved)
        {
            ResetDrawing();
        }
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (!IsPlaying || !IsLeft(eventData))
        {
            return;
        }

        Vector2 pointer = ToLocal(sky, eventData.position, eventData);
        int star = FindStar(pointer);
        if (star < 0)
        {
            return;
        }

        if (isResting && star == current)
        {
            isResting = false;
            lastPointer = pointer;
            MoveCursor(pointer);
            return;
        }

        ResetDrawing();
        current = star;
        lastPointer = pointer;
        Light(star);
        FindGuide();
        MoveCursor(pointer);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsLeft(eventData) || GameClock.IsPaused || current < 0 || isResting)
        {
            return;
        }

        // 빠르게 그어도 지나친 별을 놓치지 않도록 지난 위치부터 이어서 본다.
        Vector2 pointer = ToLocal(sky, eventData.position, eventData);
        int next = FindTouched(lastPointer, pointer);
        while (next >= 0)
        {
            Draw(next);
            if (current < 0)
            {
                return;
            }
            lastPointer = StarPosition(current);
            next = FindTouched(lastPointer, pointer);
        }
        lastPointer = pointer;
        MoveCursor(pointer);
    }

    public void OnPointerUp(PointerEventData eventData)
    {
        if (current < 0 || isResting || !IsLeft(eventData))
        {
            return;
        }
        if (Blessings.Has(BlessingKind.KeepDrawing))
        {
            isResting = true;
            cursorLine.gameObject.SetActive(false);
            return;
        }
        Fail();
    }

    private int FindStar(Vector2 pointer)
    {
        for (int i = 0; i < stars.Count; i++)
        {
            if (Vector2.Distance(StarPosition(i), pointer) <= ReachOf(i))
            {
                return i;
            }
        }
        return -1;
    }

    // 별에 닿은 것으로 보는 거리. 가까이 붙은 두 별에 한꺼번에 닿지 않도록 이웃한 별과의 거리의 절반보다 짧게 한다.
    private float ReachOf(int star)
    {
        float reach = touchRadius;
        for (int i = 0; i < stars.Count; i++)
        {
            if (i != star)
            {
                reach = Mathf.Min(reach, Vector2.Distance(StarPosition(i), StarPosition(star)) * NeighborRatio);
            }
        }
        return reach;
    }

    // 지금 별과 아직 잇지 않은 선으로 이어진 별 가운데 손끝이 지나간 것의 선 번호. 없으면 -1.
    private int FindTouched(Vector2 from, Vector2 to)
    {
        for (int i = 0; i < constellation.lines.Length; i++)
        {
            if (!isDrawn[i] && TryGetOtherEnd(i, current, out int star)
                && DistanceToSegment(StarPosition(star), from, to) <= ReachOf(star))
            {
                return i;
            }
        }
        return -1;
    }

    private void Draw(int line)
    {
        TryGetOtherEnd(line, current, out int star);
        isDrawn[line] = true;
        drawnCount++;
        flashes[line] = 1f;
        current = star;
        Light(star);

        if (drawnCount == lines.Count)
        {
            current = -1;
            isSolved = true;
            clouds.Clear();
            SageAudio.Play("star_draw_clear");
            cursorLine.gameObject.SetActive(false);
            for (int i = 0; i < lines.Count; i++)
            {
                RefreshLine(i);
            }
            StartCoroutine(TurnIntoWord());
        }
        else if (!HasNextLine())
        {
            Fail();
        }
        else
        {
            FindGuide();
        }
    }

    // 별이 많으면 길을 찾는 데 오래 걸리므로, 별을 이을 때마다 한 번만 찾는다.
    private void FindGuide()
    {
        guided = Blessings.Has(BlessingKind.StarGuide) ? FindNextStar(current, (bool[])isDrawn.Clone(), drawnCount) : -1;
    }

    private bool HasNextLine()
    {
        for (int i = 0; i < constellation.lines.Length; i++)
        {
            if (!isDrawn[i] && TryGetOtherEnd(i, current, out _))
            {
                return true;
            }
        }
        return false;
    }

    private bool TryGetOtherEnd(int line, int star, out int other)
    {
        Vector2Int ends = constellation.lines[line];
        other = ends.x == star ? ends.y : ends.x;
        return ends.x == star || ends.y == star;
    }

    private void Light(int star)
    {
        isLit[star] = true;
        stars[star].color = drawnColor;
        PlaySound(starSound, Mathf.Pow(2f, Scale[drawnCount % Scale.Length] / 12f));
        particles.Emit(stars[star].transform.position, linkSparks);
    }

    private void Fail()
    {
        current = -1;
        cursorLine.gameObject.SetActive(false);
        wrongLeft = WrongDuration;
        spring.Punch(-1.2f);
        PlaySound(wrongSound);
        ReportMistake();
    }

    private void ResetDrawing()
    {
        current = -1;
        isResting = false;
        drawnCount = 0;
        wrongLeft = 0f;
        cursorLine.gameObject.SetActive(false);
        Array.Clear(isDrawn, 0, isDrawn.Length);
        Array.Clear(isLit, 0, isLit.Length);
        Array.Clear(flashes, 0, flashes.Length);
        foreach (Image star in stars)
        {
            star.color = Color.white;
        }
    }

    private void Update()
    {
        if (isSolved)
        {
            if (IsFound)
            {
                ShowWord(1f);
            }
            return;
        }

        Place();
        for (int i = 0; i < stars.Count; i++)
        {
            float twinkle = Mathf.Sin(Time.time * 3f + i * 1.7f);
            stars[i].rectTransform.localScale = Vector3.one * (1f + 0.16f * twinkle);
            RefreshHalo(i, twinkle);
        }
        for (int i = 0; i < lines.Count; i++)
        {
            RefreshLine(i);
        }
        if (wrongLeft > 0f)
        {
            wrongLeft -= Time.deltaTime;
            if (wrongLeft <= 0f)
            {
                ResetDrawing();
            }
        }
    }

    // 별과 선을 제자리에 놓는다. 별이 움직이는 단계에서는 자리가 계속 바뀐다.
    private void Place()
    {
        for (int i = 0; i < stars.Count; i++)
        {
            halos[i].rectTransform.anchoredPosition = stars[i].rectTransform.anchoredPosition = StarPosition(i);
        }
        for (int i = 0; i < lines.Count; i++)
        {
            Vector2 from = StarPosition(constellation.lines[i].x);
            Vector2 to = StarPosition(constellation.lines[i].y);
            Vector2 shift = Vector2.Perpendicular((to - from).normalized) * lineShifts[i];
            from += shift;
            to += shift;
            Stretch(lines[i], from, to, LineWidth);
            Stretch(lineGlows[i], from, to, lineGlows[i].rectTransform.sizeDelta.y);
        }
        if (current >= 0 && !isResting)
        {
            MoveCursor(lastPointer);
        }
    }

    // 같은 두 별을 잇는 선끼리 겹치지 않도록 나란히 벌려 놓는다.
    private float ShiftOf(int line)
    {
        Vector2Int ends = constellation.lines[line];
        var twins = new List<int>();
        for (int i = 0; i < constellation.lines.Length; i++)
        {
            Vector2Int each = constellation.lines[i];
            if (each == ends || each.x == ends.y && each.y == ends.x)
            {
                twins.Add(i);
            }
        }
        float shift = (twins.IndexOf(line) - (twins.Count - 1) * 0.5f) * LineGap;
        // 거꾸로 적은 선은 옆 방향도 뒤집힌다.
        return ends.x < ends.y ? shift : -shift;
    }

    // 지금 별에서 이을 수 있는 별은 크게 숨 쉬듯 빛나, 다음에 갈 곳을 알려 준다.
    private void RefreshHalo(int star, float twinkle)
    {
        // 튜토리얼과 2단계에서는 처음 누를 별 하나를 크게 반짝여 알려 준다. 축복을 받으면 그뿐 아니라 끝까지 이을 수 있는 길만 알려 준다.
        bool isGuiding = Blessings.Has(BlessingKind.StarGuide);
        bool isStartHint = current < 0 && wrongLeft <= 0f && !isGuiding && (IsGuided || Stage == StartHintStage) && star == FirstStart();
        bool isNext = current < 0 ? isStartHint || isGuiding && wrongLeft <= 0f && CanStart(star)
            : isResting ? star == current
            : isGuiding ? star == guided
            : CanReach(star);
        float alpha = isNext ? NextHalo : isLit[star] ? LitHalo : RestingHalo;
        Color color = isLit[star] || isNext ? drawnColor : Color.white;
        // 튜토리얼에서 시간이 멈춰도 빛은 마저 바뀐다.
        color.a = Mathf.MoveTowards(halos[star].color.a, alpha * (1f + 0.2f * twinkle), Time.unscaledDeltaTime * 5f);
        halos[star].color = color;
        halos[star].rectTransform.localScale = Vector3.one * (isNext ? 1.25f + (isStartHint ? 0.45f : 0.15f) * twinkle : 1f);
    }

    private void RefreshLine(int line)
    {
        flashes[line] = Mathf.MoveTowards(flashes[line], 0f, Time.unscaledDeltaTime / FlashDuration);
        Color color = isDrawn[line] ? wrongLeft > 0f ? wrongColor : drawnColor : guideColor;
        lines[line].color = Color.Lerp(color, Color.white, flashes[line]);
        color.a = isDrawn[line] ? lineGlowAlpha * (1f + flashes[line]) : 0f;
        lineGlows[line].color = color;
    }

    // star에서 남은 선을 모두 이을 수 있는 길의 다음 별. 그런 길이 없으면 -1.
    private int FindNextStar(int star, bool[] drawn, int count)
    {
        for (int i = 0; i < drawn.Length; i++)
        {
            if (drawn[i] || !TryGetOtherEnd(i, star, out int other))
            {
                continue;
            }
            drawn[i] = true;
            bool isOpen = count + 1 == drawn.Length || FindNextStar(other, drawn, count + 1) >= 0;
            drawn[i] = false;
            if (isOpen)
            {
                return other;
            }
        }
        return -1;
    }

    // 한붓그리기는 이어진 선이 홀수 개인 별에서 시작해야 한다. 그런 별이 없으면 어디서 시작해도 된다.
    private bool CanStart(int star)
    {
        return IsOdd(star) || !Enumerable.Range(0, stars.Count).Any(IsOdd);
    }

    private int FirstStart() => Enumerable.Range(0, stars.Count).First(CanStart);

    private bool IsOdd(int star) => constellation.lines.Count(line => line.x == star || line.y == star) % 2 != 0;

    private bool CanReach(int star)
    {
        for (int i = 0; i < constellation.lines.Length; i++)
        {
            if (!isDrawn[i] && TryGetOtherEnd(i, current, out int other) && other == star)
            {
                return true;
            }
        }
        return false;
    }

    // 별자리의 선이 작은 별들로 흩어져 획을 따라 늘어서고, 별만으로 글자가 된다. wordText는 자리만 알려주고 보이지 않는다.
    private IEnumerator TurnIntoWord()
    {
        // 긴 글은 하늘을 벗어나지 않게 줄을 바꾸거나 줄인다. 획이 뭉개지지 않도록 별도 같은 비율로 줄인다.
        if (wordSize <= 0f)
        {
            wordSize = wordText.fontSize;
        }
        RoundText.FitBox(wordText, Piece, sky.rect.size - Vector2.one * WordMargin * 2f, wordSize);
        float shrink = wordText.fontSize / wordSize;
        List<Vector2> goals = GlyphSampler.TraceStrokes(wordText, starSpacing * shrink);
        var starts = new Vector2[goals.Count];
        var bends = new Vector2[goals.Count];
        var delays = new float[goals.Count];
        dustScales = new float[goals.Count];
        for (int i = 0; i < goals.Count; i++)
        {
            Vector2Int line = constellation.lines[i % constellation.lines.Length];
            starts[i] = Vector2.Lerp(StarPosition(line.x), StarPosition(line.y), Random.value);
            goals[i] = sky.InverseTransformPoint(wordText.transform.TransformPoint(goals[i]));
            bends[i] = Vector2.Lerp(starts[i], goals[i], 0.4f) + Random.insideUnitCircle * 130f;
            delays[i] = Random.Range(0f, 0.35f);
            Image dust = Spawn(starTemplate, dusts);
            dust.sprite = wordStar;
            dust.color = Color.Lerp(drawnColor, coolStarColor, Random.value * Random.value);
            dust.rectTransform.sizeDelta = Vector2.one * (wordStarSize * shrink);
            dustScales[i] = Random.Range(0.85f, 1.1f) * (i % BigStarStep == 0 ? BigStarScale : 1f);
            dust.rectTransform.localScale = Vector3.one * (dustScales[i] * GatheringScale);
            dust.rectTransform.anchoredPosition = starts[i];
        }

        for (float t = 0f; t < 1f; t += Time.deltaTime / gatherDuration)
        {
            Fade(lines, 1f - t * 2.5f);
            Fade(stars, 1f - t * 1.8f);
            Fade(halos, LitHalo * (1f - t * 1.8f));
            Fade(lineGlows, lineGlowAlpha * (2f - t * 5f));
            nameText.alpha = 1f - t * 2f;
            for (int i = 0; i < dusts.Count; i++)
            {
                float progress = Mathf.SmoothStep(0f, 1f, (t - delays[i]) / (1f - delays[i]));
                Vector2 first = Vector2.Lerp(starts[i], bends[i], progress);
                Vector2 second = Vector2.Lerp(bends[i], goals[i], progress);
                dusts[i].rectTransform.anchoredPosition = Vector2.Lerp(first, second, progress);
            }
            yield return null;
        }

        Fade(lines, 0f);
        Fade(stars, 0f);
        Fade(halos, 0f);
        Fade(lineGlows, 0f);
        nameText.alpha = 0f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / revealDuration)
        {
            ShowWord(t);
            yield return null;
        }
        ShowWord(1f);
        Complete();
    }

    // 획을 따라 늘어선 별들이 밤하늘의 별처럼 저마다 다른 때에 반짝인다. 획이 끊겨 보이지 않도록 조금만 어두워진다.
    private void ShowWord(float shown)
    {
        for (int i = 0; i < dusts.Count; i++)
        {
            float twinkle = Mathf.Sin(Time.time * (2.6f + i % 5 * 0.7f) + i * 2.4f) * shown;
            float bloom = Mathf.Lerp(GatheringScale, 1f, shown) + 0.5f * Mathf.Sin(shown * Mathf.PI);
            dusts[i].rectTransform.localScale = Vector3.one * (dustScales[i] * bloom * (1f + 0.14f * twinkle));
            Color color = dusts[i].color;
            color.a = 0.9f + 0.1f * twinkle;
            dusts[i].color = color;
        }
    }

    // 별이 움직이는 단계에서는 별마다 다르게 천천히 맴돈다.
    private Vector2 StarPosition(int star)
    {
        float time = Time.time * DriftSpeed;
        var drift = new Vector2(Mathf.Sin(time + star * 2.4f), Mathf.Cos(time * 0.8f + star * 1.7f));
        return ToSky(constellation.stars[star]) + drift * (Stage >= MovingStage ? driftDistance : 0f);
    }

    private Vector2 ToSky(Vector2 normalized) => Vector2.Scale(normalized, sky.rect.size * 0.5f);

    private void MoveCursor(Vector2 pointer)
    {
        cursorLine.gameObject.SetActive(true);
        Stretch(cursorLine, StarPosition(current), pointer, LineWidth);
    }

    private static Image Spawn(Image template, List<Image> list)
    {
        Image image = Instantiate(template, template.transform.parent);
        image.gameObject.SetActive(true);
        list.Add(image);
        return image;
    }

    private static void Clear(List<Image> images)
    {
        foreach (Image image in images)
        {
            Destroy(image.gameObject);
        }
        images.Clear();
    }

    private static void Stretch(Image line, Vector2 from, Vector2 to, float width)
    {
        Vector2 way = to - from;
        line.rectTransform.anchoredPosition = from;
        line.rectTransform.sizeDelta = new Vector2(way.magnitude, width);
        line.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(way.y, way.x) * Mathf.Rad2Deg);
    }

    private static void Fade(List<Image> images, float alpha)
    {
        foreach (Image image in images)
        {
            Color color = image.color;
            color.a = Mathf.Clamp01(alpha);
            image.color = color;
        }
    }

    private static float DistanceToSegment(Vector2 point, Vector2 from, Vector2 to)
    {
        Vector2 way = to - from;
        float ratio = way.sqrMagnitude > 0f ? Mathf.Clamp01(Vector2.Dot(point - from, way) / way.sqrMagnitude) : 0f;
        return Vector2.Distance(point, from + way * ratio);
    }
}
