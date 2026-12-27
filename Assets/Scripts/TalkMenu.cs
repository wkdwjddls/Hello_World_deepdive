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
    [SerializeField] private TMP_Text title;
    [SerializeField] private Button[] choiceButtons;
    [SerializeField] private string chooseTitle = "무엇을 물어볼까?";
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
            choiceButtons[i].onClick.AddListener(() =>
            {
                if (!IsOpen) return;
                SageUiClick.Play();
                Chosen?.Invoke(index);
            });
        }
    }

    public void Show(IReadOnlyList<string> questions, TalkReason reason)
    {
        isForced = reason != TalkReason.Clicked;
        title.text = reason switch
        {
            TalkReason.Silence => silenceTitle,
            _ => chooseTitle,
        };
        title.color = isForced ? silenceColor : talkColor;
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
