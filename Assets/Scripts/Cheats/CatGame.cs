using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>고양이 컨닝. 쪽지를 깔고 앉은 고양이를 여러 번 누르면 자리를 비켜 주고, 그 자리에 단어가 있다.</summary>
public class CatGame : CheatGame, IPointerDownHandler
{
    private const float SquashDuration = 0.18f;
    private const float SquashAmount = 0.12f;
    private const float LeaveDuration = 0.6f;
    private const int HopCount = 3;
    private const float HopHeight = 40f;
    private const float BreathAmount = 0.012f;

    [Tooltip("비켜 줄 때까지 눌러야 하는 횟수")]
    [SerializeField, Min(1)] private int requiredClicks = 7;
    [Tooltip("비켜서 가는 위치 (처음 자리 기준)")]
    [SerializeField] private float leaveDistance = 430f;
    [SerializeField] private Image cat;
    [SerializeField] private Sprite calmSprite;
    [Tooltip("절반 넘게 눌렀을 때의 그림")]
    [SerializeField] private Sprite annoyedSprite;
    [SerializeField] private TMP_Text wordText;

    [Header("고양이 효과")]
    [SerializeField] private UiBlink blink;
    [SerializeField] private Sprite calmBlinkSprite;
    [SerializeField] private Sprite annoyedBlinkSprite;
    [Tooltip("누를 때 날리는 털")]
    [SerializeField] private ParticleStyle fur;

    private int clicks;
    private Coroutine motion;

    protected override void OnPrepare()
    {
        clicks = 0;
        wordText.text = Piece;
        SetFace(calmSprite, calmBlinkSprite);
        SetCat(0f, 0f, 0f);
    }

    // 움직이는 도중에 창을 닫으면 코루틴이 멈추므로 마지막 모습으로 맞춘다.
    private void OnDisable()
    {
        motion = null;
        SetCat(IsFound ? leaveDistance : 0f, 0f, 0f);
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        // 쪽지나 빈 곳이 아니라 고양이를 눌러야 한다.
        if (IsFound || eventData.pointerCurrentRaycast.gameObject != cat.gameObject)
        {
            return;
        }

        clicks++;
        particles.Emit(PointerPosition(cat.rectTransform, eventData), fur);
        if (clicks * 2 > requiredClicks)
        {
            SetFace(annoyedSprite, annoyedBlinkSprite);
        }
        if (motion != null)
        {
            StopCoroutine(motion);
        }

        if (clicks >= requiredClicks)
        {
            motion = StartCoroutine(Leave());
            Complete();
        }
        else
        {
            motion = StartCoroutine(Squash());
        }
    }

    private void Update()
    {
        if (motion == null)
        {
            SetCat(IsFound ? leaveDistance : 0f, 0f, Mathf.Sin(Time.time * 2.4f) * BreathAmount);
        }
    }

    private void SetFace(Sprite open, Sprite closed)
    {
        cat.sprite = open;
        blink.ClosedSprite = closed;
    }

    private IEnumerator Squash()
    {
        for (float t = 0f; t < SquashDuration; t += Time.deltaTime)
        {
            SetCat(0f, 0f, Mathf.Sin(t / SquashDuration * Mathf.PI) * SquashAmount);
            yield return null;
        }
        motion = null;
    }

    private IEnumerator Leave()
    {
        for (float t = 0f; t < LeaveDuration; t += Time.deltaTime)
        {
            float progress = t / LeaveDuration;
            float hop = Mathf.Abs(Mathf.Sin(progress * Mathf.PI * HopCount)) * HopHeight;
            SetCat(leaveDistance * progress, hop, 0f);
            yield return null;
        }
        motion = null;
    }

    private void SetCat(float x, float y, float squash)
    {
        cat.rectTransform.anchoredPosition = new Vector2(x, y);
        cat.rectTransform.localScale = new Vector3(1f + squash, 1f - squash, 1f);
    }
}
