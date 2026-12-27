using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>스킬 체크. 계속 도는 바늘이 초록 칸에 들어왔을 때 Press()가 불리면 성공하고, 칸 밖에서 불리면 실수다. 칸을 그냥 지나치거나 실수해도 성공할 때까지 바늘은 계속 돈다.</summary>
public class SkillCheck : MonoBehaviour
{
    [Tooltip("바늘이 한 바퀴 도는 시간(초)")]
    [SerializeField, Min(0.1f)] private float roundDuration = 0.8f;
    [Tooltip("초록 칸의 크기 (각도)")]
    [SerializeField, Range(5f, 120f)] private float zoneSize = 55f;
    [Tooltip("초록 칸이 시작되는 위치 (바늘부터 시계 방향 각도: 최소, 최대)")]
    [SerializeField] private Vector2 zoneStart = new Vector2(150f, 280f);

    [Header("UI")]
    [SerializeField] private RectTransform needle;
    [Tooltip("원형으로 채워지는 그림 (Filled, Radial 360, Top, Clockwise)")]
    [SerializeField] private Image zone;
    [Tooltip("바늘이 초록 칸 안에 있을 때의 칸 색")]
    [SerializeField] private Color hotColor = Color.white;

    private Color zoneColor;
    private float angle;
    private float start;
    // 저주까지 셈한, 이번 초록 칸의 크기
    private float size;

    public bool IsRunning { get; private set; }

    /// <summary>초록 칸에서 눌러 성공했을 때 호출된다.</summary>
    public event Action Passed;

    /// <summary>초록 칸 밖에서 눌렀을 때 호출된다. 스킬 체크는 그대로 이어진다.</summary>
    public event Action Missed;

    /// <summary>바늘이 초록 칸 안에 있는지 여부.</summary>
    public bool IsInZone => angle >= start && angle <= start + size;

    private void Awake()
    {
        zoneColor = zone.color;
    }

    /// <summary>바늘이 위쪽에서 출발한다.</summary>
    public void Begin()
    {
        angle = 0f;
        ShowZone();
    }

    /// <summary>바늘이 멈추지 않고 돌던 자리에서 이어서, 다음 초록 칸을 바로 낸다.</summary>
    public void Continue()
    {
        angle = Mathf.Repeat(angle, 360f);
        ShowZone();
    }

    private void ShowZone()
    {
        start = angle + UnityEngine.Random.Range(zoneStart.x, zoneStart.y);
        size = zoneSize * Debuffs.Amount(DebuffKind.NarrowZone, 1f);
        zone.fillAmount = size / 360f;
        zone.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -start);
        IsRunning = true;
        SageAudio.Play("skill_check_idle", 0.65f);
        // 켜지는 순간 Awake()가 원래 색을 기억하므로, 색을 바꾸는 Refresh()보다 먼저 켠다.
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
            Missed?.Invoke();
        }
    }

    /// <summary>결과 없이 그만둔다.</summary>
    public void Cancel()
    {
        IsRunning = false;
        gameObject.SetActive(false);
    }

    private void Update()
    {
        angle += 360f / roundDuration * Time.deltaTime;
        // 지나친 칸은 제자리에 남아, 한 바퀴 뒤에 다시 만난다.
        if (angle > start + size)
        {
            start += 360f;
        }
        Refresh();
    }

    private void Refresh()
    {
        needle.localRotation = Quaternion.Euler(0f, 0f, -angle);
        zone.color = IsInZone ? hotColor : zoneColor;
    }
}
