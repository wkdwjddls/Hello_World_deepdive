using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>마우스를 올린 물건의 이름을 포인터 옆에 보여주는 툴팁. 화면 밖으로 나가지 않는다.</summary>
public class ItemTooltip : MonoBehaviour
{
    [SerializeField] private TMP_Text nameText;
    [Tooltip("포인터에서 떨어진 거리")]
    [SerializeField] private Vector2 offset = new Vector2(24f, -24f);

    public void Show(string itemName, Vector2 screenPosition, Camera eventCamera)
    {
        nameText.text = itemName;
        gameObject.SetActive(true);
        LayoutRebuilder.ForceRebuildLayoutImmediate((RectTransform)transform);
        MoveTo(screenPosition, eventCamera);
    }

    public void MoveTo(Vector2 screenPosition, Camera eventCamera)
    {
        var rect = (RectTransform)transform;
        var area = (RectTransform)rect.parent;
        RectTransformUtility.ScreenPointToLocalPointInRectangle(area, screenPosition, eventCamera, out Vector2 local);
        local += offset;
        local.x = Mathf.Min(local.x, area.rect.xMax - rect.rect.xMax);
        rect.localPosition = local;
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }
}
