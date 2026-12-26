using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>고서의 빛나는 글귀. 쪽에 그려진 글자의 일부를 금색으로 덧그려, 빛이 사라지면 주변 글자와 똑같아진다.</summary>
public class BookPhrase : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    private const float HoverSpeed = 6f;

    [Tooltip("쪽의 글자 위에 겹쳐 그리는 금색 글자")]
    [SerializeField] private RawImage ink;
    [Tooltip("글자 뒤의 빛")]
    [SerializeField] private Image halo;
    [Tooltip("빛이 약할 때와 강할 때의 글자 색")]
    [SerializeField] private Color dimInk = Color.yellow;
    [SerializeField] private Color brightInk = Color.white;
    [Tooltip("점멸하는 빠르기")]
    [SerializeField, Min(0f)] private float pulseSpeed = 2.2f;
    [Tooltip("가장 어두울 때의 밝기 (0 ~ 1)")]
    [SerializeField, Range(0f, 1f)] private float minGlow = 0.35f;
    [Tooltip("마우스를 올렸을 때 빛이 커지는 비율")]
    [SerializeField, Min(1f)] private float hoverScale = 1.35f;
    [Tooltip("얻은 뒤 빛이 사라지는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.6f;

    private float hover;
    private float strength;
    private float clarity;
    private bool isHovered;
    private bool isFading;

    public event Action<BookPhrase> Clicked;

    /// <param name="area">글귀의 자리. 부모인 쪽의 왼쪽 아래가 (0, 0), 오른쪽 위가 (1, 1)이다.</param>
    /// <param name="textClarity">쪽에 쓰인 글자의 진하기 (0 ~ 1). 흐린 쪽에서는 빛도 흐려진다.</param>
    public void Show(Sprite script, Rect area, float textClarity)
    {
        var rect = (RectTransform)transform;
        rect.anchorMin = area.min;
        rect.anchorMax = area.max;
        rect.offsetMin = rect.offsetMax = Vector2.zero;
        ink.texture = script.texture;
        ink.uvRect = area;

        clarity = textClarity;
        hover = 0f;
        strength = 1f;
        isHovered = false;
        isFading = false;
        gameObject.SetActive(true);
        Refresh();
    }

    public void Hide() => gameObject.SetActive(false);

    /// <summary>빛이 서서히 사라지고 보통 글자로 돌아간다.</summary>
    public void FadeOut() => isFading = true;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!isFading && eventData.button == PointerEventData.InputButton.Left)
        {
            Clicked?.Invoke(this);
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData) => isHovered = false;

    private void Update()
    {
        hover = Mathf.MoveTowards(hover, isHovered ? 1f : 0f, HoverSpeed * Time.deltaTime);
        if (isFading)
        {
            strength -= Time.deltaTime / fadeDuration;
            if (strength <= 0f)
            {
                Hide();
                return;
            }
        }
        Refresh();
    }

    private void Refresh()
    {
        float pulse = Mathf.Lerp(minGlow, 1f, 0.5f + 0.5f * Mathf.Sin(Time.time * pulseSpeed));
        float glow = Mathf.Max(pulse, hover) * strength;
        ink.color = Color.Lerp(dimInk, brightInk, glow);
        // 마우스를 올리면 흐린 글귀도 또렷해진다.
        float visible = Mathf.Lerp(clarity, 1f, hover);
        SetAlpha(ink, strength * visible);
        SetAlpha(halo, glow * visible);
        halo.rectTransform.localScale = Vector3.one * Mathf.Lerp(1f, hoverScale, hover);
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
