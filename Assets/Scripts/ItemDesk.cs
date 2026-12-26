using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 현재 대상의 소지품을 펼쳐 놓는 책상. 소지품 주머니를 클릭하면 열리고 닫히며, 대상이 바뀌면 닫힌다.
/// </summary>
public class ItemDesk : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [Tooltip("복제해서 사용할 소지품 칸 (비활성 상태로 둔다)")]
    [SerializeField] private ItemSlot slotTemplate;
    [Tooltip("소지품이 없을 때 보여줄 안내")]
    [SerializeField] private GameObject emptyText;

    [Header("소지품 주머니")]
    [SerializeField] private Image pouchIcon;
    [SerializeField] private GameObject pouch;
    [SerializeField] private Sprite closedSprite;
    [SerializeField] private Sprite openSprite;

    private readonly List<ItemSlot> slots = new List<ItemSlot>();

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
    }

    /// <summary>주머니를 열거나 닫는다. 주머니 버튼의 On Click()에 연결해 사용한다.</summary>
    public void Toggle()
    {
        SetOpen(!gameObject.activeSelf);
    }

    /// <summary>화면 좌표에 있는 소지품. 없거나 주머니가 닫혀 있으면 null.</summary>
    public Item FindItemAt(Vector2 screenPosition, Camera eventCamera)
    {
        if (!gameObject.activeSelf)
        {
            return null;
        }

        ItemSlot slot = slots.Find(s => s.Contains(screenPosition, eventCamera));
        return slot != null ? slot.Item : null;
    }

    private void OnTargetChanged(Target target)
    {
        foreach (ItemSlot slot in slots)
        {
            Destroy(slot.gameObject);
        }
        slots.Clear();

        SetOpen(false);
        pouch.SetActive(target != null);
        if (target == null)
        {
            return;
        }

        foreach (Item item in target.Items)
        {
            // Inspector에서 비워 둔 칸은 건너뛴다.
            if (item == null)
            {
                continue;
            }

            ItemSlot slot = Instantiate(slotTemplate, slotTemplate.transform.parent);
            slot.Show(item);
            slot.gameObject.SetActive(true);
            slots.Add(slot);
        }
        emptyText.SetActive(slots.Count == 0);
    }

    private void SetOpen(bool isOpen)
    {
        gameObject.SetActive(isOpen);
        pouchIcon.sprite = isOpen ? openSprite : closedSprite;
    }
}
