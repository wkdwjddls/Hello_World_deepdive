using UnityEngine;

/// <summary>드래그한 검사 도구(ToolIcon)를 현재 대상이나 책상 위 소지품에 사용하고, 결과를 주인공 말풍선으로 보여준다.</summary>
public class ToolPanel : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private ItemDesk desk;
    [SerializeField] private PlayerSpeech playerSpeech;
    [Tooltip("이상이 검출됐을 때의 글자 색")]
    [SerializeField] private Color detectedColor = Color.red;

    private Target target;
    private SpriteRenderer targetRenderer;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
    }

    /// <summary>화면 좌표에 이 도구를 쓸 수 있는 대상이나 소지품이 있는지 여부.</summary>
    public bool CanUseAt(ToolIcon icon, Vector2 screenPosition, Camera eventCamera)
    {
        return desk.FindItemAt(screenPosition, eventCamera) != null
            || (icon.Tool != InspectionTool.Magnifier && IsOverTarget(screenPosition));
    }

    /// <summary>화면 좌표에 있는 소지품이나 대상에게 도구를 사용한다. 쓸 수 없는 곳이면 무시한다.</summary>
    public void UseAt(ToolIcon icon, Vector2 screenPosition, Camera eventCamera)
    {
        if (!CanUseAt(icon, screenPosition, eventCamera))
        {
            return;
        }

        Item item = desk.FindItemAt(screenPosition, eventCamera);
        if (item == null)
        {
            UseOnTarget(icon);
        }
        else if (icon.Tool == InspectionTool.Magnifier)
        {
            bool hasDescription = !string.IsNullOrWhiteSpace(item.Description);
            ShowResult(hasDescription ? item.Description : icon.ItemClearText, false);
        }
        else
        {
            UseOnItem(icon, item);
        }
    }

    private bool IsOverTarget(Vector2 screenPosition)
    {
        if (target == null)
        {
            return false;
        }

        Bounds bounds = targetRenderer.bounds;
        Vector3 point = Camera.main.ScreenToWorldPoint(screenPosition);
        point.z = bounds.center.z;
        return bounds.Contains(point);
    }

    private void UseOnTarget(ToolIcon icon)
    {
        bool detected = target.IsDetectedBy(icon.Tool);
        string message = detected ? icon.DetectedText : icon.ClearText;
        ShowResult(message, detected);
    }

    private void UseOnItem(ToolIcon icon, Item item)
    {
        Item.ToolClue clue = item.FindClue(icon.Tool);
        string message = clue != null ? clue.text : icon.ItemClearText;
        ShowResult(message, clue != null && clue.isSuspicious);
    }

    private void OnTargetChanged(Target newTarget)
    {
        target = newTarget;
        targetRenderer = target != null ? target.GetComponent<SpriteRenderer>() : null;
        gameObject.SetActive(target != null);
    }

    private void ShowResult(string message, bool isWarning)
    {
        if (isWarning)
        {
            message = $"<color=#{ColorUtility.ToHtmlStringRGB(detectedColor)}>{message}</color>";
        }
        playerSpeech.Say(message);
    }
}
