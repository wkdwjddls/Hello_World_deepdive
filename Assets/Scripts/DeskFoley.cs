using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Install once per gameplay scene. No prefab or scene edits required.
[DisallowMultipleComponent]
public sealed class DeskFoley : MonoBehaviour
{
    private sealed class Pair
    {
        public CheatGame game;
        public AudioClip up, down;
        public bool visible;
    }

    private readonly List<Pair> tools = new List<Pair>();
    private CatVisit cat;
    private SleepFlower flower;
    private AudioSource source;
    private AudioClip feedClip, flowerClip;
    private bool waiting, blooming;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Register()
    {
        SceneManager.sceneLoaded -= Install;
        SceneManager.sceneLoaded += Install;
    }

    private static void Install(Scene scene, LoadSceneMode mode)
    {
        var roots = scene.GetRootGameObjects();
        foreach (var root in roots)
        {
            var desk = root.GetComponentInChildren<CheatDesk>(true);
            if (!desk) continue;
            if (!desk.GetComponent<DeskFoley>())
                desk.gameObject.AddComponent<DeskFoley>().Bind(roots);
            return;
        }
    }

    private void Bind(GameObject[] roots)
    {
        source = gameObject.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f;
        feedClip = Clip("feed");
        flowerClip = Clip("flower");
        foreach (var root in roots)
        {
            if (!cat) cat = root.GetComponentInChildren<CatVisit>(true);
            if (!flower) flower = root.GetComponentInChildren<SleepFlower>(true);
            foreach (var game in root.GetComponentsInChildren<CheatGame>(true))
            {
                string id;
                if (game is BookGame) id = "book";
                else if (game is GlobeGame) id = "globe";
                else if (game is CrystalBallGame) id = "orb";
                else if (game is TelescopeGame) id = "scope";
                else if (game.GetType().Name == "CandleGame") id = "candle";
                else continue;
                tools.Add(new Pair { game = game, up = Clip(id + "_up"),
                    down = Clip(id + "_down"), visible = game.gameObject.activeInHierarchy });
            }
        }
        waiting = cat && cat.IsWaiting;
        blooming = flower && flower.Current == SleepFlower.State.Bloom;
    }


    private static AudioClip Clip(string id)
    {
        var clip = Resources.Load<AudioClip>("DeskFoley/" + id);
        if (!clip) Debug.LogWarning("Missing DeskFoley/" + id);
        return clip;
    }

    private void Play(AudioClip clip, float gain)
    {
        if (clip && source && source.isActiveAndEnabled)
            source.PlayOneShot(clip, gain);
    }


    private void LateUpdate()
    {
        foreach (var pair in tools)
        {
            if (!pair.game) continue;
            bool visible = pair.game.gameObject.activeInHierarchy;
            if (visible == pair.visible) continue;
            pair.visible = visible;
            if (visible ? (pair.game is CrystalBallGame || pair.game.GetType().Name == "CandleGame") : (pair.game is BookGame || pair.game is GlobeGame)) continue;
            Play(visible ? pair.up : pair.down, visible ? 0.76f : 0.68f);
        }
        if (cat)
        {
            if (cat.IsWaiting && !waiting) Play(feedClip, 0.78f);
            waiting = cat.IsWaiting;
        }
        if (flower)
        {
            if (blooming && flower.Current == SleepFlower.State.Withered)
                Play(flowerClip, 0.72f);
            blooming = flower.Current == SleepFlower.State.Bloom;
        }
    }
}
