using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
/// 오래된 형광등처럼 조명을 은은하게 흔들고, 가끔 한두 번 깜빡이게 한다.
/// 깜빡임을 끄려면 Dip Depth를, 흔들림을 끄려면 Wobble을 0으로 둔다.
/// </summary>
public class LightFlicker : MonoBehaviour
{
    // 빠르게 반복되는 번쩍임은 눈에 부담이 되므로 깜빡임 사이를 충분히 띄운다.
    private const float DipSpacing = 0.45f;

    [SerializeField] private Light2D[] lights;

    [Header("은은한 흔들림")]
    [Tooltip("밝기가 흔들리는 정도")]
    [SerializeField, Range(0f, 0.5f)] private float wobble = 0.04f;
    [SerializeField, Min(0f)] private float wobbleSpeed = 2f;

    [Header("깜빡임")]
    [Tooltip("깜빡일 때 어두워지는 정도 (0이면 깜빡이지 않는다)")]
    [SerializeField, Range(0f, 1f)] private float dipDepth = 0.45f;
    [SerializeField, Min(0.05f)] private float dipDuration = 0.14f;
    [Tooltip("다음 깜빡임까지의 최소 / 최대 시간(초)")]
    [SerializeField, Min(1f)] private float minInterval = 6f;
    [SerializeField, Min(1f)] private float maxInterval = 14f;

    private float[] baseIntensities;
    private float seed;
    private float dipStart;
    private int dipCount;

    /// <summary>다른 연출이 조명을 어둡게 할 때 곱하는 값 (1이면 원래 밝기, 0이면 꺼짐).</summary>
    public float Dimmer { get; set; } = 1f;

    /// <summary>지금 조명이 깜빡이는 중인지 여부.</summary>
    public bool IsDipping { get; private set; }

    private void Awake()
    {
        baseIntensities = new float[lights.Length];
        for (int i = 0; i < lights.Length; i++)
        {
            baseIntensities[i] = lights[i].intensity;
        }
        seed = Random.value * 100f;
        ScheduleDips();
    }

    private void Update()
    {
        float noise = Mathf.PerlinNoise(seed, Time.time * wobbleSpeed) * 2f - 1f;
        float dip = DipAmount();
        IsDipping = dip > 0f;
        float level = (1f + noise * wobble) * (1f - dip) * Dimmer;
        for (int i = 0; i < lights.Length; i++)
        {
            lights[i].intensity = baseIntensities[i] * level;
        }
    }

    private float DipAmount()
    {
        float elapsed = Time.time - dipStart;
        if (elapsed < 0f)
        {
            return 0f;
        }
        if (elapsed >= dipCount * (dipDuration + DipSpacing))
        {
            ScheduleDips();
            return 0f;
        }

        float phase = elapsed % (dipDuration + DipSpacing);
        return phase < dipDuration ? dipDepth * Mathf.Sin(phase / dipDuration * Mathf.PI) : 0f;
    }

    private void ScheduleDips()
    {
        dipStart = Time.time + Random.Range(minInterval, Mathf.Max(minInterval, maxInterval));
        dipCount = Random.Range(1, 3);
    }
}
