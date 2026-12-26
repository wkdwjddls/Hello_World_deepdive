using UnityEngine;

/// <summary>켜져 있는 동안 자기 자리에서 입자를 계속 뿜는다. (김, 불티 등)</summary>
public class UiEmitter : MonoBehaviour
{
    [SerializeField] private UiParticles particles;
    [SerializeField] private ParticleStyle style;
    [Tooltip("뿜는 간격 (초: 최소, 최대)")]
    [SerializeField] private Vector2 interval = new Vector2(0.2f, 0.4f);
    [Tooltip("뿜는 자리의 가로 폭")]
    [SerializeField, Min(0f)] private float width = 60f;

    private float timeLeft;

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft > 0f)
        {
            return;
        }

        timeLeft = Random.Range(interval.x, interval.y);
        float x = Random.Range(-0.5f, 0.5f) * width;
        particles.Emit(transform.TransformPoint(new Vector3(x, 0f)), style);
    }
}
