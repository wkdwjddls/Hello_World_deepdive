using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 책상 위 컨닝 도구들을 관리한다. 도구를 누르면 화면 아래에 크게 나타나고, 빈 곳을 누르거나 화면 어디서든 우클릭하거나, 스페이스바를 누르면 내려놓는다. 질문이 바뀌면 대답 조각을 섞어 컨닝마다 숨기고,
/// 찾은 조각은 문장 조합(SentencePuzzle)으로 넘긴다. 방문 데이터가 있으면 지정한 두 도구에만 조각을 묶어 배분한다.
/// </summary>
public class CheatDesk : MonoBehaviour
{
    /// <summary>책상 위의 물건과, 눌렀을 때 눈앞에 나타나는 컨닝.</summary>
    [Serializable]
    private class Cheat
    {
        public Button button;
        public CheatGame game;
        public DeskItemMotion motion;
        [Tooltip("손님이 졸고 있는 동안 쓸 수 없는지 여부")]
        public bool blockedWhileSleepy;
    }

    [SerializeField] private Cheat[] cheats;
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private SentencePuzzle puzzle;
    [SerializeField] private SuspicionBar suspicion;

    [Header("눈앞에 나타나는 물건")]
    [SerializeField] private GameObject window;
    [Tooltip("물건이 책상에서 눈앞으로 날아오는 연출")]
    [SerializeField] private UiEntrance entrance;
    [Tooltip("2단계부터, 집은 물건이 몇 단계인지와 달라진 점을 보여준다")]
    [SerializeField] private StageBanner banner;
    [Tooltip("물건 뒤의 빈 곳. 누르면 물건을 내려놓는다")]
    [SerializeField] private Button closeButton;
    [Tooltip("물건이 눈앞에 있는 동안 숨길 것들")]
    [SerializeField] private CanvasGroup[] hiddenWhileOpen;
    [Tooltip("조각을 찾은 뒤 물건을 저절로 내려놓기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float closeDelay = 1f;
    [Tooltip("축복으로 거저 얻는 조각이, 손님이 질문한 뒤 떠오르기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float giftDelay = 0.8f;

    [Header("책상 위 물건")]
    [Tooltip("더 찾을 조각이 없는 물건의 색")]
    [SerializeField] private Color foundColor = Color.gray;
    [Tooltip("손님이 졸고 있어 잠시 쓸 수 없는 물건의 색")]
    [SerializeField] private Color blockedColor = Color.gray;

    // 아직 찾지 못한 조각
    private readonly List<string> remaining = new List<string>();
    // 얻었지만 물건을 내려놓기 전이라 아직 떠오르지 않은 조각
    private readonly List<FloatingPiece> waiting = new List<FloatingPiece>();
    private readonly Dictionary<CheatGame,List<string>> bundles = new Dictionary<CheatGame,List<string>>();
    private DialogueTable.Visit visit;
    [Header("미조사 키워드")]
    [SerializeField] private Vector2 keywordOffset = new Vector2(56f, 178f);
    [SerializeField, Range(240f, 440f)] private float keywordWidth = 344f;
    private RectTransform keywordPanel;
    private readonly TMPro.TextMeshProUGUI[] keywordLabels = new TMPro.TextMeshProUGUI[2];
    private readonly bool[] researched = new bool[2];
    private readonly int[] totals = new int[2];
    private readonly int[] collected = new int[2];
    private readonly RectTransform[] fillMasks = new RectTransform[2];
    private readonly TMPro.TextMeshProUGUI[] fillLabels = new TMPro.TextMeshProUGUI[2];
    [SerializeField] private Color researchedColor = new Color32(15, 100, 83, 255);
    private int openSerial;
    private bool questionShown;
    private TMPro.TextMeshProUGUI notice;
    private Coroutine noticeTimer;

    private static string Tool(CheatGame game)
    {
        if (game is BookGame) return "고서";
        if (game is TelescopeGame) return "별자리";
        if (game is GlobeGame) return "지구본";
        if (game is CandleGame) return "촛불";
        if (game is CrystalBallGame) return "수정구슬";
        return "";
    }

    // 말풍선과 분리해 대화 중이나 도구를 집은 동안에도 남겨 둔다.
    private void BuildKeywordPanel()
    {
        var canvas = display.SpeechBubble.GetComponentInParent<Canvas>(true);
        if (!canvas) return;
        Transform root = canvas.rootCanvas.transform;
        var sample = display.SpeechBubble.GetComponentInChildren<TMPro.TMP_Text>(true);
        keywordPanel = new GameObject("ResearchKeywords", typeof(RectTransform), typeof(CanvasGroup))
            .GetComponent<RectTransform>();
        keywordPanel.SetParent(root, false);
        keywordPanel.gameObject.SetActive(false);
        var overlay = root.Find("Tutorial");
        if (overlay == null) overlay = root.Find("PauseMenu");
        if (overlay != null) keywordPanel.SetSiblingIndex(overlay.GetSiblingIndex());
        keywordPanel.anchorMin = keywordPanel.anchorMax = keywordPanel.pivot = new Vector2(0f, 1f);
        keywordPanel.anchoredPosition = new Vector2(keywordOffset.x, -keywordOffset.y);
        var group = keywordPanel.GetComponent<CanvasGroup>();
        group.blocksRaycasts = false;
        group.interactable = false;
        Texture2D paper = Resources.Load<Texture2D>("SageParchment");
        float height = keywordWidth * (paper ? (float)paper.height / paper.width : 222f / 818f);
        keywordPanel.sizeDelta = new Vector2(keywordWidth, height * 2f + 4f);
        for (int i = 0; i < keywordLabels.Length; i++)
        {
            var bg = new GameObject("Clue" + (i + 1), typeof(RectTransform), typeof(RawImage)).GetComponent<RawImage>();
            var r = bg.rectTransform;
            r.SetParent(keywordPanel, false);
            r.anchorMin = r.anchorMax = r.pivot = new Vector2(0f, 1f);
            r.sizeDelta = new Vector2(keywordWidth, height);
            r.anchoredPosition = new Vector2(0f, -i * (height + 4f));
            bg.texture = paper;
            if (!paper) bg.color = new Color32(207, 208, 190, 255);
            bg.raycastTarget = false;
            var label = new GameObject("Keyword", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI))
                .GetComponent<TMPro.TextMeshProUGUI>();
            label.transform.SetParent(r, false);
            label.rectTransform.anchorMin = new Vector2(.08f, .19f);
            label.rectTransform.anchorMax = new Vector2(.92f, .75f);
            label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
            if (sample && sample.font) label.font = sample.font;
            label.color = new Color32(139, 44, 22, 255);
            label.alignment = TMPro.TextAlignmentOptions.Center;
            label.enableAutoSizing = true;
            label.fontSizeMin = 12f;
            label.fontSizeMax = 30f;
            label.richText = false;
            label.raycastTarget = false;
            keywordLabels[i] = label;
            // 같은 글자를 겹쳐 놓고, 위쪽 글자만 왼쪽부터 보여 준다.
            var mask = new GameObject("ProgressClip", typeof(RectTransform), typeof(RectMask2D))
                .GetComponent<RectTransform>();
            mask.SetParent(label.rectTransform, false);
            mask.anchorMin = Vector2.zero;
            mask.anchorMax = Vector2.up;
            mask.pivot = new Vector2(0f, .5f);
            mask.anchoredPosition = mask.sizeDelta = Vector2.zero;
            fillMasks[i] = mask;
            var fill = new GameObject("ProgressText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI))
                .GetComponent<TMPro.TextMeshProUGUI>();
            fill.rectTransform.SetParent(mask, false);
            fill.rectTransform.anchorMin = Vector2.zero;
            fill.rectTransform.anchorMax = Vector2.up;
            fill.rectTransform.pivot = new Vector2(0f, .5f);
            fill.rectTransform.anchoredPosition = Vector2.zero;
            fill.font = label.font;
            fill.color = researchedColor;
            fill.alignment = label.alignment;
            fill.enableAutoSizing = true;
            fill.fontSizeMin = label.fontSizeMin;
            fill.fontSizeMax = label.fontSizeMax;
            fill.richText = fill.raycastTarget = false;
            fillLabels[i] = fill;
            mask.gameObject.SetActive(false);
        }
    }

    private IEnumerator ShowAfterQuestion(Target guest)
    {
        yield return null;
        while (display.IsTyping && display.SpeechBubble.gameObject.activeInHierarchy)
            yield return null;
        if (!isUsable || target != guest || visit == null) yield break;
        questionShown = true;
        RefreshKeywords();
    }

    private void RefreshKeywords()
    {
        if (!questionShown || visit == null || !isUsable)
        {
            if (keywordPanel) keywordPanel.gameObject.SetActive(false);
            return;
        }
        if (!keywordPanel) BuildKeywordPanel();
        if (!keywordPanel || keywordPanel.gameObject.activeSelf) return;

        keywordPanel.gameObject.SetActive(true);
        for (int i = 0; i < keywordLabels.Length; i++)
        {
            var label = keywordLabels[i];
            var card = (RectTransform)label.transform.parent;
            card.gameObject.SetActive(!researched[i]);
            if (researched[i]) continue;
            label.text = visit.Keywords[i];
            UpdateInk(i);
            float y = i == 0 || researched[0] ? 0f : -card.sizeDelta.y - 4f;
            card.anchoredPosition = new Vector2(-keywordOffset.x - card.sizeDelta.x - 16f, y);
            StartCoroutine(AnimateKeyword(i, card));
        }
        HideEmptyKeywordPanel();
    }

    private void UpdateInk(int index)
    {
        if (!keywordPanel || !keywordPanel.gameObject.activeSelf) return;
        var label = keywordLabels[index];
        var mask = fillMasks[index];
        bool partialProgress = collected[index] > 0 && !researched[index];
        mask.gameObject.SetActive(partialProgress);
        label.color = researched[index] ? researchedColor : (Color)new Color32(139, 44, 22, 255);
        if (!partialProgress) return;

        label.ForceMeshUpdate();
        var fill = fillLabels[index];
        fill.text = label.text;
        float width = label.rectTransform.rect.width;
        fill.rectTransform.sizeDelta = new Vector2(width, 0f);
        // 양쪽 빈 여백을 제외한 실제 글자 폭 기준으로 분할한다.
        Bounds bounds = label.textBounds;
        float left = bounds.min.x - label.rectTransform.rect.xMin;
        float ratio = (float)collected[index] / totals[index];
        float edge = bounds.size.x > 0f ? left + bounds.size.x * ratio : width * ratio;
        mask.sizeDelta = new Vector2(Mathf.Clamp(edge, 0f, width), 0f);
    }

    private void RecordPiece(CheatGame game, string piece, int left)
    {
        int src = Array.IndexOf(visit.Tools, Tool(game));
        remaining.Remove(piece);
        collected[src] = totals[src] - left;
        researched[src] = left == 0;
        UpdateInk(src);
        if (researched[src]) Notify(visit.Hints[src]);
    }

    private void HideEmptyKeywordPanel()
    {
        foreach (var label in keywordLabels)
            if (label.transform.parent.gameObject.activeSelf) return;
        keywordPanel.gameObject.SetActive(false);
    }

    // 각 양피지가 자신의 조사 결과를 기다린다. 손님 전환 및 판정 시 StopAllCoroutines로 정리된다.
    private IEnumerator AnimateKeyword(int index, RectTransform card)
    {
        Vector2 from = card.anchoredPosition;
        Vector2 home = new Vector2(0f, from.y);
        yield return MoveKeyword(card, home, .34f);
        while (!researched[index])
        {
            // 위쪽 양피지가 화면을 벗어난 뒤에만 빈자리를 채운다.
            if (index == 1 && card.anchoredPosition.y < 0f &&
                !keywordLabels[0].transform.parent.gameObject.activeSelf)
                yield return MoveKeyword(card, Vector2.zero, .16f);
            else
                yield return null;
        }

        card.SetAsLastSibling();
        yield return MoveKeyword(card, card.anchoredPosition + Vector2.down * 16f, .13f);
        float above = keywordOffset.y + card.sizeDelta.y + 16f;
        yield return MoveKeyword(card, new Vector2(0f, above), .31f, true);
        card.gameObject.SetActive(false);
        HideEmptyKeywordPanel();
    }

    private static IEnumerator MoveKeyword(RectTransform card, Vector2 end, float duration, bool accelerate = false)
    {
        Vector2 start = card.anchoredPosition;
        float elapsed = 0f;
        while (elapsed < duration)
        {
            yield return null;
            if (GameClock.IsPaused) continue;
            elapsed += Time.deltaTime;
            float t = Mathf.Clamp01(elapsed / duration);
            float eased = accelerate ? t * t : 1f - (1f - t) * (1f - t) * (1f - t);
            card.anchoredPosition = Vector2.Lerp(start, end, eased);
        }
        card.anchoredPosition = end;
    }

    private void Notify(string line)
    {
        if (notice == null)
        {
            var canvas = display.SpeechBubble.GetComponentInParent<Canvas>(true);
            var sample = display.SpeechBubble.GetComponentInChildren<TMPro.TMP_Text>(true);
            if (!canvas || !sample) return;
            var panel = new GameObject("ResearchHint", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
            panel.transform.SetParent(canvas.rootCanvas.transform, false);
            panel.color = new Color(0.13f,0.08f,0.04f,0.94f);
            panel.raycastTarget = false;
            var rect = panel.rectTransform;
            rect.anchorMin = new Vector2(.21f,.87f);
            rect.anchorMax = new Vector2(.79f,.97f);
            rect.offsetMin = rect.offsetMax = Vector2.zero;
            notice = new GameObject("HintText", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI)).GetComponent<TMPro.TextMeshProUGUI>();
            notice.transform.SetParent(rect, false);
            notice.rectTransform.anchorMin = Vector2.zero;
            notice.rectTransform.anchorMax = Vector2.one;
            notice.rectTransform.offsetMin = new Vector2(12,4);
            notice.rectTransform.offsetMax = new Vector2(-12,-4);
            notice.font = sample.font;
            notice.alignment = TMPro.TextAlignmentOptions.Center;
            notice.enableAutoSizing = true;
            notice.fontSizeMin = 10;
            notice.fontSizeMax = 30;
            notice.raycastTarget = false;
        }
        if (noticeTimer != null) StopCoroutine(noticeTimer);
        notice.transform.parent.gameObject.SetActive(true);
        notice.text = line;
        noticeTimer = StartCoroutine(HideNotice());
    }

    private IEnumerator HideNotice()
    {
        yield return new WaitForSeconds(3.5f);
        notice.transform.parent.gameObject.SetActive(false);
        noticeTimer = null;
    }

    private void ResetNotice()
    {
        if (notice != null) notice.transform.parent.gameObject.SetActive(false);
        noticeTimer = null;
    }

    // 연습에서는 물건마다 키워드를 하나씩 보여준다. 물건을 풀면 손님의 키워드처럼 물러난다.
    private void ShowPracticeKeyword(string keyword)
    {
        if (!keywordPanel) BuildKeywordPanel();
        if (!keywordPanel) return;
        totals[0] = 1;
        collected[0] = 0;
        researched[0] = false;
        keywordPanel.gameObject.SetActive(true);
        keywordLabels[1].transform.parent.gameObject.SetActive(false);
        var card = (RectTransform)keywordLabels[0].transform.parent;
        card.gameObject.SetActive(true);
        keywordLabels[0].text = keyword;
        UpdateInk(0);
        card.anchoredPosition = new Vector2(-keywordOffset.x - card.sizeDelta.x - 16f, 0f);
        StartCoroutine(AnimateKeyword(0, card));
    }

    private void FinishPracticeKeyword()
    {
        collected[0] = totals[0];
        researched[0] = true;
        UpdateInk(0);
    }

    // 연습에서 찾은 방울로 완성하는 문장
    private static readonly string[] PracticeSentence =
    {
        "별이 쏟아지던 밤", "운명처럼", "세상 어딘가에서", "역사에 남을", "가짜 현자가 태어났다",
    };

    // 연습하는 순서와, 그때 나타나는 문장의 조각과 키워드.
    // 고서에서 책갈피를 고르는 것까지 익히도록, 고서의 키워드는 처음 펼친 편에 글귀가 없는 것을 쓴다. (BookSections.csv)
    private static readonly (Type game, string word, string keyword)[] Practices =
    {
        (typeof(BookGame), PracticeSentence[3], "옛 왕국"),
        (typeof(TelescopeGame), PracticeSentence[0], "내일 날씨"),
        (typeof(GlobeGame), PracticeSentence[2], "먼 나라"),
        (typeof(CandleGame), PracticeSentence[1], "운명의 징조"),
        (typeof(CrystalBallGame), PracticeSentence[4], "얽힌 인연"),
    };

    // 꽃잎이 지거나 고양이가 나타난 것을 지켜보는 시간(초). 그 뒤에 혼잣말로 설명한다.
    private const float PracticeWatchTime = 1f;

    private GameObject skipButton;
    private bool isPracticeSkipped;

    // 지금 집어 들어 익혀야 하는 물건. 혼잣말하는 동안에는 null.
    private CheatGame practiceGame;
    // 지금 눌러야 하는 것과 그 이름. 수면초와 실타래도 포함한다.
    private RectTransform practiceItem;
    private string practiceId;
    private string practiceKeyword;

    /// <summary>첫 손님이 오기 전에 물건을 하나씩 익히는 중인지 여부.</summary>
    public bool IsPracticing { get; private set; }

    /// <summary>익힐 물건을 집기를 기다리는 중인지 여부.</summary>
    public bool IsWaitingPractice => practiceItem != null && openGame == null && (practiceGame == null || !practiceGame.IsFound);

    /// <summary>집을 물건과 함께 비출 키워드. 없으면 null.</summary>
    public RectTransform PracticeKeywordCard => practiceGame != null && keywordPanel && keywordPanel.gameObject.activeSelf
        ? (RectTransform)keywordLabels[0].transform.parent : null;

    /// <summary>연습에서 모은 방울을 눌러 문장으로 합치기를 기다리는 중인지 여부.</summary>
    public bool IsMergingPractice { get; private set; }

    /// <summary>익힐 물건을 집으라는 안내와, 물건마다 다른 번호.</summary>
    public string PracticeGuide => SageTutorialLines.Read("Practice", practiceId + "Pick", "이 물건을 눌러 보자.").Replace("{0}", practiceKeyword);
    public int PracticeIndex { get; private set; }

    /// <summary>혼잣말을 하며 물건을 하나씩 집어 1단계를 풀고, 사이사이에 수면초와 고양이를 불러 본 뒤, 모은 방울로 문장을 완성한다. 모두 풀거나 건너뛰면 첫 손님은 2단계부터 시작한다.</summary>
    internal IEnumerator Practice()
    {
        IsPracticing = true;
        isPracticeSkipped = false;
        puzzle.BeginPractice(PracticeSentence);
        var flower = FindFirstObjectByType<SleepFlower>();
        var yarn = FindFirstObjectByType<CatFood>();
        BuildSkipButton();
        yield return new WaitForSeconds(1f);
        yield return Mutter("start", "손님이 오기 전에 스승님의 물건부터 손에 익혀 두자.");
        foreach ((Type type, string word, string keyword) in Practices)
        {
            Cheat cheat = Array.Find(cheats, each => each.game.GetType() == type);
            if (cheat == null)
            {
                continue;
            }
            yield return Mutter(type.Name, null);
            if (isPracticeSkipped)
            {
                break;
            }
            if (cheat.game is BookGame book)
            {
                var label = display.SpeechBubble.GetComponentInChildren<TMPro.TMP_Text>(true);
                book.SetSubject(keyword, label != null ? label.font : null);
            }
            cheat.game.Prepare(word);
            practiceGame = cheat.game;
            SetPracticeItem((RectTransform)cheat.button.transform, type.Name, keyword);
            ShowPracticeKeyword(keyword);
            RefreshButtons();
            // 도중에 내려놓아도 다 풀 때까지 다시 집게 한다.
            while (!isPracticeSkipped && (!cheat.game.IsFound || openGame != null))
            {
                yield return null;
            }
            practiceGame = null;
            practiceItem = null;
            RefreshButtons();
            if (type == typeof(GlobeGame) && flower != null)
            {
                yield return PracticeFlower(flower);
            }
            else if (type == typeof(CandleGame) && yarn != null)
            {
                yield return PracticeCat(yarn);
            }
        }
        yield return MergePractice();
        yield return Mutter("finish", "이 정도면 흉내는 낼 수 있겠어.");
        Destroy(skipButton);
        if (isPracticeSkipped)
        {
            PutDown();
            SkipPractice();
        }
        // 건너뛰었을 때 남은 방울이 손님의 조각과 섞이지 않게 한다.
        puzzle.EndPractice();
        FinishPracticeKeyword();
        if (flower != null)
        {
            flower.EndPractice();
        }
        if (yarn != null)
        {
            yarn.IsPracticing = false;
            yarn.Visitor.EndPractice();
        }
        IsPracticing = false;
        RefreshButtons();
    }

    private void SetPracticeItem(RectTransform item, string id, string keyword)
    {
        practiceItem = item;
        practiceId = id;
        practiceKeyword = keyword;
        PracticeIndex++;
    }

    // 수면초를 눌러 꽃잎이 지는 것을 본다. 재울 손님이 없으므로 어떻게 되는지는 말로 설명한다.
    private IEnumerator PracticeFlower(SleepFlower flower)
    {
        yield return Mutter("SleepFlower", null);
        if (isPracticeSkipped)
        {
            yield break;
        }
        flower.IsPracticing = true;
        SetPracticeItem((RectTransform)flower.transform, "SleepFlower", string.Empty);
        while (!isPracticeSkipped && flower.IsPracticing)
        {
            yield return null;
        }
        practiceItem = null;
        yield return WaitInPractice(PracticeWatchTime);
        yield return Mutter("SleepFlowerDone", null);
    }

    // 실타래를 눌러 고양이를 부르고, 머리를 내민 동안 설명한 뒤 돌려보낸다.
    private IEnumerator PracticeCat(CatFood yarn)
    {
        yield return Mutter("CatFood", null);
        if (isPracticeSkipped)
        {
            yield break;
        }
        yarn.IsPracticing = true;
        SetPracticeItem((RectTransform)yarn.transform, "CatFood", string.Empty);
        while (!isPracticeSkipped && yarn.IsPracticing)
        {
            yield return null;
        }
        practiceItem = null;
        while (!isPracticeSkipped && !yarn.Visitor.IsSettled)
        {
            yield return null;
        }
        yield return WaitInPractice(PracticeWatchTime);
        yield return Mutter("CatFoodDone", null);
        yarn.Visitor.EndPractice();
    }

    private IEnumerator WaitInPractice(float duration)
    {
        for (float left = duration; left > 0f && !isPracticeSkipped; left -= Time.deltaTime)
        {
            yield return null;
        }
    }

    // 모은 방울을 안내에 따라 순서대로 누르고, 방울이 터지면 완성한 문장을 현자가 읽는다.
    private IEnumerator MergePractice()
    {
        if (puzzle.FoundCount < PracticeSentence.Length)
        {
            yield break;
        }
        yield return Mutter("merge", "방울이 다 모였군. 순서대로 눌러 한 문장으로 이어 보자.");
        IsMergingPractice = true;
        while (!isPracticeSkipped && puzzle.SettledCount < PracticeSentence.Length)
        {
            yield return null;
        }
        IsMergingPractice = false;
        // 건너뛰면 남은 방울은 연습을 마치며 한꺼번에 터진다.
        IEnumerator popping = puzzle.PopAnswer();
        while (!isPracticeSkipped && popping.MoveNext())
        {
            yield return popping.Current;
        }
        if (!isPracticeSkipped)
        {
            yield return display.SpeakSage(string.Join(" ", PracticeSentence) + ".");
        }
    }

    /// <summary>연습하지 않고 시작할 때도 첫 손님의 단계는 같게 맞춘다.</summary>
    internal void SkipPractice()
    {
        foreach (Cheat cheat in cheats)
        {
            cheat.game.StartAt(CheatGame.FirstGuestStage);
        }
    }

    // 일시정지 버튼의 왼쪽에 둔다. 안내의 어둠보다는 앞이고 일시정지 창보다는 뒤이다.
    private void BuildSkipButton()
    {
        Transform root = display.SpeechBubble.GetComponentInParent<Canvas>(true).rootCanvas.transform;
        skipButton = new GameObject("SkipPractice", typeof(RectTransform), typeof(Image), typeof(Button));
        var rect = (RectTransform)skipButton.transform;
        rect.SetParent(root, false);
        Transform tutorial = root.Find("Tutorial");
        if (tutorial != null) rect.SetSiblingIndex(tutorial.GetSiblingIndex() + 1);
        rect.anchorMin = rect.anchorMax = Vector2.one;
        rect.pivot = new Vector2(1f, .5f);
        rect.anchoredPosition = new Vector2(-160f, -67f);
        rect.sizeDelta = new Vector2(240f, 62f);
        skipButton.GetComponent<Image>().color = new Color(0.13f, 0.08f, 0.04f, 0.94f);
        var button = skipButton.GetComponent<Button>();
        button.navigation = new Navigation { mode = Navigation.Mode.None };
        button.onClick.AddListener(OnPracticeSkipped);

        var label = new GameObject("Label", typeof(RectTransform), typeof(TMPro.TextMeshProUGUI)).GetComponent<TMPro.TextMeshProUGUI>();
        label.rectTransform.SetParent(rect, false);
        label.rectTransform.anchorMin = Vector2.zero;
        label.rectTransform.anchorMax = Vector2.one;
        label.rectTransform.offsetMin = label.rectTransform.offsetMax = Vector2.zero;
        var sample = display.SpeechBubble.GetComponentInChildren<TMPro.TMP_Text>(true);
        if (sample && sample.font) label.font = sample.font;
        label.text = SageTutorialLines.Read("Practice", "skip", "연습 건너뛰기");
        label.fontSize = 28f;
        label.alignment = TMPro.TextAlignmentOptions.Center;
        label.raycastTarget = false;
    }

    private void OnPracticeSkipped()
    {
        if (GameClock.IsPaused)
        {
            return;
        }
        isPracticeSkipped = true;
        skipButton.SetActive(false);
        display.HideSage();
    }

    private IEnumerator Mutter(string id, string fallback)
    {
        string line = SageTutorialLines.Read("Practice", id, fallback);
        if (!isPracticeSkipped && !string.IsNullOrWhiteSpace(line))
        {
            yield return display.SpeakSage(line);
        }
    }

    private Target target;
    private CheatGame openGame;
    private bool isUsable;
    private bool isGuestSleepy;

    /// <summary>손님에게 들킬 수 있는 상태인지 여부. 조각을 찾은 뒤 내려놓기를 기다리는 동안과 튜토리얼 동안은 제외한다.</summary>
    public bool IsCheating => openGame != null && openGame.IsPlaying && !IsLearning;

    private bool IsLearning => OpenGame != null && OpenGame.IsLearning;

    /// <summary>지금 눈앞에 있는 컨닝. 없으면 null.</summary>
    public CheatGame OpenGame => openGame;

    /// <summary>지금 집을 수 있는 물건들.</summary>
    public IEnumerable<RectTransform> UsableItems => IsPracticing && practiceItem != null
        ? new[] { practiceItem }
        : cheats.Where(cheat => cheat.button.interactable).Select(cheat => (RectTransform)cheat.button.transform);

    /// <summary>아직 찾지 못한 조각이 있는지 여부.</summary>
    public bool HasPiecesLeft => remaining.Count > 0;

    /// <summary>다 풀어서 조각이 나타나는 중인지 여부. 이때 내려놓으면 조각을 얻지 못한다.</summary>
    public bool IsRevealing => openGame != null && !openGame.IsPlaying && !openGame.IsFound;

    // 한 책상에 연결된 미니게임과 문장 조합의 실수를 함께 전달한다.
    public event Action Mistake;
    public event Action UnrelatedToolSelected;
    private void OnMistake() => Mistake?.Invoke();

    private void Awake()
    {
        display.Desk = this;
        display.TargetChanged += OnTargetChanged;
        puzzle.Mistake += OnMistake;
        judge.Judged += OnJudged;
        closeButton.onClick.AddListener(PutDownByPlayer);
        foreach (Cheat cheat in cheats)
        {
            cheat.button.onClick.AddListener(() => Open(cheat));
            cheat.game.Found += OnFound;
            cheat.game.Mistake += OnMistake;
        }
        // 첫 손님이 질문하기 전에는 누를 수 없다.
        RefreshButtons();
    }

    private void OnDestroy()
    {
        if (keywordPanel != null) Destroy(keywordPanel.gameObject);
        if (notice != null) Destroy(notice.transform.parent.gameObject);
        puzzle.Mistake -= OnMistake;
        foreach (Cheat cheat in cheats)
        {
            cheat.game.Mistake -= OnMistake;
            cheat.game.Found -= OnFound;
        }
        display.TargetChanged -= OnTargetChanged;
        judge.Judged -= OnJudged;
    }

    private void Update()
    {
        bool isRightClicked = Mouse.current != null && Mouse.current.rightButton.wasPressedThisFrame;
        bool isSpacePressed = Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
        if ((isRightClicked || isSpacePressed) && openGame != null && !GameClock.IsPaused)
        {
            PutDownByPlayer();
        }
    }

    private void OnTargetChanged(Target newTarget)
    {
        target = newTarget;
        ResetNotice();
        bundles.Clear();
        visit = DialogueTable.GetVisit(target);
        Array.Clear(totals, 0, totals.Length);
        Array.Clear(collected, 0, collected.Length);
        Array.Clear(researched, 0, researched.Length);
        questionShown = false;
        RefreshKeywords();
        StopAllCoroutines();
        PutDown();

        // 컨닝 순서만 보고 문장 순서를 알 수 없도록 조각을 섞어 나눠 준다.
        string[] pieces = target != null
            ? target.AnswerPieces.OrderBy(_ => UnityEngine.Random.value).ToArray()
            : Array.Empty<string>();
        remaining.Clear();
        remaining.AddRange(pieces);
        for (int i = 0; i < cheats.Length; i++)
        {
            if (visit != null)
            {
                var game = cheats[i].game;
                cheats[i].button.gameObject.SetActive(true);
                int src = Array.IndexOf(visit.Tools, Tool(game));
                if (src >= 0)
                {
                    var group = target.AnswerPieces.Where((x,j) => visit.Sources[j] == src)
                        .OrderBy(x => UnityEngine.Random.value).ToList();
                    bundles.Add(game,group);
                    totals[src] = group.Count;
                    if (game is BookGame book)
                    {
                        var label = display.SpeechBubble.GetComponentInChildren<TMPro.TMP_Text>(true);
                        book.SetSubject(visit.Keywords[src], label != null ? label.font : null);
                    }
                    game.Prepare(group[0]);
                }
                continue;
            }
            bool isUsed = i < pieces.Length;
            cheats[i].button.gameObject.SetActive(isUsed);
            if (isUsed)
            {
                cheats[i].game.Prepare(pieces[i]);
            }
        }
        isUsable = target != null;
        if (isUsable && visit != null) StartCoroutine(ShowAfterQuestion(target));
        RefreshButtons();
        if (target != null && !display.IsTutorial && Blessings.Has(BlessingKind.FreePiece))
        {
            StartCoroutine(GivePiece());
        }
    }

    // 아무 물건이나 하나의 조각을 거저 얻는다. 지금 들고 있는 물건은 건드리지 않는다.
    private IEnumerator GivePiece()
    {
        yield return new WaitForSeconds(giftDelay);
        CheatGame gift = cheats
            .Where(cheat => visit == null || bundles.ContainsKey(cheat.game))
            .Where(cheat => cheat.button.gameObject.activeSelf && !cheat.game.IsFound && cheat.game != openGame)
            .OrderBy(_ => UnityEngine.Random.value)
            .Select(cheat => cheat.game)
            .FirstOrDefault();
        if (gift != null)
        {
            if (visit == null || bundles[gift].Count == 1) gift.Give();
            else
            {
                var group = bundles[gift];
                string extra = group[group.Count-1];
                group.RemoveAt(group.Count-1);
                RecordPiece(gift, extra, group.Count);
                puzzle.Add(extra, FindCheat(gift).button.transform.position, gift.BubbleTint).Rise();
            }
        }
    }

    private void OnJudged(bool isSuccess)
    {
        StopAllCoroutines();
        PutDown();
        ResetNotice();
        isUsable = false;
        questionShown = false;
        RefreshKeywords();
        RefreshButtons();
    }

    /// <summary>손님이 조는 동안 일부 물건을 쓸 수 없게 한다.</summary>
    public void SetGuestSleepy(bool isSleepy)
    {
        isGuestSleepy = isSleepy;
        RefreshButtons();
    }

    private void Open(Cheat cheat)
    {
        PutDown();
        if (visit != null && !bundles.ContainsKey(cheat.game))
        {
            if (!isUsable || judge.IsReacting || display.IsTutorial) return;
            OnMistake(); // 수면초만 해제한다. 고양이의 남은 시간은 유지한다.
            UnrelatedToolSelected?.Invoke();
            return;
        }
        openSerial++;
        openGame = cheat.game;
        window.SetActive(true);
        SetHidden(true);
        openGame.gameObject.SetActive(true);
        SageAudio.Open(openGame);
        entrance.Play(cheat.button.transform.position);
        openGame.IsLearning = display.IsTutorial;
        openGame.IsGuided = IsPracticing;
        if (openGame.Stage > 1)
        {
            banner.Show(openGame);
        }
        else
        {
            banner.Hide();
        }
    }

    // 다 풀어서 조각이 나타나는 중에는 놓치지 않도록 내려놓지 않는다.
    private void PutDownByPlayer()
    {
        if (!IsRevealing)
        {
            PutDown();
        }
    }

    /// <summary>하고 있던 컨닝을 멈추고 물건을 책상에 내려놓는다.</summary>
    public void PutDown()
    {
        if (openGame != null)
        {
            SageAudio.Close(openGame);
            openGame.gameObject.SetActive(false);
            // 성공 연출이 끝나고 내려놓은 뒤에만 다음 조각을 준비한다.
            if (openGame.IsFound && bundles.TryGetValue(openGame, out var pending) && pending.Count > 0)
            {
                openGame.Prepare(pending[0]);
                RefreshButtons();
            }
            FindCheat(openGame).motion.Hop();
            openGame = null;
        }
        window.SetActive(false);
        SetHidden(false);
        ReleasePieces();
    }

    // 책상 위의 물건이 다시 보일 때 그 자리에서 방울이 떠오르게 한다.
    private void ReleasePieces()
    {
        foreach (FloatingPiece piece in waiting)
        {
            // 그사이 손님이 바뀌어 사라졌을 수도 있다.
            if (piece != null)
            {
                piece.Rise();
            }
        }
        waiting.Clear();
    }

    private void SetHidden(bool isHidden)
    {
        foreach (CanvasGroup group in hiddenWhileOpen)
        {
            group.alpha = isHidden ? 0f : 1f;
            group.blocksRaycasts = !isHidden;
        }
    }

    private void OnFound(CheatGame game)
    {
        // 연습에서 찾은 조각도 방울로 떠오르지만, 손님에게 할 대답이 아니므로 기록하지 않는다.
        if (IsPracticing)
        {
            FinishPracticeKeyword();
            waiting.Add(puzzle.Add(game.Piece, FindCheat(game).button.transform.position, game.BubbleTint));
            if (openGame == game) StartCoroutine(FinishCheat(game, openSerial));
            return;
        }
        if (visit != null)
        {
            if (!bundles.TryGetValue(game, out var group) || group.Count == 0) return;
            string part = group[0];
            group.RemoveAt(0);
            waiting.Add(puzzle.Add(part, FindCheat(game).button.transform.position, game.BubbleTint));
            RecordPiece(game, part, group.Count);
            if (openGame != game && group.Count > 0) game.Prepare(group[0]);
        }
        else
        {
            waiting.Add(puzzle.Add(game.Piece, FindCheat(game).button.transform.position, game.BubbleTint));
            remaining.Remove(game.Piece);
        }
        if (openGame != game)
        {
            ReleasePieces();
        }
        suspicion.Add(-Blessings.Amount(BlessingKind.CalmPiece, 0f));
        RefreshButtons();
        if (openGame == game) StartCoroutine(FinishCheat(game, openSerial));
    }

    private IEnumerator FinishCheat(CheatGame game, int serial)
    {
        yield return new WaitForSeconds(closeDelay);

        // 기다리는 동안 직접 닫고 다른 컨닝을 열었을 수도 있다.
        if (openGame == game && serial == openSerial)
        {
            PutDown();
        }
    }

    private Cheat FindCheat(CheatGame game)
    {
        return Array.Find(cheats, cheat => cheat.game == game);
    }

    private void RefreshButtons()
    {
        foreach (Cheat cheat in cheats)
        {
            if (IsPracticing)
            {
                bool isNext = cheat.game == practiceGame && !cheat.game.IsFound;
                cheat.button.image.color = isNext ? Color.white : foundColor;
                cheat.button.interactable = isNext;
                continue;
            }
            bool unrelated = visit != null && !bundles.ContainsKey(cheat.game);
            bool isFound = remaining.Count == 0 || (unrelated ? display.IsTutorial : cheat.game.IsFound);
            bool isBlocked = isGuestSleepy && cheat.blockedWhileSleepy;
            cheat.button.image.color = isFound ? foundColor : isBlocked ? blockedColor : Color.white;
            cheat.button.interactable = isUsable && !isFound && !isBlocked;
        }
    }
}
