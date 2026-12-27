using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>마우스를 올리면 살짝 커지고, 떠나면 원래 크기로 돌아온다. 게임이 멈춘 동안에도 움직이도록 멈춘 시간을 따르지 않는다.</summary>
public class HoverGrow : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    [Tooltip("마우스를 올렸을 때의 크기 배율")]
    [SerializeField, Min(1f)] private float hoverScale = 1.05f;
    [Tooltip("커지고 작아지는 빠르기")]
    [SerializeField, Min(0.1f)] private float speed = 14f;

    private bool isHovered;
    private float scale = 1f;

    private void OnDisable()
    {
        // 숨겨진 뒤에는 떠나는 이벤트가 오지 않으므로 직접 되돌린다.
        isHovered = false;
        scale = 1f;
        transform.localScale = Vector3.one;
    }

    private void Update()
    {
        float goal = isHovered ? hoverScale : 1f;
        scale = Mathf.Lerp(scale, goal, 1f - Mathf.Exp(-speed * Time.unscaledDeltaTime));
        transform.localScale = Vector3.one * scale;
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData) => isHovered = false;
}
