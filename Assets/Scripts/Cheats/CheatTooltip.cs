using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>책상 위 컨닝 도구에 마우스를 올리면 이름과 조작 방법을 툴팁으로 보여준다.</summary>
public class CheatTooltip : MonoBehaviour,
    IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, IPointerDownHandler
{
    [SerializeField] private CheatGame game;
    [SerializeField] private ItemTooltip tooltip;

    public void OnPointerEnter(PointerEventData eventData)
    {
        tooltip.Show($"{game.Title} <size=80%>{game.Stage}단계</size>\n<size=80%>{game.Hint}</size>", eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        tooltip.MoveTo(eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerExit(PointerEventData eventData) => tooltip.Hide();

    // 누르면 물건이 눈앞에 나타나므로 툴팁을 치운다.
    public void OnPointerDown(PointerEventData eventData) => tooltip.Hide();
}
