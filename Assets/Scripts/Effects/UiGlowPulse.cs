using UnityEngine;
using UnityEngine.UI;

/// <summary>빛이 촛불처럼 불규칙하게 일렁인다. 켜질 때는 서서히 밝아진다.</summary>
[RequireComponent(typeof(Image))]
public class UiGlowPulse : MonoBehaviour
{
    [Tooltip("일렁이는 정도 (0이면 일정한 밝기)")]
    [SerializeField, Range(0f, 1f)] private float amount = 0.3f;
    [SerializeField, Min(0f)] private float speed = 1.5f;
    [SerializeField, Min(0.01f)] private float fadeIn = 0.35f;

    private Image image;
    private float baseAlpha;
    private float shown;
    private float seed;

    private void Awake()
    {
        image = GetComponent<Image>();
        baseAlpha = image.color.a;
        seed = Random.value * 100f;
    }

    private void OnEnable()
    {
        shown = 0f;
        Refresh();
    }

    private void Update()
    {
        shown = Mathf.MoveTowards(shown, 1f, Time.deltaTime / fadeIn);
        Refresh();
    }

    private void Refresh()
    {
        float noise = Mathf.PerlinNoise(seed, Time.time * speed) * 2f - 1f;
        Color color = image.color;
        color.a = baseAlpha * shown * (1f + noise * amount);
        image.color = color;
    }
}
