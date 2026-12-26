using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>대답 조각을 얼마나 모았는지 보여주는 탐색 진행도. 조각을 얻을 때마다 빛나며 차오른다.</summary>
public class SearchProgressBar : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private SentencePuzzle puzzle;
    [SerializeField] private Image fill;
    [SerializeField] private TMP_Text percentText;
    [SerializeField] private Color normalColor = Color.yellow;
    [Tooltip("차오르는 동안의 색")]
    [SerializeField] private Color risingColor = Color.white;
    [Tooltip("1초에 차오르는 양 (1이면 전체)")]
    [SerializeField, Min(0.01f)] private float riseSpeed = 0.35f;

    private float shown;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        Refresh();
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
    }

    private void OnTargetChanged(Target target)
    {
        gameObject.SetActive(target != null);
        shown = 0f;
        Refresh();
    }

    private void Update()
    {
        shown = Mathf.MoveTowards(shown, puzzle.Progress, riseSpeed * Time.deltaTime);
        Refresh();
    }

    private void Refresh()
    {
        bool isRising = shown < puzzle.Progress;
        fill.rectTransform.anchorMax = new Vector2(shown, 1f);
        fill.color = isRising ? risingColor : normalColor;
        percentText.text = $"{Mathf.RoundToInt(shown * 100f)}%";
        percentText.color = fill.color;
    }
}
