using UnityEngine;

/// <summary>
/// 게임의 시간과 소리를 멈췄다가 다시 흐르게 한다. 시간만 느리게 흐르게 할 수도 있다.
/// 누르고 있던 마우스는 놓이지 않으므로, 드래그로 진행하는 것은 IsPaused를 확인해야 한다.
/// </summary>
public static class GameClock
{
    private static float normalScale = 1f;
    private static float speed = 1f;

    public static bool IsPaused { get; private set; }

    public static void Pause()
    {
        if (IsPaused)
        {
            return;
        }

        RememberScale();
        IsPaused = true;
        Apply();
        AudioListener.pause = true;
    }

    public static void Resume()
    {
        if (!IsPaused)
        {
            return;
        }

        IsPaused = false;
        Apply();
        AudioListener.pause = false;
    }

    /// <summary>시간이 흐르는 빠르기를 정한다. 멈춰 있는 동안 바꾸면 다시 흐를 때 적용된다.</summary>
    /// <param name="ratio">1이면 원래 빠르기.</param>
    public static void SetSpeed(float ratio)
    {
        if (ratio != speed)
        {
            RememberScale();
            speed = ratio;
            Apply();
        }
    }

    private static void RememberScale()
    {
        if (!IsPaused && speed == 1f)
        {
            normalScale = Time.timeScale;
        }
    }

    private static void Apply() => Time.timeScale = IsPaused ? 0f : normalScale * speed;
}
