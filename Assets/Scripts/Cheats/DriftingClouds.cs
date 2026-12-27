using UnityEngine;

/// <summary>밤하늘을 천천히 지나가며 별을 가리는 반투명한 구름들. 오른쪽으로 다 지나간 구름은 다른 높이로 왼쪽에서 다시 나타난다.</summary>
[RequireComponent(typeof(CanvasGroup))]
public class DriftingClouds : MonoBehaviour
{
    // 다시 나타날 때까지의 거리가 구름마다 조금씩 다르다.
    private const float LargestGap = 90f;

    [Tooltip("지나갈 구름들. 이 오브젝트의 영역을 가로지른다")]
    [SerializeField] private RectTransform[] clouds;
    [Tooltip("1초에 움직이는 거리 (최소, 최대)")]
    [SerializeField] private Vector2 speed = new Vector2(50f, 95f);
    [Tooltip("구름의 크기 (최소, 최대)")]
    [SerializeField] private Vector2 scale = new Vector2(0.85f, 1.2f);
    [Tooltip("구름이 걷히는 시간(초)")]
    [SerializeField, Min(0.01f)] private float clearDuration = 0.5f;

    private CanvasGroup group;
    private float[] speeds;
    private bool isClearing;

    private Rect Area => ((RectTransform)transform).rect;

    /// <summary>구름을 고르게 흩어 놓고 흘려보낸다.</summary>
    public void Gather()
    {
        group = GetComponent<CanvasGroup>();
        group.alpha = 1f;
        isClearing = false;
        speeds = new float[clouds.Length];
        gameObject.SetActive(true);
        for (int i = 0; i < clouds.Length; i++)
        {
            Send(i, Mathf.Lerp(Area.xMin, Area.xMax, (i + Random.value) / clouds.Length));
        }
    }

    /// <summary>모든 구름이 옅어지며 걷힌다.</summary>
    public void Clear() => isClearing = true;

    public void Hide() => gameObject.SetActive(false);

    private void Update()
    {
        for (int i = 0; i < clouds.Length; i++)
        {
            clouds[i].anchoredPosition += Vector2.right * (speeds[i] * Time.deltaTime);
            float half = HalfWidth(i);
            if (clouds[i].anchoredPosition.x - half > Area.xMax)
            {
                Send(i, Area.xMin - half - Random.Range(0f, LargestGap));
            }
        }
        if (isClearing)
        {
            group.alpha = Mathf.MoveTowards(group.alpha, 0f, Time.deltaTime / clearDuration);
        }
    }

    // 구름마다 높이를 나눠 맡아 한곳에 몰리지 않는다.
    private void Send(int cloud, float x)
    {
        float y = Mathf.Lerp(Area.yMin, Area.yMax, (cloud + Random.value) / clouds.Length);
        float size = Random.Range(scale.x, scale.y);
        clouds[cloud].localScale = new Vector3(Random.value < 0.5f ? -size : size, size, 1f);
        clouds[cloud].anchoredPosition = new Vector2(x, y);
        speeds[cloud] = Random.Range(speed.x, speed.y);
    }

    private float HalfWidth(int cloud) => clouds[cloud].rect.width * Mathf.Abs(clouds[cloud].localScale.x) * 0.5f;
}
