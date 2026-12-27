using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 고서. 페이지를 누르거나 마우스 휠을 굴려 책장을 넘기며 빛나는 글귀를 찾아 클릭한다. 글귀가 여럿이어도 하나만 찾으면 된다.
/// 글귀에 가까운 장일수록 종이 가장자리가 밝게 빛난다. 휠을 계속 굴리면 책장이 점점 빨리 넘어가서, 멈춰도 한두 장은 더 넘어간다.
/// 1단계에서는 책장이 비어 있고 빛나는 글귀만 보이지만, 2단계부터는 책장의 글자가 모두 보여 그 사이에서 찾아야 한다.
/// </summary>
public class BookGame : CheatGame, IScrollHandler
{
    private const int PagesPerSpread = 2;

    // 이 단계부터 책장의 글자가 보인다.
    private const int WrittenStage = 2;

    // 넘기는 종이가 세워졌을 때 커지는 비율
    private const float SheetLift = 0.06f;

    // 휠을 계속 굴릴 때 한 장마다 빨라지는 비율과, 휠을 멈춰도 더 넘어가는 장 수
    private const float RushRatio = 0.6f;
    private const int MaxQueued = 2;

    // 가장자리의 빛이 바뀌는 빠르기와 일렁이는 빠르기
    private const float TraceFade = 2.5f;
    private const float TracePulse = 2.4f;

    /// <summary>쪽에 그려진 글자와, 그 가운데 빛날 수 있는 글귀의 자리.</summary>
    [Serializable]
    private class Script
    {
        public Sprite sprite;
        [Tooltip("글귀의 자리. 그림의 왼쪽 아래가 (0, 0), 오른쪽 위가 (1, 1)이다")]
        public Rect[] phrases;
    }

    private class Phrase
    {
        public int page;
        public Rect area;
    }

    [Header("책 설정")]
    [Tooltip("전체 쪽수 (짝수)")]
    [SerializeField, Min(4)] private int pageCount = 30;
    [Tooltip("손님마다 나타나는 빛나는 글귀의 수. 한 쪽에 하나까지만 나타난다")]
    [SerializeField, Min(1)] private int phraseCount = 1;
    [Tooltip("한 장을 넘기는 데 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float flipDuration = 0.28f;
    [Tooltip("휠을 계속 굴려 가장 빨라졌을 때 한 장을 넘기는 데 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float rushDuration = 0.08f;
    [Tooltip("쪽마다 돌아가며 쓰는 글자 그림")]
    [SerializeField] private Script[] scripts;

    [Header("연결 (왼쪽, 오른쪽 순서)")]
    [SerializeField] private Image[] pages;
    [SerializeField] private TMP_Text[] pageNumbers;
    [SerializeField] private BookPhrase[] phraseViews;
    [Tooltip("왼쪽 페이지. 글귀가 아닌 곳을 누르면 이전 장으로 넘어간다")]
    [SerializeField] private Button previousButton;
    [Tooltip("오른쪽 페이지. 글귀가 아닌 곳을 누르면 다음 장으로 넘어간다")]
    [SerializeField] private Button nextButton;

    [Header("글귀에 가까울수록 밝아지는 가장자리")]
    [SerializeField] private Image[] traces;
    [Tooltip("글귀가 이만큼(장) 떨어져 있으면 빛나지 않는다")]
    [SerializeField, Min(1)] private int traceRange = 7;
    [Tooltip("글귀가 있는 장에서의 밝기")]
    [SerializeField, Range(0f, 1f)] private float traceStrength = 0.9f;

    [Header("넘어가는 종이")]
    [Tooltip("책등을 축으로 접히므로 Pivot X가 0이어야 한다")]
    [SerializeField] private RectTransform flippingSheet;
    [SerializeField] private Image sheetScript;
    [Tooltip("넘기는 종이가 세워졌을 때 어두워지는 색")]
    [SerializeField] private Color sheetShade = Color.gray;
    [Tooltip("책장을 넘길 때 날리는 먼지")]
    [SerializeField] private ParticleStyle pageDust;

    [Header("글귀를 얻었을 때")]
    [SerializeField] private ParticleStyle phraseBurst;

    [Header("모든 글귀를 얻었을 때")]
    [Tooltip("책장의 글자가 물드는 색")]
    [SerializeField] private Color gildedInk = Color.yellow;
    [Tooltip("글자가 다 물들 때까지 걸리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float gildDuration = 0.7f;
    [Tooltip("책 둘레의 빛과 떠오르는 금빛 가루")]
    [SerializeField] private GameObject completeGlow;

    [Header("고서의 소리")]
    [SerializeField] private AudioClip flipSound;
    [SerializeField] private AudioClip phraseSound;

    [Header("튜토리얼 안내")]
    [SerializeField] private string searchGuide = "이쪽을 누르거나 휠을 굴려, 빛나는 글귀가 나올 때까지 넘기세요";
    [SerializeField] private string phraseGuide = "빛나는 글귀를 클릭!";
    [Tooltip("책장을 넘기다가 이만큼(초) 멈춰 있으면 넘기는 방법을 다시 알려 준다")]
    [SerializeField, Min(0f)] private float searchReminder = 2f;

    private Phrase[] phrases = Array.Empty<Phrase>();
    // 책장에 쓰인 글자의 원래 색
    private Color? writtenInk;
    private int spread;
    private bool isFlipping;
    // 넘기는 동안 휠을 더 굴려 이어서 넘길 장 수 (뒤로 넘기면 음수)
    private int queued;
    private float trace;
    private bool hasFlipped;

    public override TutorialStep? Step
    {
        get
        {
            if (IsFound || isFlipping)
            {
                return null;
            }

            Phrase phrase = phrases[0];
            int way = phrase.page / PagesPerSpread - spread;
            if (way == 0)
            {
                return TutorialStep.Box(1, phraseGuide, (RectTransform)phraseViews[phrase.page % PagesPerSpread].transform, 14f, 0.3f);
            }
            // 한 번 넘겨 보면 다음부터는 스스로 넘기게 둔다.
            return TutorialStep.Box(0, searchGuide, pages[way > 0 ? 1 : 0].rectTransform, 24f, hasFlipped ? searchReminder : 0.3f);
        }
    }

    private Color PlainInk
    {
        get
        {
            // 책을 처음 펼치기 전에도 쓰이므로 Awake()에서 기억하지 않는다.
            writtenInk ??= pages[0].color;
            Color ink = writtenInk.Value;
            ink.a = Stage >= WrittenStage ? ink.a : 0f;
            return ink;
        }
    }

    private int PageCount => pageCount - Mathf.RoundToInt(Blessings.Amount(BlessingKind.FewerPages, 0f));
    private int LastSpread => PageCount / PagesPerSpread - 1;
    private int PhraseCount => phraseCount + Mathf.RoundToInt(Blessings.Amount(BlessingKind.ExtraPhrase, 0f));

    private void Awake()
    {
        previousButton.onClick.AddListener(() => Flip(-1));
        nextButton.onClick.AddListener(() => Flip(1));
        foreach (BookPhrase view in phraseViews)
        {
            view.Clicked += OnPhraseClicked;
        }
    }

    // 넘기는 도중에 내려놓으면 코루틴이 멈추므로 넘긴 상태로 마무리한다.
    private void OnDisable()
    {
        isFlipping = false;
        queued = 0;
        flippingSheet.gameObject.SetActive(false);
        ShowSpread();
    }

    protected override void OnPrepare()
    {
        spread = 0;
        hasFlipped = false;
        SetInk(PlainInk);
        completeGlow.SetActive(false);
        // 책을 펼치자마자 보이지 않도록 첫 두 쪽은 피한다.
        phrases = Enumerable.Range(PagesPerSpread, PageCount - PagesPerSpread)
            .OrderBy(_ => Random.value)
            .Take(PhraseCount)
            .Select(CreatePhrase)
            .ToArray();
        ShowSpread();
    }

    private Phrase CreatePhrase(int page)
    {
        Rect[] areas = ScriptOf(page).phrases;
        return new Phrase { page = page, area = areas[Random.Range(0, areas.Length)] };
    }

    public void OnScroll(PointerEventData eventData)
    {
        if (eventData.scrollDelta.y == 0f)
        {
            return;
        }

        int direction = eventData.scrollDelta.y < 0f ? 1 : -1;
        if (isFlipping)
        {
            // 반대로 굴리면 이어서 넘기려던 것을 멈추고 되돌아간다.
            queued = queued * direction < 0 ? direction : Mathf.Clamp(queued + direction, -MaxQueued, MaxQueued);
        }
        else
        {
            Flip(direction);
        }
    }

    private bool CanFlip(int direction) => spread + direction >= 0 && spread + direction <= LastSpread;

    private void Flip(int direction)
    {
        if (!isFlipping && CanFlip(direction))
        {
            StartCoroutine(FlipRoutine(direction));
        }
    }

    private IEnumerator FlipRoutine(int direction)
    {
        isFlipping = true;
        hasFlipped = true;
        yield return TurnPage(direction, flipDuration);
        float duration = flipDuration;
        while (queued != 0 && !IsFound)
        {
            int next = Math.Sign(queued);
            if (!CanFlip(next))
            {
                break;
            }
            queued -= next;
            duration = next == direction ? Mathf.Max(rushDuration, duration * RushRatio) : flipDuration;
            direction = next;
            yield return TurnPage(direction, duration);
        }
        queued = 0;
        isFlipping = false;
    }

    // 넘기는 종이의 앞면에는 지금 쪽, 뒷면에는 다음 쪽이 보인다.
    private IEnumerator TurnPage(int direction, float duration)
    {
        int leavingSide = direction > 0 ? 1 : 0;
        int arrivingSide = 1 - leavingSide;
        Sprite front = pages[leavingSide].sprite;
        spread += direction;
        Sprite back = ScriptOf(PageAt(arrivingSide)).sprite;

        ShowPage(leavingSide);
        RefreshButtons();
        spring.Punch(0.5f);
        particles.Emit(flippingSheet.position, pageDust);
        PlaySound(SageAudio.Clip("book_turning_paper_slowly", flipSound), Random.Range(0.92f, 1.08f));
        var sheetImage = flippingSheet.GetComponent<Image>();
        flippingSheet.gameObject.SetActive(true);
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float width = Mathf.Cos(Mathf.SmoothStep(0f, 1f, t / duration) * Mathf.PI) * direction;
            // 세워질수록 앞으로 들려 조금 커 보이고 그늘이 진다.
            float lift = 1f - Mathf.Abs(width);
            flippingSheet.localScale = new Vector3(width, 1f + lift * SheetLift, 1f);
            sheetImage.color = Color.Lerp(Color.white, sheetShade, lift);
            // 왼쪽으로 넘어간 종이는 좌우가 뒤집히므로 글자를 다시 뒤집어 바로 보이게 한다.
            sheetScript.sprite = width * direction > 0f ? front : back;
            sheetScript.rectTransform.localScale = new Vector3(width < 0f ? -1f : 1f, 1f, 1f);
            yield return null;
        }
        flippingSheet.gameObject.SetActive(false);
        ShowPage(arrivingSide);
    }

    private void Update()
    {
        trace = Mathf.MoveTowards(trace, IsFound ? 0f : Closeness(), TraceFade * Time.deltaTime);
        float pulse = 0.88f + 0.12f * Mathf.Sin(Time.time * TracePulse);
        foreach (Image edge in traces)
        {
            Color color = edge.color;
            color.a = trace * traceStrength * pulse;
            edge.color = color;
        }
    }

    // 가장 가까운 글귀까지 남은 장 수에 따라 0(멀다) ~ 1(지금 펼친 장에 있다)
    private float Closeness()
    {
        int distance = phrases.Min(phrase => Mathf.Abs(phrase.page / PagesPerSpread - spread));
        return Mathf.Clamp01(1f - (float)distance / traceRange);
    }

    private void ShowSpread()
    {
        for (int side = 0; side < PagesPerSpread; side++)
        {
            ShowPage(side);
        }
        RefreshButtons();
    }

    private void RefreshButtons()
    {
        previousButton.interactable = spread > 0;
        nextButton.interactable = spread < LastSpread;
    }

    private void ShowPage(int side)
    {
        int page = PageAt(side);
        pages[side].sprite = ScriptOf(page).sprite;
        pageNumbers[side].text = (page + 1).ToString();

        Phrase phrase = FindPhrase(side);
        if (phrase != null && !IsFound)
        {
            phraseViews[side].Show(pages[side].sprite, phrase.area);
        }
        else
        {
            phraseViews[side].Hide();
        }
    }

    // 책장의 글자가 서서히 금빛으로 물든다.
    private IEnumerator Gild()
    {
        Color plainInk = PlainInk;
        for (float t = 0f; t < gildDuration; t += Time.deltaTime)
        {
            SetInk(Color.Lerp(plainInk, gildedInk, Mathf.SmoothStep(0f, 1f, t / gildDuration)));
            yield return null;
        }
        SetInk(gildedInk);
    }

    private void SetInk(Color ink)
    {
        foreach (Image script in pages.Append(sheetScript))
        {
            script.color = ink;
        }
    }

    private int PageAt(int side) => spread * PagesPerSpread + side;

    private Script ScriptOf(int page) => scripts[page % scripts.Length];

    private Phrase FindPhrase(int side) => Array.Find(phrases, phrase => phrase.page == PageAt(side));

    private void OnPhraseClicked(BookPhrase view)
    {
        if (IsFound)
        {
            return;
        }

        // 옆 쪽에 다른 글귀가 있으면 함께 사라진다.
        foreach (BookPhrase each in phraseViews)
        {
            each.FadeOut();
        }
        particles.Emit(view.transform.position, phraseBurst);
        PlaySound(phraseSound);
        completeGlow.SetActive(true);
        StartCoroutine(Gild());
        Complete();
    }
}
