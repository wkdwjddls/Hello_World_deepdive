using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>책상 위에 놓인 소지품 하나. 그림만 보여주고, 마우스를 올리면 이름을 툴팁으로 띄운다.</summary>
public class ItemSlot : MonoBehaviour, IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler
{
    [SerializeField] private Image icon;
    [SerializeField] private ItemTooltip tooltip;

    private bool isHovered;

    public Item Item { get; private set; }

    public void Show(Item item)
    {
        Item = item;

        SpriteRenderer source = item.GetComponent<SpriteRenderer>();
        icon.sprite = source.sprite;
        icon.color = source.color;
        icon.enabled = source.sprite != null;
    }

    /// <summary>화면 좌표가 이 소지품 위인지 여부.</summary>
    public bool Contains(Vector2 screenPosition, Camera eventCamera)
    {
        return RectTransformUtility.RectangleContainsScreenPoint((RectTransform)transform, screenPosition, eventCamera);
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        isHovered = true;
        tooltip.Show(Item.ItemName, eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        if (isHovered)
        {
            tooltip.MoveTo(eventData.position, eventData.enterEventCamera);
        }
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        HideTooltip();
    }

    // 툴팁이 떠 있는 동안 대상이 바뀌어 칸이 사라지는 경우를 처리한다.
    private void OnDisable()
    {
        HideTooltip();
    }

    private void HideTooltip()
    {
        if (isHovered && tooltip != null)
        {
            tooltip.Hide();
        }
        isHovered = false;
    }
}
