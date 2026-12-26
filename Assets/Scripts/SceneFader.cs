using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 씬이 바뀔 때 화면을 검게 덮었다가 다시 밝힌다. 처음 쓸 때 스스로 만들어지므로 씬에 배치하지 않아도 된다.
/// </summary>
public class SceneFader : MonoBehaviour
{
    private const float FadeOutDuration = 0.5f;
    private const float FadeInDuration = 0.7f;
    private const int SortingOrder = 1000;

    // 씬을 불러온 직후 프레임이 끊겨도 페이드가 건너뛰어지지 않도록 제한한다.
    private const float MaxDeltaTime = 0.05f;

    private static SceneFader instance;

    private Image cover;
    private bool isLoading;

    private static SceneFader Instance
    {
        get
        {
            if (instance == null)
            {
                instance = Create();
            }
            return instance;
        }
    }

    /// <summary>화면을 어둡게 한 뒤 씬을 불러온다. 이미 이동 중이면 무시한다.</summary>
    public static void Load(string sceneName)
    {
        if (Instance.isLoading)
        {
            return;
        }

        Instance.isLoading = true;
        // 밝아지는 중이었다면 멈춘다. 두 페이드가 함께 돌면 서로 밀어내 끝나지 않는다.
        Instance.StopAllCoroutines();
        Instance.StartCoroutine(Instance.LoadRoutine(sceneName));
    }

    /// <summary>화면을 검게 덮는다. 다음 씬이 열리면 자동으로 다시 밝아진다.</summary>
    public static IEnumerator FadeOut()
    {
        Instance.StopAllCoroutines();
        return Instance.Fade(1f, FadeOutDuration);
    }

    private static SceneFader Create()
    {
        var root = new GameObject(nameof(SceneFader), typeof(Canvas), typeof(GraphicRaycaster));
        DontDestroyOnLoad(root);
        var canvas = root.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = SortingOrder;

        var cover = new GameObject("Cover", typeof(Image));
        cover.transform.SetParent(root.transform, false);
        var rect = (RectTransform)cover.transform;
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.sizeDelta = Vector2.zero;

        var fader = root.AddComponent<SceneFader>();
        fader.cover = cover.GetComponent<Image>();
        fader.SetAlpha(0f);
        return fader;
    }

    private void OnEnable()
    {
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    private void OnDisable()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        isLoading = false;
        StopAllCoroutines();
        StartCoroutine(Fade(0f, FadeInDuration));
    }

    private IEnumerator LoadRoutine(string sceneName)
    {
        yield return Fade(1f, FadeOutDuration);
        SceneManager.LoadScene(sceneName);
    }

    private IEnumerator Fade(float target, float duration)
    {
        while (!Mathf.Approximately(cover.color.a, target))
        {
            float delta = Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime);
            SetAlpha(Mathf.MoveTowards(cover.color.a, target, delta / duration));
            yield return null;
        }
    }

    private void SetAlpha(float alpha)
    {
        cover.color = new Color(0f, 0f, 0f, alpha);
        // 완전히 밝아지면 꺼서 화면과 클릭을 막지 않게 한다.
        cover.enabled = alpha > 0f;
    }
}
