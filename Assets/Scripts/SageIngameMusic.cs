using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

[DisallowMultipleComponent]
public sealed class SageIngameMusic : MonoBehaviour
{
    private const string Path = "SageAudio/ingame_theme";
    private const float Level = 0.42f;
    private AnswerJudge judge;
    private AudioSource music;
    private bool failed;
    private float quiet;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Loaded;
        SceneManager.sceneLoaded += Loaded;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void FirstScene() => Ensure(SceneManager.GetActiveScene());

    private static void Loaded(Scene scene, LoadSceneMode mode) => Ensure(scene);

    private static void Ensure(Scene scene)
    {
        if (!scene.IsValid() || !scene.isLoaded) return;
        AnswerJudge owner = null;
        foreach (var root in scene.GetRootGameObjects())
        {
            if (root.GetComponentInChildren<SageIngameMusic>(true)) return;
            if (!owner) owner = root.GetComponentInChildren<AnswerJudge>(true);
        }
        if (!owner && scene.name != "Play") return;
        var host = new GameObject("Ingame BGM");
        SceneManager.MoveGameObjectToScene(host, scene);
        host.AddComponent<SageIngameMusic>().judge = owner;
    }

    private IEnumerator Start()
    {
        if (judge) judge.Judged += OnJudged;
        var clip = Resources.Load<AudioClip>(Path);
        if (!clip)
        {
            Debug.LogError("[BGM] Missing Assets/Resources/SageAudio/ingame_theme.mp3", this);
            yield break;
        }
        music = gameObject.AddComponent<AudioSource>();
        music.playOnAwake = false;
        music.loop = true;
        music.spatialBlend = 0f;
        music.priority = 32;
        music.volume = Level;
        music.ignoreListenerPause = true;
        music.clip = clip;
        if (clip.loadState == AudioDataLoadState.Unloaded)
            clip.LoadAudioData();
        float limit = Time.realtimeSinceStartup + 12f;
        while (clip.loadState == AudioDataLoadState.Loading && Time.realtimeSinceStartup < limit)
            yield return null;
        if (clip.loadState != AudioDataLoadState.Loaded)
        {
            Debug.LogError("[BGM] Audio data " + clip.loadState + " - check MP3 import settings.", clip);
            yield break;
        }
        Debug.Log("[BGM] Loaded " + clip.name + " in " + gameObject.scene.name, this);
        for (int attempt = 0; attempt < 2; attempt++)
        {
            while (GameClock.IsPaused) yield return null;
            music.Play();
            float elapsed = 0f;
            while (elapsed < 1f)
            {
                yield return null;
                if (!GameClock.IsPaused) elapsed += Time.unscaledDeltaTime;
            }
            string info = $"[BGM] playing={music.isPlaying}, time={music.time:F2}, source={music.volume:F2}, master={AudioListener.volume:F2}, listenerPause={AudioListener.pause}, state={clip.loadState}";
            if (music.isPlaying && music.time > 0f)
            {
                if (AudioListener.volume <= 0f) Debug.LogWarning(info, this);
                else Debug.Log(info, this);
                yield break;
            }
            Debug.LogWarning(info, this);
            music.Stop();
        }
        Debug.LogError("[BGM] Playback did not advance. Check AudioClip preview and Audio Profiler.", this);
    }

    private bool paused;
    private void Update()
    {
        if (!music) return;
        if (paused != GameClock.IsPaused)
        {
            paused = GameClock.IsPaused;
            if (paused) music.Pause();
            else music.UnPause();
        }
        if (paused) return;
        quiet -= Time.unscaledDeltaTime;
        float goal = failed ? 0f : (quiet > 0f ? 0.09f : Level);
        music.volume = Mathf.MoveTowards(music.volume, goal, Time.unscaledDeltaTime * (goal < music.volume ? 2f : 0.5f));
    }

    private void OnJudged(bool success)
    {
        failed = !success;
        quiet = 2.75f;
    }

    private void OnDestroy()
    {
        if (judge) judge.Judged -= OnJudged;
    }
}
