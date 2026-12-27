using UnityEngine;

/// <summary>책상 위 수정구슬 곁을 떠다니는 구름 한 덩이. 천천히 좌우로 흘러가며 조금씩 위아래로 떠오르고 가라앉는다.</summary>
public class BallClouds : MonoBehaviour
{
    [Tooltip("좌우로 흘러가는 거리 (캔버스 단위)")]
    [SerializeField, Min(0f)] private float drift = 9f;
    [Tooltip("한 번 오가는 데 걸리는 시간(초)")]
    [SerializeField, Min(1f)] private float period = 7f;
    [Tooltip("위아래로 떠오르는 거리")]
    [SerializeField, Min(0f)] private float bob = 4f;
    [Tooltip("다른 구름과 엇갈려 움직이게 하는 값 (0 ~ 1)")]
    [SerializeField, Range(0f, 1f)] private float offset;

    private RectTransform rect;
    private Vector2 origin;

    private void Awake()
    {
        rect = (RectTransform)transform;
        origin = rect.anchoredPosition;
    }

    private void Update()
    {
        float phase = (Time.time / period + offset) * Mathf.PI * 2f;
        rect.anchoredPosition = origin + new Vector2(Mathf.Sin(phase) * drift, Mathf.Sin(phase * 0.5f + 1.3f) * bob);
    }
}
