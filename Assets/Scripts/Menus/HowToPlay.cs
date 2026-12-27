using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>게임 방법을 한 쪽씩 넘겨 보는 창. 버튼의 On Click()에 Open을 연결해 사용하고, Esc로도 닫는다.</summary>
public class HowToPlay : MonoBehaviour
{
    [Serializable]
    private class Entry
    {
        public Sprite icon;
        public string title;
        [TextArea(1, 3)] public string text;
    }

    [Serializable]
    private class Page
    {
        public string title;
        public Entry[] entries;
    }

    /// <summary>한 항목을 보여주는 줄.</summary>
    [Serializable]
    private class Row
    {
        public GameObject root;
        public Image icon;
        public TMP_Text title;
        public TMP_Text text;
    }

    [SerializeField] private Page[] pages;

    [Header("연결")]
    [Tooltip("열고 닫을 창 (배경 가림막 포함)")]
    [SerializeField] private GameObject window;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text pageText;
    [SerializeField] private Row[] rows;
    [SerializeField] private Button previousButton;
    [SerializeField] private Button nextButton;
    [SerializeField] private TMP_Text nextLabel;
    [SerializeField] private Button closeButton;
    [SerializeField] private string nextLabelText = "다음";
    [SerializeField] private string lastLabelText = "알겠다!";

    private int current;

    /// <summary>창을 닫았을 때 호출된다.</summary>
    public event Action Closed;

    private void Awake()
    {
        lastLabelText = SageTutorialLines.Read("HowToPlay", "finish", lastLabelText);
        for (int p = 0; p < pages.Length; p++)
        {
            Page page = pages[p];
            page.title = SageTutorialLines.Read("HowToPlay", "page" + (p + 1), page.title);
            for (int i = 0; i < page.entries.Length; i++)
            {
                Entry entry = page.entries[i];
                entry.text = SageTutorialLines.Read("HowToPlay", "entry" + (p + 1) + (i + 1), entry.text);
            }
        }
        window.SetActive(false);
        previousButton.onClick.AddListener(() => Show(current - 1));
        nextButton.onClick.AddListener(OnNextClicked);
        closeButton.onClick.AddListener(Close);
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
        Show(0);
    }

    public void Close()
    {
        window.SetActive(false);
        Closed?.Invoke();
    }

    private void OnNextClicked()
    {
        if (current < pages.Length - 1)
        {
            Show(current + 1);
        }
        else
        {
            Close();
        }
    }

    private void Show(int index)
    {
        current = index;
        Page page = pages[index];
        titleText.text = page.title;
        pageText.text = $"{index + 1} / {pages.Length}";
        previousButton.gameObject.SetActive(index > 0);
        nextLabel.text = index < pages.Length - 1 ? nextLabelText : lastLabelText;
        for (int i = 0; i < rows.Length; i++)
        {
            bool isUsed = i < page.entries.Length;
            rows[i].root.SetActive(isUsed);
            if (isUsed)
            {
                rows[i].icon.sprite = page.entries[i].icon;
                rows[i].title.text = page.entries[i].title;
                rows[i].text.text = page.entries[i].text;
            }
        }
    }
}
