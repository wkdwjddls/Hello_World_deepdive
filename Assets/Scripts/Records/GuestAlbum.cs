using System;
using System.Linq;
using System.Text;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 손님 도감. 만난 손님을 고르면 지금까지 본 표정과 이야기를 보여준다. 아직 못 본 것은 가려 둔다.
/// 버튼의 On Click()에 Open / Close를 연결해 사용하고, Esc로도 닫는다.
/// </summary>
public class GuestAlbum : MonoBehaviour
{
    [Serializable]
    private class Page
    {
        public Target guest;
        [Tooltip("그림에서 손님이 차지하는 부분 (0 ~ 1). 둘레의 여백을 빼고 크게 보여준다")]
        public Rect visible = new Rect(0f, 0f, 1f, 1f);
    }

    private const string Unknown = "???";

    // 도감에 보여주는 표정과 순서
    private static readonly Mood[] Moods =
    {
        Mood.Idle, Mood.Suspicious, Mood.Sigh, Mood.Thinking, Mood.Sleepy, Mood.Sleep, Mood.Happy,
    };

    private static readonly string[] MoodNames = { "평소", "의심", "한숨", "생각", "졸림", "잠", "기쁨" };

    [Tooltip("도감에 실을 손님 (목록 칸의 수까지)")]
    [SerializeField] private Page[] pages;
    [SerializeField] private GameObject window;

    [Header("손님 목록")]
    [SerializeField] private Button[] guestButtons;
    [Tooltip("목록 칸 안의 그림 (칸과 같은 순서)")]
    [SerializeField] private Image[] guestPictures;
    [SerializeField] private TMP_Text[] guestNames;
    [Tooltip("아직 못 만난 손님의 그림 색")]
    [SerializeField] private Color lockedColor = Color.black;

    [Header("칸과 버튼의 색")]
    [SerializeField] private Color normalColor = Color.gray;
    [SerializeField] private Color selectedColor = Color.white;

    [Header("고른 손님")]
    [SerializeField] private Image picture;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text storyText;
    [SerializeField] private ScrollRect storyScroll;
    [Tooltip("표정 버튼 7개 (평소, 의심, 한숨, 생각, 졸림, 잠, 기쁨)")]
    [SerializeField] private Button[] moodButtons;
    [Tooltip("만난 손님이 없을 때 보여줄 안내")]
    [SerializeField] private GameObject emptyText;
    [SerializeField] private GameObject detail;

    private Page selected;

    private void Awake()
    {
        window.SetActive(false);
        for (int i = 0; i < guestButtons.Length; i++)
        {
            int index = i;
            guestButtons[i].onClick.AddListener(() => Select(pages[index]));
        }
        for (int i = 0; i < moodButtons.Length; i++)
        {
            Mood mood = Moods[i];
            moodButtons[i].onClick.AddListener(() => ShowMood(mood));
        }
    }

    private void Update()
    {
        if (window.activeSelf && EscapeKey.TryUse())
        {
            Close();
        }
    }

    public void Open()
    {
        window.SetActive(true);
        Page first = pages.FirstOrDefault(page => GuestRecords.IsMet(page.guest.TargetName));
        emptyText.SetActive(first == null);
        detail.SetActive(first != null);
        Select(first);
    }

    public void Close() => window.SetActive(false);

    private void Select(Page page)
    {
        selected = page;
        RefreshList();
        if (page == null)
        {
            return;
        }

        Target guest = page.guest;
        nameText.text = guest.TargetName;
        // 표정 그림이 없는 손님은 표정을 고를 수 없다.
        bool hasMoods = guest.GetComponent<GuestExpression>() != null;
        for (int i = 0; i < moodButtons.Length; i++)
        {
            bool isSeen = GuestRecords.HasSeen(guest.TargetName, Moods[i]);
            moodButtons[i].gameObject.SetActive(hasMoods);
            moodButtons[i].interactable = isSeen;
            moodButtons[i].GetComponentInChildren<TMP_Text>().text = isSeen ? MoodNames[i] : Unknown;
        }
        ShowMood(Mood.Idle);
        storyText.text = StoryOf(guest);
        storyScroll.verticalNormalizedPosition = 1f;
    }

    private void RefreshList()
    {
        for (int i = 0; i < guestButtons.Length; i++)
        {
            bool isUsed = i < pages.Length;
            guestButtons[i].gameObject.SetActive(isUsed);
            if (!isUsed)
            {
                continue;
            }

            Target guest = pages[i].guest;
            bool isMet = GuestRecords.IsMet(guest.TargetName);
            guestButtons[i].interactable = isMet;
            guestButtons[i].image.color = pages[i] == selected ? selectedColor : normalColor;
            Draw(guestPictures[i], pages[i], Mood.Idle);
            guestPictures[i].color = isMet ? Color.white : lockedColor;
            guestNames[i].text = isMet ? guest.TargetName : Unknown;
        }
    }

    private void ShowMood(Mood mood)
    {
        Draw(picture, selected, mood);
        for (int i = 0; i < moodButtons.Length; i++)
        {
            moodButtons[i].image.color = Moods[i] == mood ? selectedColor : normalColor;
        }
    }

    // 손님이 있는 부분이 액자에 꽉 차도록 그림을 키우고 옮긴다. 넘치는 여백은 액자(Rect Mask 2D)가 가린다.
    private static void Draw(Image image, Page page, Mood mood)
    {
        image.sprite = PictureOf(page.guest, mood);
        Vector2 frame = ((RectTransform)image.transform.parent).rect.size;
        Vector2 size = image.sprite.rect.size;
        Vector2 visible = size * page.visible.size;
        size *= Mathf.Min(frame.x / visible.x, frame.y / visible.y);
        image.rectTransform.sizeDelta = size;
        image.rectTransform.anchoredPosition = (new Vector2(0.5f, 0.5f) - page.visible.center) * size;
    }

    private static Sprite PictureOf(Target guest, Mood mood)
    {
        var expression = guest.GetComponent<GuestExpression>();
        return expression != null ? expression.PictureOf(mood) : guest.GetComponent<SpriteRenderer>().sprite;
    }

    private static string StoryOf(Target guest)
    {
        var story = new StringBuilder();
        AddPart(story, "질문", guest.Question);
        AddPart(story, "현자의 대답", GuestRecords.IsAnswered(guest.TargetName) ? string.Join(" ", guest.AnswerPieces) : Unknown);
        for (int i = 0; i < guest.Topics.Count; i++)
        {
            bool isHeard = GuestRecords.HasHeard(guest.TargetName, i);
            string text = isHeard
                ? $"“{guest.Topics[i].RightQuestion}”\n{string.Join("\n", guest.Topics[i].Confession)}"
                : Unknown;
            AddPart(story, $"이야기 {i + 1}", text);
        }
        return story.ToString();
    }

    private static void AddPart(StringBuilder story, string title, string text)
    {
        if (story.Length > 0)
        {
            story.Append("\n\n");
        }
        story.Append($"<color=#D6CF9C><size=80%>{title}</size></color>\n{text}");
    }
}
