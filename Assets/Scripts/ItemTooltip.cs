using TMPro;
using UnityEngine;

/// <summary>마우스를 올린 소지품의 이름을 포인터 옆에 보여주는 툴팁.</summary>
public class ItemTooltip : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [Tooltip("포인터에서 떨어진 거리")]
    [SerializeField] private Vector2 offset = new Vector2(24f, -24f);

    public void Show(string itemName, Vector2 screenPosition, Camera eventCamera)
    {
        nameText.text = itemName;
        gameObject.SetActive(true);
        MoveTo(screenPosition, eventCamera);
    }

    public void MoveTo(Vector2 screenPosition, Camera eventCamera)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(
            (RectTransform)transform.parent, screenPosition, eventCamera, out Vector2 local);
        transform.localPosition = local + offset;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
