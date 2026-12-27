using UnityEngine;

/// <summary>
/// 배경(방) 위에 따로 놓인 커튼을 위쪽 모서리를 축으로 흔든다.
/// 평소에는 아주 작게 숨 쉬듯 흔들리고, 손님이 들어오거나 나갈 때 바깥으로 밀렸다가 용수철처럼 돌아온다.
/// 시작할 때 각 커튼 위에 회전 축(피벗)을 만들어 둔다. 씬의 커튼 오브젝트 위치는 그대로다.
/// </summary>
public class CurtainSway : MonoBehaviour
{
    [Tooltip("왼쪽 커튼 스프라이트")]
    [SerializeField] private SpriteRenderer leftCurtain;
    [Tooltip("오른쪽 커튼 스프라이트")]
    [SerializeField] private SpriteRenderer rightCurtain;
    [Tooltip("손님이 나타나고 사라짐을 알려 주는 곳. 비워 두면 평소 흔들림만 한다.")]
    [SerializeField] private TargetDisplay guests;

    [Header("평소 흔들림")]
    [Tooltip("평소 흔들리는 최대 각도(도)")]
    [SerializeField, Min(0f)] private float idleAngle = 0.7f;
    [Tooltip("한 번 흔들리는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.5f)] private float idlePeriod = 6f;

    [Header("밀림과 되돌아옴")]
    [Tooltip("손님이 들어올 때 커튼을 밀어내는 세기(도/초)")]
    [SerializeField, Min(0f)] private float arriveKick = 30f;
    [Tooltip("손님이 나갈 때 커튼을 밀어내는 세기(도/초)")]
    [SerializeField, Min(0f)] private float leaveKick = 20f;
    [Tooltip("되돌아오는 힘. 클수록 빨리 돌아온다.")]
    [SerializeField, Min(1f)] private float stiffness = 55f;
    [Tooltip("흔들림을 줄이는 힘. 작을수록 여러 번 출렁인다.")]
    [SerializeField, Min(0f)] private float damping = 5f;

    private Panel[] panels;

    private class Panel
    {
        public Transform pivot;
        public float side;   // 바깥쪽 방향: 왼쪽 -1, 오른쪽 +1
        public float phase;  // 흔들림의 시작 위치
        public float offset; // 밀림에서 남은 각도(도)
        public float speed;  // 밀림의 각속도(도/초)
    }

    private void Awake()
    {
        panels = new[]
        {
            MakePanel(leftCurtain, -1f, 0f),
            MakePanel(rightCurtain, 1f, 1.7f),
        };
    }

    private void OnEnable()
    {
        if (guests != null)
        {
            guests.TargetChanged += OnTargetChanged;
            guests.TargetLeft += OnTargetLeft;
        }
    }

    private void OnDisable()
    {
        if (guests != null)
        {
            guests.TargetChanged -= OnTargetChanged;
            guests.TargetLeft -= OnTargetLeft;
        }
    }

    private void Update()
    {
        // 게임이 멈춘 동안에도 커튼은 살아 있어야 하므로 멈춘 시간을 따르지 않는다.
        float dt = Mathf.Min(Time.unscaledDeltaTime, 0.05f);
        float t = Time.unscaledTime;
        foreach (Panel panel in panels)
        {
            if (panel == null || panel.pivot == null)
            {
                continue;
            }

            // 밀림: 용수철 운동(되돌아오는 힘 + 감쇠)
            float acceleration = -stiffness * panel.offset - damping * panel.speed;
            panel.speed += acceleration * dt;
            panel.offset += panel.speed * dt;

            // 평소 흔들림: 느린 파동 두 개를 겹쳐 자연스럽게
            float wave = Mathf.Sin(t * Mathf.PI * 2f / idlePeriod + panel.phase)
                       + 0.4f * Mathf.Sin(t * Mathf.PI * 2f / (idlePeriod * 0.37f) + panel.phase * 2f);
            float idle = idleAngle * wave / 1.4f;

            panel.pivot.localRotation = Quaternion.Euler(0f, 0f, idle + panel.offset);
        }
    }

    private void OnTargetChanged(Target target)
    {
        // 손님이 다 나타났을 때만 밀린다. 남은 손님이 없으면 target이 null이다.
        if (target != null)
        {
            Push(arriveKick);
        }
    }

    private void OnTargetLeft()
    {
        Push(leaveKick);
    }

    private void Push(float kick)
    {
        if (panels == null)
        {
            return;
        }

        foreach (Panel panel in panels)
        {
            if (panel != null)
            {
                panel.speed += panel.side * kick;
            }
        }
    }

    /// <summary>커튼 위쪽 가운데에 피벗을 만들고 커튼을 그 아래로 옮긴다.</summary>
    private static Panel MakePanel(SpriteRenderer curtain, float side, float phase)
    {
        if (curtain == null)
        {
            return null;
        }

        Transform body = curtain.transform;
        Bounds bounds = curtain.bounds;
        Vector3 top = new Vector3(bounds.center.x, bounds.max.y, bounds.center.z);

        var pivotObject = new GameObject(curtain.name + " (Pivot)");
        Transform pivot = pivotObject.transform;
        pivot.SetParent(body.parent, false);
        pivot.position = top;
        pivot.rotation = Quaternion.identity;
        body.SetParent(pivot, true);

        return new Panel { pivot = pivot, side = side, phase = phase };
    }
}
