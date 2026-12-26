using UnityEngine;

/// <summary>
/// 게임의 시간과 소리를 멈췄다가 다시 흐르게 한다.
/// 누르고 있던 마우스는 놓이지 않으므로, 드래그로 진행하는 것은 IsPaused를 확인해야 한다.
/// </summary>
public static class GameClock
{
    private static float normalScale = 1f;

    public static bool IsPaused { get; private set; }

    public static void Pause()
    {
        if (IsPaused)
        {
            return;
        }

        IsPaused = true;
        normalScale = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
    }

    public static void Resume()
    {
        if (!IsPaused)
        {
            return;
        }

        IsPaused = false;
        Time.timeScale = normalScale;
        AudioListener.pause = false;
    }
}
