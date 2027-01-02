using TMPro;
using UnityEngine;

/// <summary>수정구 속을 떠다니는 글자 하나. 둥근 영역 안에서 떠다니다가, 사라지거나 제자리로 모여든다.</summary>
public class DriftingLetter : MonoBehaviour
{
    private enum State
    {
        Drifting,
        Vanishing,
        Gathering,
    }

    private const float SwayAngle = 9f;
    private const float SwaySpeed = 1.4f;
    private const float VanishDuration = 0.35f;
    private const float VanishScale = 2f;
    // 모여든 글자는 이만큼 작아지며 단어에 녹아든다.
    private const float GatheredScale = 0.7f;
    // 글자 하나의 폭. 이보다 긴 글은 가로로 긴 덩어리로 다룬다.
    private const float LetterWidth = 30f;

    [SerializeField] private TMP_Text label;
    [Tooltip("떠다니는 속도 (최소, 최대)")]
    [SerializeField] private Vector2 speedRange = new Vector2(28f, 60f);
    [Tooltip("사라질 때 바뀌는 색")]
    [SerializeField] private Color vanishColor = Color.magenta;

    private RectTransform rect;
    private State state;
    private Vector2 velocity;
    private float radius;
    private float phase;
    private float progress;
    private float duration;
    private Vector2 start;
    private Vector2 goal;
    private Color color;

    /// <summary>이 글자를 없애는 키의 글자.</summary>
    public char Letter { get; private set; }
    public Vector2 Position => rect.anchoredPosition;

    /// <summary>글자 하나보다 길게 뻗은 길이의 절반. 한 글자면 0이다.</summary>
    public float HalfLength { get; private set; }

    /// <summary>아무 방향으로 떠다니기 시작한다.</summary>
    /// <param name="area">부모의 가운데에서 글자가 벗어날 수 없는 거리.</param>
    /// <param name="shown">letter 대신 보여줄 글. 비워 두면 letter를 그대로 보여준다.</param>
    public void Launch(char letter, Vector2 position, float area, string shown = null)
    {
        rect = (RectTransform)transform;
        Letter = letter;
        label.text = shown ?? letter.ToString();
        color = label.color;
        HalfLength = shown == null ? 0f : Mathf.Max(0f, label.GetPreferredValues().x - LetterWidth) * 0.5f;
        radius = area - HalfLength;
        phase = Random.value * 10f;
        rect.anchoredPosition = position;
        float angle = Random.value * 2f * Mathf.PI;
        velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(speedRange.x, speedRange.y);
    }

    /// <summary>글자의 색을 바꾼다.</summary>
    public void Tint(Color tint) => label.color = color = tint;

    /// <summary>스스로 떠다니지 않고, MoveTo()로 정해 주는 자리에 머문다.</summary>
    public void Hold()
    {
        velocity = Vector2.zero;
        IsHeld = true;
    }

    /// <summary>단어에 묶여 스스로 떠다니지 않는지 여부.</summary>
    public bool IsHeld { get; private set; }

    public void MoveTo(Vector2 position) => rect.anchoredPosition = position;

    /// <summary>부풀어 오르며 사라진다.</summary>
    public void Vanish() => Begin(State.Vanishing, VanishDuration);

    /// <summary>position으로 모여들며 옅어진다.</summary>
    public void Gather(Vector2 position, float seconds)
    {
        start = rect.anchoredPosition;
        goal = position;
        Begin(State.Gathering, seconds);
    }

    private void Begin(State next, float seconds)
    {
        state = next;
        duration = seconds;
        progress = 0f;
    }

    private void Update()
    {
        rect.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * SwaySpeed + phase) * SwayAngle);
        if (state == State.Drifting)
        {
            Drift();
            return;
        }

        // 튜토리얼에서 시간이 멈춰도 없앤 글자는 마저 사라진다.
        float delta = state == State.Vanishing ? Time.unscaledDeltaTime : Time.deltaTime;
        progress = Mathf.Min(1f, progress + delta / duration);
        if (state == State.Vanishing)
        {
            rect.localScale = Vector3.one * Mathf.Lerp(1f, VanishScale, progress);
            label.color = Color.Lerp(color, vanishColor, progress * 3f);
            label.alpha = 1f - progress;
        }
        else
        {
            float eased = Mathf.SmoothStep(0f, 1f, progress);
            rect.anchoredPosition = Vector2.Lerp(start, goal, eased);
            rect.localScale = Vector3.one * Mathf.Lerp(1f, GatheredScale, eased);
            // 다 모일 때쯤 단어와 겹치며 사라진다.
            label.alpha = Mathf.Clamp01((1f - progress) * 3f);
        }
        if (progress >= 1f)
        {
            Destroy(gameObject);
        }
    }

    /// <summary>떠다니는 자리를 조금 옮긴다. 영역 밖으로는 나가지 않는다.</summary>
    public void Nudge(Vector2 offset)
    {
        rect.anchoredPosition = Vector2.ClampMagnitude(rect.anchoredPosition + offset, radius);
    }

    private void Drift()
    {
        Vector2 position = rect.anchoredPosition + velocity * Time.deltaTime;
        if (position.magnitude > radius)
        {
            Vector2 normal = position.normalized;
            position = normal * radius;
            // 벽 바깥을 향할 때만 튕긴다.
            if (Vector2.Dot(velocity, normal) > 0f)
            {
                velocity = Vector2.Reflect(velocity, normal);
            }
        }
        rect.anchoredPosition = position;
    }
}
