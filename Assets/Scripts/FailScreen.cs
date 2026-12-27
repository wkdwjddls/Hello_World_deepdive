using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>
/// 실패 화면. 어둠 속에 마지막 손님의 그림자가 드러난 뒤 실패한 이유, 답하지 못한 질문, 결과, 버튼이 차례로 나타난다.
/// 화면을 누르거나 스페이스바, 엔터를 누르면 한 번에 다 보여준다.
/// </summary>
public class FailScreen : MonoBehaviour
{
    // 플레이 화면에서 1유닛이 차지하는 크기 (카메라 높이 10유닛 = 캔버스 1080)
    private const float PixelsPerUnit = 108f;

    // 나타날 때 아래에서 올라오는 거리
    private const float RiseDistance = 26f;

    // 조각이 하나씩 나타나는 간격과 시간(초)
    private const float PieceInterval = 0.12f;
    private const float PieceDuration = 0.28f;
    private const float PieceOvershoot = 0.25f;

    /// <summary>실패한 이유마다 다른 글과 색.</summary>
    [Serializable]
    private class Cause
    {
        public string heading;
        [TextArea(1, 3)] public string line;
        public Color color = Color.white;
        [Tooltip("손님 뒤에서 비치는 빛")]
        public Color glow = Color.white;
    }

    [Header("이유")]
    [SerializeField] private Cause caught;
    [SerializeField] private Cause timeUp;

    [Header("나타나는 때 (씬이 열린 뒤 초)")]
    [SerializeField, Min(0f)] private float darkUntil = 0.5f;
    [Tooltip("그림자였던 손님이 밝아지며 이유가 나타나는 때")]
    [SerializeField, Min(0f)] private float headingTime = 1.4f;
    [SerializeField, Min(0f)] private float questionTime = 2.2f;
    [SerializeField, Min(0f)] private float resultTime = 3.2f;
    [SerializeField, Min(0f)] private float buttonsTime = 4f;
    [Tooltip("하나가 다 나타나는 데 걸리는 시간")]
    [SerializeField, Min(0.01f)] private float showDuration = 0.45f;
    [Tooltip("숫자가 올라가는 시간")]
    [SerializeField, Min(0.01f)] private float countDuration = 0.9f;

    [Header("손님")]
    [SerializeField] private Image guest;
    [Tooltip("플레이 화면보다 얼마나 크게 보일지")]
    [SerializeField, Min(0.1f)] private float guestZoom = 1.1f;
    [Tooltip("밝아지기 전 그림자의 색")]
    [SerializeField] private Color shadowColor = Color.black;
    [SerializeField] private Image glow;

    [Header("글")]
    [SerializeField] private Image blackScreen;
    [SerializeField] private TMP_Text headingText;
    [SerializeField] private TypedText lineText;
    [SerializeField] private CanvasGroup questionGroup;
    [SerializeField] private TMP_Text questionLabel;
    [SerializeField] private TMP_Text questionText;
    [Tooltip("찾은 조각만큼 빛나는 방울. 왼쪽부터 채운다")]
    [SerializeField] private Image[] pieces;
    [Tooltip("찾은 방울 안에서 빛나는 빛. 방울과 순서가 같다")]
    [SerializeField] private Image[] pieceLights;
    [SerializeField] private Color missingPieceColor = new Color(1f, 1f, 1f, 0.2f);
    [SerializeField] private TMP_Text pieceText;

    [Header("답한 손님과 타로 카드 (찾은 조각 위)")]
    [Tooltip("답한 손님 수와 모은 타로 카드 수. 손님에게 답하면 카드 한 장을 얻는다.")]
    [SerializeField] private TMP_Text answeredText;
    [Tooltip("모은 카드만큼 채워지는 카드 자리. 왼쪽부터 채운다")]
    [SerializeField] private Image[] tarotCards;

    [Header("결과와 버튼")]
    [SerializeField] private CanvasGroup resultGroup;
    [SerializeField] private ResultPanel result;
    [SerializeField] private CanvasGroup buttonGroup;

    private Vector2 questionHome;
    private Vector2 resultHome;
    private Vector2 buttonHome;
    private Cause cause;
    private float elapsed;
    private bool isLineShown;

    private float EndTime => Mathf.Max(buttonsTime + showDuration, resultTime + countDuration);

    private void Start()
    {
        questionHome = HomeOf(questionGroup);
        resultHome = HomeOf(resultGroup);
        buttonHome = HomeOf(buttonGroup);

        // 이 씬만 따로 실행하면 실패 기록이 없으므로 손님과 질문을 비워 둔다.
        FailureReport failure = GameResult.Failure;
        cause = failure != null && failure.WasCaught ? caught : timeUp;
        headingText.text = cause.heading;
        headingText.color = cause.color;
        lineText.gameObject.SetActive(false);
        guest.enabled = failure != null;
        questionGroup.gameObject.SetActive(failure != null);
        if (failure != null)
        {
            PlaceGuest(failure);
            questionLabel.text = $"{failure.GuestName}에게 답하지 못한 질문";
            questionText.text = failure.Question;
            pieceText.text = $"찾은 조각 {failure.FoundPieces} / {pieces.Length}";
            for (int i = failure.FoundPieces; i < pieces.Length; i++)
            {
                pieces[i].color = missingPieceColor;
                pieceLights[i].enabled = false;
            }

            // 손님 한 명에게 답할 때마다 타로 카드를 한 장 고르므로, 모은 카드 수는 답한 손님 수와 같다.
            int answered = GameResult.AnsweredCount;
            answeredText.text = $"답한 손님 {answered} / {GameResult.GuestCount}명 · 모은 타로 카드 {Mathf.Min(answered, tarotCards.Length)} / {tarotCards.Length}";
            for (int i = 0; i < tarotCards.Length; i++)
            {
                tarotCards[i].color = i < answered ? Color.white : missingPieceColor;
            }
        }
        Apply();
    }

    private void Update()
    {
        if (elapsed >= EndTime)
        {
            enabled = false;
            return;
        }

        elapsed += Time.deltaTime;
        if (elapsed > darkUntil && IsSkipPressed())
        {
            elapsed = EndTime;
        }
        Apply();
    }

    // 뗄 때 넘긴다. 누를 때 넘기면 같은 클릭이 그 자리에 나타난 버튼까지 누를 수 있다.
    private static bool IsSkipPressed()
    {
        Pointer pointer = Pointer.current;
        Keyboard keyboard = Keyboard.current;
        return pointer != null && pointer.press.wasReleasedThisFrame
            || keyboard != null && (keyboard.spaceKey.wasPressedThisFrame || keyboard.enterKey.wasPressedThisFrame);
    }

    // 모든 것이 지난 시간만으로 정해지므로 언제든 끝으로 건너뛸 수 있다.
    private void Apply()
    {
        blackScreen.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(darkUntil, headingTime, elapsed)));

        float lit = Shown(headingTime);
        guest.color = Color.Lerp(shadowColor, Color.white, lit);
        Color light = cause.glow;
        light.a *= Mathf.Lerp(0.45f, 1f, lit);
        glow.color = light;

        headingText.alpha = lit;
        headingText.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.35f, 1f, lit);
        if (!isLineShown && lit >= 1f)
        {
            isLineShown = true;
            lineText.gameObject.SetActive(true);
            lineText.Show(cause.line);
        }

        Rise(questionGroup, questionHome, Shown(questionTime));
        for (int i = 0; i < pieces.Length; i++)
        {
            float t = Mathf.Clamp01((elapsed - questionTime - showDuration - i * PieceInterval) / PieceDuration);
            pieces[i].rectTransform.localScale = Vector3.one * (t + Mathf.Sin(t * Mathf.PI) * PieceOvershoot);
        }
        for (int i = 0; i < tarotCards.Length; i++)
        {
            float t = Mathf.Clamp01((elapsed - questionTime - showDuration - i * PieceInterval) / PieceDuration);
            tarotCards[i].rectTransform.localScale = Vector3.one * (t + Mathf.Sin(t * Mathf.PI) * PieceOvershoot);
        }

        Rise(resultGroup, resultHome, Shown(resultTime));
        result.Show(EaseOut((elapsed - resultTime) / countDuration));

        float buttons = Shown(buttonsTime);
        Rise(buttonGroup, buttonHome, buttons);
        buttonGroup.blocksRaycasts = buttons >= 1f;
    }

    private void PlaceGuest(FailureReport failure)
    {
        Sprite sprite = failure.Picture;
        Vector2 size = sprite.bounds.size * (failure.PictureScale * PixelsPerUnit * guestZoom);
        RectTransform rect = guest.rectTransform;
        guest.sprite = sprite;
        rect.sizeDelta = size;
        rect.pivot = sprite.pivot / sprite.rect.size;

        // 그림의 아래쪽 끝이 화면 안으로 들어와 잘린 자리가 보이지 않게 한다.
        float floor = -((RectTransform)rect.parent).rect.height * 0.5f;
        Vector2 position = rect.anchoredPosition;
        position.y = Mathf.Min(position.y, floor + rect.pivot.y * size.y);
        rect.anchoredPosition = position;
    }

    private float Shown(float startTime) => EaseOut((elapsed - startTime) / showDuration);

    private static float EaseOut(float t)
    {
        float left = 1f - Mathf.Clamp01(t);
        return 1f - left * left * left;
    }

    private static Vector2 HomeOf(CanvasGroup group) => ((RectTransform)group.transform).anchoredPosition;

    private static void Rise(CanvasGroup group, Vector2 home, float shown)
    {
        group.alpha = shown;
        ((RectTransform)group.transform).anchoredPosition = home + Vector2.down * (RiseDistance * (1f - shown));
    }
}
