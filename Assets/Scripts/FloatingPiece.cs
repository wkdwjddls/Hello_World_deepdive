using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>부모 영역 안을 떠다니는 문장 조각 하나. 가장자리에 닿으면 튕긴다.</summary>
public class FloatingPiece : MonoBehaviour, IPointerDownHandler
{
    private const float ShakeDuration = 0.4f;
    private const float ShakeAngle = 8f;

    [Tooltip("떠다니는 속도 (최소, 최대)")]
    [SerializeField] private Vector2 speedRange = new Vector2(110f, 190f);
    [SerializeField] private Image frame;
    [SerializeField] private TMP_Text label;
    [Tooltip("순서가 틀렸을 때 잠시 바뀌는 색")]
    [SerializeField] private Color wrongColor = Color.red;

    private RectTransform rect;
    private Vector2 velocity;
    private Color normalColor;
    private float shakeLeft;

    public string Text { get; private set; }

    public event Action<FloatingPiece> Clicked;

    /// <summary>아무 방향으로 떠다니기 시작한다.</summary>
    /// <param name="startX">처음 가로 위치 (0 = 왼쪽 끝, 1 = 오른쪽 끝).</param>
    public void Launch(string text, float startX)
    {
        rect = (RectTransform)transform;
        normalColor = frame.color;
        Text = text;
        label.text = text;

        Vector2 limit = Limit();
        rect.anchoredPosition = new Vector2(Mathf.Lerp(-limit.x, limit.x, startX), Random.Range(-limit.y, limit.y));
        // 가로나 세로로만 움직이면 단조로우므로 대각선에 가깝게 띄운다.
        float angle = (Random.Range(0, 4) * 90f + Random.Range(25f, 65f)) * Mathf.Deg2Rad;
        velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(speedRange.x, speedRange.y);
    }

    /// <summary>순서가 틀렸음을 흔들림과 색으로 알린다.</summary>
    public void Refuse()
    {
        shakeLeft = ShakeDuration;
    }

    // 움직이는 조각을 놓치지 않도록 떼는 순간이 아니라 누르는 순간에 반응한다.
    public void OnPointerDown(PointerEventData eventData)
    {
        Clicked?.Invoke(this);
    }

    private void Update()
    {
        Vector2 limit = Limit();
        Vector2 position = rect.anchoredPosition + velocity * Time.deltaTime;
        velocity.x = Bounce(position.x, velocity.x, limit.x);
        velocity.y = Bounce(position.y, velocity.y, limit.y);
        rect.anchoredPosition = new Vector2(Mathf.Clamp(position.x, -limit.x, limit.x), Mathf.Clamp(position.y, -limit.y, limit.y));

        shakeLeft = Mathf.Max(0f, shakeLeft - Time.deltaTime);
        float strength = shakeLeft / ShakeDuration;
        frame.color = Color.Lerp(normalColor, wrongColor, strength);
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(shakeLeft * 50f) * ShakeAngle * strength);
    }

    // 조각이 부모 영역을 벗어나지 않는 중심 위치의 한계
    private Vector2 Limit()
    {
        Vector2 area = ((RectTransform)rect.parent).rect.size;
        return Vector2.Max(Vector2.zero, (area - rect.rect.size) * 0.5f);
    }

    private static float Bounce(float position, float speed, float limit)
    {
        if (position > limit)
        {
            return -Mathf.Abs(speed);
        }
        return position < -limit ? Mathf.Abs(speed) : speed;
    }
}
