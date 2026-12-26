using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>가마솥에 드래그해 넣는 재료 하나. 그림만 보여주고, 마우스를 올리면 이름을 툴팁으로 띄운다.</summary>
public class Ingredient : MonoBehaviour,
    IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const float FollowSharpness = 14f;
    private const float BobHeight = 5f;
    private const float HoverScale = 1.18f;
    private const float DragScale = 1.3f;

    [SerializeField] private CauldronGame cauldron;
    [SerializeField] private Image icon;
    [SerializeField] private ItemTooltip tooltip;

    private bool isHovered;
    private bool isDragging;

    public Item Item { get; private set; }

    public void Show(Item item)
    {
        Item = item;

        SpriteRenderer source = item.GetComponent<SpriteRenderer>();
        icon.sprite = source.sprite;
        icon.color = source.color;
    }

    /// <summary>가마솥에 넣은 재료는 자리를 남긴 채 보이지 않게 한다.</summary>
    public void SetUsed(bool isUsed)
    {
        icon.enabled = !isUsed;
        if (isUsed)
        {
            HideTooltip();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            isDragging = true;
            HideTooltip();
        }
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (isDragging)
        {
            RectTransformUtility.ScreenPointToWorldPointInRectangle(
                (RectTransform)transform, eventData.position, eventData.pressEventCamera, out Vector3 position);
            icon.transform.position = position;
        }
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (isDragging)
        {
            isDragging = false;
            cauldron.Drop(this, eventData);
        }
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (isDragging || !icon.enabled)
        {
            return;
        }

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

    // 가만히 있을 때는 둥실거리고, 놓치면 제자리로 미끄러져 돌아온다.
    private void Update()
    {
        float follow = 1f - Mathf.Exp(-FollowSharpness * Time.deltaTime);
        float scale = isDragging ? DragScale : isHovered ? HoverScale : 1f;
        icon.transform.localScale = Vector3.Lerp(icon.transform.localScale, Vector3.one * scale, follow);
        if (!isDragging)
        {
            float phase = transform.GetSiblingIndex() * 0.9f;
            var home = new Vector3(0f, Mathf.Sin(Time.time * 2f + phase) * BobHeight, 0f);
            icon.transform.localPosition = Vector3.Lerp(icon.transform.localPosition, home, follow);
        }
    }

    // 드래그하거나 툴팁이 떠 있는 동안 창이 닫히는 경우를 처리한다.
    private void OnDisable()
    {
        ReturnHome();
        HideTooltip();
    }

    private void ReturnHome()
    {
        isDragging = false;
        icon.transform.localPosition = Vector3.zero;
        icon.transform.localScale = Vector3.one;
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
