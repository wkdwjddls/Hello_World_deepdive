using UnityEngine;

/// <summary>
/// 가마솥에 넣는 재료 하나의 정보. 재료마다 프리팹을 만들어 CauldronGame의 재료 목록에 드래그한다.
/// 이미지는 같은 오브젝트의 Sprite Renderer에서 바꾼다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Item : MonoBehaviour
{
    [SerializeField] private string itemName = "이름 없음";

    public string ItemName => itemName;
}
