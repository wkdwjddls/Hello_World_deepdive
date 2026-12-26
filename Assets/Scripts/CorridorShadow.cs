using UnityEngine;

/// <summary>조명이 깜빡이는 순간에만 가끔 나타났다 사라지는 사람 형체.</summary>
[RequireComponent(typeof(SpriteRenderer))]
public class CorridorShadow : MonoBehaviour
{
    [SerializeField] private LightFlicker flicker;
    [Tooltip("조명이 깜빡일 때 나타날 확률")]
    [SerializeField, Range(0f, 1f)] private float chance = 0.5f;
    [Tooltip("한 번 나타났을 때 보이는 시간(초)")]
    [SerializeField, Min(0.05f)] private float visibleDuration = 0.3f;

    private SpriteRenderer shadow;
    private bool wasDipping;
    private float hideTime;

    private void Awake()
    {
        shadow = GetComponent<SpriteRenderer>();
        shadow.enabled = false;
    }

    private void Update()
    {
        bool isDipping = flicker.IsDipping;
        if (isDipping && !wasDipping && Random.value < chance)
        {
            hideTime = Time.time + visibleDuration;
        }
        wasDipping = isDipping;
        shadow.enabled = Time.time < hideTime;
    }
}
