using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 망원경 컨닝. 창문 밖 밤하늘의 별자리를 한붓그리기로 이으면, 별들이 흩어졌다 모여 단어 모양의 별자리가 된다.
/// 손을 떼거나 더 이을 선이 없으면 처음부터 다시 그린다.
/// </summary>
public class TelescopeGame : CheatGame, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float LineWidth = 7f;
    private const float WrongDuration = 0.45f;
    private const float FlashDuration = 0.35f;

    // 저주에 걸린 별이 맴도는 빠르기
    private const float DriftSpeed = 1.3f;

    // 별빛의 진하기: 가만히 있을 때, 이어진 별, 지금 별에서 이을 수 있는 별
    private const float RestingHalo = 0.16f;
    private const float LitHalo = 0.42f;
    private const float NextHalo = 0.75f;

    // 글자를 이루는 별은 몇 개마다 하나씩 크게 빛나고, 가까운 것끼리 가는 선으로 이어진다.
    private const int BigStarStep = 7;
    private const float BigStarScale = 2.6f;
    private const float LinkWidth = 2f;
    private const float LinkAlpha = 0.5f;
    private const float WordHaloSize = 40f;
    private const float WordHaloAlpha = 0.22f;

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

    [SerializeField] private Constellation[] constellations;
    [Tooltip("별이 많아지는 저주에 걸렸을 때 대신 나오는 별자리")]
    [SerializeField] private Constellation[] largeConstellations;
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
    [Tooltip("한 글자를 이루는 별의 수")]
    [SerializeField, Min(1)] private int starsPerLetter = 85;
    [Tooltip("별들 뒤로 비치는 글자의 진하기. 별만으로 읽기 어렵지 않게 돕는다")]
    [SerializeField, Range(0f, 1f)] private float wordGlow = 0.2f;
    [Tooltip("글자를 이루는 별빛의 두 번째 색. 별마다 두 색 사이에서 정해진다")]
    [SerializeField] private Color coolStarColor = new Color(0.78f, 0.87f, 1f);
    [Tooltip("글자를 이루는 큰 별끼리 잇는 거리")]
    [SerializeField, Min(0f)] private float linkDistance = 22f;
    [SerializeField] private float dustSize = 12f;
    [Tooltip("별들이 글자 자리로 날아가는 시간(초)")]
    [SerializeField, Min(0.1f)] private float gatherDuration = 1f;
    [Tooltip("별들이 이어지고 글자가 비쳐 보이는 시간(초)")]
    [SerializeField, Min(0.1f)] private float revealDuration = 0.45f;

    private readonly List<Image> stars = new List<Image>();
    private readonly List<Image> lines = new List<Image>();
    private readonly List<Image> dusts = new List<Image>();
    private readonly List<Image> halos = new List<Image>();
    private readonly List<Image> lineGlows = new List<Image>();
    // 글자가 된 별자리의 큰 별 뒤의 빛과, 별을 잇는 선
    private readonly List<Image> wordHalos = new List<Image>();
    private readonly List<Image> wordLinks = new List<Image>();
    private Constellation constellation;
    private bool[] isDrawn;
    private bool[] isLit;
    // 방금 이은 선이 번쩍이는 정도 (1에서 0으로)
    private float[] flashes;
    private int drawnCount;
    private int current = -1;
    private Vector2 lastPointer;
    private float wrongLeft;
    private bool isSolved;

    // 별자리를 완성한 뒤 글자로 변하는 동안에는 이미 답을 얻은 것으로 본다.
    public override bool IsPlaying => base.IsPlaying && !isSolved;

    protected override void OnPrepare()
    {
        Clear(stars);
        Clear(lines);
        Clear(dusts);
        Clear(halos);
        Clear(lineGlows);
        Clear(wordHalos);
        Clear(wordLinks);
        isSolved = false;
        wordText.alpha = 0f;

        Constellation[] choices = Debuffs.Has(DebuffKind.MoreStars) ? largeConstellations : constellations;
        constellation = choices[Random.Range(0, choices.Length)];
        nameText.text = constellation.name;
        nameText.alpha = 1f;
        isDrawn = new bool[constellation.lines.Length];
        flashes = new float[constellation.lines.Length];
        isLit = new bool[constellation.stars.Length];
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

        ResetDrawing();
        current = star;
        lastPointer = pointer;
        Light(star);
        MoveCursor(pointer);
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsLeft(eventData) || GameClock.IsPaused || current < 0)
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
        if (current >= 0 && IsLeft(eventData))
        {
            Fail();
        }
    }

    private int FindStar(Vector2 pointer)
    {
        for (int i = 0; i < stars.Count; i++)
        {
            if (Vector2.Distance(StarPosition(i), pointer) <= touchRadius)
            {
                return i;
            }
        }
        return -1;
    }

    // 지금 별과 아직 잇지 않은 선으로 이어진 별 가운데 손끝이 지나간 것의 선 번호. 없으면 -1.
    private int FindTouched(Vector2 from, Vector2 to)
    {
        for (int i = 0; i < constellation.lines.Length; i++)
        {
            if (!isDrawn[i] && TryGetOtherEnd(i, current, out int star)
                && DistanceToSegment(StarPosition(star), from, to) <= touchRadius)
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
    }

    private void ResetDrawing()
    {
        current = -1;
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
            TwinkleWord();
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

    // 별과 선을 제자리에 놓는다. 별이 움직이는 저주에 걸리면 자리가 계속 바뀐다.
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
            Stretch(lines[i], from, to, LineWidth);
            Stretch(lineGlows[i], from, to, lineGlows[i].rectTransform.sizeDelta.y);
        }
        if (current >= 0)
        {
            MoveCursor(lastPointer);
        }
    }

    // 지금 별에서 이을 수 있는 별은 크게 숨 쉬듯 빛나, 다음에 갈 곳을 알려 준다.
    private void RefreshHalo(int star, float twinkle)
    {
        bool isNext = current >= 0 && CanReach(star);
        float alpha = isNext ? NextHalo : isLit[star] ? LitHalo : RestingHalo;
        Color color = isLit[star] || isNext ? drawnColor : Color.white;
        color.a = Mathf.MoveTowards(halos[star].color.a, alpha * (1f + 0.2f * twinkle), Time.deltaTime * 5f);
        halos[star].color = color;
        halos[star].rectTransform.localScale = Vector3.one * (isNext ? 1.25f + 0.15f * twinkle : 1f);
    }

    private void RefreshLine(int line)
    {
        flashes[line] = Mathf.MoveTowards(flashes[line], 0f, Time.deltaTime / FlashDuration);
        Color color = isDrawn[line] ? wrongLeft > 0f ? wrongColor : drawnColor : guideColor;
        lines[line].color = Color.Lerp(color, Color.white, flashes[line]);
        color.a = isDrawn[line] ? lineGlowAlpha * (1f + flashes[line]) : 0f;
        lineGlows[line].color = color;
    }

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

    // 별자리의 선이 작은 별들로 흩어져 획 위로 모이고, 큰 별끼리 이어져 글자 모양의 별자리가 된다.
    private IEnumerator TurnIntoWord()
    {
        List<Vector2> goals = GlyphSampler.Sample(wordText, starsPerLetter * wordText.text.Length);
        var starts = new Vector2[goals.Count];
        var bends = new Vector2[goals.Count];
        var delays = new float[goals.Count];
        for (int i = 0; i < goals.Count; i++)
        {
            Vector2Int line = constellation.lines[i % constellation.lines.Length];
            starts[i] = Vector2.Lerp(StarPosition(line.x), StarPosition(line.y), Random.value);
            goals[i] = sky.InverseTransformPoint(wordText.transform.TransformPoint(goals[i]));
            bends[i] = Vector2.Lerp(starts[i], goals[i], 0.4f) + Random.insideUnitCircle * 130f;
            delays[i] = Random.Range(0f, 0.35f);
            Image dust = Spawn(starTemplate, dusts);
            dust.color = Color.Lerp(drawnColor, coolStarColor, Random.value);
            dust.rectTransform.sizeDelta = Vector2.one * dustSize * Random.Range(0.8f, 1.7f);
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
        LinkBigStars(goals);
        for (float t = 0f; t < 1f; t += Time.deltaTime / revealDuration)
        {
            ShowWord(t);
            yield return null;
        }
        ShowWord(1f);
        Complete();
    }

    private void LinkBigStars(List<Vector2> goals)
    {
        for (int i = 0; i < goals.Count; i += BigStarStep)
        {
            Image halo = Spawn(haloTemplate, wordHalos);
            halo.rectTransform.anchoredPosition = goals[i];
            halo.rectTransform.sizeDelta = Vector2.one * WordHaloSize;
            for (int j = i + BigStarStep; j < goals.Count; j += BigStarStep)
            {
                if (Vector2.Distance(goals[i], goals[j]) <= linkDistance)
                {
                    Stretch(Spawn(lineTemplate, wordLinks), goals[i], goals[j], LinkWidth);
                }
            }
        }
    }

    private void ShowWord(float shown)
    {
        wordText.alpha = wordGlow * shown;
        for (int i = 0; i < dusts.Count; i += BigStarStep)
        {
            dusts[i].rectTransform.sizeDelta = Vector2.one * (dustSize * Mathf.Lerp(1f, BigStarScale, shown));
        }
        SetGlow(wordHalos, WordHaloAlpha * shown);
        SetGlow(wordLinks, LinkAlpha * shown);
    }

    private void SetGlow(List<Image> images, float alpha)
    {
        foreach (Image image in images)
        {
            Color color = drawnColor;
            color.a = alpha;
            image.color = color;
        }
    }

    // 글자를 이루는 별들도 밤하늘의 별처럼 저마다 다른 때에 반짝인다.
    private void TwinkleWord()
    {
        for (int i = 0; i < dusts.Count; i++)
        {
            float twinkle = Mathf.Sin(Time.time * (3f + i % 5 * 0.7f) + i * 2.4f);
            dusts[i].rectTransform.localScale = Vector3.one * (1f + 0.3f * twinkle);
            Color color = dusts[i].color;
            color.a = 0.8f + 0.2f * twinkle;
            dusts[i].color = color;
        }
    }

    // 저주의 세기는 별이 제자리에서 벗어나는 거리다. 별마다 다르게 천천히 맴돈다.
    private Vector2 StarPosition(int star)
    {
        float time = Time.time * DriftSpeed;
        var drift = new Vector2(Mathf.Sin(time + star * 2.4f), Mathf.Cos(time * 0.8f + star * 1.7f));
        return ToSky(constellation.stars[star]) + drift * Debuffs.Amount(DebuffKind.DriftingStars, 0f);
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
