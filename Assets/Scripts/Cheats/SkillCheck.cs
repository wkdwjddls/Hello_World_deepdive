using System;
using UnityEngine;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>스킬 체크. 계속 도는 바늘이 붉은 칸에 들어왔을 때 Press()가 불리면 성공하고, 칸 밖에서 불리면 실수다. 칸을 그냥 지나치거나 실수해도 성공할 때까지 바늘은 계속 돈다. 높은 단계에서는 바늘이 가끔 거꾸로 돌거나, 칸이 둘이고 그 가운데 붉은 칸이 자꾸 바뀐다.</summary>
public class SkillCheck : MonoBehaviour
{
    private static readonly int ZoneId = Shader.PropertyToID("_Zone");
    private static readonly int ZoneColorId = Shader.PropertyToID("_ZoneColor");
    private static readonly int DecoyId = Shader.PropertyToID("_Decoy");
    private static readonly int DecoyColorId = Shader.PropertyToID("_DecoyColor");

    // 칸이 커졌다 작아지는 빠르기와, 바늘의 빠르기가 바뀌는 빠르기
    private const float PulseSpeed = 5f;
    private const float SwingSpeed = 2.3f;

    // 바늘의 빠르기가 아무리 느려져도 멈춘 것처럼 보이지 않는 비율
    private const float SlowestPace = 0.25f;

    private const float FadeDuration = 0.15f;
    private const float LargestZone = 220f;
    // 칸이 둘일 때 한 칸의 가장 큰 크기와, 두 칸이 떨어지는 가장 짧은 거리 (각도)
    private const float LargestTwin = 150f;
    private const float TwinGap = 15f;

    // 바늘이 느려졌다가 반대로 도는 데 걸리는 시간(초)
    private const float TurnDuration = 0.4f;

    /// <summary>한 단계의 규칙.</summary>
    [Serializable]
    private class Rule
    {
        [Tooltip("붉은 칸의 크기 (각도: 최소, 최대). 칸이 나올 때마다 이 사이에서 정해진다. 한 바퀴의 45%는 162도이다")]
        public Vector2 zoneSize = new Vector2(55f, 55f);
        [Tooltip("붉은 칸이 시작되는 위치 (바늘부터 시계 방향 각도: 최소, 최대)")]
        public Vector2 zoneStart = new Vector2(150f, 280f);
        [Tooltip("칸이 커졌다 작아졌다 하는 정도 (0이면 그대로)")]
        [Range(0f, 0.9f)] public float unevenness;
        [Tooltip("바늘의 빠르기가 들쭉날쭉한 정도 (0이면 일정하다)")]
        [Range(0f, 1f)] public float speedSwing;
        [Tooltip("칸이 보이는 시간(초). 0이면 사라지지 않는다")]
        [Min(0f)] public float visibleTime;
        [Tooltip("바늘이 거꾸로 돌기까지의 시간(초: 최소, 최대). 0이면 거꾸로 돌지 않는다")]
        public Vector2 reverseInterval;
        [Tooltip("거꾸로 도는 시간(초: 최소, 최대)")]
        public Vector2 reverseDuration = new Vector2(0.7f, 1.3f);
        [Tooltip("칸을 둘 보여주고 붉은 칸이 서로 바뀌기까지의 시간(초: 최소, 최대). 0이면 칸이 하나다")]
        public Vector2 swapInterval;
    }

    [Tooltip("바늘이 한 바퀴 도는 시간(초)")]
    [SerializeField, Min(0.1f)] private float roundDuration = 1f;
    [Tooltip("1단계부터 차례로")]
    [SerializeField] private Rule[] rules;

    [Header("UI")]
    [SerializeField] private RectTransform needle;
    [Tooltip("지구본을 두른 고리. UI/GlobeRing 셰이더로 붉은 칸을 칠한다")]
    [SerializeField] private Image ring;
    [SerializeField] private Color zoneColor = Color.red;
    [Tooltip("바늘이 붉은 칸 안에 있을 때의 칸 색")]
    [SerializeField] private Color hotColor = Color.white;
    [Tooltip("칸이 둘일 때, 지금은 틀린 칸의 색")]
    [SerializeField] private Color decoyColor = new Color(0.36f, 0.46f, 0.68f);

    private Rule rule;
    private Material material;
    private float angle;
    // 붉은 칸의 가운데와, 커지거나 작아지기 전의 크기
    private float center;
    private float baseSize;
    // 지금은 틀린 칸의 가운데와, 두 칸이 바뀔 때까지 남은 시간
    private float decoy;
    private float nextSwap;
    private float size;
    // 칸이 나온 뒤, 또는 실수해서 다시 보여준 뒤 지난 시간
    private float shownTime;
    // 바늘이 도는 방향 (1이면 시계 방향, -1이면 반대). turn은 heading을 서서히 따라간다.
    private float heading = 1f;
    private float turn = 1f;
    private float nextTurn;

    public bool IsRunning { get; private set; }

    /// <summary>붉은 칸에서 눌러 성공했을 때 호출된다.</summary>
    public event Action Passed;

    /// <summary>붉은 칸 밖에서 눌렀을 때 호출된다. 스킬 체크는 그대로 이어진다.</summary>
    public event Action Missed;

    /// <summary>바늘이 붉은 칸 안에 있는지 여부.</summary>
    public bool IsInZone => IsNear(center);

    private bool HasDecoy => rule.swapInterval.y > 0f;

    private bool IsNear(float middle) => Mathf.Abs(Mathf.DeltaAngle(angle, middle)) <= size * 0.5f;

    private void OnDestroy() => Destroy(material);

    /// <summary>바늘이 위쪽에서 출발한다.</summary>
    /// <param name="stage">단계 (1부터).</param>
    public void Begin(int stage)
    {
        rule = rules[Mathf.Clamp(stage, 1, rules.Length) - 1];
        angle = 0f;
        heading = turn = 1f;
        nextTurn = Random.Range(rule.reverseInterval.x, rule.reverseInterval.y);
        ShowZone();
    }

    /// <summary>바늘이 멈추지 않고 돌던 자리에서 이어서, 다음 붉은 칸을 바로 낸다.</summary>
    public void Continue()
    {
        angle = Mathf.Repeat(angle, 360f);
        ShowZone();
    }

    private void ShowZone()
    {
        baseSize = Mathf.Min(LargestZone, Random.Range(rule.zoneSize.x, rule.zoneSize.y) * Blessings.Amount(BlessingKind.WideZone, 1f));
        if (HasDecoy)
        {
            baseSize = Mathf.Min(LargestTwin, baseSize);
        }
        center = angle + heading * (Random.Range(rule.zoneStart.x, rule.zoneStart.y) + baseSize * 0.5f);
        decoy = center + Random.Range(baseSize + TwinGap, 360f - baseSize - TwinGap);
        nextSwap = Random.Range(rule.swapInterval.x, rule.swapInterval.y);
        shownTime = 0f;
        IsRunning = true;
        SageAudio.Play("skill_check_idle", 0.65f);
        gameObject.SetActive(true);
        Refresh();
    }

    public void Press()
    {
        if (!IsRunning)
        {
            return;
        }

        if (IsInZone)
        {
            Cancel();
            Passed?.Invoke();
        }
        else
        {
            // 사라진 칸은 틀리면 한 번 더 보여준다.
            shownTime = 0f;
            Missed?.Invoke();
        }
    }

    /// <summary>결과 없이 그만둔다.</summary>
    public void Cancel()
    {
        IsRunning = false;
        Paint(0f, zoneColor, 0f);
        gameObject.SetActive(false);
    }

    private void Update()
    {
        shownTime += Time.deltaTime;
        UpdateTurn();
        angle += 360f / roundDuration * Pace() * turn * Time.deltaTime;
        UpdateSwap();
        Refresh();
    }

    // 누르려는 순간에 바뀌면 억울하므로, 바늘이 두 칸 모두의 밖에 있을 때만 바꾼다.
    private void UpdateSwap()
    {
        if (!HasDecoy)
        {
            return;
        }
        nextSwap -= Time.deltaTime;
        if (nextSwap <= 0f && !IsNear(center) && !IsNear(decoy))
        {
            (center, decoy) = (decoy, center);
            nextSwap = Random.Range(rule.swapInterval.x, rule.swapInterval.y);
        }
    }

    // 돌아서기 전에 느려지므로, 눈여겨보면 미리 알 수 있다.
    private void UpdateTurn()
    {
        if (rule.reverseInterval.y > 0f)
        {
            nextTurn -= Time.deltaTime;
            if (nextTurn <= 0f)
            {
                heading = -heading;
                Vector2 range = heading < 0f ? rule.reverseDuration : rule.reverseInterval;
                nextTurn = Random.Range(range.x, range.y);
            }
        }
        turn = Mathf.MoveTowards(turn, heading, 2f / TurnDuration * Time.deltaTime);
    }

    // 박자가 다른 두 흔들림을 섞어, 언제 빨라질지 알 수 없게 한다.
    private float Pace()
    {
        float time = Time.time * SwingSpeed;
        float swing = Mathf.Sin(time) * 0.6f + Mathf.Sin(time * 2.7f + 1f) * 0.4f;
        return Mathf.Max(SlowestPace, 1f + rule.speedSwing * swing);
    }

    private void Refresh()
    {
        size = baseSize * (1f + rule.unevenness * Mathf.Sin(shownTime * PulseSpeed));
        needle.localRotation = Quaternion.Euler(0f, 0f, -angle);
        bool isHidden = rule.visibleTime > 0f;
        Color color = IsInZone && !isHidden ? hotColor : zoneColor;
        if (isHidden)
        {
            color.a *= 1f - Mathf.Clamp01((shownTime - rule.visibleTime) / FadeDuration);
        }
        Paint(size * 0.5f, color, HasDecoy ? size * 0.5f : 0f);
    }

    // 고리는 바늘과 칸이 없을 때도 보인다.
    private void Paint(float halfSize, Color color, float decoyHalfSize)
    {
        if (material == null)
        {
            // 원본 머티리얼 파일이 바뀌지 않도록 복사해서 쓴다.
            material = new Material(ring.material);
            ring.material = material;
        }
        material.SetVector(ZoneId, new Vector4(Mathf.Repeat(center, 360f), halfSize));
        material.SetColor(ZoneColorId, color);
        material.SetVector(DecoyId, new Vector4(Mathf.Repeat(decoy, 360f), decoyHalfSize));
        material.SetColor(DecoyColorId, decoyColor);
    }
}
