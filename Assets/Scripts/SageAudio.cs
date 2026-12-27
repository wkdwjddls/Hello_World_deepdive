using UnityEngine;

// Scene-local source stays active when a minigame closes.
public sealed class SageAudio : MonoBehaviour
{
    private static SageAudio current;
    private AudioSource effects, fire;
    private const string Folder = "SageAudio/";

    public static AudioClip Clip(string id, AudioClip fallback = null)
    {
        AudioClip clip = Resources.Load<AudioClip>(Folder + id);
        return clip ? clip : fallback;
    }

    private static SageAudio Get()
    {
        if (current) return current;
        var obj = new GameObject("SageAudio");
        current = obj.AddComponent<SageAudio>();
        current.effects = obj.AddComponent<AudioSource>();
        current.fire = obj.AddComponent<AudioSource>();
        current.fire.loop = true;
        current.fire.playOnAwake = current.effects.playOnAwake = false;
        return current;
    }

    public static void Play(string id, float gain = 1f)
    {
        var clip = Clip(id);
        if (clip) Get().effects.PlayOneShot(clip, gain);
    }

    public static void Open(CheatGame game)
    {
        if (game is CrystalBallGame) Play("get_crystal_ball");
        if (game.GetType().Name != "CandleGame") return;
        Play("get_candle");
        var loop = Get().fire;
        loop.clip = Clip("flame");
        loop.volume = 0.4f;
        if (loop.clip) loop.Play();
    }

    public static void Close(CheatGame game)
    {
        if (current) current.fire.Stop();
        if (game is BookGame) Play("put_down_book");
        if (game is GlobeGame) Play("put_down_globe");
    }

    private void OnDestroy()
    {
        if (current == this) current = null;
    }
}
