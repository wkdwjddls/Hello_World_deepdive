using System;
using System.Collections;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>
/// 고서. 페이지를 누르거나 마우스 휠을 굴려 책장을 넘기며 빛나는 글귀를 찾아 클릭한다. 글귀마다 조각을 하나씩 얻는다.
/// 손님이 보고 있어도 읽을 수 있지만, 그때 글귀를 클릭하면 의심을 산다. (CheatDesk)
/// </summary>
public class BookGame : CheatGame, IScrollHandler
{
    private const int PagesPerSpread = 2;

    // 넘기는 종이가 세워졌을 때 커지는 비율
    private const float SheetLift = 0.06f;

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
        public bool isTaken;
    }

    [Header("책 설정")]
    [Tooltip("전체 쪽수 (짝수)")]
    [SerializeField, Min(4)] private int pageCount = 30;
    [Tooltip("손님마다 나타나는 빛나는 글귀의 수. 한 쪽에 하나까지만 나타난다")]
    [SerializeField, Min(1)] private int phraseCount = 1;
    [Tooltip("한 장을 넘기는 데 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float flipDuration = 0.5f;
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
    private Color plainInk;
    private int spread;
    private bool isFlipping;
    private bool hasFlipped;

    // 책을 읽는 것만으로는 의심받지 않는다.
    public override bool IsHarmless => true;

    public override TutorialStep? Step
    {
        get
        {
            Phrase phrase = Array.Find(phrases, each => !each.isTaken);
            if (phrase == null || isFlipping)
            {
                return null;
            }

            int way = phrase.page / PagesPerSpread - spread;
            if (way == 0)
            {
                return TutorialStep.Box(1, phraseGuide, (RectTransform)phraseViews[phrase.page % PagesPerSpread].transform, 14f, 0.3f);
            }
            // 한 번 넘겨 보면 다음부터는 스스로 넘기게 둔다.
            return TutorialStep.Box(0, searchGuide, pages[way > 0 ? 1 : 0].rectTransform, 24f, hasFlipped ? searchReminder : 0.3f);
        }
    }

    private int PageCount => pageCount + Mathf.RoundToInt(Debuffs.Amount(DebuffKind.MorePages, 0f));
    private int LastSpread => PageCount / PagesPerSpread - 1;

    // 글자의 진하기 (1이면 또렷하다)
    private static float Clarity => Debuffs.Amount(DebuffKind.FaintText, 1f);

    private void Awake()
    {
        plainInk = pages[0].color;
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
        flippingSheet.gameObject.SetActive(false);
        ShowSpread();
    }

    protected override void OnPrepare()
    {
        spread = 0;
        hasFlipped = false;
        SetInk(plainInk);
        completeGlow.SetActive(false);
        // 책을 펼치자마자 보이지 않도록 첫 두 쪽은 피한다.
        phrases = Enumerable.Range(PagesPerSpread, PageCount - PagesPerSpread)
            .OrderBy(_ => Random.value)
            .Take(phraseCount)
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
        if (eventData.scrollDelta.y != 0f)
        {
            Flip(eventData.scrollDelta.y < 0f ? 1 : -1);
        }
    }

    private void Flip(int direction)
    {
        int next = spread + direction;
        if (isFlipping || next < 0 || next > LastSpread)
        {
            return;
        }
        StartCoroutine(FlipRoutine(next, direction));
    }

    // 넘기는 종이의 앞면에는 지금 쪽, 뒷면에는 다음 쪽이 보인다.
    private IEnumerator FlipRoutine(int next, int direction)
    {
        int leavingSide = direction > 0 ? 1 : 0;
        int arrivingSide = 1 - leavingSide;
        Sprite front = pages[leavingSide].sprite;
        spread = next;
        Sprite back = ScriptOf(PageAt(arrivingSide)).sprite;

        isFlipping = true;
        hasFlipped = true;
        SetClarity(sheetScript);
        ShowPage(leavingSide);
        RefreshButtons();
        spring.Punch(0.5f);
        particles.Emit(flippingSheet.position, pageDust);
        PlaySound(SageAudio.Clip("book_turning_paper_slowly", flipSound), Random.Range(0.92f, 1.08f));
        var sheetImage = flippingSheet.GetComponent<Image>();
        flippingSheet.gameObject.SetActive(true);
        for (float t = 0f; t < flipDuration; t += Time.deltaTime)
        {
            float width = Mathf.Cos(Mathf.SmoothStep(0f, 1f, t / flipDuration) * Mathf.PI) * direction;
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
        isFlipping = false;
        ShowPage(arrivingSide);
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
        SetClarity(pages[side]);
        pageNumbers[side].text = (page + 1).ToString();

        Phrase phrase = FindPhrase(side);
        if (phrase != null && !phrase.isTaken)
        {
            phraseViews[side].Show(pages[side].sprite, phrase.area, Clarity);
        }
        else
        {
            phraseViews[side].Hide();
        }
    }

    // 책장의 글자가 서서히 금빛으로 물든다.
    private IEnumerator Gild()
    {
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
            SetClarity(script);
        }
    }

    private static void SetClarity(Image script)
    {
        Color color = script.color;
        color.a = Clarity;
        script.color = color;
    }

    private int PageAt(int side) => spread * PagesPerSpread + side;

    private Script ScriptOf(int page) => scripts[page % scripts.Length];

    private Phrase FindPhrase(int side) => Array.Find(phrases, phrase => phrase.page == PageAt(side));

    private void OnPhraseClicked(BookPhrase view)
    {
        Phrase phrase = FindPhrase(Array.IndexOf(phraseViews, view));
        if (phrase == null || phrase.isTaken || !HasPiece)
        {
            return;
        }

        phrase.isTaken = true;
        view.FadeOut();
        particles.Emit(view.transform.position, phraseBurst);
        PlaySound(phraseSound);
        if (phrases.All(each => each.isTaken))
        {
            completeGlow.SetActive(true);
            StartCoroutine(Gild());
            Complete();
        }
        else
        {
            spring.Punch(1f);
            Collect();
        }
    }
}
