using UnityEngine;
using UnityEngine.UI;

/// <summary>손님 머리 옆에 톡 튀어나왔다가 사라지는 감정 표시. (느낌표, 화남, 땀 등)</summary>
[RequireComponent(typeof(Image))]
public class MoodMark : MonoBehaviour
{
    private const float PopDuration = 0.22f;
    private const float FadeDuration = 0.25f;
    private const float Overshoot = 2.2f;

    private Image image;
    private float elapsed;
    private float duration;

    public bool IsShown => gameObject.activeSelf;

    private void Awake()
    {
        image = GetComponent<Image>();
    }

    /// <param name="position">나타날 위치 (캔버스의 월드 좌표).</param>
    public void Show(Sprite sprite, Vector3 position, float seconds)
    {
        gameObject.SetActive(true);
        image.sprite = sprite;
        transform.position = position;
        elapsed = 0f;
        duration = seconds;
        Refresh();
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    private void Update()
    {
        elapsed += Time.deltaTime;
        if (elapsed >= duration)
        {
            Hide();
            return;
        }
        Refresh();
    }

    private void Refresh()
    {
        float left = 1f - Mathf.Clamp01(elapsed / PopDuration);
        float scale = 1f - left * left * ((Overshoot + 1f) * left - Overshoot);
        transform.localScale = Vector3.one * scale;
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(elapsed * 9f) * 6f);

        Color color = image.color;
        color.a = Mathf.Clamp01((duration - elapsed) / FadeDuration);
        image.color = color;
    }
}
