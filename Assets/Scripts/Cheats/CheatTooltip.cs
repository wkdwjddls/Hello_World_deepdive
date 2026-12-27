using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>책상 위 컨닝 도구에 마우스를 올리면 이름과 조작 방법을 툴팁으로 보여준다.</summary>
public class CheatTooltip : MonoBehaviour,
    IPointerEnterHandler, IPointerMoveHandler, IPointerExitHandler, IPointerDownHandler
{
    [SerializeField] private CheatGame game;
    [SerializeField] private ItemTooltip tooltip;

    [SerializeField] private Color subjectColor = new Color32(218, 154, 65, 255);

    private string Subject()
    {
        if (game is BookGame) return "지식";
        if (game is CrystalBallGame) return "인간관계";
        if (game is CandleGame) return "운명";
        if (game is TelescopeGame) return "기상, 예보";
        if (game is GlobeGame) return "지리, 국가";
        return string.Empty;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        string title = game.Title;
        string subject = Subject();
        if (subject.Length > 0)
        {
            string color = ColorUtility.ToHtmlStringRGB(subjectColor);
            title += $"  <size=80%><color=#{color}>[{subject}]</color></size>";
        }
        tooltip.Show($"{title}\n<size=80%>{game.Hint}</size>", eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        tooltip.MoveTo(eventData.position, eventData.enterEventCamera);
    }

    public void OnPointerExit(PointerEventData eventData) => tooltip.Hide();

    // 누르면 물건이 눈앞에 나타나므로 툴팁을 치운다.
    public void OnPointerDown(PointerEventData eventData) => tooltip.Hide();
}
