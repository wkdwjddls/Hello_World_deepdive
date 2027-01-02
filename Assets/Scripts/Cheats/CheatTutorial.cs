using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 첫 손님이 오기 전에는 키워드와 함께 물건을 하나씩 집게 하고 쓰는 방법을 짚어 준 뒤, 모은 방울을 눌러 문장을 완성하게 한다. (CheatDesk.Practice) 이때는 시간이 아주 느리게 흐르다가, 플레이어가 행동해야 할 때 완전히 멈춘다.
/// 튜토리얼 손님을 맞는 동안에는 손님을 대하는 방법만 짚어 주고, 물건을 쓰는 방법은 다시 말하지 않는다.
/// 멈춘 동안에는 행동할 자리만 남기고 화면이 어두워지고, 그 가까이에 할 일이 글로 나타난다. 행동하면 다시 느리게 흐른다.
/// 손님이 들어오면 먼저 손님의 말을 짚어 주고, 플레이어가 읽고 화면을 클릭할 때까지 기다린다.
/// 손님이 현자를 보고 있으면 아무것도 만지지 말라고 알리고, 물건을 들고 있으면 내려놓을 때까지 시간을 멈춘다.
/// 손님이 눈을 돌리면 시간을 늦추고, 물건을 고르라고 알린다.
/// 첫 조각을 찾은 뒤 손님이 보면 말 걸기를 알려 주고, 조각을 다 모으면 방울을 순서대로 눌러 합치도록 하나씩 짚어 준다.
/// </summary>
public class CheatTutorial : MonoBehaviour, IPointerDownHandler, IPointerClickHandler
{
    /// <summary>지금 알려 줄 것.</summary>
    private enum Lesson
    {
        None,
        /// <summary>손님의 말 읽기</summary>
        Speech,
        /// <summary>물건을 들고 답을 찾는 방법 (손님이 오기 전에만)</summary>
        Cheat,
        /// <summary>손님이 보고 있으니 만지지 않기</summary>
        Watched,
        /// <summary>손님이 보고 있으니 들고 있는 물건 내려놓기</summary>
        Caught,
        /// <summary>물건 고르기</summary>
        Pick,
        /// <summary>말 걸기 버튼 누르기</summary>
        Talk,
        /// <summary>물어볼 것 고르기</summary>
        Ask,
        /// <summary>방울을 눌러 문장으로 합치기</summary>
        Merge,
    }

    // 프레임이 끊겨도 멈춰야 할 순간을 지나치지 않도록 한 번에 셀 수 있는 가장 긴 시간(초)
    private const float MaxStep = 1f / 30f;

    // 처음 나타날 때 밝은 자리가 이만큼 크게 시작해 좁혀진다.
    private const float OpenScale = 1.5f;

    // 컨닝의 행동과 겹치지 않는 번호
    private const int WatchedId = -10;
    private const int PickId = -11;
    private const int ConfessionId = -12;
    private const int TalkId = -13;
    private const int AskId = -14;
    private const int SpeechId = -15;
    // 물건마다 하나씩 작은 번호를 쓴다.
    private const int PracticeId = -100;
    // 방울마다 하나씩 작은 번호를 쓴다.
    private const int MergeId = -20;

    // 질문을 고르는 동안 함께 밝히는 말풍선 둘레로 넓히는 크기. 꼬리까지 담는다.
    private const float SpeechMargin = 24f;

    // 연습에서 물건과 함께 밝히는 키워드 둘레로 넓히는 크기
    private const float KeywordMargin = 8f;

    // 말 걸기 버튼과 선택지, 방울 둘레로 넓히는 크기
    private const float TalkMargin = 14f;
    private const float BubbleMargin = 16f;

    // 방울 옆에 쓴 글이 말 걸기 버튼을 가리지 않는 가장 높은 곳
    private const float HighestBeside = 10f;

    // 고를 수 있는 물건들 둘레로 넓히는 크기
    private const float ItemMargin = 24f;

    // 손님 둘레로 밝게 남기는 크기
    private const float GuestRadius = 175f;

    // 손님 아래에 쓴 글이 이보다 내려가면 책상을 가리므로 위에 쓴다.
    private const float LowestText = -90f;

    // 손님 근처에 쓴 글이 오른쪽의 말풍선과 말 걸기 버튼을 가리지 않는 끝
    private const float BubbleLeft = 226f;

    // 글이 화면 가장자리에서 떨어지는 거리
    private const float ScreenMargin = 40f;

    private static readonly int SizeId = Shader.PropertyToID("_Size");
    private static readonly int CenterId = Shader.PropertyToID("_Center");
    private static readonly int HalfId = Shader.PropertyToID("_Half");
    private static readonly int CornerId = Shader.PropertyToID("_Corner");
    private static readonly int AngleId = Shader.PropertyToID("_Angle");
    private static readonly int SideId = Shader.PropertyToID("_Side");
    private static readonly int SideStrengthId = Shader.PropertyToID("_SideStrength");

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private GuestGaze gaze;
    [SerializeField] private GuestTalk talk;
    [SerializeField] private CheatDesk desk;
    [SerializeField] private SentencePuzzle puzzle;
    [SerializeField] private RectTransform talkButton;
    [Tooltip("질문 선택지가 놓인 판")]
    [SerializeField] private RectTransform talkPanel;
    [Tooltip("질문 선택지 뒤를 어둡게 덮는 그림. 튜토리얼에서는 shade가 대신 덮는다")]
    [SerializeField] private Image talkDim;
    [Tooltip("물건이 날아오는 동안에는 시간을 늦추지 않는다")]
    [SerializeField] private UiEntrance entrance;
    [Tooltip("화면을 덮는 어둠. Spotlight 셰이더를 쓰는 머티리얼이 필요하다. 색의 투명도가 가장 어두울 때의 값이다")]
    [SerializeField] private Image shade;
    [SerializeField] private TMP_Text guideText;
    [Tooltip("밝은 자리와 글 사이의 거리")]
    [SerializeField, Min(0f)] private float textGap = 14f;
    [Tooltip("어두워지고 밝아지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.25f;
    [Tooltip("밝은 자리가 다음 행동으로 옮겨 가는 빠르기")]
    [SerializeField, Min(1f)] private float moveSharpness = 14f;

    [Header("손님이 들어왔을 때")]
    [SerializeField, TextArea] private string speechGuide = "손님이 고민을 이야기합니다\n다 읽었으면 화면을 클릭하세요";

    [Header("손님이 보고 있을 때")]
    [SerializeField, TextArea] private string watchedGuide = "손님이 보고 있습니다\n아무것도 만지지 마세요";
    [Tooltip("물건을 들고 있을 때")]
    [SerializeField, TextArea] private string caughtGuide = "손님이 보고 있습니다!\n우클릭 또는 스페이스바로 물건을 내려놓으세요";
    [Tooltip("돌아본 뒤 안내가 나타나기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float watchedDelay = 0.15f;

    [Header("손님이 눈을 돌렸을 때")]
    [SerializeField, TextArea] private string pickGuide = "손님이 눈을 돌렸습니다\n다시 물건을 선택하세요";
    [Tooltip("물건을 고르는 동안 시간이 흐르는 빠르기 (1 = 원래 빠르기)")]
    [SerializeField, Range(0.05f, 1f)] private float pickSpeed = 0.3f;

    [Header("말 걸기")]
    [SerializeField, TextArea] private string talkGuide = "손님에게 말을 걸면 의심을 풀 수 있습니다\n말 걸기를 누르세요";
    [SerializeField, TextArea] private string askGuide = "손님의 고민과 어울리는 질문을 고르세요\n맞으면 의심도가 줄고, 이야기하는 동안 눈을 돌립니다";
    [Tooltip("엉뚱한 질문을 한 뒤 다시 말을 걸게 할 때")]
    [SerializeField, TextArea] private string retryGuide = "고민과 어울리지 않는 질문이었습니다\n다시 말 걸기를 누르세요";
    [Tooltip("손님이 이야기하느라 눈을 돌렸을 때")]
    [SerializeField, TextArea] private string confessionGuide = "손님이 이야기하느라 눈을 돌렸습니다\n이 틈에 물건을 선택하세요";

    [Header("방울 합치기")]
    [Tooltip("{0} = 눌러야 하는 방울의 글, {1} = 몇 번째인지, {2} = 모두 몇 개인지")]
    [SerializeField, TextArea] private string mergeGuide = "방울을 문장 순서대로 눌러 합치세요 ({1}/{2})\n‘{0}’ 방울을 누르세요";
    [Tooltip("방울이 제자리로 날아간 뒤 다음 방울을 짚기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float mergeDelay = 0.45f;

    private readonly Vector3[] corners = new Vector3[4];
    private Canvas canvas;
    private Material material;
    private float darkness;
    private float shown;
    private int stepId;
    private bool hasStep;
    private float waited;
    // 밝은 자리의 가운데(xy)와 절반 크기(zw)
    private Vector4 area;
    private float angle;
    private float corner;
    // 함께 밝히는 말풍선이나 키워드의 가운데(xy)와 절반 크기(zw), 밝은 정도
    private Vector4 speechArea;
    private float speechShown;
    private bool isSpeechRead;
    private int thoughtIndex;
    private string[] thoughts;
    private string nextPrompt;
    private bool isTalkLearned;
    private bool hasAskedWrong;

    private void Awake()
    {
        speechGuide = SageTutorialLines.Read("CheatTutorial", "speechGuide", speechGuide);
        watchedGuide = SageTutorialLines.Read("CheatTutorial", "watchedGuide", watchedGuide);
        caughtGuide = SageTutorialLines.Read("CheatTutorial", "caughtGuide", caughtGuide);
        pickGuide = SageTutorialLines.Read("CheatTutorial", "pickGuide", pickGuide);
        talkGuide = SageTutorialLines.Read("CheatTutorial", "talkGuide", talkGuide);
        askGuide = SageTutorialLines.Read("CheatTutorial", "askGuide", askGuide);
        retryGuide = SageTutorialLines.Read("CheatTutorial", "retryGuide", retryGuide);
        confessionGuide = SageTutorialLines.Read("CheatTutorial", "confessionGuide", confessionGuide);
        mergeGuide = SageTutorialLines.Read("CheatTutorial", "mergeGuide", mergeGuide);
        nextPrompt = SageTutorialLines.Read("CheatTutorial", "next", "[클릭]");
        // 원본 머티리얼 파일이 바뀌지 않도록 복사해서 쓴다.
        material = new Material(shade.material);
        shade.material = material;
        darkness = shade.color.a;
        canvas = shade.canvas.rootCanvas;
        talk.Asked += OnAsked;
        Apply();
    }

    private void OnDestroy()
    {
        talk.Asked -= OnAsked;
        Destroy(material);
    }

    private void OnDisable() => GameClock.SetSpeed(1f);

    private bool pressedWhileTyping;

    // 손님의 말을 한꺼번에 띄운 누름이, 손을 뗄 때 안내까지 넘기지 않게 한다.
    public void OnPointerDown(PointerEventData eventData) => pressedWhileTyping = display.IsTyping;

    // 손님의 말을 짚어 주는 동안에는 어둠이 화면 전체의 클릭을 받아 여기로 넘긴다.
    public void OnPointerClick(PointerEventData eventData)
    {
        if (hasStep && stepId == SpeechId && !display.IsTyping && !pressedWhileTyping)
        {
            if (eventData.button != PointerEventData.InputButton.Left || GameClock.IsPaused || thoughts == null) return;
            if (thoughtIndex + 1 < thoughts.Length) thoughtIndex++;
            else isSpeechRead = true;
        }
    }

    private string Thought()
    {
        if (thoughts == null)
        {
            var visit = DialogueTable.GetVisit(display.Current);
            bool wheat = display.Current.Question.Contains("밀밭") && display.Current.Question.Contains("첫서리");
            string first = wheat ? speechGuide : SageTutorialLines.Read("CheatTutorial", "generic", "이걸 내가 어떻게 알지?");
            string study = SageTutorialLines.Read("CheatTutorial", "library", "스승님의 서재라면 답이 있을 거야.");
            string clue = wheat ? SageTutorialLines.Read("CheatTutorial", "clue", "고서와 망원경을 살피자.")
                : SageTutorialLines.Read("CheatTutorial", "genericClue", "색이 다른 두 말을 잘 보자.");
            thoughts = visit == null ? new[] { first, study } : new[] { first, study, clue };
        }
        return thoughts[thoughtIndex] + "\n<size=70%>" + nextPrompt + "</size>";
    }

    private void OnAsked(bool isRight)
    {
        isTalkLearned |= isRight;
        hasAskedWrong = !isRight;
    }

    // 컨닝이 이번 프레임의 움직임을 마친 뒤에 확인한다.
    private void LateUpdate()
    {
        if (GameClock.IsPaused)
        {
            return;
        }

        // 물건이 다 날아온 뒤부터 든 것으로 본다.
        CheatGame game = display.IsTutorial && !entrance.enabled ? desk.OpenGame : null;
        Lesson lesson = FindLesson(game);
        if (lesson == Lesson.Talk || lesson == Lesson.Ask)
        {
            lesson = PrepareQuestion(lesson);
        }
        TutorialStep? step = lesson switch
        {
            Lesson.Cheat => game.Step,
            Lesson.Speech => TutorialStep.Box(SpeechId, Thought(), display.SpeechBubble, SpeechMargin, watchedDelay),
            Lesson.Watched => WatchedStep(watchedGuide),
            Lesson.Caught => WatchedStep(caughtGuide),
            Lesson.Pick => PickStep(),
            Lesson.Talk => TutorialStep.Box(TalkId, hasAskedWrong ? retryGuide : talkGuide, talkButton, TalkMargin, 0.3f),
            Lesson.Ask => TutorialStep.Box(AskId, askGuide, talkPanel, TalkMargin, 0.15f),
            Lesson.Merge => MergeStep(),
            _ => null,
        };
        bool isShown = step.HasValue && Wait(step.Value);
        if (!step.HasValue)
        {
            hasStep = false;
        }
        if (isShown)
        {
            Focus(step.Value, lesson);
        }

        // 보고 있는 손님이 다시 눈을 돌리거나 물건을 고르기를 기다리는 동안에는 시간이 흐르게 둔다.
        // 손님의 말은 다 나타난 뒤에 멈춘다.
        bool isFrozen = isShown && lesson != Lesson.Watched && lesson != Lesson.Pick && !(lesson == Lesson.Speech && display.IsTyping);
        GameClock.SetSpeed(isFrozen ? 0f : lesson == Lesson.Pick && !desk.IsPracticing ? pickSpeed
            : lesson == Lesson.Cheat && game.NeedsSlowTime ? game.TutorialSpeed : 1f);
        // 말을 읽거나 물건을 내려놓으라고 하는 동안에는 물건을 만질 수 없다.
        shade.raycastTarget = lesson == Lesson.Speech || isFrozen && lesson == Lesson.Caught;

        // 다음 안내를 기다리는 짧은 동안에는 밝기가 출렁이지 않도록 그대로 둔다.
        float goal = isShown ? 1f : step.HasValue ? shown : 0f;
        shown = Mathf.MoveTowards(shown, goal, Time.unscaledDeltaTime / fadeDuration);
        if (lesson == Lesson.Ask)
        {
            LightSide(display.SpeechBubble, SpeechMargin);
            // 겹쳐서 덮으면 밝은 자리까지 어두워진다.
            Color dim = talkDim.color;
            dim.a = 0f;
            talkDim.color = dim;
        }
        else
        {
            LightSide(lesson == Lesson.Pick && desk.IsPracticing ? desk.PracticeKeywordCard : null, KeywordMargin);
        }
        Apply();
    }

    // 질문을 고르려면 손님의 고민을 읽을 수 있어야 한다. 다른 말을 하고 닫혔으면 다시 띄우고, 글자가 다 나타날 때까지 기다린다.
    private Lesson PrepareQuestion(Lesson lesson)
    {
        if (!display.SpeechBubble.gameObject.activeSelf)
        {
            display.Say(display.Current.Question);
        }
        return display.IsTyping ? Lesson.None : lesson;
    }

    // 행동할 자리와 함께 읽어야 하는 것을 비춘다. 없으면 null.
    private void LightSide(RectTransform side, float margin)
    {
        speechShown = Mathf.MoveTowards(speechShown, side != null ? 1f : 0f, Time.unscaledDeltaTime / fadeDuration);
        if (side == null)
        {
            return;
        }
        Vector2 center = transform.InverseTransformPoint(side.TransformPoint(side.rect.center));
        Vector2 half = side.rect.size * 0.5f + Vector2.one * margin;
        speechArea = new Vector4(center.x, center.y, half.x, half.y);
    }

    private Lesson FindLesson(CheatGame game)
    {
        if (desk.IsPracticing)
        {
            return game != null ? Lesson.Cheat : desk.IsWaitingPractice ? Lesson.Pick
                : desk.IsMergingPractice && CanMerge() ? Lesson.Merge : Lesson.None;
        }
        if (!display.IsTutorial || display.Current == null || judge.IsReacting)
        {
            return Lesson.None;
        }
        if (!isSpeechRead && display.SpeechBubble.gameObject.activeSelf)
        {
            return Lesson.Speech;
        }
        if (talk.IsChoosing)
        {
            return isTalkLearned ? Lesson.None : Lesson.Ask;
        }
        if (CanTeachTalk())
        {
            return Lesson.Talk;
        }
        if (IsWatched())
        {
            return game != null ? Lesson.Caught : Lesson.Watched;
        }
        if (CanPick())
        {
            return Lesson.Pick;
        }
        if (CanMerge())
        {
            return Lesson.Merge;
        }
        return Lesson.None;
    }

    // 컨닝을 한 번 해 본 뒤, 손님이 보고 있어 아무것도 만질 수 없을 때 알려 준다. 그럴 틈이 없었으면 방울을 합치기 전에 알려 준다.
    private bool CanTeachTalk()
    {
        return !isTalkLearned && talk.CanTalk && desk.OpenGame == null && puzzle.FoundCount > 0
            && (gaze.Current == GuestGaze.State.Looking || !desk.HasPiecesLeft);
    }

    // 답을 다 찾았거나, 답이 나타나는 중이거나, 물건 없이 이야기하는 중에는 보고 있어도 괜찮다.
    private bool IsWatched()
    {
        return desk.HasPiecesLeft && gaze.Current == GuestGaze.State.Looking
            && (desk.OpenGame != null ? desk.OpenGame.IsPlaying : !talk.IsBusy);
    }

    // 돌아보려고 움찔할 때는 물건을 집지 않도록 안내하지 않는다.
    private bool CanPick()
    {
        return desk.HasPiecesLeft && gaze.Current == GuestGaze.State.Away && desk.OpenGame == null
            && (!talk.IsBusy || IsConfessing);
    }

    private bool IsConfessing => talk.Current != GuestTalk.Phase.None;

    private bool CanMerge()
    {
        return desk.OpenGame == null && (!talk.IsBusy || IsConfessing)
            && puzzle.IsFullyGrown && puzzle.NextPiece != null;
    }

    // 다른 방울에 가려 누르지 못하는 일이 없도록 맨 앞으로 꺼낸다.
    private TutorialStep MergeStep()
    {
        FloatingPiece piece = puzzle.NextPiece;
        piece.transform.SetAsLastSibling();
        string text = string.Format(mergeGuide, piece.Text, puzzle.SettledCount + 1, puzzle.AnswerLength);
        float radius = ((RectTransform)piece.transform).rect.width * 0.5f + BubbleMargin;
        return TutorialStep.Circle(MergeId - puzzle.SettledCount, text, piece.transform.position, radius, mergeDelay);
    }

    // 아직 조각이 남은 물건들을 한꺼번에 비춘다.
    private TutorialStep PickStep()
    {
        Vector2 min = Vector2.positiveInfinity;
        Vector2 max = Vector2.negativeInfinity;
        foreach (RectTransform item in desk.UsableItems)
        {
            item.GetWorldCorners(corners);
            foreach (Vector3 each in corners)
            {
                Vector2 point = transform.InverseTransformPoint(each);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }
        }
        Vector3 center = transform.TransformPoint((min + max) * 0.5f);
        if (desk.IsPracticing)
        {
            return TutorialStep.Area(PracticeId - desk.PracticeIndex, desk.PracticeGuide, center, (max - min) * 0.5f + Vector2.one * ItemMargin, ItemMargin * 2f, watchedDelay);
        }
        return TutorialStep.Area(IsConfessing ? ConfessionId : PickId, IsConfessing ? confessionGuide : pickGuide, center, (max - min) * 0.5f + Vector2.one * ItemMargin, ItemMargin * 2f, watchedDelay);
    }

    private TutorialStep WatchedStep(string guide)
    {
        return TutorialStep.Circle(WatchedId, guide, GuestPosition(), GuestRadius, watchedDelay);
    }

    // 손님의 얼굴이 캔버스에서 놓인 곳
    private Vector3 GuestPosition()
    {
        var expression = display.Current.GetComponent<GuestExpression>();
        Vector3 face = expression != null
            ? (expression.LeftEyePosition + expression.RightEyePosition) * 0.5f
            : display.Current.GetComponent<SpriteRenderer>().bounds.center;
        Vector2 screen = Camera.main.WorldToScreenPoint(face);
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        RectTransformUtility.ScreenPointToWorldPointInRectangle((RectTransform)transform, screen, uiCamera, out Vector3 position);
        return position;
    }

    // 행동할 때가 된 뒤 step.Delay만큼 지났으면 true
    private bool Wait(TutorialStep step)
    {
        bool isNew = !hasStep || stepId != step.Id;
        if (isNew || Time.unscaledTime - step.LastActed < step.Delay && step.LastActed > 0f)
        {
            waited = 0f;
        }
        hasStep = true;
        stepId = step.Id;
        waited += Mathf.Min(Time.unscaledDeltaTime, MaxStep);
        return waited >= step.Delay;
    }

    private void Focus(TutorialStep step, Lesson lesson)
    {
        Vector2 from = transform.InverseTransformPoint(step.From);
        Vector2 to = transform.InverseTransformPoint(step.To);
        Vector2 way = to - from;
        Vector2 center = (from + to) * 0.5f;
        var half = new Vector2(way.magnitude * 0.5f + step.Margin.x, step.Margin.y);
        var goal = new Vector4(center.x, center.y, half.x, half.y);
        float goalAngle = way.sqrMagnitude > 0.01f ? Mathf.Atan2(way.y, way.x) : 0f;
        if (shown <= 0f)
        {
            area = new Vector4(goal.x, goal.y, goal.z * OpenScale, goal.w * OpenScale);
            angle = goalAngle;
            corner = step.Corner * OpenScale;
        }
        float ratio = 1f - Mathf.Exp(-moveSharpness * Time.unscaledDeltaTime);
        area = Vector4.Lerp(area, goal, ratio);
        // 띠는 반 바퀴 돌려도 같은 모양이므로 가까운 쪽으로 돈다.
        float turn = Mathf.Repeat(goalAngle - angle + Mathf.PI * 0.5f, Mathf.PI) - Mathf.PI * 0.5f;
        angle += turn * ratio;
        corner = Mathf.Lerp(corner, step.Corner, ratio);

        guideText.richText = true;
        guideText.text = step.Text;
        guideText.rectTransform.sizeDelta = guideText.GetPreferredValues();
        if (lesson == Lesson.Merge)
        {
            PlaceTextBeside(center, half.x);
        }
        else
        {
            PlaceText(center, half, goalAngle, lesson);
        }
    }

    // 밝은 자리의 바로 위에 두고, 위에 자리가 없으면 아래에 둔다. 손님을 비출 때는 들고 있는 물건과 가깝도록 아래에 먼저 두고,
    // 말 걸기 버튼을 비출 때는 말풍선을 가리지 않도록 아래에 둔다.
    private void PlaceText(Vector2 center, Vector2 half, float goalAngle, Lesson lesson)
    {
        bool isGuest = lesson == Lesson.Watched || lesson == Lesson.Caught;
        Rect screen = ((RectTransform)transform).rect;
        Vector2 size = guideText.rectTransform.sizeDelta;
        float height = Mathf.Abs(Mathf.Sin(goalAngle)) * half.x + Mathf.Abs(Mathf.Cos(goalAngle)) * half.y;
        float offset = height + textGap + size.y * 0.5f;
        bool isAbove = isGuest
            ? center.y - offset < LowestText
            : lesson != Lesson.Talk && center.y + offset + size.y * 0.5f <= screen.yMax - ScreenMargin;
        float limit = Mathf.Max(0f, screen.width * 0.5f - ScreenMargin - size.x * 0.5f);
        float right = (isGuest || lesson == Lesson.Pick && !desk.IsPracticing) && isAbove ? Mathf.Min(limit, BubbleLeft - size.x * 0.5f) : limit;
        float y = center.y + (isAbove ? offset : -offset);
        if (lesson == Lesson.Speech && !isAbove)
        {
            // 말풍선 아래에는 말 걸기 버튼이 있으므로 버튼보다 더 아래에 둔다.
            float buttonBottom = transform.InverseTransformPoint(talkButton.TransformPoint(talkButton.rect.min)).y;
            y = Mathf.Min(y, buttonBottom - textGap - size.y * 0.5f);
        }
        guideText.rectTransform.anchoredPosition = new Vector2(Mathf.Clamp(center.x, -limit, right), y);
    }

    // 위에는 손님의 말이, 아래에는 이미 합친 방울이 있으므로 화면 가운데 쪽 옆에 둔다.
    private void PlaceTextBeside(Vector2 center, float radius)
    {
        float offset = radius + textGap + guideText.rectTransform.sizeDelta.x * 0.5f;
        guideText.rectTransform.anchoredPosition = new Vector2(
            center.x + (center.x > 0f ? -offset : offset), Mathf.Min(center.y, HighestBeside));
    }

    private void Apply()
    {
        shade.gameObject.SetActive(shown > 0f);
        guideText.gameObject.SetActive(shown > 0f);
        Color color = shade.color;
        color.a = darkness * shown;
        shade.color = color;
        guideText.alpha = shown;
        material.SetVector(SizeId, shade.rectTransform.rect.size);
        material.SetVector(CenterId, new Vector2(area.x, area.y));
        material.SetVector(HalfId, new Vector2(area.z, area.w));
        material.SetFloat(CornerId, corner);
        material.SetFloat(AngleId, angle);
        material.SetVector(SideId, speechArea);
        material.SetFloat(SideStrengthId, speechShown);
    }
}

// 씬을 덮어쓰지 않고 에디터와 빌드에서 같은 문구를 사용한다.
internal static class SageTutorialLines
{
    private static readonly System.Collections.Generic.Dictionary<string,string> Lines =
        new System.Collections.Generic.Dictionary<string,string>();
    private static bool loaded;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void Reset()
    {
        Lines.Clear();
        loaded = false;
    }

    public static string Read(string group, string id, string fallback)
    {
        if (!loaded) Load();
        return Lines.TryGetValue(group + "." + id, out var value) ? value : fallback;
    }

    private static void Load()
    {
        loaded = true;
        var data = Resources.Load<TextAsset>("SageTutorial");
        if (data == null) return;
        try
        {
            var rows = DialogueTable.Parse(data.text.TrimStart('\uFEFF'));
            for (int i = 1; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Length != 4 || string.IsNullOrWhiteSpace(row[3])) continue;
                string value = row[3].Replace("\\n", "\n");
                try
                {
                    if (row[1] == "mergeGuide") string.Format(value, "A", 1, 5);
                    else string.Format(value, "A");
                }
                catch (System.FormatException) { Debug.LogWarning("SageTutorial.csv 형식 오류 " + row[1]); continue; }
                Lines[row[0].Trim() + "." + row[1].Trim()] = value;
            }
        }
        catch (System.IO.InvalidDataException e) { Debug.LogWarning("SageTutorial.csv " + e.Message); }
    }
}
