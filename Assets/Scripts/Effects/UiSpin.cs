using UnityEngine;

/// <summary>일정한 속도로 계속 돈다.</summary>
public class UiSpin : MonoBehaviour
{
    [SerializeField] private float degreesPerSecond = 30f;

    private void Update()
    {
        transform.Rotate(0f, 0f, degreesPerSecond * Time.deltaTime);
    }
}
