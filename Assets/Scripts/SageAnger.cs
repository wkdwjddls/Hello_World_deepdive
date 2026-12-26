using System;
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 오답일 때 현자가 들어와 화를 내는 연출. 마지막 오답이면 총을 겨누고 쏜 뒤 화면이 어두워진다.
/// </summary>
public class SageAnger : MonoBehaviour
{
    [Header("대사")]
    [Tooltip("틀린 순서대로 사용한다. 모자라면 마지막 대사를 반복한다")]
    [SerializeField, TextArea(1, 3)] private string[] scoldLines;
    [Tooltip("한 번만 더 틀리면 끝날 때")]
    [SerializeField, TextArea(1, 3)] private string lastChanceLine;
    [Tooltip("총을 꺼내기 직전")]
    [SerializeField, TextArea(1, 3)] private string finalLine;

    [Header("이미지")]
    [SerializeField] private Sprite angrySprite;
    [SerializeField] private Sprite aimSprite;

    [Header("시간(초)")]
    [SerializeField, Min(0.1f)] private float enterDuration = 0.9f;
    [SerializeField, Min(0f)] private float scoldDuration = 2.8f;
    [SerializeField, Min(0.1f)] private float exitDuration = 0.5f;
    [Tooltip("총을 겨눈 채 멈춰 있는 시간")]
    [SerializeField, Min(0.1f)] private float aimDuration = 1.6f;
    [Tooltip("총에 맞은 뒤 완전히 어두워지기까지의 시간")]
    [SerializeField, Min(0.1f)] private float fallDuration = 1.8f;

    [Header("세기")]
    [Tooltip("화면 밖에서 들어오는 거리")]
    [SerializeField] private float enterDistance = 1500f;
    [Tooltip("소리칠 때 흔들리는 정도")]
    [SerializeField, Min(0f)] private float shakeAmount = 26f;
    [SerializeField, Range(0f, 1f)] private float dimAlpha = 0.6f;

    [Header("연결")]
    [SerializeField] private GameObject view;
    [SerializeField] private Image dim;
    [SerializeField] private Image sage;
    [SerializeField] private Image muzzleFlash;
    [SerializeField] private GameObject lineBox;
    [SerializeField] private TMP_Text lineText;
    [Tooltip("총에 맞은 뒤 붉게 물들었다가 검게 변하는 화면")]
    [SerializeField] private Image hitScreen;

    private Vector2 home;

    private void Awake()
    {
        home = sage.rectTransform.anchoredPosition;
        view.SetActive(false);
    }

    /// <summary>현자가 들어와 화를 내고 나간다.</summary>
    /// <param name="wrongCount">지금까지 틀린 횟수</param>
    /// <param name="isLastChance">한 번만 더 틀리면 끝나는지 여부</param>
    public IEnumerator Scold(int wrongCount, bool isLastChance)
    {
        string line = isLastChance || scoldLines.Length == 0
            ? lastChanceLine
            : scoldLines[Mathf.Clamp(wrongCount - 1, 0, scoldLines.Length - 1)];

        yield return Enter();
        yield return Shout(line);
        yield return new WaitForSeconds(scoldDuration);

        lineBox.SetActive(false);
        yield return Animate(exitDuration, t =>
        {
            SetSage(new Vector2(enterDistance * t * t, 0f), 1f);
            SetAlpha(dim, dimAlpha * (1f - t));
        });
        view.SetActive(false);
    }

    /// <summary>현자가 들어와 총을 쏜다. 끝나면 화면이 검게 덮인 상태로 남는다.</summary>
    public IEnumerator Execute()
    {
        yield return Enter();
        yield return Shout(finalLine);
        yield return new WaitForSeconds(scoldDuration * 0.7f);

        lineBox.SetActive(false);
        sage.sprite = aimSprite;
        yield return Animate(aimDuration, t =>
        {
            // 총을 들어 올린 뒤 천천히 다가온다.
            float raise = Mathf.Clamp01(t * 8f);
            SetSage(new Vector2(0f, -60f * (1f - raise)), Mathf.Lerp(1f, 1.12f, t));
            SetAlpha(dim, Mathf.Lerp(dimAlpha, 0.85f, t));
        });

        muzzleFlash.gameObject.SetActive(true);
        yield return Animate(0.12f, t => SetSage(Vector2.zero, Mathf.Lerp(1.12f, 1.2f, t)));
        muzzleFlash.gameObject.SetActive(false);

        // 맞은 충격으로 화면이 붉어지고, 쓰러지며 시야가 기울다가 어두워진다.
        Color hit = hitScreen.color;
        yield return Animate(fallDuration, t =>
        {
            float fall = t * t;
            SetSage(new Vector2(0f, -420f * fall) + Shake(1f - t), 1.2f);
            sage.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -24f * fall);
            float darkness = Mathf.Clamp01((t - 0.25f) / 0.75f);
            Color color = Color.Lerp(hit, Color.black, darkness);
            color.a = Mathf.Lerp(0.55f, 1f, darkness);
            hitScreen.color = color;
        });
    }

    private IEnumerator Enter()
    {
        view.SetActive(true);
        lineBox.SetActive(false);
        muzzleFlash.gameObject.SetActive(false);
        SetAlpha(hitScreen, 0f);
        sage.sprite = angrySprite;
        yield return Animate(enterDuration, t =>
        {
            float ease = 1f - (1f - t) * (1f - t);
            // 성큼성큼 걸어 들어오듯 위아래로 움직인다.
            float step = -Mathf.Abs(Mathf.Sin(t * Mathf.PI * 3f)) * 40f * (1f - t);
            SetSage(new Vector2(enterDistance * (1f - ease), step), 1f);
            SetAlpha(dim, dimAlpha * t);
        });
    }

    private IEnumerator Shout(string line)
    {
        lineBox.SetActive(true);
        lineText.text = line;
        yield return Animate(0.45f, t =>
        {
            float lunge = t < 0.25f ? Mathf.Lerp(1f, 1.15f, t / 0.25f) : Mathf.Lerp(1.15f, 1f, (t - 0.25f) / 0.75f);
            SetSage(Shake(1f - t), lunge);
        });
        SetSage(Vector2.zero, 1f);
    }

    private Vector2 Shake(float strength)
    {
        return UnityEngine.Random.insideUnitCircle * (shakeAmount * strength);
    }

    private void SetSage(Vector2 offset, float scale)
    {
        sage.rectTransform.anchoredPosition = home + offset;
        sage.rectTransform.localScale = new Vector3(scale, scale, 1f);
    }

    private static IEnumerator Animate(float duration, Action<float> apply)
    {
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            apply(t / duration);
            yield return null;
        }
        apply(1f);
    }

    private static void SetAlpha(Graphic graphic, float alpha)
    {
        Color color = graphic.color;
        color.a = alpha;
        graphic.color = color;
    }
}
