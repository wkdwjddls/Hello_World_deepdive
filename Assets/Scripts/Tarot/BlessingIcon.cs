using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>받은 축복 하나를 나타내는 작은 카드.</summary>
public class BlessingIcon : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
{
    [SerializeField] private Image art;
    [SerializeField] private ItemTooltip tooltip;
    [Tooltip("한 번만 쓸 수 있는 축복을 이미 썼을 때의 색")]
    [SerializeField] private Color spentColor = new Color(0.35f, 0.33f, 0.42f, 0.8f);

    private TarotCard card;

    public void Show(TarotCard shown)
    {
        card = shown;
        art.sprite = card.Art;
        art.color = Blessings.IsSpent(card.Kind) ? spentColor : Color.white;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        string note = Blessings.IsSpent(card.Kind) ? "\n(이미 썼습니다)" : string.Empty;
        tooltip.Show($"{card.Title}\n<size=80%>{card.Description}{note}</size>", eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        tooltip.MoveTo(eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerExit(PointerEventData eventData) => tooltip.Hide();
}
