using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>책상 위 물건에 마우스를 올리면 이름과 지금 상태에 맞는 설명을 툴팁으로 보여준다.</summary>
public class DeskTooltip : MonoBehaviour,
    IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, IPointerDownHandler
{
    [SerializeField] private string title;
    [SerializeField] private ItemTooltip tooltip;

    /// <summary>이름 아래에 보여줄 말.</summary>
    public string Hint { get; set; }

    public void OnPointerEnter(PointerEventData eventData)
    {
        tooltip.Show($"{title}\n<size=80%>{Hint}</size>", eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        tooltip.MoveTo(eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerExit(PointerEventData eventData) => tooltip.Hide();

    public void OnPointerDown(PointerEventData eventData) => tooltip.Hide();
}
