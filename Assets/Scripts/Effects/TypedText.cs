using TMPro;
using UnityEngine;

/// <summary>글을 한 글자씩 드러낸다. 글 전체의 자리를 먼저 잡아 두므로 말풍선의 크기와 줄바꿈은 움직이지 않는다.</summary>
[RequireComponent(typeof(TMP_Text))]
public class TypedText : MonoBehaviour
{
    [Tooltip("한 글자가 나타나는 간격(초)")]
    [SerializeField, Min(0f)] private float interval = 0.04f;
    [Tooltip("아무리 긴 글이라도 이 시간(초) 안에 다 나타난다")]
    [SerializeField, Min(0.01f)] private float maxDuration = 1.5f;

    private TMP_Text label;
    private int length;
    private float shown;

    /// <summary>아직 글자가 나타나는 중인지 여부.</summary>
    public bool IsTyping => isActiveAndEnabled;

    /// <summary>처음부터 한 글자씩 보여준다.</summary>
    public void Show(string text)
    {
        if (label == null)
        {
            label = GetComponent<TMP_Text>();
        }

        label.maxVisibleCharacters = 0;
        label.text = text;
        length = label.GetTextInfo(text).characterCount;
        shown = 0f;
        enabled = true;
    }

    /// <summary>남은 글자를 한꺼번에 보여준다.</summary>
    public void Complete()
    {
        if (!enabled || label == null) return;
        shown = length;
        label.maxVisibleCharacters = length;
        enabled = false;
    }

    private void Update()
    {
        float duration = Mathf.Min(length * interval, maxDuration);
        shown = duration > 0f ? shown + length * Time.deltaTime / duration : length;
        label.maxVisibleCharacters = Mathf.CeilToInt(shown);
        if (shown >= length)
        {
            enabled = false;
        }
    }
}
