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
    [Tooltip("켜면 판마다 등장 순서를 섞는다. 끄면 목록의 위에서부터 등장한다")]
    [SerializeField] private bool isShuffled = true;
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

    private Target[] roster;
    private bool storyMode;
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

    /// <summary>손님의 말풍선. 할 말이 없으면 꺼져 있다.</summary>
    public RectTransform SpeechBubble => (RectTransform)speechBubble.transform;

    /// <summary>말풍선에 아직 글자가 나타나는 중인지 여부.</summary>
    public bool IsTyping => typingSage || (speechBubble.activeInHierarchy && speechText.IsTyping);

    private IEnumerator Start()
    {
        Say(null);
        storyMode = firstTarget == null && Guests.Count == 8 &&
            Guests.Select(t => DialogueTable.GetVisit(t)?.Order ?? 0).OrderBy(x => x).SequenceEqual(Enumerable.Range(1,8));
        roster = storyMode ? Guests.OrderBy(t => DialogueTable.GetVisit(t).Order).ToArray() : isShuffled ? Guests.OrderBy(_ => Random.value).ToArray() : Guests.ToArray();
        if (firstTarget != null)
        {
            roster = roster.Where(each => each != firstTarget).Prepend(firstTarget).ToArray();
        }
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
        // 프리팹의 위치는 손님마다 등장 지점에서 비켜서는 거리이다.
        if (nextIndex > 0)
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
        Target prefab = roster[nextIndex];
        Target next = Instantiate(prefab, spawnPoint.position + prefab.transform.position, Quaternion.identity);
        nextIndex++;
        yield return Fade(next, 0f, 1f, appearDuration, nextIndex == 1);
        var visit = DialogueTable.GetVisit(next);
        if (visit != null)
        {
            yield return Speak(next.TargetName, visit.Intro[0]);
            yield return Speak("현자", visit.Intro[1]);
            yield return Speak(next.TargetName, visit.Intro[2]);
        }
        Current = next;
        Say(Current.Question);
        TargetChanged?.Invoke(Current);
    }

    private IEnumerator Speak(string speaker, string line)
    {
        if (speaker == "현자")
        {
            yield return SpeakSage(line);
            yield break;
        }
        Say(line);
        yield return null;
        while (IsTyping) yield return null;
        float left = 1.0f + line.Length * 0.05f;
        while (left > 0f)
        {
            var mouse = UnityEngine.InputSystem.Mouse.current;
            if (!GameClock.IsPaused && mouse != null && mouse.leftButton.wasPressedThisFrame) break;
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
                var mouse = UnityEngine.InputSystem.Mouse.current;
                bool clicked = mouse != null && mouse.leftButton.wasPressedThisFrame;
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

    private IEnumerator Epilogue()
    {
        var asset = Resources.Load<TextAsset>("SageEpilogue");
        if (asset == null) yield break;
        List<string[]> lines;
        try { lines = DialogueTable.Parse(asset.text.TrimStart('\uFEFF')); }
        catch (System.IO.InvalidDataException e) { Debug.LogWarning(e.Message); lines = null; }
        if (lines == null || lines.Count < 3 || lines.Any(x => x.Length != 3)) yield break;
        float returnAt = Time.time + Random.Range(3f, 5f) - DoorbellLead;
        yield return Speak(lines[1][1], lines[1][2]);
        Say(null);
        if (Time.time < returnAt) yield return new WaitForSeconds(returnAt - Time.time);
        Target prefab = roster[0];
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
