using UnityEngine;

/// <summary>
/// 물건 하나의 정보. 물건마다 프리팹을 만든다.
/// 이미지는 같은 오브젝트의 Sprite Renderer에서 바꾼다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Item : MonoBehaviour
{
    [SerializeField] private string itemName = "이름 없음";

    public string ItemName => itemName;
}
