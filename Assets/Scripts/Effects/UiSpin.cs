using UnityEngine;

/// <summary>일정한 속도로 계속 돈다.</summary>
public class UiSpin : MonoBehaviour
{
    [SerializeField] private float degreesPerSecond = 30f;
    [Tooltip("게임이 멈춰 있어도 도는지 여부")]
    [SerializeField] private bool ignorePause;

    private void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * (ignorePause ? Time.unscaledDeltaTime : Time.deltaTime));
    }
}
