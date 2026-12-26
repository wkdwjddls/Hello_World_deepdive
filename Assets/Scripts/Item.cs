using UnityEngine;

/// <summary>
/// 검사 대상이 가진 소지품 하나의 정보. 소지품마다 프리팹을 만들어 Target의 소지품 목록에 드래그한다.
/// 이미지는 같은 오브젝트의 Sprite Renderer에서 바꾼다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Item : MonoBehaviour
{
    [SerializeField] private string itemName = "이름 없음";
    [SerializeField, TextArea(2, 4)] private string description;

    public string ItemName => itemName;
    public string Description => description;
}
