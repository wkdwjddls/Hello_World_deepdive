using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 현재 대상의 소지품을 펼쳐 놓는 책상.
/// </summary>
public class ItemDesk : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [Tooltip("복제해서 사용할 소지품 칸 (비활성 상태로 둔다)")]
    [SerializeField] private ItemSlot slotTemplate;
    [Tooltip("소지품이 없을 때 보여줄 안내")]
    [SerializeField] private GameObject emptyText;

    private readonly List<ItemSlot> slots = new List<ItemSlot>();

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
    }

    /// <summary>화면 좌표에 있는 소지품. 없으면 null.</summary>
    public Item FindItemAt(Vector2 screenPosition, Camera eventCamera)
    {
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

        gameObject.SetActive(target != null);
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
}
