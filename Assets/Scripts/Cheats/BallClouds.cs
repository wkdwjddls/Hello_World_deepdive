using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 수정구슬 겉을 떠다니는 구름. 천천히 좌우로 흘러가며 조금씩 위아래로 떠오르고 가라앉는다.
/// 구슬 몸통 밖으로는 Mask가 잘라 준다.
/// </summary>
[RequireComponent(typeof(RawImage))]
public class BallClouds : MonoBehaviour
{
    [Tooltip("좌우로 흘러가는 거리 (캔버스 단위)")]
    [SerializeField, Min(0f)] private float drift = 60f;
    [Tooltip("한 번 오가는 데 걸리는 시간(초)")]
    [SerializeField, Min(1f)] private float period = 14f;
    [Tooltip("위아래로 떠오르는 거리")]
    [SerializeField, Min(0f)] private float bob = 6f;

    private RectTransform rect;
    private Vector2 origin;

    private void Awake()
    {
        rect = (RectTransform)transform;
        origin = rect.anchoredPosition;
    }

    private void Update()
    {
        float phase = Time.time * Mathf.PI * 2f / period;
        rect.anchoredPosition = origin + new Vector2(Mathf.Sin(phase) * drift, Mathf.Sin(phase * 0.5f + 1.3f) * bob);
    }
}
