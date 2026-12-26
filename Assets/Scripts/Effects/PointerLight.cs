using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>등불을 든 손처럼, 마우스가 가리키는 곳을 빛이 천천히 따라다니며 비춘다.</summary>
public class PointerLight : MonoBehaviour, IPointerMoveHandler
{
    [Tooltip("따라다닐 빛. 이 오브젝트의 자식으로 둔다")]
    [SerializeField] private RectTransform lightImage;
    [Tooltip("따라오는 빠르기")]
    [SerializeField, Min(0.1f)] private float followSpeed = 9f;

    private Vector2 target;

    private void OnEnable()
    {
        target = Vector2.zero;
        lightImage.anchoredPosition = target;
    }

    public void OnPointerMove(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform, eventData.position, eventData.enterEventCamera, out target);
    }

    private void Update()
    {
        lightImage.anchoredPosition = Vector2.Lerp(lightImage.anchoredPosition, target, 1f - Mathf.Exp(-followSpeed * Time.deltaTime));
    }
}
