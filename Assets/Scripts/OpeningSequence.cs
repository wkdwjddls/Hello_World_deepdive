using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 오프닝 연출. 이미지들을 자막과 함께 차례로 보여준 뒤 다음 씬으로 이동한다.
/// 화면을 클릭하면 다음 이미지로 넘어간다.
/// </summary>
public class OpeningSequence : MonoBehaviour, IPointerClickHandler
{
    [Serializable]
    private class Slide
    {
        public Sprite image;
        [TextArea(1, 3)] public string caption;
        [Min(0.1f)] public float duration = 3.5f;
    }

    [Header("오프닝 이미지 (위에서부터 순서대로)")]
    [SerializeField] private Slide[] slides;
    [Tooltip("이미지가 밝아지고 어두워지는 데 걸리는 시간(초)")]
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.7f;
    [Tooltip("오프닝이 끝난 뒤 이동할 씬 (Build Settings에 등록되어 있어야 함)")]
    [SerializeField] private string nextSceneName = "Loading";

    [Header("연결")]
    [SerializeField] private Image slideImage;
    [SerializeField] private GameObject captionBox;
    [SerializeField] private TMP_Text captionText;
    [SerializeField] private Image blackScreen;

    private bool skipRequested;

    public void OnPointerClick(PointerEventData eventData)
    {
        skipRequested = true;
    }

    private IEnumerator Start()
    {
        SetBlack(1f);
        foreach (Slide slide in slides)
        {
            slideImage.sprite = slide.image;
            captionText.text = slide.caption;
            captionBox.SetActive(!string.IsNullOrWhiteSpace(slide.caption));

            skipRequested = false;
            yield return Fade(1f, 0f);
            for (float t = 0f; t < slide.duration && !skipRequested; t += Time.deltaTime)
            {
                yield return null;
            }
            yield return Fade(0f, 1f);
        }
        SceneManager.LoadScene(nextSceneName);
    }

    private IEnumerator Fade(float from, float to)
    {
        for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
        {
            SetBlack(Mathf.Lerp(from, to, t / fadeDuration));
            yield return null;
        }
        SetBlack(to);
    }

    private void SetBlack(float alpha)
    {
        Color color = blackScreen.color;
        color.a = alpha;
        blackScreen.color = color;
    }
}
