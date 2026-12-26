using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// 현재 손님의 질문과, 모은 대답 조각을 보여준다. 컨닝 중에는 찾은 순서대로, 문장을 조합할 때는 문장 순서대로 왼쪽부터 채워진다.
/// </summary>
public class WordBoard : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [Tooltip("복제해서 사용할 조각 칸 (비활성 상태로 둔다)")]
    [SerializeField] private WordSlot slotTemplate;

    [Header("질문")]
    [SerializeField] private GameObject questionPanel;
    [SerializeField] private TMP_Text questionText;
    [SerializeField] private TMP_Text countText;

    private readonly List<WordSlot> slots = new List<WordSlot>();

    /// <summary>채워진 칸의 수.</summary>
    public int Count { get; private set; }

    public bool IsFull => Count == slots.Count;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
    }

    /// <summary>비어 있는 첫 칸에 조각을 넣는다.</summary>
    public void Add(string piece)
    {
        slots[Count].Show(piece);
        Count++;
        RefreshCount();
    }

    /// <summary>모든 칸을 비운다.</summary>
    public void Clear()
    {
        foreach (WordSlot slot in slots)
        {
            slot.Clear();
        }
        Count = 0;
        RefreshCount();
    }

    private void OnTargetChanged(Target target)
    {
        foreach (WordSlot slot in slots)
        {
            Destroy(slot.gameObject);
        }
        slots.Clear();

        questionPanel.SetActive(target != null);
        if (target == null)
        {
            return;
        }

        for (int i = 0; i < target.AnswerPieces.Count; i++)
        {
            WordSlot slot = Instantiate(slotTemplate, slotTemplate.transform.parent);
            slot.gameObject.SetActive(true);
            slots.Add(slot);
        }
        questionText.text = target.Question;
        Clear();
    }

    private void RefreshCount()
    {
        countText.text = $"{Count} / {slots.Count}";
    }
}
