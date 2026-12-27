using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 오프닝 연출. 이미지들을 자막과 함께 차례로 보여준 뒤 다음 씬으로 이동한다.
/// 화면을 클릭하면 입력 중인 자막이 모두 나오고, 한 번 더 클릭하면 다음 이미지로 넘어간다.
/// </summary>
public class OpeningSequence : MonoBehaviour, IPointerClickHandler
{
    [Serializable]
    private class Slide
    {
        public Sprite image;
        [TextArea(1, 3)] public string caption;
        [Tooltip("자막이 다 나온 뒤 머무는 시간(초)")]
        [Min(0.1f)] public float duration = 3.5f;
    }

    [Header("오프닝 이미지 (위에서부터 순서대로)")]
    [SerializeField] private Slide[] slides;
    [Tooltip("이미지가 밝아지고 어두워지는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.7f;
    [Tooltip("오프닝이 끝난 뒤 이동할 씬 (Build Settings에 등록되어 있어야 함)")]
    [SerializeField] private string nextSceneName = "Loading";

    [Header("이미지 움직임")]
    [SerializeField, Min(1f)] private float startZoom = 1.05f;
    [SerializeField, Min(1f)] private float endZoom = 1.14f;
    [Tooltip("옆으로 움직이는 거리. 이미지마다 방향이 번갈아 바뀐다")]
    [SerializeField, Min(0f)] private float panDistance = 40f;

    [Header("자막")]
    [Tooltip("한 글자가 나오는 시간(초)")]
    [SerializeField, Min(0.001f)] private float typeInterval = 0.06f;

    [Header("연결")]
    [SerializeField] private Image slideImage;
    [SerializeField] private GameObject captionBox;
    [SerializeField] private TMP_Text captionText;
    [SerializeField] private Image blackScreen;
    [Tooltip("넘어가는 종이. SlideImage 바로 위에 둔다 (기본적으로 꺼져 있음)")]
    [SerializeField] private Image pageSheet;

    [Header("책장 넘김")]
    [Tooltip("한 장을 넘기는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.1f)] private float turnDuration = 0.9f;
    [Tooltip("넘어가는 종이에 드리우는 그늘 색 (고서의 누렇고 어두운 종이)")]
    [SerializeField] private Color paperShade = new Color(0.62f, 0.55f, 0.44f);

    private bool skipRequested;
    private bool acceptingSkip;
    private float slideTime;
    private float slideLength = 1f;
    private float panDirection = 1f;

    public void OnPointerClick(PointerEventData eventData)
    {
        if (!skipRequested && captionBox.activeSelf && acceptingSkip)
            SageUiClick.Play();
        skipRequested = true;
    }

    private IEnumerator Start()
    {
        SetBlack(1f);
        pageSheet.gameObject.SetActive(false);
        bool first = true;
        foreach (Slide slide in slides)
        {
            slideTime = 0f;
            slideLength = turnDuration + slide.caption.Length * typeInterval + slide.duration;
            panDirection = -panDirection;
            captionBox.SetActive(false);
            captionText.text = slide.caption;
            captionText.maxVisibleCharacters = 0;

            // 첫 그림은 검은 화면에서 밝아지고, 다음 그림부터는 책장을 넘긴다.
            if (first)
            {
                slideImage.sprite = slide.image;
                yield return Fade(1f, 0f);
            }
            else
            {
                yield return TurnPage(slide.image);
            }
            first = false;

            captionBox.SetActive(!string.IsNullOrWhiteSpace(slide.caption));
            acceptingSkip = true;
            yield return TypeCaption();

            skipRequested = false;
            for (float t = 0f; t < slide.duration && !skipRequested; t += Time.deltaTime)
            {
                yield return null;
            }
            acceptingSkip = false;
        }
        yield return Fade(0f, 1f);
        SceneFader.Load(nextSceneName);
    }

    // 이미지가 보이는 동안 천천히 확대되며 옆으로 움직인다.
    private void Update()
    {
        slideTime += Time.deltaTime;
        float t = Mathf.Clamp01(slideTime / slideLength);
        float zoom = Mathf.Lerp(startZoom, endZoom, t);
        // 확대한 만큼만 움직여 화면 가장자리가 비지 않게 한다.
        float limit = slideImage.rectTransform.rect.width * (zoom - 1f) * 0.5f;
        float pan = Mathf.Clamp(Mathf.Lerp(-panDistance, panDistance, t) * panDirection, -limit, limit);
        slideImage.rectTransform.localScale = new Vector3(zoom, zoom, 1f);
        slideImage.rectTransform.anchoredPosition = new Vector2(pan, 0f);
    }

    private IEnumerator TypeCaption()
    {
        skipRequested = false;
        int length = captionText.text.Length;
        for (float t = 0f; t < length * typeInterval && !skipRequested; t += Time.deltaTime)
        {
            captionText.maxVisibleCharacters = Mathf.FloorToInt(t / typeInterval);
            yield return null;
        }
        captionText.maxVisibleCharacters = int.MaxValue;
    }

    // 지금 그림을 넘기는 종이에 옮기고, 아래에는 다음 그림을 깐다. 종이는 가운데 축을 따라 넘어가며,
    // 세워질수록 조금 들리고 그늘이 진다. 종이 뒷면이 바로 다음 그림이므로 끝나면 자연스럽게 이어진다.
    private IEnumerator TurnPage(Sprite next)
    {
        Sprite current = slideImage.sprite;
        slideImage.sprite = next;
        pageSheet.sprite = current;
        pageSheet.color = Color.white;
        pageSheet.gameObject.SetActive(true);
        SageAudio.Play("book_turning_paper_slowly", 0.8f);

        RectTransform sheet = pageSheet.rectTransform;
        for (float t = 0f; t < turnDuration; t += Time.deltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, t / turnDuration);
            float width = Mathf.Cos(progress * Mathf.PI);
            float lift = 1f - Mathf.Abs(width);

            // 그림의 확대와 이동을 그대로 따라 가서 넘어가는 종이와 아래 그림이 어긋나지 않게 한다.
            RectTransform image = slideImage.rectTransform;
            sheet.anchoredPosition = image.anchoredPosition;
            sheet.localScale = new Vector3(Mathf.Abs(width) * image.localScale.x, image.localScale.y * (1f + lift * 0.02f), 1f);
            pageSheet.sprite = width > 0f ? current : next;
            pageSheet.color = Color.Lerp(Color.white, paperShade, lift);
            yield return null;
        }
        pageSheet.gameObject.SetActive(false);
    }

    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
        {
            SetBlack(Mathf.Lerp(from, to, t / fadeDuration));
            yield return null;
        }
        SetBlack(to);
    }

    private void SetBlack(float alpha)
    {
        Color color = blackScreen.color;
        color.a = alpha;
        blackScreen.color = color;
    }
}
