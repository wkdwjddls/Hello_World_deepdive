using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>대답 조각 한 칸. 비어 있을 때는 물음표만 보이고, 조각이 들어오면 튀어나오며 나타난다.</summary>
public class WordSlot : MonoBehaviour
{
    private const string EmptyText = "?";
    private const float PopScale = 1.2f;
    private const float PopDuration = 0.25f;

    [SerializeField] private Image frame;
    [SerializeField] private TMP_Text wordText;

    [Header("비어 있을 때")]
    [SerializeField] private Sprite hiddenSprite;
    [SerializeField] private Color hiddenColor = Color.gray;

    [Header("조각이 있을 때")]
    [SerializeField] private Sprite foundSprite;
    [SerializeField] private Color foundColor = Color.white;

    public void Clear()
    {
        SetLook(EmptyText, hiddenColor, hiddenSprite);
    }

    public void Show(string word)
    {
        SetLook(word, foundColor, foundSprite);
        StartCoroutine(Pop());
    }

    private void SetLook(string text, Color color, Sprite sprite)
    {
        wordText.text = text;
        wordText.color = color;
        frame.sprite = sprite;
    }

    private IEnumerator Pop()
    {
        for (float t = 0f; t < PopDuration; t += Time.deltaTime)
        {
            transform.localScale = Vector3.one * Mathf.Lerp(PopScale, 1f, t / PopDuration);
            yield return null;
        }
        transform.localScale = Vector3.one;
    }
}
