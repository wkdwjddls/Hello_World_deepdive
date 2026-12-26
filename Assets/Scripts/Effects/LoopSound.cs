using UnityEngine;

/// <summary>무언가를 하는 동안 이어지는 소리. Level에 맞춰 소리가 부드럽게 커지고 작아진다.</summary>
[RequireComponent(typeof(AudioSource))]
public class LoopSound : MonoBehaviour
{
    [Tooltip("Level이 1일 때의 크기")]
    [SerializeField, Range(0f, 1f)] private float maxVolume = 0.4f;
    [Tooltip("소리가 커지거나 작아지는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.15f;

    private AudioSource source;

    /// <summary>소리의 세기 (0 ~ 1).</summary>
    public float Level { get; set; }

    private void Awake()
    {
        source = GetComponent<AudioSource>();
        source.loop = true;
    }

    private void OnEnable()
    {
        Level = 0f;
        source.volume = 0f;
        source.Play();
    }

    private void Update()
    {
        source.volume = Mathf.MoveTowards(source.volume, Level * maxVolume, maxVolume * Time.deltaTime / fadeDuration);
    }
}
