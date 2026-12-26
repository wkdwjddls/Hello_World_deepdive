using UnityEngine;

/// <summary>
/// 가마솥에 넣는 재료 하나의 정보. 재료마다 프리팹을 만들어 CauldronGame의 재료 목록에 드래그한다.
/// 이미지는 같은 오브젝트의 Sprite Renderer에서 바꾼다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Item : MonoBehaviour
{
    [SerializeField] private string itemName = "이름 없음";
    [Tooltip("가마솥에 넣었을 때 현자가 하는 말")]
    [SerializeField, TextArea(2, 4)] private string description;

    public string ItemName => itemName;
    public string Description => description;
}
