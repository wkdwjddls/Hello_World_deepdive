using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>화면에 펼쳐진 타로카드 한 장. 뒤집힌 채 날아와 앞면으로 뒤집히고, 마우스를 올리면 떠오르며 금박이 반짝인다.</summary>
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
    // 축복을 받을 때 빛이 깜빡이는 빠르기
    private const float PresentPulse = 4f;
    // 금박에 빛이 스치는 시간과, 마우스를 올려 둔 동안 다시 스치기까지의 시간(초)
    private const float SweepDuration = 0.9f;
    private const float SweepInterval = 1.9f;

    private static readonly int Sweep = Shader.PropertyToID("_Sweep");

    [Tooltip("움직이는 카드. 이 오브젝트는 제자리에 남아 마우스를 받는다")]
    [SerializeField] private RectTransform body;
    [SerializeField] private CanvasGroup bodyGroup;
    [SerializeField] private GameObject front;
    [SerializeField] private GameObject back;
    [SerializeField] private Image glow;
    [Tooltip("마우스를 올렸을 때의 빛")]
    [SerializeField] private Color hoverGlow = Color.yellow;
    [Tooltip("골라서 축복을 받을 때의 빛")]
    [SerializeField] private Color presentGlow = Color.magenta;
    [Tooltip("UI/CardFoil 셰이더를 쓰는 금박 그림들. 빛줄기가 함께 스친다")]
    [SerializeField] private Image[] foils;
    [Tooltip("카드가 날아오는 곳과 버려지는 곳 (화면 가운데 기준)")]
    [SerializeField] private Vector2 deckPosition = new Vector2(0f, -950f);

    [Header("앞면")]
    [SerializeField] private Image art;
    [SerializeField] private Image sign;
    [SerializeField] private TMP_Text numeralText;
    [SerializeField] private TMP_Text nameText;
    [SerializeField] private TMP_Text titleText;
    [SerializeField] private TMP_Text descriptionText;

    private bool isHovered;
    private bool isPresented;
    private float hover;
    private Material foil;
    private float sweepTime = float.PositiveInfinity;

    public TarotCard Card { get; private set; }

    /// <summary>날아와서 앞면으로 다 뒤집히기 전인지 여부.</summary>
    public bool IsMoving { get; private set; }

    public bool IsSelectable { get; set; }

    public event Action<TarotCardView> Clicked;

    // 화면 가운데에서 본 이 카드의 자리. body의 위치는 이 자리를 기준으로 한다.
    private Vector2 Home => ((RectTransform)transform).anchoredPosition;

    private void Awake()
    {
        // 카드마다 따로 반짝이도록 머티리얼을 복사해서 쓴다.
        foil = new Material(foils[0].material);
        foreach (Image image in foils)
        {
            image.material = foil;
        }
    }

    private void OnDestroy()
    {
        Destroy(foil);
    }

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
        sign.sprite = card.Sign;
        numeralText.text = card.Numeral;
        nameText.text = $"{card.CardName}  ·  {card.SignName}";
        titleText.text = card.Title;
        descriptionText.text = card.Description;
        StartCoroutine(DealRoutine());
    }

    /// <summary>고른 카드. 화면 가운데로 나와 축복의 빛을 낸다.</summary>
    public void Present()
    {
        isPresented = true;
        sweepTime = 0f;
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
        sweepTime = 0f;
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
        Color color = isPresented ? presentGlow : hoverGlow;
        color.a *= light;
        glow.color = color;
        UpdateFoil(isRaised || isPresented);

        if (IsSelectable && !IsMoving)
        {
            float raised = Mathf.SmoothStep(0f, 1f, hover);
            float drift = Mathf.Sin(Time.unscaledTime * FloatSpeed + Home.x) * FloatHeight;
            body.anchoredPosition = Vector2.up * (drift + HoverLift * raised);
            body.localScale = Vector3.one * Mathf.Lerp(1f, HoverScale, raised);
        }
    }

    private void UpdateFoil(bool repeats)
    {
        sweepTime += Time.unscaledDeltaTime;
        if (repeats && sweepTime >= SweepInterval)
        {
            sweepTime = 0f;
        }
        foil.SetFloat(Sweep, Mathf.Clamp01(sweepTime / SweepDuration));
    }

    private void ShowSide(bool isFront)
    {
        front.SetActive(isFront);
        back.SetActive(!isFront);
    }
}
