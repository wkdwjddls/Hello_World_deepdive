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
    public IEnumerable<RectTransform> UsableItems =>
        cheats.Where(cheat => cheat.button.interactable).Select(cheat => (RectTransform)cheat.button.transform);

    /// <summary>아직 찾지 못한 조각이 있는지 여부.</summary>
    public bool HasPiecesLeft => remaining.Count > 0;

    /// <summary>다 풀어서 조각이 나타나는 중인지 여부. 이때 내려놓으면 조각을 얻지 못한다.</summary>
    public bool IsRevealing => openGame != null && !openGame.IsPlaying && !openGame.IsFound;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        judge.Judged += OnJudged;
        closeButton.onClick.AddListener(PutDownByPlayer);
        foreach (Cheat cheat in cheats)
        {
            cheat.button.onClick.AddListener(() => Open(cheat));
            cheat.game.Found += OnFound;
        }
        // 첫 손님이 질문하기 전에는 누를 수 없다.
        RefreshButtons();
    }

    private void OnDestroy()
    {
        if (notice != null) Destroy(notice.transform.parent.gameObject);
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
            if (visit == null) gift.Give();
            else
            {
                var group = bundles[gift];
                string extra = group[group.Count-1];
                group.RemoveAt(group.Count-1);
                remaining.Remove(extra);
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
            Notify(Tool(cheat.game) + "에는 이 질문에 필요한 단서가 없다.");
            return;
        }
        openGame = cheat.game;
        window.SetActive(true);
        SetHidden(true);
        openGame.gameObject.SetActive(true);
        SageAudio.Open(openGame);
        entrance.Play(cheat.button.transform.position);
        openGame.IsLearning = display.IsTutorial;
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
        if (visit != null)
        {
            if (!bundles.TryGetValue(game, out var group) || group.Count == 0) return;
            int src = Array.IndexOf(visit.Tools, Tool(game));
            Notify(visit.Keywords[src] + "  ·  " + visit.Hints[src]);
            foreach (string part in group)
            {
                waiting.Add(puzzle.Add(part, FindCheat(game).button.transform.position, game.BubbleTint));
                remaining.Remove(part);
            }
            group.Clear();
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
        StartCoroutine(FinishCheat(game));
    }

    private IEnumerator FinishCheat(CheatGame game)
    {
        yield return new WaitForSeconds(closeDelay);

        // 기다리는 동안 직접 닫고 다른 컨닝을 열었을 수도 있다.
        if (openGame == game)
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
            bool unrelated = visit != null && !bundles.ContainsKey(cheat.game);
            bool isFound = remaining.Count == 0 || (unrelated ? display.IsTutorial : cheat.game.IsFound);
            bool isBlocked = isGuestSleepy && cheat.blockedWhileSleepy;
            cheat.button.image.color = isFound ? foundColor : isBlocked ? blockedColor : Color.white;
            cheat.button.interactable = isUsable && !isFound && !isBlocked;
        }
    }
}

