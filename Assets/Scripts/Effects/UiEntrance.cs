using UnityEngine;

/// <summary>책상 위에서 집어 든 것처럼, 지정한 위치에서 제자리로 커지며 날아온다.</summary>
public class UiEntrance : MonoBehaviour
{
    // 살짝 지나쳤다가 돌아오는 정도
    private const float Overshoot = 1.4f;

    [SerializeField, Min(0f)] private float duration = 0.32f;
    [SerializeField, Range(0f, 1f)] private float startScale = 0.3f;

    private RectTransform rect;
    private Vector2 home;
    private Vector3 homeLocal;
    private Vector3 start;
    private float elapsed;

    private void Awake()
    {
        rect = (RectTransform)transform;
        home = rect.anchoredPosition;
    }

    /// <param name="from">출발 위치 (월드 좌표).</param>
    public void Play(Vector3 from)
    {
        rect.anchoredPosition = home;
        homeLocal = rect.localPosition;
        start = rect.parent.InverseTransformPoint(from);
        elapsed = 0f;
        enabled = true;
        Apply();
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        Apply();
    }

    private void Apply()
    {
        if (elapsed >= duration)
        {
            rect.anchoredPosition = home;
            rect.localScale = Vector3.one;
            enabled = false;
            return;
        }

        float left = 1f - elapsed / duration;
        rect.localPosition = Vector3.Lerp(homeLocal, start, left * left * left);
        float back = 1f - left * left * ((Overshoot + 1f) * left - Overshoot);
        rect.localScale = Vector3.one * Mathf.LerpUnclamped(startScale, 1f, back);
    }
}
