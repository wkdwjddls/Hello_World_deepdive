using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 엔딩 연출. 이미지들을 차례로 보여준 뒤 복도를 걸어가 문을 열고 나가고,
/// HELLO WORLD를 외친 다음 크레딧을 올린다. 화면을 클릭하면 현재 장면을 넘긴다.
/// </summary>
public class EndingSequence : MonoBehaviour, IPointerClickHandler
{
    [Serializable]
    private class Slide
    {
        public Sprite image;
        [TextArea(1, 3)] public string caption;
        [Min(0.1f)] public float duration = 3.5f;
    }

    [Header("1. 엔딩 이미지 (위에서부터 순서대로)")]
    [SerializeField] private Slide[] slides;
    [SerializeField] private Image slideImage;

    [Header("2. 복도를 걸어가는 장면")]
    [SerializeField, TextArea(1, 3)] private string walkCaption;
    [SerializeField, Min(0.1f)] private float walkDuration = 5f;
    [Tooltip("걸어간 뒤의 카메라 크기 (작을수록 문에 가까워진다)")]
    [SerializeField, Min(0.1f)] private float walkEndSize = 1.4f;

    [Header("3. 문을 열고 나가는 장면")]
    [SerializeField, TextArea(1, 3)] private string doorCaption;
    [SerializeField] private RectTransform doorView;
    [Tooltip("왼쪽 끝을 축으로 열리는 문짝")]
    [SerializeField] private Image doorLeaf;
    [SerializeField] private Image doorGlow;
    [SerializeField, Min(0.1f)] private float doorOpenDuration = 2.5f;
    [SerializeField, Min(0.1f)] private float exitDuration = 2f;

    [Header("4. 외침")]
    [SerializeField] private TMP_Text shoutText;
    [SerializeField, Min(0.1f)] private float shoutDuration = 3f;
    [Tooltip("외칠 때 글자가 흔들리는 정도")]
    [SerializeField, Min(0f)] private float shakeAmount = 14f;

    [Header("5. 크레딧")]
    [SerializeField] private RectTransform credits;
    [Tooltip("올라가는 속도")]
    [SerializeField, Min(1f)] private float creditsSpeed = 110f;
    [Tooltip("크레딧이 끝난 뒤 이동할 씬")]
    [SerializeField] private string nextSceneName = "Main";

    [Header("공통")]
    [SerializeField] private GameObject captionBox;
    [SerializeField] private TMP_Text captionText;
    [SerializeField] private Image whiteScreen;
    [SerializeField] private Image blackScreen;

    private bool skipRequested;

    public void OnPointerClick(PointerEventData eventData)
    {
        skipRequested = true;
    }

    private IEnumerator Start()
    {
        SetAlpha(blackScreen, 1f);
        SetAlpha(whiteScreen, 0f);
        slideImage.gameObject.SetActive(false);
        doorView.gameObject.SetActive(false);
        shoutText.gameObject.SetActive(false);
        credits.gameObject.SetActive(false);

        yield return PlaySlides();
        yield return PlayWalk();
        yield return PlayDoor();
        yield return PlayShout();
        yield return PlayCredits();
        SceneManager.LoadScene(nextSceneName);
    }

    private IEnumerator PlaySlides()
    {
        slideImage.gameObject.SetActive(true);
        foreach (Slide slide in slides)
        {
            slideImage.sprite = slide.image;
            SetCaption(slide.caption);
            yield return Fade(blackScreen, 1f, 0f, 0.8f);
            yield return Wait(slide.duration);
            yield return Fade(blackScreen, 0f, 1f, 0.6f);
        }
        slideImage.gameObject.SetActive(false);
    }

    private IEnumerator PlayWalk()
    {
        Camera cam = Camera.main;
        float startSize = cam.orthographicSize;
        SetCaption(walkCaption);
        StartCoroutine(Fade(blackScreen, 1f, 0f, 0.8f));
        yield return Animate(walkDuration, t =>
        {
            cam.orthographicSize = Mathf.Lerp(startSize, walkEndSize, t * t);
            // 발걸음에 맞춰 화면이 살짝 오르내린다.
            float bob = Mathf.Sin(t * walkDuration * 2f * Mathf.PI) * 0.02f * cam.orthographicSize;
            cam.transform.position = new Vector3(0f, bob, cam.transform.position.z);
        }, true);
        yield return Fade(blackScreen, 0f, 1f, 0.6f);
    }

    private IEnumerator PlayDoor()
    {
        doorView.gameObject.SetActive(true);
        SetAlpha(doorGlow, 0f);
        SetCaption(doorCaption);
        yield return Fade(blackScreen, 1f, 0f, 0.8f);
        yield return Wait(2f);

        SetCaption(null);
        yield return Animate(doorOpenDuration, t =>
        {
            float open = Mathf.SmoothStep(0f, 1f, t);
            doorLeaf.rectTransform.localScale = new Vector3(Mathf.Lerp(1f, 0.12f, open), 1f, 1f);
            float shade = Mathf.Lerp(1f, 0.45f, open);
            doorLeaf.color = new Color(shade, shade, shade);
            SetAlpha(doorGlow, open);
        }, false);
        yield return Animate(exitDuration, t =>
        {
            doorView.localScale = Vector3.one * Mathf.Lerp(1f, 3f, t * t);
            SetAlpha(whiteScreen, Mathf.Clamp01(t * 1.4f - 0.4f));
        }, false);
        doorView.gameObject.SetActive(false);
    }

    private IEnumerator PlayShout()
    {
        yield return Wait(0.8f);
        shoutText.gameObject.SetActive(true);
        Vector3 home = shoutText.transform.localPosition;
        yield return Animate(0.6f, t =>
        {
            float punch = t < 0.3f ? Mathf.Lerp(0.5f, 1.2f, t / 0.3f) : Mathf.Lerp(1.2f, 1f, (t - 0.3f) / 0.7f);
            shoutText.transform.localScale = Vector3.one * punch;
            Vector2 shake = UnityEngine.Random.insideUnitCircle * (shakeAmount * (1f - t));
            shoutText.transform.localPosition = home + (Vector3)shake;
        }, false);
        shoutText.transform.localPosition = home;
        yield return Wait(shoutDuration);

        yield return Fade(blackScreen, 0f, 1f, 1.2f);
        shoutText.gameObject.SetActive(false);
    }

    private IEnumerator PlayCredits()
    {
        credits.gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate(credits);
        float screenHeight = ((RectTransform)credits.parent).rect.height;
        float distance = screenHeight + credits.rect.height;
        // 크레딧의 기준점은 위쪽이므로 화면 바로 아래에서 시작해 위로 완전히 지나간다.
        float startY = -screenHeight * 0.5f;
        yield return Animate(distance / creditsSpeed, t =>
        {
            credits.localPosition = new Vector3(0f, startY + distance * t, 0f);
        }, true);
    }

    private void SetCaption(string caption)
    {
        captionBox.SetActive(!string.IsNullOrWhiteSpace(caption));
        captionText.text = caption;
    }

    private IEnumerator Wait(float duration)
    {
        skipRequested = false;
        for (float t = 0f; t < duration && !skipRequested; t += Time.deltaTime)
        {
            yield return null;
        }
    }

    private static IEnumerator Fade(Graphic graphic, float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetAlpha(graphic, Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        SetAlpha(graphic, to);
    }

    private IEnumerator Animate(float duration, Action<float> apply, bool canSkip)
    {
        skipRequested = false;
        for (float t = 0f; t < duration && !(canSkip && skipRequested); t += Time.deltaTime)
        {
            apply(t / duration);
            yield return null;
        }
        if (!(canSkip && skipRequested))
        {
            apply(1f);
        }
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
