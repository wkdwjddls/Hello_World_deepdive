using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>받은 축복 하나를 나타내는 작은 카드.</summary>
public class BlessingIcon : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
{
    [SerializeField] private Image art;
    [SerializeField] private ItemTooltip tooltip;

    private TarotCard card;

    public void Show(TarotCard shown)
    {
        card = shown;
        art.sprite = card.Art;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        tooltip.Show($"{card.Title}\n<size=80%>{card.Description}</size>", eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        tooltip.MoveTo(eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerExit(PointerEventData eventData) => tooltip.Hide();
}
