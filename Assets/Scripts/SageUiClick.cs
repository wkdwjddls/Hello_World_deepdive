using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

[DefaultExecutionOrder(-500)]
public sealed class SageUiClick : MonoBehaviour
{
    private static SageUiClick instance;
    private AudioSource output;
    private int lastFrame = -1;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Install()
    {
        if (!instance)
        {
            var host = new GameObject("Sage UI Sound");
            DontDestroyOnLoad(host);
            instance = host.AddComponent<SageUiClick>();
            var player = host.AddComponent<AudioSource>();
            instance.output = player;
            player.playOnAwake = false;
            player.ignoreListenerPause = true;
            player.spatialBlend = 0f;
            player.pitch = player.volume = 1f;
            player.bypassEffects = player.bypassReverbZones = true;
            player.clip = Resources.Load<AudioClip>("SageSelect/talk_select");
            if (!player.clip) Debug.LogError("[SageUI] Missing SageSelect/talk_select.wav");
        }
        SceneManager.sceneLoaded -= BindScene;
        SceneManager.sceneLoaded += BindScene;
    }

    private static void BindScene(Scene scene, LoadSceneMode mode)
    {
        foreach (var root in scene.GetRootGameObjects())
        {
            foreach (var widget in root.GetComponentsInChildren<Selectable>(true))
            {
                // TalkMenu handles its own choices and cancellation directly.
                if (!IsMenuControl(widget) || widget.TryGetComponent<SageUiBinding>(out _))
                    continue;
                widget.gameObject.AddComponent<SageUiBinding>().Bind(widget);
            }
        }
    }

    private static bool IsMenuControl(Selectable widget)
    {
        if (!(widget is Button || widget is Slider || widget is Toggle)) return false;

        // Only menu panels own automatic UI sounds. Desk tools have their own audio.
        if (widget.GetComponentInParent<PauseMenu>(true) ||
            widget.GetComponentInParent<SettingsWindow>(true) ||
            widget.GetComponentInParent<HowToPlay>(true) ||
            widget.GetComponentInParent<GuestAlbum>(true))
            return true;

        // Main menu launchers and result buttons sit outside their target panels.
        if (!(widget is Button button)) return false;
        var actions = button.onClick;
        for (int i = 0; i < actions.GetPersistentEventCount(); i++)
        {
            var target = actions.GetPersistentTarget(i);
            if (target is StartButton || target is QuitButton ||
                target is SettingsWindow || target is GuestAlbum || target is HowToPlay)
                return true;
        }
        return false;
    }

    public static void Play()
    {
        if (!instance) Install();
        if (instance.lastFrame == Time.frameCount) return;
        instance.lastFrame = Time.frameCount;
        var source = instance.output;
        if (!source.clip) return;
        source.Stop();
        source.Play();
#if UNITY_EDITOR
        Debug.Log("[SageUI] talk_select", source.clip);
#endif
    }

    private void OnDestroy()
    {
        if (instance != this) return;
        SceneManager.sceneLoaded -= BindScene;
        instance = null;
    }
}
