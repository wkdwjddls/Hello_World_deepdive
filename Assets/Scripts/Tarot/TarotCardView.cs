using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>화면에 펼쳐진 타로카드 한 장. 뒤집힌 채 날아와 앞면으로 뒤집히고, 마우스를 올리면 떠오른다.</summary>
public class TarotCardView : MonoBehaviour, IPointerClickHandler, IPointerEnterHandler, IPointerExitHandler
{
    private const float DealDuration = 0.5f;
    private const float FlipDuration = 0.45f;
    private const float LeaveDuration = 0.45f;
    private const float DealTilt = 25f;
    private const float HoverSpeed = 7f;
    private const float HoverLift = 26f;
    private const float HoverScale = 1.06f;
    private const float PresentScale = 1.12f;
    private const float FloatHeight = 6f;
    private const float FloatSpeed = 1.5f;
    // 저주가 걸릴 때 빛이 깜빡이는 빠르기
    private const float PresentPulse = 7f;

    [Tooltip("움직이는 카드. 이 오브젝트는 제자리에 남아 마우스를 받는다")]
    [SerializeField] private RectTransform body;
    [SerializeField] private CanvasGroup bodyGroup;
    [SerializeField] private GameObject front;
    [SerializeField] private GameObject back;
    [SerializeField] private Image glow;
    [Tooltip("카드가 날아오는 곳과 버려지는 곳 (화면 가운데 기준)")]
    [SerializeField] private Vector2 deckPosition = new Vector2(0f, -950f);

    [Header("앞면")]
    [SerializeField] private Image art;
    [SerializeField] private TMP_Text numeralText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    private bool isHovered;
    private bool isPresented;
    private float hover;

    public TarotCard Card { get; private set; }

    /// <summary>날아와서 앞면으로 다 뒤집히기 전인지 여부.</summary>
    public bool IsMoving { get; private set; }

    public bool IsSelectable { get; set; }

    public event Action<TarotCardView> Clicked;

    // 화면 가운데에서 본 이 카드의 자리. body의 위치는 이 자리를 기준으로 한다.
    private Vector2 Home => ((RectTransform)transform).anchoredPosition;

    /// <summary>카드 없이 자리를 비운다.</summary>
    public void Hide()
    {
        StopAllCoroutines();
        Card = null;
        IsMoving = false;
        IsSelectable = false;
        isPresented = false;
        isHovered = false;
        hover = 0f;
        body.gameObject.SetActive(false);
    }

    /// <summary>카드를 받아 앞면으로 뒤집는다.</summary>
    public void Deal(TarotCard card)
    {
        Card = card;
        art.sprite = card.Art;
        numeralText.text = card.Numeral;
        nameText.text = card.CardName;
        titleText.text = card.Title;
        descriptionText.text = card.Description;
        StartCoroutine(DealRoutine());
    }

    /// <summary>고른 카드. 화면 가운데로 나와 붉게 빛난다.</summary>
    public void Present()
    {
        isPresented = true;
        transform.SetAsLastSibling();
        StartCoroutine(Move(Vector2.zero, -Home, 1f, PresentScale, 0f, LeaveDuration));
    }

    /// <summary>고르지 않은 카드. 아래로 떨어지며 사라진다.</summary>
    public void Discard()
    {
        if (Card != null)
        {
            StartCoroutine(DiscardRoutine());
        }
    }

    public void OnPointerClick(PointerEventData eventData)
    {
        if (IsSelectable && eventData.button == PointerEventData.InputButton.Left)
        {
            Clicked?.Invoke(this);
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData) => isHovered = false;

    private IEnumerator DealRoutine()
    {
        IsMoving = true;
        ShowSide(false);
        bodyGroup.alpha = 1f;
        body.gameObject.SetActive(true);
        yield return Move(deckPosition - Home, Vector2.zero, 1f, 1f, Random.Range(-DealTilt, DealTilt), DealDuration);

        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / FlipDuration)
        {
            ShowSide(t >= 0.5f);
            body.localScale = new Vector3(Mathf.Abs(Mathf.Cos(t * Mathf.PI)), 1f, 1f);
            yield return null;
        }
        ShowSide(true);
        body.localScale = Vector3.one;
        IsMoving = false;
    }

    private IEnumerator DiscardRoutine()
    {
        Vector2 from = body.anchoredPosition;
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / LeaveDuration)
        {
            body.anchoredPosition = from + Vector2.down * (400f * t * t);
            bodyGroup.alpha = 1f - t;
            yield return null;
        }
        Hide();
    }

    // 점점 느려지며 목표에 닿는다. 기울기는 닿을 때 0이 된다.
    private IEnumerator Move(Vector2 from, Vector2 to, float fromScale, float toScale, float tilt, float duration)
    {
        for (float t = 0f; t < 1f; t += Time.unscaledDeltaTime / duration)
        {
            float left = (1f - t) * (1f - t) * (1f - t);
            body.anchoredPosition = Vector2.Lerp(to, from, left);
            body.localScale = Vector3.one * Mathf.Lerp(toScale, fromScale, left);
            body.localRotation = Quaternion.Euler(0f, 0f, tilt * left);
            yield return null;
        }
        body.anchoredPosition = to;
        body.localScale = Vector3.one * toScale;
        body.localRotation = Quaternion.identity;
    }

    private void Update()
    {
        bool isRaised = isHovered && IsSelectable;
        hover = Mathf.MoveTowards(hover, isRaised ? 1f : 0f, HoverSpeed * Time.unscaledDeltaTime);
        float light = isPresented ? 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * PresentPulse) : hover;
        glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, light);

        if (IsSelectable && !IsMoving)
        {
            float raised = Mathf.SmoothStep(0f, 1f, hover);
            float drift = Mathf.Sin(Time.unscaledTime * FloatSpeed + Home.x) * FloatHeight;
            body.anchoredPosition = Vector2.up * (drift + HoverLift * raised);
            body.localScale = Vector3.one * Mathf.Lerp(1f, HoverScale, raised);
        }
    }

    private void ShowSide(bool isFront)
    {
        front.SetActive(isFront);
        back.SetActive(!isFront);
    }
}
