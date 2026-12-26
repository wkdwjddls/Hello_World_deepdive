using UnityEngine;

/// <summary>건드리면 젤리처럼 찌그러졌다가 제 모양으로 돌아온다.</summary>
public class UiSpring : MonoBehaviour
{
    private const float MaxStep = 1f / 30f;

    [Tooltip("클수록 빠르게 떨린다")]
    [SerializeField, Min(0f)] private float stiffness = 320f;
    [Tooltip("클수록 빨리 멈춘다")]
    [SerializeField, Min(0f)] private float damping = 11f;

    private float offset;
    private float velocity;

    /// <param name="strength">찌그러지는 정도. 1이면 약 5% 넓어진다.</param>
    public void Punch(float strength)
    {
        velocity = strength;
    }

    private void Update()
    {
        float step = Mathf.Min(Time.deltaTime, MaxStep);
        velocity -= (offset * stiffness + velocity * damping) * step;
        offset += velocity * step;
        transform.localScale = new Vector3(1f + offset, 1f - offset, 1f);
    }

    private void OnDisable()
    {
        offset = 0f;
        velocity = 0f;
        transform.localScale = Vector3.one;
    }
}
