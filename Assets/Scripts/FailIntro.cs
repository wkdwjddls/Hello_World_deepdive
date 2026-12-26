using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>총에 맞은 뒤 정신이 돌아오듯, 이명이 울리는 어둠 속에서 실패 화면이 천천히 나타난다.</summary>
public class FailIntro : MonoBehaviour
{
    // 거의 다 밝아지면 연출이 끝나기 전이라도 버튼을 누를 수 있게 한다.
    private const float ClickableAlpha = 0.3f;

    [SerializeField] private Image blackScreen;
    [Tooltip("이명 소리. 크기는 Audio Source의 Volume에서 바꾼다")]
    [SerializeField] private AudioSource ringing;
    [Tooltip("밝아지기 전에 이명만 들리는 시간(초)")]
    [SerializeField, Min(0f)] private float darkDuration = 1.2f;
    [SerializeField, Min(0.1f)] private float fadeDuration = 3.5f;

    private IEnumerator Start()
    {
        SetAlpha(1f);
        ringing.Play();
        yield return new WaitForSeconds(darkDuration);
        for (float t = 0f; t < fadeDuration; t += Time.deltaTime)
        {
            SetAlpha(1f - Mathf.SmoothStep(0f, 1f, t / fadeDuration));
            yield return null;
        }
        SetAlpha(0f);
    }

    private void SetAlpha(float alpha)
    {
        blackScreen.color = new Color(0f, 0f, 0f, alpha);
        blackScreen.raycastTarget = alpha > ClickableAlpha;
    }
}
