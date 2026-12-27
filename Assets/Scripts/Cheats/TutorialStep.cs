using UnityEngine;

/// <summary>튜토리얼에서 플레이어가 해야 할 행동 하나. 할 말과, 화면이 어두워져도 밝게 남길 자리를 담는다.</summary>
public readonly struct TutorialStep
{
    /// <summary>같은 행동인지 알아보는 번호. 달라지면 새 행동으로 본다.</summary>
    public readonly int Id;
    public readonly string Text;
    /// <summary>밝게 남길 자리의 양 끝 (월드 좌표). 한 곳이면 둘이 같다.</summary>
    public readonly Vector3 From;
    public readonly Vector3 To;
    /// <summary>양 끝에서 바깥으로 더 넓힐 거리와, 모서리가 둥근 정도 (캔버스 기준).</summary>
    public readonly Vector2 Margin;
    public readonly float Corner;
    /// <summary>이 행동을 할 때가 된 뒤 화면이 멈추기까지의 시간(초).</summary>
    public readonly float Delay;
    /// <summary>플레이어가 마지막으로 이 행동을 한 때 (Time.unscaledTime). Delay를 이때부터 다시 센다.</summary>
    public readonly float LastActed;

    private TutorialStep(int id, string text, Vector3 from, Vector3 to, Vector2 margin, float corner, float delay, float lastActed)
    {
        Id = id;
        Text = text;
        From = from;
        To = to;
        Margin = margin;
        Corner = corner;
        Delay = delay;
        LastActed = lastActed;
    }

    public static TutorialStep Circle(int id, string text, Vector3 center, float radius, float delay, float lastActed = 0f)
        => new TutorialStep(id, text, center, center, Vector2.one * radius, radius, delay, lastActed);

    /// <summary>두 곳을 잇는, 양 끝이 둥근 띠.</summary>
    public static TutorialStep Line(int id, string text, Vector3 from, Vector3 to, float radius, float delay)
        => new TutorialStep(id, text, from, to, Vector2.one * radius, radius, delay, 0f);

    /// <summary>center를 가운데로 하는, 모서리가 둥근 네모.</summary>
    public static TutorialStep Area(int id, string text, Vector3 center, Vector2 halfSize, float corner, float delay)
        => new TutorialStep(id, text, center, center, halfSize, corner, delay, 0f);

    /// <summary>rect를 margin만큼 넓게 두르는 네모.</summary>
    public static TutorialStep Box(int id, string text, RectTransform rect, float margin, float delay)
    {
        Vector3 center = rect.TransformPoint(rect.rect.center);
        return new TutorialStep(id, text, center, center, rect.rect.size * 0.5f + Vector2.one * margin, margin, delay, 0f);
    }
}
