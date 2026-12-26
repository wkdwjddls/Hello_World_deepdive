using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 망원경 컨닝. 창문 밖 밤하늘의 별자리를 한붓그리기로 이으면, 별들이 흩어졌다 모여 단어가 된다.
/// 손을 떼거나 더 이을 선이 없으면 처음부터 다시 그린다.
/// </summary>
public class TelescopeGame : CheatGame, IPointerDownHandler, IDragHandler, IPointerUpHandler
{
    private const float LineWidth = 7f;
    private const float WrongDuration = 0.45f;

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

    [Header("글자로 변하는 연출")]
    [SerializeField] private TMP_Text wordText;
    [Tooltip("글자를 이루는 별가루의 수")]
    [SerializeField, Min(1)] private int dustCount = 260;
    [SerializeField] private float dustSize = 12f;
    [Tooltip("별가루가 글자 자리로 날아가는 시간(초)")]
    [SerializeField, Min(0.1f)] private float gatherDuration = 1f;
    [Tooltip("글자가 또렷해지는 시간(초)")]
    [SerializeField, Min(0.1f)] private float revealDuration = 0.45f;

    private readonly List<Image> stars = new List<Image>();
    private readonly List<Image> lines = new List<Image>();
    private readonly List<Image> dusts = new List<Image>();
    private Constellation constellation;
    private bool[] isDrawn;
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
        isSolved = false;
        wordText.alpha = 0f;

        constellation = constellations[Random.Range(0, constellations.Length)];
        nameText.text = constellation.name;
        nameText.alpha = 1f;
        isDrawn = new bool[constellation.lines.Length];
        foreach (Vector2Int line in constellation.lines)
        {
            Image image = Spawn(lineTemplate, lines);
            Stretch(image, StarPosition(line.x), StarPosition(line.y));
        }
        for (int i = 0; i < constellation.stars.Length; i++)
        {
            Spawn(starTemplate, stars).rectTransform.anchoredPosition = StarPosition(i);
        }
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
        if (!IsPlaying)
        {
            return;
        }

        Vector2 pointer = ToLocal(sky, eventData.position, eventData);
        int star = Array.FindIndex(constellation.stars, each => Vector2.Distance(ToSky(each), pointer) <= touchRadius);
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
        if (GameClock.IsPaused || current < 0)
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
        if (current >= 0)
        {
            Fail();
        }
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
        lines[line].color = drawnColor;
        current = star;
        Light(star);

        if (drawnCount == lines.Count)
        {
            current = -1;
            isSolved = true;
            cursorLine.gameObject.SetActive(false);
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
        stars[star].color = drawnColor;
        particles.Emit(stars[star].transform.position, linkSparks);
    }

    private void Fail()
    {
        current = -1;
        cursorLine.gameObject.SetActive(false);
        wrongLeft = WrongDuration;
        for (int i = 0; i < lines.Count; i++)
        {
            if (isDrawn[i])
            {
                lines[i].color = wrongColor;
            }
        }
    }

    private void ResetDrawing()
    {
        current = -1;
        drawnCount = 0;
        wrongLeft = 0f;
        cursorLine.gameObject.SetActive(false);
        Array.Clear(isDrawn, 0, isDrawn.Length);
        foreach (Image line in lines)
        {
            line.color = guideColor;
        }
        foreach (Image star in stars)
        {
            star.color = Color.white;
        }
    }

    private void Update()
    {
        if (isSolved)
        {
            return;
        }

        for (int i = 0; i < stars.Count; i++)
        {
            stars[i].rectTransform.localScale = Vector3.one * (1f + 0.16f * Mathf.Sin(Time.time * 3f + i * 1.7f));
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

    // 별자리의 선이 별가루로 흩어져 획 위로 모이고, 그 자리에 글자가 또렷해진다.
    private IEnumerator TurnIntoWord()
    {
        List<Vector2> goals = GlyphSampler.Sample(wordText, dustCount);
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
            dust.color = drawnColor;
            dust.rectTransform.sizeDelta = Vector2.one * dustSize * Random.Range(0.8f, 1.3f);
            dust.rectTransform.anchoredPosition = starts[i];
        }

        for (float t = 0f; t < 1f; t += Time.deltaTime / gatherDuration)
        {
            Fade(lines, 1f - t * 2.5f);
            Fade(stars, 1f - t * 1.8f);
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
        nameText.alpha = 0f;
        for (float t = 0f; t < 1f; t += Time.deltaTime / revealDuration)
        {
            wordText.alpha = t;
            Fade(dusts, 1f - t);
            yield return null;
        }
        wordText.alpha = 1f;
        Fade(dusts, 0f);
        Complete();
    }

    private Vector2 StarPosition(int star) => ToSky(constellation.stars[star]);

    private Vector2 ToSky(Vector2 normalized) => Vector2.Scale(normalized, sky.rect.size * 0.5f);

    private void MoveCursor(Vector2 pointer)
    {
        cursorLine.gameObject.SetActive(true);
        Stretch(cursorLine, StarPosition(current), pointer);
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

    private static void Stretch(Image line, Vector2 from, Vector2 to)
    {
        Vector2 way = to - from;
        line.rectTransform.anchoredPosition = from;
        line.rectTransform.sizeDelta = new Vector2(way.magnitude, LineWidth);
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
