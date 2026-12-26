using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 손님의 의심도. 손님이 앞을 보고 있을 때 컨닝 창을 열어 두면 점점 차오르고, 가득 차면 들킨다.
/// 손님이 바뀌면 처음부터 다시 시작한다.
/// </summary>
public class SuspicionBar : MonoBehaviour
{
    [Header("의심도 설정")]
    [Tooltip("손님이 보는 앞에서 이만큼(초) 컨닝하면 가득 찬다")]
    [SerializeField, Min(0.1f)] private float fillDuration = 5f;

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

    [Header("손님의 시선 표시")]
    [SerializeField] private Image eyeIcon;
    [SerializeField] private Sprite closedEye;
    [SerializeField] private Sprite openEye;
    [SerializeField] private TMP_Text gazeText;
    [SerializeField] private Color awayColor = Color.gray;
    [SerializeField] private Color warningColor = Color.yellow;
    [SerializeField] private Color lookingColor = Color.red;

    private Color normalFrameColor;

    /// <summary>의심도 (0 ~ 1).</summary>
    public float Value { get; private set; }

    private void Awake()
    {
        normalFrameColor = frame.color;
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
        Refresh(isRising);

        if (isRising && Value >= 1f)
        {
            judge.Caught();
        }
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
                ShowGaze(openEye, "돌아본다...", warningColor);
                break;
            default:
                ShowGaze(closedEye, "뒤돌아 있음", awayColor);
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
