using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>질문 선택지가 뜬 이유. 스스로 말을 건 것이 아니면 하나를 고를 때까지 닫을 수 없다.</summary>
public enum TalkReason
{
    Clicked,
    Silence,
}

/// <summary>말 걸기 버튼과 질문 선택지. 무엇을 묻고 어떻게 되는지는 GuestTalk이 정한다.</summary>
public class TalkMenu : MonoBehaviour
{
    [Header("말 걸기 버튼")]
    [SerializeField] private Button talkButton;
    [SerializeField] private TMP_Text talkLabel;
    [Tooltip("침묵이 길어지면 버튼 뒤에서 깜빡이는 빛")]
    [SerializeField] private Image silenceGlow;
    [SerializeField] private string talkText = "말 걸기";
    [SerializeField] private string silenceText = "침묵이 길다!";
    [SerializeField] private Color talkColor = Color.white;
    [SerializeField] private Color silenceColor = Color.yellow;

    [Header("질문 선택지")]
    [SerializeField] private GameObject choices;
    [Tooltip("선택지 뒤의 빈 곳. 스스로 말을 걸었을 때만, 누르면 선택지를 닫는다")]
    [SerializeField] private Button background;
    [Tooltip("침묵이 길어 어쩔 수 없이 말을 걸 때만 두루마리 위에 나타난다")]
    [SerializeField] private TMP_Text title;
    [SerializeField] private Button[] choiceButtons;
    [SerializeField] private string silenceTitle = "침묵이 너무 길었다! 얼른 말을 걸자";
    [SerializeField, Range(0f, 1f)] private float dim = 0.3f;
    [SerializeField, Range(0f, 1f)] private float forcedDim = 0.6f;

    private bool isForced;

    public bool IsOpen => choices.activeSelf;

    /// <summary>하나를 고를 때까지 닫을 수 없는 선택지가 떠 있는지 여부.</summary>
    public bool IsForced => IsOpen && isForced;

    /// <summary>말 걸기 버튼을 눌렀을 때 호출된다.</summary>
    public event Action TalkClicked;

    /// <summary>질문을 골랐을 때 몇 번째인지 전달한다.</summary>
    public event Action<int> Chosen;

    private void Awake()
    {
        talkButton.onClick.AddListener(() =>
        {
            SageUiClick.Play();
            TalkClicked?.Invoke();
        });
        SageUiBinding.MarkBackground(background, this);
        background.onClick.AddListener(OnBackgroundClicked);
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            int index = i;
            FitLabel(choiceButtons[i].GetComponentInChildren<TMP_Text>(true));
            choiceButtons[i].onClick.AddListener(() =>
            {
                if (!IsOpen) return;
                SageUiClick.Play();
                Chosen?.Invoke(index);
            });
        }
    }

    // 긴 질문은 두루마리를 벗어나지 않도록 줄을 바꾸고, 그래도 넘치면 글자를 줄인다. 짧은 질문은 원래 크기로 둔다.
    private static void FitLabel(TMP_Text label)
    {
        label.textWrappingMode = TextWrappingModes.Normal;
        label.fontSizeMax = label.fontSize;
        label.fontSizeMin = Mathf.Min(label.fontSizeMin, label.fontSizeMax);
        label.enableAutoSizing = true;
    }

    public void Show(IReadOnlyList<string> questions, TalkReason reason)
    {
        isForced = reason != TalkReason.Clicked;
        title.gameObject.SetActive(isForced);
        title.text = silenceTitle;
        title.color = silenceColor;
        background.image.color = new Color(0f, 0f, 0f, isForced ? forcedDim : dim);
        for (int i = 0; i < choiceButtons.Length; i++)
        {
            bool isUsed = i < questions.Count;
            choiceButtons[i].gameObject.SetActive(isUsed);
            if (isUsed)
            {
                choiceButtons[i].GetComponentInChildren<TMP_Text>().text = questions[i];
            }
        }
        choices.SetActive(true);
    }

    public void Hide()
    {
        choices.SetActive(false);
    }

    public void SetButton(bool isShown, bool isSilent)
    {
        talkButton.gameObject.SetActive(isShown);
        talkLabel.text = isSilent ? silenceText : talkText;
        talkLabel.color = isSilent ? silenceColor : talkColor;

        Color glow = silenceColor;
        glow.a = isSilent ? Mathf.PingPong(Time.time * 1.6f, 0.7f) : 0f;
        silenceGlow.color = glow;
    }

    private void OnBackgroundClicked()
    {
        if (IsOpen && !isForced)
        {
            SageUiClick.Play();
            Hide();
        }
    }
}
