using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 다음 씬을 비동기로 불러오면서 진행률을 로딩바에 표시하고, 100%가 되면 씬을 전환한다.
/// </summary>
public class LoadingBar : MonoBehaviour
{
    // allowSceneActivation이 false이면 AsyncOperation.progress는 0.9에서 멈춘다.
    private const float ReadyProgress = 0.9f;

    // 로딩 중 프레임이 끊겨도 바가 한 번에 튀지 않도록 제한한다.
    private const float MaxDeltaTime = 0.05f;

    [Header("불러올 씬 (Build Settings에 등록되어 있어야 함)")]
    [SerializeField] private string nextSceneName = "Play";

    [Header("UI")]
    [SerializeField] private RectTransform fill;
    [SerializeField] private TMP_Text statusText;
    [SerializeField] private TMP_Text percentText;
    [Tooltip("로딩 글자 그림. 있으면 글자 대신 쓰고, 점 그림이 하나씩 켜진다")]
    [SerializeField] private Image[] dotImages;

    [Header("연출")]
    [Tooltip("로딩이 빨리 끝나도 바가 다 차기까지 걸리는 최소 시간(초)")]
    [SerializeField, Min(0.1f)] private float minLoadTime = 2.5f;
    [Tooltip("100%가 된 뒤 씬이 전환되기까지의 대기 시간(초)")]
    [SerializeField, Min(0f)] private float completeDelay = 0.4f;

    private IEnumerator Start()
    {
        SetProgress(0f);
        yield return null;

        AsyncOperation load = SceneManager.LoadSceneAsync(nextSceneName);
        if (load == null)
        {
            Debug.LogError($"'{nextSceneName}' 씬을 불러올 수 없습니다. Build Settings를 확인하세요.", this);
            yield break;
        }
        load.allowSceneActivation = false;

        float shown = 0f;
        float elapsed = 0f;
        while (shown < 1f)
        {
            float delta = Mathf.Min(Time.unscaledDeltaTime, MaxDeltaTime);
            elapsed += delta;

            float loaded = Mathf.Clamp01(load.progress / ReadyProgress);
            shown = Mathf.MoveTowards(shown, loaded, delta / minLoadTime);

            SetProgress(shown);
            AnimateStatus(elapsed);
            yield return null;
        }

        if (statusText) statusText.text = "COMPLETE!";
        yield return new WaitForSecondsRealtime(completeDelay);
        yield return SceneFader.FadeOut();
        load.allowSceneActivation = true;
    }

    private void SetProgress(float value)
    {
        fill.anchorMax = new Vector2(value, 1f);
        if (percentText) percentText.text = $"{Mathf.FloorToInt(value * 100f)}%";
    }

    private void AnimateStatus(float elapsed)
    {
        int dots = (int)(elapsed / 0.4f) % 4;
        if (dotImages != null && dotImages.Length > 0)
        {
            for (int i = 0; i < dotImages.Length; i++)
            {
                dotImages[i].enabled = i < dots;
            }
            return;
        }
        if (statusText) statusText.text = "LOADING" + new string('.', dots);
    }
}
