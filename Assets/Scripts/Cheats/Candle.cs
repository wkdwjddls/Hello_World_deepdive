using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>촛불 컨닝의 초 한 자루. 불씨를 받을수록 불꽃이 커지고, 누르면 알린다. 언제 눌러야 하는지는 CandleGame이 정한다.</summary>
public class Candle : MonoBehaviour, IPointerDownHandler
{
    // 처음 불이 붙었을 때의 크기 (다 커졌을 때가 1)
    private const float SmallestFlame = 0.34f;

    private const float GrowSpeed = 2.4f;
    private const float FlareSize = 0.3f;
    private const float FlareDuration = 0.45f;
    private const float DimmedFlame = 0.6f;
    private const float FlickerSpeed = 7f;

    // 초가 밑동을 축으로 천천히 기우뚱거리는 각도와 빠르기
    private const float SwayAngle = 1.1f;
    private const float SwaySpeed = 0.9f;

    [Tooltip("불씨가 닿는 심지 끝")]
    [SerializeField] private RectTransform tip;
    [Tooltip("아래쪽 끝을 축으로 커진다. Pivot Y는 0으로 둔다")]
    [SerializeField] private RectTransform flame;
    [Tooltip("불꽃 둘레로 번지는 빛")]
    [SerializeField] private Image halo;
    [Tooltip("초에 새긴 글자. 이 초를 누르는 키이다")]
    [SerializeField] private TMP_Text keyText;

    private float haloAlpha;
    private float level;
    private float size;
    private float flare;
    private float lockLeft;
    private float seed;

    /// <summary>초를 눌렀을 때 호출된다.</summary>
    public event Action<Candle> Pressed;

    public Vector3 TipPosition => tip.position;

    /// <summary>잘못 눌러 잠시 쓸 수 없는지 여부.</summary>
    public bool IsLocked => lockLeft > 0f;

    private void Awake()
    {
        haloAlpha = halo.color.a;
        seed = UnityEngine.Random.value * 100f;
        Refresh();
    }

    private void OnDisable()
    {
        lockLeft = 0f;
        flare = 0f;
    }

    /// <summary>이 초를 누르는 키를 몸통에 새긴다.</summary>
    public void Engrave(string key) => keyText.text = key;

    /// <summary>불을 끄고 처음 상태로 되돌린다.</summary>
    public void PutOut()
    {
        level = 0f;
        size = 0f;
        flare = 0f;
        lockLeft = 0f;
        Refresh();
    }

    /// <summary>불씨를 받아 불꽃이 확 타올랐다가 새 크기로 자리 잡는다.</summary>
    /// <param name="growth">불꽃이 자란 정도 (0이면 갓 붙은 불, 1이면 다 자란 불).</param>
    public void Feed(float growth)
    {
        level = Mathf.Lerp(SmallestFlame, 1f, growth);
        flare = 1f;
    }

    /// <summary>불꽃이 움츠러들고 잠시 눌리지 않는다.</summary>
    public void Lock(float duration)
    {
        lockLeft = duration;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button == PointerEventData.InputButton.Left)
        {
            Pressed?.Invoke(this);
        }
    }

    private void Update()
    {
        Sway();
        lockLeft = Mathf.Max(0f, lockLeft - Time.deltaTime);
        flare = Mathf.MoveTowards(flare, 0f, Time.deltaTime / FlareDuration);
        size = Mathf.MoveTowards(size, IsLocked ? level * DimmedFlame : level, GrowSpeed * Time.deltaTime);
        Refresh();
    }

    // 두 박자를 섞어 똑같이 되풀이되어 보이지 않게 한다. 불꽃은 초가 기울어도 곧게 선다.
    private void Sway()
    {
        float time = Time.time * SwaySpeed + seed;
        float angle = (Mathf.Sin(time) * 0.7f + Mathf.Sin(time * 0.43f + 2f) * 0.3f) * SwayAngle;
        transform.localRotation = Quaternion.Euler(0f, 0f, angle);
        flame.localRotation = Quaternion.Euler(0f, 0f, -angle);
    }

    private void Refresh()
    {
        bool isLit = size > 0.01f;
        flame.gameObject.SetActive(isLit);
        halo.gameObject.SetActive(isLit);
        if (!isLit)
        {
            return;
        }

        float shown = size * (1f + flare * FlareSize);
        flame.localScale = new Vector3(shown, shown, 1f);
        halo.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.45f, 1f, shown);
        float flicker = 1f + 0.16f * (Mathf.PerlinNoise(seed, Time.time * FlickerSpeed) * 2f - 1f);
        Color color = halo.color;
        color.a = haloAlpha * Mathf.Clamp01(shown + flare * 0.3f) * flicker;
        halo.color = color;
    }
}
