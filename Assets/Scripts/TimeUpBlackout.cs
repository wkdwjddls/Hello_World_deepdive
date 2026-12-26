using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>시간이 다 되거나 컨닝을 들키면 잠시 뒤 조명이 한 번 꺼졌다 켜진다. UI 글자는 계속 읽을 수 있다.</summary>
public class TimeUpBlackout : MonoBehaviour
{
    [Header("시간(초)")]
    [Tooltip("실패한 뒤 조명이 꺼지기까지의 시간")]
    [SerializeField, Min(0f)] private float delay = 0.5f;
    [Tooltip("꺼지는 데 걸리는 시간")]
    [SerializeField, Min(0f)] private float fadeOut = 0.08f;
    [Tooltip("꺼져 있는 시간")]
    [SerializeField, Min(0f)] private float hold = 0.5f;
    [Tooltip("다시 켜지는 데 걸리는 시간")]
    [SerializeField, Min(0f)] private float fadeIn = 0.25f;

    [Header("세기")]
    [Tooltip("꺼졌을 때 남는 밝기 (0이면 완전히 꺼짐)")]
    [SerializeField, Range(0f, 1f)] private float darkLevel = 0.03f;

    [Header("연결")]
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private Light2D globalLight;
    [SerializeField] private LightFlicker[] lamps;
    [Tooltip("조명과 함께 어두워질 UI 이미지 (접수대 등)")]
    [SerializeField] private Graphic[] dimmedImages;

    private float baseGlobalIntensity;
    private Color[] baseColors;
    private Coroutine blackout;

    private void Awake()
    {
        baseGlobalIntensity = globalLight.intensity;
        baseColors = new Color[dimmedImages.Length];
        for (int i = 0; i < dimmedImages.Length; i++)
        {
            baseColors[i] = dimmedImages[i].color;
        }
        judge.Judged += OnJudged;
    }

    private void OnDestroy()
    {
        judge.Judged -= OnJudged;
    }

    private void OnJudged(bool isSuccess)
    {
        if (isSuccess)
        {
            return;
        }

        if (blackout != null)
        {
            StopCoroutine(blackout);
            SetLevel(1f);
        }
        blackout = StartCoroutine(Blackout());
    }

    private IEnumerator Blackout()
    {
        yield return new WaitForSeconds(delay);
        yield return Fade(1f, darkLevel, fadeOut);
        yield return new WaitForSeconds(hold);
        yield return Fade(darkLevel, 1f, fadeIn);
        blackout = null;
    }

    private IEnumerator Fade(float from, float to, float duration)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            SetLevel(Mathf.Lerp(from, to, t / duration));
            yield return null;
        }
        SetLevel(to);
    }

    private void SetLevel(float level)
    {
        globalLight.intensity = baseGlobalIntensity * level;
        foreach (LightFlicker lamp in lamps)
        {
            lamp.Dimmer = level;
        }
        for (int i = 0; i < dimmedImages.Length; i++)
        {
            Color color = baseColors[i] * level;
            color.a = baseColors[i].a;
            dimmedImages[i].color = color;
        }
    }
}
