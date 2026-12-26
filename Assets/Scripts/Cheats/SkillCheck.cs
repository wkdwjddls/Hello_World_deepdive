using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>스킬 체크. 한 바퀴 도는 바늘이 초록 칸에 들어왔을 때 Press()가 불리면 성공, 일찍 누르거나 지나치면 실패한다.</summary>
public class SkillCheck : MonoBehaviour
{
    [Tooltip("바늘이 한 바퀴 도는 시간(초)")]
    [SerializeField, Min(0.1f)] private float roundDuration = 1.8f;
    [Tooltip("초록 칸의 크기 (각도)")]
    [SerializeField, Range(5f, 120f)] private float zoneSize = 55f;
    [Tooltip("초록 칸이 시작되는 위치 (위쪽부터 시계 방향 각도: 최소, 최대)")]
    [SerializeField] private Vector2 zoneStart = new Vector2(150f, 280f);

    [Header("UI")]
    [SerializeField] private RectTransform needle;
    [Tooltip("원형으로 채워지는 그림 (Filled, Radial 360, Top, Clockwise)")]
    [SerializeField] private Image zone;

    private float angle;
    private float start;

    public bool IsRunning { get; private set; }

    /// <summary>끝났을 때 호출된다. 성공하면 true를 전달한다.</summary>
    public event Action<bool> Finished;

    public void Begin()
    {
        angle = 0f;
        start = UnityEngine.Random.Range(zoneStart.x, zoneStart.y);
        zone.fillAmount = zoneSize / 360f;
        zone.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -start);
        IsRunning = true;
        gameObject.SetActive(true);
        Refresh();
    }

    public void Press()
    {
        if (IsRunning)
        {
            Finish(angle >= start);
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
        Refresh();
        if (angle > start + zoneSize)
        {
            Finish(false);
        }
    }

    private void Finish(bool isSuccess)
    {
        Cancel();
        Finished?.Invoke(isSuccess);
    }

    private void Refresh()
    {
        needle.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }
}
