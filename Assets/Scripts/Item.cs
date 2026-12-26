using System;
using UnityEngine;

/// <summary>
/// 검사 대상이 가진 소지품 하나의 정보. 소지품마다 프리팹을 만들어 Target의 소지품 목록에 드래그한다.
/// 이미지는 같은 오브젝트의 Sprite Renderer에서 바꾼다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Item : MonoBehaviour
{
    /// <summary>특정 도구를 사용했을 때 드러나는 단서.</summary>
    [Serializable]
    public class ToolClue
    {
        [Tooltip("이 단서를 찾을 수 있는 도구 (여러 개 선택 가능)")]
        public InspectionTool tool;
        [Tooltip("도구를 사용했을 때 보여줄 문구")]
        [TextArea(2, 4)] public string text;
        [Tooltip("체크하면 결과가 경고 색으로 표시된다")]
        public bool isSuspicious;
    }

    [SerializeField] private string itemName = "이름 없음";
    [SerializeField, TextArea(2, 4)] private string description;

    [Header("도구로 찾을 수 있는 단서 (없는 도구는 '이상 없음'으로 나온다)")]
    [SerializeField] private ToolClue[] toolClues = Array.Empty<ToolClue>();

    public string ItemName => itemName;
    public string Description => description;

    /// <summary>해당 도구로 찾을 수 있는 단서. 없으면 null.</summary>
    public ToolClue FindClue(InspectionTool tool)
    {
        return Array.Find(toolClues, clue => (clue.tool & tool) != 0);
    }
}
