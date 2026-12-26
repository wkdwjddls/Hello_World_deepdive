using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>구슬 컨닝. 수정 구슬을 문지르면 안개가 걷히듯 단어가 서서히 나타난다.</summary>
public class CrystalBallGame : CheatGame, IDragHandler
{
    // 처음 얼마 동안은 빛만 나고, 그 뒤부터 단어가 보이기 시작한다.
    private const float WordStart = 0.3f;

    // 이만큼 문지를 때마다 반짝임이 튄다.
    private const float SparkDistance = 140f;

    // 문지르기 전에도 은은하게 빛나는 밝기
    private const float IdleGlow = 0.16f;

    [Tooltip("단어가 완전히 나타날 때까지 문질러야 하는 거리")]
    [SerializeField, Min(1f)] private float rubDistance = 3500f;
    [Tooltip("구슬 부분의 영역. 이 원 안에서 문질러야 한다")]
    [SerializeField] private RectTransform ball;
    [SerializeField] private Image glow;
    [SerializeField] private TMP_Text wordText;
    [Tooltip("문지르는 손끝에서 튀는 반짝임")]
    [SerializeField] private ParticleStyle rubSparks;

    private float rubbed;
    private float nextSpark;

    protected override void OnPrepare()
    {
        rubbed = 0f;
        nextSpark = SparkDistance;
        Refresh();
    }

    protected override void OnPieceChanged() => wordText.text = Piece;

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 fromCenter = ToLocal(ball, eventData.position, eventData) - ball.rect.center;
        if (GameClock.IsPaused || IsFound || fromCenter.magnitude > ball.rect.width * 0.5f)
        {
            return;
        }

        rubbed += DragDelta(ball, eventData).magnitude;
        Refresh();
        if (rubbed >= nextSpark)
        {
            nextSpark = rubbed + SparkDistance;
            particles.Emit(PointerPosition(ball, eventData), rubSparks);
            spring.Punch(0.3f);
        }
        if (rubbed >= rubDistance)
        {
            Complete();
        }
    }

    private void Update()
    {
        Refresh();
    }

    private void Refresh()
    {
        float progress = Mathf.Clamp01(rubbed / rubDistance);
        float idle = IdleGlow * (1f + 0.5f * Mathf.Sin(Time.time * 2f));
        glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, Mathf.Max(progress, idle));
        wordText.alpha = Mathf.InverseLerp(WordStart, 1f, progress);
    }
}
