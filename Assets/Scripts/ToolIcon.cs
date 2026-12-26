using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 드래그해서 사용하는 검사 도구 아이콘. 대상이나 소지품에 놓으면 검사하고, 놓은 뒤에는 제자리로 돌아간다.
/// 아이콘 이미지는 자식 오브젝트 Icon의 Image에서 바꾼다.
/// </summary>
public class ToolIcon : MonoBehaviour, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private const float HoverScale = 1.15f;

    [SerializeField] private ToolPanel panel;
    [SerializeField] private InspectionTool tool;
    [Tooltip("대상에게서 이상이 검출됐을 때의 문구")]
    [SerializeField, TextArea(1, 3)] private string detectedText;
    [Tooltip("대상에게 이상이 없을 때의 문구")]
    [SerializeField, TextArea(1, 3)] private string clearText;
    [Tooltip("소지품에서 단서를 찾지 못했을 때의 문구")]
    [SerializeField, TextArea(1, 3)] private string itemClearText;

    private Vector3 homePosition;
    private Vector3 grabOffset;
    private bool isDragging;

    public InspectionTool Tool => tool;
    public string DetectedText => detectedText;
    public string ClearText => clearText;
    public string ItemClearText => itemClearText;

    public void OnBeginDrag(PointerEventData eventData)
    {
        if (eventData.button != PointerEventData.InputButton.Left)
        {
            return;
        }

        isDragging = true;
        homePosition = transform.localPosition;
        grabOffset = homePosition - PointerToLocal(eventData);
        transform.SetAsLastSibling();
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        transform.localPosition = PointerToLocal(eventData) + grabOffset;
        // 사용할 수 있는 곳에 있으면 살짝 커져서 놓을 수 있음을 알려준다.
        transform.localScale = Vector3.one * (panel.CanUseAt(this, eventData.position, eventData.pressEventCamera) ? HoverScale : 1f);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        if (!isDragging)
        {
            return;
        }

        ReturnHome();
        panel.UseAt(this, eventData.position, eventData.pressEventCamera);
    }

    private void OnDisable()
    {
        if (isDragging)
        {
            ReturnHome();
        }
    }

    private void ReturnHome()
    {
        isDragging = false;
        transform.localPosition = homePosition;
        transform.localScale = Vector3.one;
    }

    private Vector3 PointerToLocal(PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform.parent, eventData.position, eventData.pressEventCamera, out Vector2 local);
        return local;
    }
}
