using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>구슬 컨닝. 수정 구슬을 문지르면 안개가 걷히듯 단어가 서서히 나타난다.</summary>
public class CrystalBallGame : CheatGame, IDragHandler
{
    // 처음 얼마 동안은 빛만 나고, 그 뒤부터 단어가 보이기 시작한다.
    private const float WordStart = 0.3f;

    [Tooltip("단어가 완전히 나타날 때까지 문질러야 하는 거리")]
    [SerializeField, Min(1f)] private float rubDistance = 3500f;
    [Tooltip("구슬 부분의 영역. 이 원 안에서 문질러야 한다")]
    [SerializeField] private RectTransform ball;
    [SerializeField] private Image glow;
    [SerializeField] private TMP_Text wordText;

    private float rubbed;

    protected override void OnPrepare()
    {
        rubbed = 0f;
        wordText.text = Piece;
        Refresh();
    }

    public void OnDrag(PointerEventData eventData)
    {
        Vector2 fromCenter = ToLocal(ball, eventData.position, eventData) - ball.rect.center;
        if (IsFound || fromCenter.magnitude > ball.rect.width * 0.5f)
        {
            return;
        }

        rubbed += DragDelta(ball, eventData).magnitude;
        Refresh();
        if (rubbed >= rubDistance)
        {
            Complete();
        }
    }

    private void Refresh()
    {
        float progress = Mathf.Clamp01(rubbed / rubDistance);
        glow.color = new Color(glow.color.r, glow.color.g, glow.color.b, progress);
        wordText.alpha = Mathf.InverseLerp(WordStart, 1f, progress);
    }
}
