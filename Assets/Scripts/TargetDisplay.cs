using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using TMPro;
using Random = UnityEngine.Random;

/// <summary>
/// 방문객 프리팹을 하나씩 화면 중앙에 서서히 등장시키고, 말풍선에 질문과 대사를 표시한다.
/// </summary>
public class TargetDisplay : MonoBehaviour
{
    [Header("등장할 방문객 프리팹 ")]
    [SerializeField] private Target[] targetPrefabs;
    [Tooltip("테스트용. 넣어 두면 위의 목록 대신 이 손님들만 등장한다. 비우면 원래대로 돌아간다")]
    [SerializeField] private Target[] onlyTargets;
    [Tooltip("판마다 첫 손님을 튜토리얼로 진행한다. 끄면 첫 손님부터 바로 실전이다")]
    [SerializeField] private bool startsWithTutorial = true;
    [SerializeField] private Transform spawnPoint;

    [Header("등장과 퇴장 (초)")]
    [Tooltip("손님이 서서히 나타나는 시간. 다 나타난 뒤에 질문하고 제한 시간이 흐른다")]
    [SerializeField, Min(0f)] private float appearDuration = 2f;
    [Tooltip("손님이 서서히 사라지는 시간")]
    [SerializeField, Min(0f)] private float leaveDuration = 1.8f;

    [Header("말풍선")]
    [SerializeField] private GameObject speechBubble;
    [SerializeField] private TypedText speechText;

    [Header("현자 대화창")]
    [SerializeField, Range(0f, 0.4f)] private float sageBottom = 0.047f;
    [SerializeField, Range(0.01f, 0.08f)] private float sageInterval = 0.032f;
    private RectTransform sagePanel;
    private TextMeshProUGUI sageLine;
    [Header("메인 질문 강조")]
    [SerializeField] private Color keywordColor = new Color32(157, 47, 23, 255);
    private TMP_Text guestLabel;
    private bool[] keywordMask;
    private bool typingSage;

    internal event Action PreparingRun;
    internal event Action<Target[], int, bool, bool> VisitStarting;

    // Awake에서 타로가 초기화되고 방문 순서가 결정된 뒤, 첫 손님이 오기 전에 호출한다.
    internal void ResumeVisit(Target[] order, int index, bool story, bool tutorial)
    {
        roster = order;
        nextIndex = index;
        storyMode = story;
        startsWithTutorial = tutorial;
        skipGuestGap = true;
        isPrepared = true;
    }

    private static readonly string[] StoryKeys =
    {
        "Target_11_Samuel", "Target_16_Lady", "Target_07_Victor", "Target_17_Hunter",
        "Target_18_Dwarf", "Target_05_Noah", "Target_19_Noble", "Target_06_Grace"
    };

    private Target[] roster;
    private bool storyMode;
    private bool skipGuestGap;
    // 물건을 익히는 과정을 이미 마쳤거나, 실패한 손님부터 이어서 하느라 필요 없는지 여부
    private bool isPrepared;
    [SerializeField] private bool showVisitEpilogue = true;
    // 테스트 플레이에서 고른 첫 손님. 고르지 않았으면 null.
    private Target firstTarget;
    private int nextIndex;
    private string spokenLine;

    /// <summary>등장할 수 있는 모든 손님의 프리팹.</summary>
    public IReadOnlyList<Target> Guests => onlyTargets.Length > 0 ? onlyTargets : targetPrefabs;

    /// <summary>이번 판에 등장하는 손님의 수.</summary>
    public int GuestCount => roster.Length;

    /// <summary>아직 등장하지 않은 손님이 있는지 여부.</summary>
    public bool HasNext => nextIndex < roster.Length;

    /// <summary>손님이 다 사라졌을 때 호출된다.</summary>
    public event Action TargetLeft;

    /// <summary>새 손님이 다 나타났을 때 호출된다. 남은 손님이 없으면 null을 전달한다.</summary>
    public event Action<Target> TargetChanged;

    /// <summary>지금 질문하고 있는 손님. 없거나 아직 나타나는 중이면 null.</summary>
    public Target Current { get; private set; }

    /// <summary>
    /// 튜토리얼로 진행하는 첫 손님인지 여부. 이 손님은 의심하지 않고 시간이 다 돼도 떠나지 않으며, 컨닝은 모두 튜토리얼로 진행한다.
    /// </summary>
    public bool IsTutorial { get; private set; }

    internal CheatDesk Desk { get; set; }

    /// <summary>첫 손님이 오기 전에 물건을 익히는 중인지 여부.</summary>
    public bool IsPracticing => Desk != null && Desk.IsPracticing;

    /// <summary>손님의 말풍선. 할 말이 없으면 꺼져 있다.</summary>
    public RectTransform SpeechBubble => (RectTransform)speechBubble.transform;

    /// <summary>말풍선에 아직 글자가 나타나는 중인지 여부.</summary>
    public bool IsTyping => typingSage || (speechBubble.activeInHierarchy && speechText.IsTyping);

#if UNITY_EDITOR || DEVELOPMENT_BUILD
    // 씬을 다시 불러오는 한 프레임 동안만 목적지를 유지한다.
    private static int pendingJump;
    private bool reloading;
    private CheatDesk debugDesk;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetJump() => pendingJump = 0;

    private void Update()
    {
        if (reloading || GameClock.IsPaused) return;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        if (keyboard == null || keyboard.ctrlKey.isPressed || keyboard.altKey.isPressed ||
            keyboard.shiftKey.isPressed) return;
        // 수정구슬은 자판 위 숫자와 숫자패드를 모두 사용한다.
        if (debugDesk != null && debugDesk.OpenGame is CrystalBallGame) return;
        var events = UnityEngine.EventSystems.EventSystem.current;
        var selected = events == null ? null : events.currentSelectedGameObject;
        if (selected != null && (selected.GetComponentInParent<TMP_InputField>() != null ||
            selected.GetComponentInParent<InputField>() != null)) return;
        for (int i = 0; i < 9; i++)
        {
            var digit = (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Digit1 + i);
            var pad = (UnityEngine.InputSystem.Key)((int)UnityEngine.InputSystem.Key.Numpad1 + i);
            if (!keyboard[digit].wasPressedThisFrame && !keyboard[pad].wasPressedThisFrame) continue;
            var scene = gameObject.scene;
            if (scene.buildIndex < 0)
            {
                Debug.LogWarning("라운드 이동은 빌드 목록에 등록된 Play 씬에서 사용할 수 있습니다.");
                return;
            }
            reloading = true;
            pendingJump = i + 1;
            GameClock.SetSpeed(1f);
            UnityEngine.SceneManagement.SceneManager.LoadScene(scene.buildIndex);
            return;
        }
    }

    private IEnumerator PreviewEnding()
    {
        yield return null;
        yield return Epilogue();
        if (!reloading) UnityEngine.SceneManagement.SceneManager.LoadScene("Ending");
    }
#endif

    private IEnumerator Start()
    {
        Say(null);
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        debugDesk = UnityEngine.Object.FindFirstObjectByType<CheatDesk>(FindObjectsInactive.Include);
        int jump = pendingJump;
        pendingJump = 0;
        if (jump != 0)
        {
            // 테스트 시작 메뉴의 임의 손님 설정보다 명시적인 숫자 이동을 우선한다.
            firstTarget = null;
        }
#endif
        var guests = Guests.Where(t => t != null).ToArray();
        if (guests.Length == 0)
        {
            roster = Array.Empty<Target>();
            Debug.LogError("[방문 순서] Play 씬에 손님 프리팹이 없습니다.", this);
            return ShowNext();
        }
        // 정상 CSV의 방문 순서를 최우선으로 사용한다. 데이터 오류가 나도 순서를 섞지 않는다.
        var orders = guests.Select(t => DialogueTable.GetVisit(t)?.Order ?? 0).ToArray();
        bool valid = orders.All(n => n > 0) && orders.Distinct().Count() == guests.Length &&
                     (guests.Length != StoryKeys.Length || orders.Max() == StoryKeys.Length);
        bool full = guests.Length == StoryKeys.Length &&
                    new HashSet<string>(guests.Select(t => t.DialogueKey)).SetEquals(StoryKeys);
        storyMode = firstTarget == null && full;
        if (valid)
        {
            roster = guests.OrderBy(t => DialogueTable.GetVisit(t).Order).ToArray();
        }
        else
        {
            Debug.LogWarning("[방문 순서] CSV 누락 또는 중복. 고정 순서를 사용합니다. " +
                string.Join(", ", guests.Select((t, i) => t.DialogueKey + "=" + orders[i])), this);
            roster = guests.OrderBy(t => {
                int index = Array.IndexOf(StoryKeys, t.DialogueKey);
                return index < 0 ? int.MaxValue : index;
            }).ToArray();
        }
        if (firstTarget != null)
        {
            roster = roster.Where(each => each != firstTarget).Prepend(firstTarget).ToArray();
        }
#if UNITY_EDITOR || DEVELOPMENT_BUILD
        if (jump == 9) return PreviewEnding();
        if (jump >= 1 && jump <= 8)
        {
            if (storyMode)
            {
                nextIndex = jump - 1;
                startsWithTutorial = jump == 1;
                skipGuestGap = true;
                Debug.Log($"[Debug] {jump}번째 방문객: {roster[nextIndex].TargetName}");
            }
            else Debug.LogWarning("방문객 8명의 CSV 방문 순서를 확인하세요. 기본 순서로 시작합니다.");
        }
#endif
        PreparingRun?.Invoke();
        Debug.Log("[방문 순서] " + string.Join(" → ", roster.Select(t => t.TargetName)) +
            $" (시작 {nextIndex + 1}번)", this);
        return ShowNext();
    }

    /// <summary>테스트용. 이 손님부터 튜토리얼 없이 시작한다. 첫 손님이 등장하기 전에 부른다.</summary>
    public void StartWith(Target prefab)
    {
        firstTarget = prefab;
        startsWithTutorial = false;
    }

    /// <summary>지금 손님을 내보내고 다음 손님을 등장시킨다. 남은 손님이 없으면 Current가 null인 채로 끝난다.</summary>
    public IEnumerator ShowNext()
    {
        bool afterFarmer = Current != null && nextIndex == 1 && Current.DialogueKey == "Target_11_Samuel";
        if (Current != null)
        {
            Say(null);
            yield return Fade(Current, 1f, 0f, leaveDuration);
            Destroy(Current.gameObject);
            Current = null;
            IsTutorial = false;
            TargetLeft?.Invoke();
        }

        if (!HasNext)
        {
            if (storyMode && showVisitEpilogue) yield return Epilogue();
            TargetChanged?.Invoke(null);
            yield break;
        }

        IsTutorial = startsWithTutorial && nextIndex == 0;
        if (!isPrepared && Desk != null)
        {
            isPrepared = true;
            if (IsTutorial)
            {
                yield return Desk.Practice();
            }
            else
            {
                Desk.SkipPractice();
            }
        }
        // 프리팹의 위치는 손님마다 등장 지점에서 비켜서는 거리이다.
        bool firstInScene = nextIndex == 0 || skipGuestGap;
        skipGuestGap = false;
        if (!firstInScene)
        {
            // 앞 손님 퇴장 완료부터 다음 손님의 페이드인 시작까지 초인종 선행 시간 포함.
            float gap = Random.Range(3f, 5f);
            if (afterFarmer)
            {
                string thought = SageTutorialLines.Read("CheatTutorial", "afterFarmer",
                    "휴, 앞으로도 이렇게 시선을 돌려놓고 조언에 필요한 자료를 찾으면 되겠어.");
                // 독백도 손님 사이의 대기 시간에 포함한다.
                float reading = Mathf.Min(4.8f, 1.15f + thought.Length * (sageInterval + .05f));
                gap = Mathf.Max(gap, reading + DoorbellLead);
                float ringAt = Time.time + gap - DoorbellLead;
                yield return SpeakSage(thought);
                if (Time.time < ringAt) yield return new WaitForSeconds(ringAt - Time.time);
            }
            else yield return new WaitForSeconds(gap - DoorbellLead);
        }
        VisitStarting?.Invoke(roster, nextIndex, storyMode, startsWithTutorial);
        Target prefab = roster[nextIndex];
        Target next = Instantiate(prefab, spawnPoint.position + prefab.transform.position, Quaternion.identity);
        nextIndex++;
        yield return Fade(next, 0f, 1f, appearDuration, firstInScene);
        var visit = DialogueTable.GetVisit(next);
        if (visit != null)
        {
            yield return Speak(next.TargetName, visit.Intro[0]);
            yield return Speak("현자", visit.Intro[1]);
            yield return Speak(next.TargetName, visit.Intro[2]);
        }
        Current = next;
        Say(Current.Question);
        // 부른 쪽이 질문이 끝나기를 기다리지 않도록 따로 돌린다.
        StartCoroutine(SkipTyping(Current.Question));
        TargetChanged?.Invoke(Current);
    }

    // 이 대사의 글자가 나타나는 동안 화면을 누르면 남은 글자를 한꺼번에 보여준다.
    private IEnumerator SkipTyping(string line)
    {
        // 앞 대사를 넘긴 입력이 이 대사까지 넘기지 않게 한다.
        yield return null;
        while (IsTyping && spokenLine == line)
        {
            if (SkipPressed()) speechText.Complete();
            yield return null;
        }
    }

    // 마우스 왼쪽 버튼과 터치를 모두 받는다.
    private static bool SkipPressed()
    {
        var pointer = UnityEngine.InputSystem.Pointer.current;
        return !GameClock.IsPaused && pointer != null && pointer.press.wasPressedThisFrame;
    }

    private IEnumerator Speak(string speaker, string line)
    {
        if (speaker == "현자")
        {
            yield return SpeakSage(line);
            yield break;
        }
        Say(line);
        yield return SkipTyping(line);
        float left = 1.0f + line.Length * 0.05f;
        while (left > 0f)
        {
            if (SkipPressed()) break;
            left -= Time.deltaTime;
            yield return null;
        }
    }

    private static RectTransform Region(Transform parent, string id, float x, float y, float w, float h)
    {
        var r = new GameObject(id, typeof(RectTransform)).GetComponent<RectTransform>();
        r.SetParent(parent, false);
        r.anchorMin = new Vector2(x,y);
        r.anchorMax = new Vector2(x+w,y+h);
        r.offsetMin = r.offsetMax = Vector2.zero;
        return r;
    }

    private static TextMeshProUGUI Label(RectTransform area, TMP_Text sample, Color32 ink, float size)
    {
        var text = area.gameObject.AddComponent<TextMeshProUGUI>();
        if (sample != null && sample.font != null) text.font = sample.font;
        text.color = ink;
        text.raycastTarget = false;
        text.alignment = TextAlignmentOptions.Center;
        text.richText = false;
        text.enableAutoSizing = true;
        text.fontSizeMin = 8f;
        text.fontSizeMax = size;
        return text;
    }

    private void ShowSage(string message)
    {
        HideSage();
        if (sagePanel == null)
        {
            var canvas = SpeechBubble.GetComponentInParent<Canvas>(true);
            Transform parent = canvas != null ? canvas.rootCanvas.transform : SpeechBubble.parent;
            var sample = speechText.GetComponent<TMP_Text>();
            if (!sample) sample = speechBubble.GetComponentInChildren<TMP_Text>(true);
            sagePanel = Region(parent,"SageDialogue",0,0,1,1);
            var group = sagePanel.gameObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;
            var paper = Region(sagePanel,"Parchment",0,0,1,1);
            var fit = paper.gameObject.AddComponent<AspectRatioFitter>();
            fit.aspectRatio = 818f / 222f;
            fit.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            var art = paper.gameObject.AddComponent<RawImage>();
            art.texture = Resources.Load<Texture2D>("SageParchment");
            art.raycastTarget = false;
            if (!art.texture) art.color = new Color32(207,208,190,255);
            sageLine = Label(Region(paper,"Line",.084f,.18f,.832f,.582f),sample,
                new Color32(48,32,23,255),29f);
            sageLine.alignment = TextAlignmentOptions.Center;
        }
        float height = .20556f;
        sagePanel.anchorMin = new Vector2(.05f,sageBottom);
        sagePanel.anchorMax = new Vector2(.95f,sageBottom + height);
        sagePanel.offsetMin = sagePanel.offsetMax = Vector2.zero;
        sagePanel.gameObject.SetActive(true);
        sageLine.text = message;
        sageLine.maxVisibleCharacters = int.MaxValue;
        sageLine.ForceMeshUpdate();
    }

    public void HideSage()
    {
        typingSage = false;
        if (sagePanel != null) sagePanel.gameObject.SetActive(false);
    }

    public IEnumerator SpeakSage(string line)
    {
        Say(null);
        ShowSage(line);
        int count = sageLine.textInfo.characterCount;
        typingSage = true;
        sageLine.maxVisibleCharacters = 0;
        yield return null;
        float elapsed = 0f;
        float hold = 1f + count * .05f;
        while (sagePanel != null && sagePanel.gameObject.activeSelf)
        {
            if (!GameClock.IsPaused)
            {
                bool clicked = SkipPressed();
                if (typingSage)
                {
                    elapsed += Time.deltaTime;
                    int shown = clicked ? count : Mathf.Min(count, 1 + Mathf.FloorToInt(elapsed / Mathf.Max(.001f, sageInterval)));
                    sageLine.maxVisibleCharacters = shown;
                    typingSage = shown < count;
                }
                else
                {
                    hold -= Time.deltaTime;
                    if (clicked || hold <= 0f) break;
                }
            }
            yield return null;
        }
        HideSage();
    }

    private void OnDestroy()
    {
        if (guestLabel != null) guestLabel.OnPreRenderText -= TintKeywords;
        if (sagePanel != null) Destroy(sagePanel.gameObject);
    }

    private static bool PageClick()
    {
        var mouse = UnityEngine.InputSystem.Mouse.current;
        var keyboard = UnityEngine.InputSystem.Keyboard.current;
        return (mouse != null && mouse.leftButton.wasPressedThisFrame) ||
            (keyboard != null && keyboard.spaceKey.wasPressedThisFrame);
    }

    private static IEnumerator FadePage(CanvasGroup page, float start, float end)
    {
        float t = 0f;
        while (t < .44f)
        {
            if (!GameClock.IsPaused) t += Time.unscaledDeltaTime;
            page.alpha = Mathf.SmoothStep(start, end, t / .44f);
            yield return null;
        }
        page.alpha = end;
    }

    private IEnumerator Epilogue()
    {
        // 일반 클리어와 9번 미리보기에서 동일한 순서로 한 번씩 재생한다.
        yield return FarmerEpilogue();
        var asset = Resources.Load<TextAsset>("SageEnding/Captions");
        List<string[]> rows = null;
        if (asset != null)
        {
            try { rows = DialogueTable.Parse(asset.text.TrimStart('\uFEFF')).Skip(1).ToList(); }
            catch (System.IO.InvalidDataException error) { Debug.LogWarning(error.Message); }
        }
        // CSV에서 실제로 사용하는 그림만 한 번씩 로드한다.
        var pages = new Dictionary<int, Texture2D>();
        bool valid = rows != null && rows.Count > 0;
        if (valid)
        {
            foreach (var entry in rows)
            {
                if (entry.Length != 2 || !int.TryParse(entry[0], out int pageId) || pageId < 1)
                {
                    valid = false;
                    break;
                }
                if (pages.ContainsKey(pageId)) continue;
                var texture = Resources.Load<Texture2D>("SageEnding/Page" + pageId);
                if (texture == null)
                {
                    Debug.LogWarning($"SageEnding/Page{pageId} 그림 누락");
                    valid = false;
                    break;
                }
                pages.Add(pageId, texture);
            }
        }
        if (!valid)
        {
            Debug.LogWarning("SageEnding 리소스를 확인하세요. 컷신을 건너뜁니다.");
            yield break;
        }
        Say(null);
        HideSage();
        var root = new GameObject("SageEnding", typeof(RectTransform), typeof(Canvas),
            typeof(CanvasScaler), typeof(GraphicRaycaster), typeof(CanvasGroup));
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 500;
        var scaler = root.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920,1080);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var overlay = root.GetComponent<CanvasGroup>();
        overlay.alpha = 0f;
        var black = new GameObject("Matte",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
        black.rectTransform.SetParent(root.transform,false);
        black.rectTransform.anchorMin = Vector2.zero;
        black.rectTransform.anchorMax = Vector2.one;
        black.rectTransform.offsetMin = black.rectTransform.offsetMax = Vector2.zero;
        black.color = Color.black;
        var image = new GameObject("Page",typeof(RectTransform),typeof(RawImage),typeof(CanvasGroup))
            .GetComponent<RawImage>();
        image.rectTransform.SetParent(root.transform,false);
        image.rectTransform.sizeDelta = new Vector2(1920,1080);
        var opacity = image.GetComponent<CanvasGroup>();
        opacity.alpha = 0f;
        var text = new GameObject("Caption",typeof(RectTransform),typeof(TextMeshProUGUI))
            .GetComponent<TextMeshProUGUI>();
        text.rectTransform.SetParent(image.transform,false);
        // OpeningSequence.Fit과 같은 1920 x 1080 기준. CaptionText 안쪽 여백도 동일하게 적용.
        var caption = text.rectTransform;
        caption.anchorMin = caption.anchorMax = caption.pivot = new Vector2(.5f, .5f);
        caption.sizeDelta = new Vector2(1650f, 176f);
        caption.anchoredPosition = new Vector2(0f, -1080f * .36667f - 24f);
        text.margin = new Vector4(36f, 14f, 36f, 14f);
        var sample = speechBubble.GetComponentInChildren<TMP_Text>(true);
        if (sample && sample.font) text.font = sample.font;
        text.color = new Color32(42, 22, 15, 255);
        text.alignment = TextAlignmentOptions.Top;
        text.richText = false;
        text.enableAutoSizing = false;
        text.fontSize = 40f;
        text.maxVisibleLines = int.MaxValue;
        text.raycastTarget = false;
        try
        {
            yield return FadePage(overlay,0f,1f);
            foreach (var row in rows)
            {
                var next = pages[int.Parse(row[0])];
                if (image.texture != next)
                {
                    if (image.texture != null) yield return FadePage(opacity,1f,0f);
                    text.text = "";
                    image.texture = next;
                    yield return FadePage(opacity,0f,1f);
                }
                text.text = row[1].Replace("\\n","\n");
                text.maxVisibleCharacters = int.MaxValue;
                text.ForceMeshUpdate();
                int count = text.textInfo.characterCount;
                text.maxVisibleCharacters = 0;
                float elapsed = 0f;
                float duration = row == rows[rows.Count-1] ? 4.5f : Mathf.Max(3f,1.4f + count*.081f);
                while (elapsed < duration)
                {
                    yield return null;
                    if (GameClock.IsPaused) continue;
                    if (PageClick())
                    {
                        if (text.maxVisibleCharacters >= count) break;
                        elapsed = count * .035f;
                        text.maxVisibleCharacters = count;
                        continue;
                    }
                    elapsed += Time.unscaledDeltaTime;
                    text.maxVisibleCharacters = Mathf.Min(count,1 + Mathf.FloorToInt(elapsed / .035f));
                }
            }
            yield return FadePage(opacity,1f,0f);
            yield return FadePage(overlay,1f,0f);
        }
        finally { Destroy(root); }
    }

    private IEnumerator FarmerEpilogue()
    {
        var asset = Resources.Load<TextAsset>("SageEpilogue");
        Target prefab = roster?.FirstOrDefault(t => t != null && t.DialogueKey == "Target_11_Samuel");
        if (asset == null || prefab == null)
        {
            Debug.LogWarning("사무엘 프리팹 또는 SageEpilogue.csv가 없어 재방문 대화를 건너뜁니다.");
            yield break;
        }
        List<string[]> lines;
        try { lines = DialogueTable.Parse(asset.text.TrimStart('\uFEFF')); }
        catch (System.IO.InvalidDataException e) { Debug.LogWarning(e.Message); lines = null; }
        if (lines == null || lines.Count < 3 || lines.Any(x => x.Length != 3)) yield break;
        float returnAt = Time.time + Random.Range(3f, 5f) - DoorbellLead;
        yield return Speak(lines[1][1], lines[1][2]);
        Say(null);
        if (Time.time < returnAt) yield return new WaitForSeconds(returnAt - Time.time);
        var farmer = Instantiate(prefab, spawnPoint.position + prefab.transform.position, Quaternion.identity);
        yield return Fade(farmer, 0f, 1f, appearDuration);
        foreach (var row in lines.Skip(2)) yield return Speak(row[1], row[2]);
        Say(null);
        yield return Fade(farmer, 1f, 0f, leaveDuration);
        Destroy(farmer.gameObject);
    }

    private const float DoorbellLead = 0.2f;

    private static IEnumerator Fade(Target target, float from, float to, float duration, bool firstGuest = false)
    {
        SpriteRenderer body = target.GetComponent<SpriteRenderer>();
        var expression = target.GetComponent<GuestExpression>();
        Color color = body.color;
        float fullAlpha = color.a;
        if (from == 0f && to == 1f)
        {
            // 프리팹 초기화와 첫 씬 전환을 먼저 마친다. 초인종이 울릴 때는 손님을 숨긴다.
            color.a = 0f;
            body.color = color;
            if (expression != null) expression.Presence = 0f;
            yield return null;
            if (firstGuest) yield return new WaitForSecondsRealtime(0.75f);
            while (GameClock.IsPaused) yield return null;
            SageAudio.Play("new_customer", 0.6f);
            yield return new WaitForSeconds(DoorbellLead);
        }
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float shown = Mathf.SmoothStep(from, to, t / duration);
            color.a = fullAlpha * shown;
            body.color = color;
            if (expression != null)
            {
                expression.Presence = shown;
            }
            yield return null;
        }
        color.a = fullAlpha * to;
        body.color = color;
        if (expression != null)
        {
            expression.Presence = to;
        }
    }

    // 원문과 타이핑 길이는 그대로 유지한다. 튜토리얼에서 질문을 다시 띄울 때도 적용한다.
    private void PrepareKeywords(string line)
    {
        keywordMask = null;
        if (Current == null || string.IsNullOrEmpty(line) || line != Current.Question) return;
        var visit = DialogueTable.GetVisit(Current);
        if (visit == null || visit.Keywords == null) return;
        if (guestLabel == null)
        {
            guestLabel = speechText.GetComponent<TMP_Text>();
            if (guestLabel == null) guestLabel = speechText.GetComponentInChildren<TMP_Text>(true);
            if (guestLabel == null) guestLabel = speechBubble.GetComponentInChildren<TMP_Text>(true);
            if (guestLabel == null) return;
            guestLabel.OnPreRenderText += TintKeywords;
        }
        keywordMask = new bool[line.Length];
        foreach (string key in visit.Keywords)
        {
            if (string.IsNullOrWhiteSpace(key)) continue;
            int start = 0;
            while ((start = line.IndexOf(key, start, StringComparison.Ordinal)) >= 0)
            {
                for (int j = start; j < start + key.Length; j++) keywordMask[j] = true;
                start += key.Length;
            }
        }
    }

    private void TintKeywords(TMP_TextInfo info)
    {
        if (keywordMask == null) return;
        Color32 accent = keywordColor;
        for (int i = 0; i < info.characterCount; i++)
        {
            var ch = info.characterInfo[i];
            if (!ch.isVisible || ch.index < 0 || ch.index >= keywordMask.Length || !keywordMask[ch.index]) continue;
            var colors = info.meshInfo[ch.materialReferenceIndex].colors32;
            for (int v = ch.vertexIndex; v < ch.vertexIndex + 4; v++)
            {
                accent.a = colors[v].a;
                colors[v] = accent;
            }
        }
    }

    /// <summary>말풍선에 대사를 한 글자씩 표시한다. 이미 하고 있는 말이면 그대로 두고, 내용이 없으면 말풍선을 숨긴다.</summary>
    public void Say(string line)
    {
        bool hasLine = !string.IsNullOrWhiteSpace(line);
        if (!hasLine || line != spokenLine) PrepareKeywords(line);
        speechBubble.SetActive(hasLine);
        if (hasLine && line != spokenLine)
        {
            speechText.Show(line);
        }
        spokenLine = hasLine ? line : null;
    }
}
