using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>구슬 컨닝. 수정 구슬을 문지르면 닦은 자리의 안개가 걷히고, 그 속에 떠오른 단어가 보인다.</summary>
public class CrystalBallGame : CheatGame, IDragHandler
{
    // 이만큼 문지를 때마다 반짝임이 튄다.
    private const float SparkDistance = 140f;

    // 문지르기 전에도 은은하게 빛나는 밝기
    private const float IdleGlow = 0.16f;

    // 다 찾은 뒤 남은 안개가 사라지는 시간(초)
    private const float ClearDuration = 0.4f;

    // 손을 멈춘 뒤 문지르는 소리가 잦아드는 시간(초)
    private const float QuietDuration = 0.25f;

    [Tooltip("안개를 이만큼 걷으면 단어를 읽은 것으로 본다 (1 = 전부)")]
    [SerializeField, Range(0.1f, 1f)] private float requiredClear = 0.8f;
    [Tooltip("한 번에 닦이는 넓이 (구슬 반지름의 몇 배인지)")]
    [SerializeField, Range(0.05f, 1f)] private float brushRadius = 0.34f;
    [Tooltip("닦이는 정도. 클수록 적게 문질러도 걷힌다")]
    [SerializeField, Range(0.01f, 1f)] private float brushStrength = 0.34f;
    [Tooltip("구슬 부분의 영역. 이 원 안에서 문질러야 한다")]
    [SerializeField] private RectTransform ball;
    [Tooltip("UI/CrystalFog 셰이더를 쓰는 안개 그림. 단어보다 앞에 둔다")]
    [SerializeField] private RawImage fog;
    [SerializeField] private Image glow;
    [SerializeField] private TMP_Text wordText;
    [Tooltip("문지르는 손끝에서 튀는 반짝임")]
    [SerializeField] private ParticleStyle rubSparks;
    [Tooltip("문지르는 동안 나는 소리")]
    [SerializeField] private LoopSound rubSound;

    private FogMask mask;
    private float rubbed;
    private float nextSpark;

    private FogMask Mask => mask ??= new FogMask();

    private void OnDestroy()
    {
        if (mask != null)
        {
            Destroy(mask.Texture);
        }
    }

    protected override void OnPrepare()
    {
        rubbed = 0f;
        nextSpark = SparkDistance;
        Mask.Fill();
        fog.texture = Mask.Texture;
        SetFogAlpha(1f);
        Refresh();
    }

    protected override Vector3 Center => ball.position;

    protected override void OnPieceChanged() => wordText.text = Piece;

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 pointer = ToBall(eventData.position, eventData);
        if (!IsLeft(eventData) || GameClock.IsPaused || IsFound || pointer.magnitude > 1f)
        {
            return;
        }

        Mask.Wipe(ToBall(eventData.position - eventData.delta, eventData), pointer, brushRadius, brushStrength);
        rubbed += DragDelta(ball, eventData).magnitude;
        rubSound.Level = 1f;
        Refresh();
        if (rubbed >= nextSpark)
        {
            nextSpark = rubbed + SparkDistance;
            particles.Emit(PointerPosition(ball, eventData), rubSparks);
            spring.Punch(0.3f);
        }
        if (Mask.Cleared >= requiredClear)
        {
            Complete();
        }
    }

    // 구슬 가운데가 (0, 0), 가장자리까지의 거리가 1인 좌표
    private Vector2 ToBall(Vector2 screenPosition, PointerEventData eventData)
    {
        return (ToLocal(ball, screenPosition, eventData) - ball.rect.center) / (ball.rect.width * 0.5f);
    }

    private void Update()
    {
        rubSound.Level = Mathf.MoveTowards(rubSound.Level, 0f, Time.deltaTime / QuietDuration);
        if (IsFound)
        {
            SetFogAlpha(Mathf.MoveTowards(fog.color.a, 0f, Time.deltaTime / ClearDuration));
        }
        Refresh();
    }

    private void SetFogAlpha(float alpha)
    {
        fog.color = new Color(1f, 1f, 1f, alpha);
    }

    private void Refresh()
    {
        float progress = Mathf.Clamp01(Mask.Cleared / requiredClear);
        float idle = IdleGlow * (1f + 0.5f * Mathf.Sin(Time.time * 2f));
        glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, Mathf.Max(progress, idle));
        wordText.alpha = progress;
    }
}
