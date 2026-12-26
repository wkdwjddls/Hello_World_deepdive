using UnityEngine;

/// <summary>플레이어 설정을 저장하고 적용한다. 저장된 음량은 어느 씬에서 시작하든 자동으로 적용된다.</summary>
public static class GameSettings
{
    private const string VolumeKey = "Settings.Volume";
    private const float DefaultVolume = 1f;
    private const int WindowedWidth = 1280;
    private const int WindowedHeight = 720;

    /// <summary>전체 음량 (0~1).</summary>
    public static float Volume
    {
        get => PlayerPrefs.GetFloat(VolumeKey, DefaultVolume);
        set
        {
            float volume = Mathf.Clamp01(value);
            PlayerPrefs.SetFloat(VolumeKey, volume);
            AudioListener.volume = volume;
        }
    }

    /// <summary>전체 화면 여부. 저장은 Unity가 한다. 에디터의 Game 창에서는 바뀌지 않는다.</summary>
    public static bool Fullscreen
    {
        get => Screen.fullScreen;
        set
        {
            if (value)
            {
                Resolution display = Screen.currentResolution;
                Screen.SetResolution(display.width, display.height, FullScreenMode.FullScreenWindow);
            }
            else
            {
                Screen.SetResolution(WindowedWidth, WindowedHeight, FullScreenMode.Windowed);
            }
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void ApplyOnStart()
    {
        AudioListener.volume = Volume;
    }
}
