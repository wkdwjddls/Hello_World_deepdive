using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 엔딩 연출. 이미지들을 차례로 보여준 뒤 복도를 걸어가 문 앞에서 자신이 사람인지 답하고,
/// 문을 열고 나가 콘솔에 HELLO WORLD를 입력한 다음 크레딧을 올린다. 화면을 클릭하면 현재 장면을 넘긴다.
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

    [Header("3. 문 앞에서 자신을 검사하는 장면")]
    [SerializeField, TextArea(1, 3)] private string doorCaption;
    [SerializeField, TextArea(1, 3)] private string questionCaption;
    [Tooltip("YES(나는 사람이다)를 골랐을 때. 주인공은 사람이 아니므로 오답이다")]
    [SerializeField, TextArea(1, 3)] private string wrongCaption;
    [Tooltip("NO(나는 사람이 아니다)를 골랐을 때")]
    [SerializeField, TextArea(1, 3)] private string correctCaption;
    [SerializeField, Min(0.1f)] private float answerDuration = 2.5f;
    [Tooltip("오답일 때 화면이 흔들리는 정도")]
    [SerializeField, Min(0f)] private float wrongShakeAmount = 24f;
    [SerializeField] private GameObject answerButtons;
    [Tooltip("오답일 때 화면을 붉게 물들이는 이미지")]
    [SerializeField] private Image wrongScreen;

    [Header("4. 문을 열고 나가는 장면")]
    [SerializeField] private RectTransform doorView;
    [Tooltip("왼쪽 끝을 축으로 열리는 문짝")]
    [SerializeField] private Image doorLeaf;
    [SerializeField] private Image doorGlow;
    [SerializeField, Min(0.1f)] private float doorOpenDuration = 2.5f;
    [SerializeField, Min(0.1f)] private float exitDuration = 2f;

    [Header("5. 콘솔에 HELLO WORLD를 입력하는 장면")]
    [Tooltip("입력할 문장은 이 텍스트의 내용이다")]
    [SerializeField] private TMP_Text shoutText;
    [SerializeField] private Image consoleScreen;
    [SerializeField] private string prompt = "> ";
    [Tooltip("입력을 시작하기 전에 커서만 깜빡이는 시간")]
    [SerializeField, Min(0f)] private float typeDelay = 1.6f;
    [Tooltip("한 글자를 입력하는 시간")]
    [SerializeField, Min(0.01f)] private float typeInterval = 0.14f;
    [SerializeField, Min(0.1f)] private float shoutDuration = 3f;

    [Header("6. 크레딧")]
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
    private bool isAnswered;
    private bool answeredHuman;

    public void OnPointerClick(PointerEventData eventData)
    {
        skipRequested = true;
    }

    /// <summary>YES(true): 나는 사람이다 / NO(false): 나는 사람이 아니다. 버튼의 On Click()에 연결해 사용한다.</summary>
    public void Answer(bool isHuman)
    {
        answeredHuman = isHuman;
        isAnswered = true;
    }

    private IEnumerator Start()
    {
        SetAlpha(blackScreen, 1f);
        SetAlpha(whiteScreen, 0f);
        SetAlpha(wrongScreen, 0f);
        consoleScreen.gameObject.SetActive(false);
        answerButtons.SetActive(false);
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
        yield return PlaySelfInspection();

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

    // 무엇을 골라도 이야기는 이어지고, 결과 연출만 달라진다.
    private IEnumerator PlaySelfInspection()
    {
        SetCaption(questionCaption);
        isAnswered = false;
        answerButtons.SetActive(true);
        yield return new WaitUntil(() => isAnswered);
        answerButtons.SetActive(false);

        if (answeredHuman)
        {
            yield return PlayWrongAnswer();
        }
        else
        {
            SetCaption(correctCaption);
        }
        yield return Wait(answerDuration);
        yield return Fade(wrongScreen, wrongScreen.color.a, 0f, 0.4f);
    }

    // 심사 때의 오답처럼 조명이 꺼졌다 켜지고, 붉은 화면이 흔들린다.
    private IEnumerator PlayWrongAnswer()
    {
        SetCaption(null);
        yield return Fade(blackScreen, 0f, 1f, 0.08f);
        yield return new WaitForSeconds(0.5f);
        SetAlpha(wrongScreen, 0.45f);
        SetCaption(wrongCaption);
        yield return Fade(blackScreen, 1f, 0f, 0.12f);

        Vector3 home = doorView.localPosition;
        yield return Animate(0.6f, t =>
        {
            Vector2 shake = UnityEngine.Random.insideUnitCircle * (wrongShakeAmount * (1f - t));
            doorView.localPosition = home + (Vector3)shake;
            // 흔들리는 동안 화면 가장자리가 비지 않도록 살짝 키운다.
            doorView.localScale = Vector3.one * (1f + wrongShakeAmount / 500f * (1f - t));
        }, false);
        doorView.localPosition = home;
    }

    private IEnumerator PlayShout()
    {
        string message = shoutText.text;
        yield return Wait(0.8f);
        consoleScreen.gameObject.SetActive(true);
        shoutText.gameObject.SetActive(true);

        yield return BlinkCursor(message, 0, typeDelay);
        for (int typed = 1; typed <= message.Length; typed++)
        {
            ShowConsole(message, typed, true);
            yield return new WaitForSeconds(typeInterval);
        }
        yield return BlinkCursor(message, message.Length, shoutDuration);

        yield return Fade(blackScreen, 0f, 1f, 1.2f);
        shoutText.gameObject.SetActive(false);
        consoleScreen.gameObject.SetActive(false);
    }

    private IEnumerator BlinkCursor(string message, int typed, float duration)
    {
        skipRequested = false;
        for (float t = 0f; t < duration && !skipRequested; t += Time.deltaTime)
        {
            ShowConsole(message, typed, t % 1f < 0.5f);
            yield return null;
        }
    }

    // 아직 입력하지 않은 글자도 투명하게 넣어, 입력하는 동안 글자 위치가 움직이지 않게 한다.
    private void ShowConsole(string message, int typed, bool showCursor)
    {
        string cursor = showCursor ? "_" : "<alpha=#00>_";
        shoutText.text = $"<mspace=0.8em>{prompt}{message.Substring(0, typed)}{cursor}<alpha=#00>{message.Substring(typed)}";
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
