using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 오프닝 연출. 이미지들을 자막과 함께 차례로 보여준 뒤 다음 씬으로 이동한다.
/// 이미지가 없는 컷은 검은 화면에 표시한다.
/// </summary>
public class OpeningSequence : MonoBehaviour, IPointerClickHandler
{
    [Serializable]
    private class Slide
    {
        public Sprite image;
        [TextArea(1, 3)] public string caption;
        [Tooltip("전환을 포함한 컷 길이(초)")]
        [Min(0.1f)] public float duration = 3.5f;
    }

    [Header("오프닝 이미지 (위에서부터 순서대로)")]
    [SerializeField] private Slide[] slides;
    [Tooltip("이미지가 밝아지고 어두워지는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.7f;
    [Tooltip("오프닝이 끝난 뒤 이동할 씬 (Build Settings에 등록되어 있어야 함)")]
    [SerializeField] private string nextSceneName = "Loading";

    [Header("암전")]
    [SerializeField, Min(0)] private float silence = 1.5f;

    [Header("자막")]
    [Tooltip("한 글자마다 걸리는 시간(초). 작을수록 빠릅니다.")]
    [SerializeField, Min(0.001f)] private float typeInterval = 0.035f;

    [Header("연결")]
    [SerializeField] private Image slideImage;
    [SerializeField] private GameObject captionBox;
    [SerializeField] private TMP_Text captionText;
    [Tooltip("자막 상자를 아래로 옮길 거리 (1080p 기준)")]
    [SerializeField, Range(0f, 48f)] private float captionDrop = 24f;
    [SerializeField] private Image blackScreen;

    [Tooltip("화면에 맞춘 그림 크기. 1은 최대 크기, 0.9는 90%입니다.")]
    [SerializeField, Range(0.5f, 1f)] private float pictureScale = 1f;
    [Tooltip("넘어가는 종이. SlideImage 바로 위에 둔다 (기본적으로 꺼져 있음)")]
    [SerializeField] private Image pageSheet;

    [Header("책장 넘김")]
    [Tooltip("한 장을 넘기는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.1f)] private float turnDuration = 0.9f;
    [Tooltip("넘어가는 종이에 드리우는 그늘 색 (고서의 누렇고 어두운 종이)")]
    [SerializeField] private Color paperShade = new Color(0.62f, 0.55f, 0.44f);

    private bool centered;
    private RectTransform box;
    private bool advance;

    private void Fit()
    {
        var image = slideImage.rectTransform;
        var area = ((RectTransform)image.parent).rect;
        if (area.width <= 0f || area.height <= 0f) return;
        var sprite = slideImage.sprite;
        float ratio = sprite ? sprite.rect.width / sprite.rect.height : 16f / 9f;
        float h = Mathf.Min(area.width / ratio, area.height) * Mathf.Clamp(pictureScale,0.5f,1f);
        image.sizeDelta = new Vector2(h * ratio, h);
        float scale = Mathf.Min(h / 1080f, h * ratio / 1920f);
        box.localScale = Vector3.one * scale;
        float y = centered ? 0f : -h * 0.36667f;
        box.anchoredPosition = new Vector2(0f, y - captionDrop * scale);
    }

    private void OnRectTransformDimensionsChange()
    {
        if (box && slideImage) Fit();
    }
    private AudioSource score;

    public void OnPointerClick(PointerEventData data)
    {
        if (data.button == PointerEventData.InputButton.Left) advance = true;
    }

    // 이전 그림만 오른쪽부터 걷어 낸다. 아래의 새 그림은 고정하고 복제하지 않는다.
    private IEnumerator TurnPage(Sprite next)
    {
        var sheet = pageSheet.rectTransform;
        var image = slideImage.rectTransform;
        sheet.anchorMin = sheet.anchorMax = sheet.pivot = new Vector2(0.5f, 0.5f);
        sheet.localScale = Vector3.one;
        sheet.localRotation = Quaternion.identity;
        sheet.anchoredPosition = image.anchoredPosition;
        sheet.sizeDelta = image.sizeDelta;
        pageSheet.sprite = slideImage.sprite;
        pageSheet.raycastTarget = false;
        pageSheet.type = Image.Type.Filled;
        pageSheet.fillMethod = Image.FillMethod.Horizontal;
        pageSheet.fillOrigin = (int)Image.OriginHorizontal.Left;
        pageSheet.fillAmount = 1f;
        pageSheet.color = Color.white;
        pageSheet.gameObject.SetActive(true);

        slideImage.sprite = next;
        Fit();
        SageAudio.Play("book_turning_paper_slowly", 0.8f);
        float seconds = Mathf.Max(0.1f, turnDuration);
        for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
        {
            float progress = Mathf.SmoothStep(0f, 1f, t / seconds);
            pageSheet.fillAmount = 1f - progress;
            pageSheet.color = Color.Lerp(Color.white, paperShade, 0.25f * progress);
            yield return null;
        }
        pageSheet.gameObject.SetActive(false);
        pageSheet.sprite = null;
        pageSheet.fillAmount = 1f;
        pageSheet.color = Color.white;
    }

    private IEnumerator Start()
    {
        if (pageSheet) pageSheet.gameObject.SetActive(false);
        var theme = Resources.Load<AudioClip>("SageAudio/ingame_theme");
        if (theme)
        {
            score = gameObject.AddComponent<AudioSource>();
            score.playOnAwake = false;
            score.clip = theme;
            score.volume = 0f;
            score.Play();
        }
        var image = slideImage.rectTransform;
        image.anchorMin = image.anchorMax = image.pivot = new Vector2(0.5f, 0.5f);
        image.anchoredPosition = Vector2.zero;
        image.localScale = Vector3.one;
        slideImage.preserveAspect = true;

        var bars = new GameObject("Letterbox", typeof(RectTransform), typeof(Image)).GetComponent<Image>();
        bars.rectTransform.SetParent(image.parent, false);
        bars.rectTransform.SetAsFirstSibling();
        bars.rectTransform.anchorMin = Vector2.zero;
        bars.rectTransform.anchorMax = Vector2.one;
        bars.rectTransform.offsetMin = bars.rectTransform.offsetMax = Vector2.zero;
        bars.color = Color.black;
        bars.raycastTarget = false;
        box = (RectTransform)captionBox.transform;
        var backing = captionBox.GetComponent<Image>();
        if (backing) backing.enabled = false;
        captionText.alignment = TextAlignmentOptions.Top;
        captionText.maxVisibleLines = int.MaxValue;
        captionText.enableAutoSizing = false;
        captionBox.SetActive(true);
        blackScreen.color = Color.black;
        for (int i = 0; i < slides.Length; i++)
        {
            var slide = slides[i];
            bool card = slide.image == null;
            bool last = i == slides.Length - 1;
            bool endMusic = !card && (last || slides[i + 1].image == null);
            if (card && score) score.Stop();
            if (card && i > 0 && slides[i - 1].image == null)
                yield return new WaitForSecondsRealtime(silence);

            bool entering = pageSheet != null && !card && i > 0 && slides[i - 1].image != null;
            bool turningNext = pageSheet != null && !card && !endMusic;
            captionText.maxVisibleCharacters = 0;
            if (entering)
            {
                blackScreen.color = Color.clear;
                yield return TurnPage(slide.image);
            }
            else slideImage.sprite = slide.image;
            slideImage.color = card ? Color.black : Color.white;
            box.anchorMin = box.anchorMax = box.pivot = new Vector2(0.5f, 0.5f);
            box.sizeDelta = new Vector2(1650f, 176f);
            centered = card;
            Fit();
            captionText.color = card ? new Color32(255,243,218,255) : new Color32(42,22,15,255);
            captionText.fontSize = card ? (last ? 66f : 48f) : 40f;
            // 전체 문장으로 먼저 배치해 한 글자씩 보여도 줄바꿈과 정렬을 유지한다.
            captionText.text = slide.caption ?? string.Empty;
            captionText.maxVisibleCharacters = int.MaxValue;
            captionText.ForceMeshUpdate();
            int count = captionText.textInfo.characterCount;
            captionText.maxVisibleCharacters = 0;
            float interval = Mathf.Max(0.001f, typeInterval);
            int shown = 0;
            float duration = Mathf.Max(0.3f,slide.duration);
            float fade = Mathf.Clamp(fadeDuration,0.01f,duration * 0.45f);
            float intro = entering ? 0.01f : (card && last ? 0.12f : fade);
            // 느린 속도로 바꿔도 마지막 글자가 나온 뒤 읽을 시간을 남긴다.
            duration = Mathf.Max(duration, intro + count * interval + 0.8f + fade);
            advance = false;
            bool leaving = false;
            for (float t = 0; t < duration; t += Time.unscaledDeltaTime)
            {
                if (advance && !leaving)
                {
                    advance = false;
                    if (shown < count)
                    {
                        shown = count;
                        captionText.maxVisibleCharacters = count;
                    }
                    else if (t >= intro)
                    {
                        if (turningNext) break;
                        leaving = true;
                        t = Mathf.Max(t, duration - fade);
                    }
                }
                if (shown < count && t >= intro)
                {
                    shown = Mathf.Min(count, 1 + Mathf.FloorToInt((t - intro) / interval));
                    captionText.maxVisibleCharacters = shown;
                }
                float left = duration - t;
                float opacity = Mathf.Clamp01(Mathf.Min(entering ? 1f : t / intro, turningNext ? 1f : left / fade));
                blackScreen.color = new Color(0f,0f,0f,1f-opacity);
                if (!card && score)
                {
                    float target = endMusic ? 0.52f * Mathf.Clamp01(left / 3f) : 0.52f;
                    score.volume = Mathf.MoveTowards(score.volume, target, Time.unscaledDeltaTime * (leaving ? 1.3f : 0.65f));
                }
                yield return null;
            }
            blackScreen.color = turningNext ? Color.clear : Color.black;
        }
        SceneFader.Load(nextSceneName);
    }
}
