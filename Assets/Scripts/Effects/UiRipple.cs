using UnityEngine;
using UnityEngine.UI;

/// <summary>한 점에서 고리가 퍼져 나가며 사라진다.</summary>
[RequireComponent(typeof(Image))]
public class UiRipple : MonoBehaviour
{
    [SerializeField, Min(0.01f)] private float duration = 0.6f;
    [SerializeField] private float startScale = 0.3f;
    [SerializeField] private float endScale = 1.7f;

    private Image image;
    private float startAlpha;
    private float time;

    private void Awake()
    {
        image = GetComponent<Image>();
        startAlpha = image.color.a;
        time = duration;
        Refresh();
    }

    /// <param name="position">퍼지기 시작하는 곳 (캔버스의 월드 좌표).</param>
    public void Play(Vector3 position)
    {
        // 화면이 꺼져 있으면 보여 줄 것이 없다. (아직 Awake도 불리지 않았을 수 있다)
        if (!isActiveAndEnabled)
        {
            return;
        }

        transform.position = position;
        time = 0f;
        Refresh();
    }

    private void OnDisable()
    {
        time = duration;
        Refresh();
    }

    private void Update()
    {
        if (time < duration)
        {
            time += Time.deltaTime;
            Refresh();
        }
    }

    private void Refresh()
    {
        float left = 1f - Mathf.Clamp01(time / duration);
        transform.localScale = Vector3.one * Mathf.Lerp(endScale, startScale, left * left);
        image.color = new Color(image.color.r, image.color.g, image.color.b, startAlpha * left);
        image.enabled = left > 0f;
    }
}
