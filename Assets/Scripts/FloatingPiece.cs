using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using Random = UnityEngine.Random;

/// <summary>부모 영역 안을 떠다니는 방울 모양의 문장 조각 하나. 가장자리에 닿으면 튕기고, 순서에 맞게 누르면 제자리로 날아가 멈춘다.</summary>
public class FloatingPiece : MonoBehaviour, IPointerDownHandler, IPointerEnterHandler, IPointerExitHandler
{
    private const float ShakeDuration = 0.4f;
    private const float ShakeAngle = 8f;
    private const float SettleSharpness = 12f;
    private const float ScaleSharpness = 14f;
    private const float SwayAngle = 3f;
    private const float WobbleAmount = 0.035f;
    private const float HoverScale = 1.12f;
    private const float ReadyPulse = 0.04f;
    private const float CheerDuration = 0.45f;
    private const float CheerHeight = 45f;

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
    private bool isSettled;
    private Vector3 settledPosition;
    private float phase;
    private float scale;
    private bool isHovered;
    private float cheerTime = float.PositiveInfinity;

    public string Text { get; private set; }

    public event Action<FloatingPiece> Clicked;

    /// <summary>아무 방향으로 떠다니기 시작한다.</summary>
    /// <param name="from">처음 위치 (월드 좌표). 영역 밖이면 가장 가까운 안쪽에서 시작한다.</param>
    public void Launch(string text, Vector3 from)
    {
        rect = (RectTransform)transform;
        normalColor = frame.color;
        Text = text;
        label.text = text;

        phase = Random.value * 10f;
        scale = 0f;
        rect.localScale = Vector3.zero;
        rect.position = from;
        rect.anchoredPosition = Clamp(rect.anchoredPosition, Limit());
        // 가로나 세로로만 움직이면 단조로우므로 대각선에 가깝게 띄운다.
        float angle = (Random.Range(0, 4) * 90f + Random.Range(25f, 65f)) * Mathf.Deg2Rad;
        velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(speedRange.x, speedRange.y)
            * Debuffs.Amount(DebuffKind.FastBubbles, 1f);
    }

    public void SetClickable(bool isClickable)
    {
        frame.raycastTarget = isClickable;
    }

    /// <summary>떠다니기를 멈추고 문장 속 자기 자리로 날아간다.</summary>
    public void Settle(Vector3 position)
    {
        isSettled = true;
        settledPosition = position;
        SetClickable(false);
    }

    /// <summary>문장이 완성되면 기다렸다가 한 번 뛰어오른다. 조각마다 다르게 기다리면 물결처럼 보인다.</summary>
    public void Cheer(float delay)
    {
        cheerTime = -delay;
    }

    /// <summary>순서가 틀렸음을 흔들림과 색으로 알린다.</summary>
    public void Refuse()
    {
        shakeLeft = ShakeDuration;
    }

    // 움직이는 조각을 놓치지 않도록 떼는 순간이 아니라 누르는 순간에 반응한다.
    public void OnPointerDown(PointerEventData eventData)
    {
        if (!isSettled && eventData.button == PointerEventData.InputButton.Left)
        {
            Clicked?.Invoke(this);
        }
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData) => isHovered = false;

    private void Update()
    {
        if (isSettled)
        {
            cheerTime += Time.deltaTime;
            float cheer = Mathf.Sin(Mathf.Clamp01(cheerTime / CheerDuration) * Mathf.PI) * CheerHeight;
            Vector3 goal = settledPosition + rect.parent.TransformVector(new Vector3(0f, cheer));
            rect.position = Vector3.Lerp(rect.position, goal, 1f - Mathf.Exp(-SettleSharpness * Time.deltaTime));
        }
        else
        {
            Drift();
        }

        shakeLeft = Mathf.Max(0f, shakeLeft - Time.deltaTime);
        float strength = shakeLeft / ShakeDuration;
        frame.color = Color.Lerp(normalColor, wrongColor, strength);
        float sway = isSettled ? 0f : Mathf.Sin(Time.time * 1.6f + phase) * SwayAngle;
        rect.localRotation = Quaternion.Euler(0f, 0f, sway + Mathf.Sin(shakeLeft * 50f) * ShakeAngle * strength);

        // 누를 수 있게 되면 두근거려서 알린다.
        bool isReady = frame.raycastTarget;
        float goalScale = isReady && isHovered ? HoverScale : 1f;
        scale = Mathf.Lerp(scale, goalScale, 1f - Mathf.Exp(-ScaleSharpness * Time.deltaTime));
        float pulse = isReady ? Mathf.Sin(Time.time * 5f + phase) * ReadyPulse : 0f;

        // 물방울처럼 가로세로로 번갈아 늘어난다.
        float wobble = Mathf.Sin(Time.time * 3.2f + phase) * WobbleAmount;
        float size = scale * (1f + pulse);
        rect.localScale = new Vector3(size * (1f + wobble), size * (1f - wobble), 1f);
    }

    private void Drift()
    {
        Vector2 limit = Limit();
        Vector2 position = rect.anchoredPosition + velocity * Time.deltaTime;
        velocity.x = Bounce(position.x, velocity.x, limit.x);
        velocity.y = Bounce(position.y, velocity.y, limit.y);
        rect.anchoredPosition = Clamp(position, limit);
    }

    // 조각이 부모 영역을 벗어나지 않는 중심 위치의 한계
    private Vector2 Limit()
    {
        Vector2 area = ((RectTransform)rect.parent).rect.size;
        return Vector2.Max(Vector2.zero, (area - rect.rect.size) * 0.5f);
    }

    private static Vector2 Clamp(Vector2 position, Vector2 limit)
    {
        return new Vector2(Mathf.Clamp(position.x, -limit.x, limit.x), Mathf.Clamp(position.y, -limit.y, limit.y));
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
