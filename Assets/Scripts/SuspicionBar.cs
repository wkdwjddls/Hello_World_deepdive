using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 손님의 의심도. 손님이 앞을 보고 있을 때 컨닝 창을 열어 두면 점점 차오르고, 가득 차면 들킨다.
/// 들킬 행동을 멈추면 아주 서서히 줄어든다.
/// 손님이 바뀌면 처음부터 다시 시작한다.
/// </summary>
public class SuspicionBar : MonoBehaviour
{
    [Header("의심도 설정")]
    [Tooltip("손님이 보는 앞에서 이만큼(초) 컨닝하면 가득 찬다")]
    [SerializeField, Min(0.1f)] private float fillDuration = 2.5f;
    [Tooltip("의심받지 않는 동안 1초에 줄어드는 양 (0.01 = 1%)")]
    [SerializeField, Range(0f, 1f)] private float decayPerSecond = 0.01f;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private CheatDesk desk;
    [SerializeField] private GuestGaze gaze;

    [Header("UI")]
    [SerializeField] private Image frame;
    [SerializeField] private Image fill;
    [SerializeField] private Color lowColor = Color.yellow;
    [SerializeField] private Color highColor = Color.red;
    [Tooltip("의심도가 오르는 동안 깜빡이는 패널 색")]
    [SerializeField] private Color alarmColor = Color.red;

    [Header("화면 테두리 경고")]
    [Tooltip("의심도가 오르는 동안 붉어지는 테두리. 색의 투명도가 가장 진할 때의 값이다")]
    [SerializeField] private Image dangerBorder;
    [Tooltip("의심도가 0일 때의 진하기 (가득 차면 1)")]
    [SerializeField, Range(0f, 1f)] private float minDanger = 0.3f;
    [Tooltip("나타나고 사라지는 빠르기")]
    [SerializeField, Min(0.1f)] private float dangerFadeSpeed = 3f;

    [Header("손님의 시선 표시")]
    [SerializeField] private Image eyeIcon;
    [SerializeField] private Sprite closedEye;
    [SerializeField] private Sprite openEye;
    [SerializeField] private TMP_Text gazeText;
    [SerializeField] private Color awayColor = Color.gray;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color lookingColor = Color.red;

    private Color normalFrameColor;
    private float dangerAlpha;
    private float danger;

    /// <summary>의심도 (0 ~ 1).</summary>
    public float Value { get; private set; }

    private void Awake()
    {
        normalFrameColor = frame.color;
        dangerAlpha = dangerBorder.color.a;
        ShowDanger(false);
        display.TargetChanged += OnTargetChanged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
    }

    private void OnTargetChanged(Target target)
    {
        gameObject.SetActive(target != null);
        Value = 0f;
    }

    private void Update()
    {
        bool isRising = !judge.IsReacting && gaze.Current == GuestGaze.State.Looking && desk.IsCheating;
        if (isRising)
        {
            Value = Mathf.Min(1f, Value + Time.deltaTime / fillDuration);
        }
        else if (!judge.IsReacting)
        {
            Value = Mathf.Max(0f, Value - decayPerSecond * Time.deltaTime);
        }
        Refresh(isRising);
        ShowDanger(isRising);

        if (isRising && Value >= 1f)
        {
            judge.Caught();
        }
    }

    // 의심도가 높을수록 진해지고, 오르는 동안 심장 박동처럼 일렁인다.
    private void ShowDanger(bool isRising)
    {
        danger = Mathf.MoveTowards(danger, isRising ? 1f : 0f, dangerFadeSpeed * Time.deltaTime);
        float beat = 0.85f + 0.15f * Mathf.Sin(Time.time * 9f);
        Color color = dangerBorder.color;
        color.a = dangerAlpha * danger * beat * Mathf.Lerp(minDanger, 1f, Value);
        dangerBorder.color = color;
    }

    private void Refresh(bool isRising)
    {
        fill.rectTransform.anchorMax = new Vector2(Value, 1f);
        fill.color = Color.Lerp(lowColor, highColor, Value);
        frame.color = isRising
            ? Color.Lerp(normalFrameColor, alarmColor, Mathf.PingPong(Time.time * 6f, 1f))
            : normalFrameColor;

        switch (gaze.Current)
        {
            case GuestGaze.State.Looking:
                ShowGaze(openEye, "보고 있다!", lookingColor);
                break;
            case GuestGaze.State.Warning:
                ShowGaze(openEye, gaze.ClosesEyes ? "눈을 뜬다..." : "돌아본다...", warningColor);
                break;
            default:
                ShowGaze(closedEye, "안 보는 중", awayColor);
                break;
        }
    }

    private void ShowGaze(Sprite eye, string text, Color color)
    {
        eyeIcon.sprite = eye;
        eyeIcon.color = color;
        gazeText.text = text;
        gazeText.color = color;
    }
}
