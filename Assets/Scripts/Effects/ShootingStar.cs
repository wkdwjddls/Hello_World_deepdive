using UnityEngine;
using UnityEngine.UI;

/// <summary>밤하늘에 이따금 별똥별이 떨어진다. 별똥별 그림에 붙이며, 부모의 영역 안에서 떨어진다.</summary>
[RequireComponent(typeof(Image))]
public class ShootingStar : MonoBehaviour
{
    [Tooltip("다음 별똥별까지의 시간(초) (최소, 최대)")]
    [SerializeField] private Vector2 interval = new Vector2(2f, 5f);
    [SerializeField, Min(0.05f)] private float duration = 0.7f;
    [SerializeField] private float distance = 260f;
    [Tooltip("떨어지는 방향 (각도, 0이면 오른쪽)")]
    [SerializeField] private Vector2 angle = new Vector2(200f, 225f);

    private Image image;
    private Vector2 start;
    private Vector2 way;
    private float time;

    private void Awake()
    {
        image = GetComponent<Image>();
    }

    private void OnEnable()
    {
        image.enabled = false;
        time = -Random.Range(interval.x, interval.y);
    }

    private void Update()
    {
        bool wasWaiting = time < 0f;
        time += Time.deltaTime;
        if (time < 0f)
        {
            return;
        }
        if (wasWaiting)
        {
            Launch();
        }

        float progress = time / duration;
        image.rectTransform.anchoredPosition = start + way * progress;
        image.color = new Color(image.color.r, image.color.g, image.color.b, Mathf.Sin(Mathf.Clamp01(progress) * Mathf.PI));
        if (progress >= 1f)
        {
            OnEnable();
        }
    }

    private void Launch()
    {
        Rect area = ((RectTransform)transform.parent).rect;
        start = new Vector2(Random.Range(area.center.x, area.xMax), Random.Range(area.center.y, area.yMax));
        float direction = Random.Range(angle.x, angle.y);
        way = Quaternion.Euler(0f, 0f, direction) * Vector2.right * distance;
        transform.localRotation = Quaternion.Euler(0f, 0f, direction);
        image.enabled = true;
    }
}
