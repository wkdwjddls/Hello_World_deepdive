using System.Collections;
using UnityEngine;

/// <summary>
/// 상황에 맞춰 손님의 표정과 효과를 정한다. GuestExpression이 붙어 있는 손님에게만 적용된다.
/// 안 볼 때는 눈을 감고(가끔 한숨), 컨닝을 보면 화내고, 시간이 얼마 없으면 슬퍼하고, 답을 들으면 웃는다.
/// </summary>
public class GuestMood : MonoBehaviour
{
    private const float BlinkDuration = 0.12f;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private GuestGaze gaze;
    [SerializeField] private CheatDesk desk;
    [SerializeField] private TimeBar timeBar;

    [Header("시간 (초: 최소, 최대)")]
    [SerializeField] private Vector2 blinkInterval = new Vector2(1.8f, 4.5f);
    [Tooltip("눈을 감은 뒤 한숨을 쉬기까지")]
    [SerializeField] private Vector2 sighDelay = new Vector2(0.8f, 1.6f);
    [SerializeField, Min(0f)] private float sighDuration = 1.3f;
    [Tooltip("눈을 감고 있을 때 한숨을 쉴 확률")]
    [SerializeField, Range(0f, 1f)] private float sighChance = 0.6f;
    [Tooltip("컨닝을 멈춘 뒤에도 화난 표정이 남아 있는 시간")]
    [SerializeField, Min(0f)] private float angerLinger = 0.8f;
    [Tooltip("시간이 얼마 없을 때 땀을 흘리는 간격")]
    [SerializeField, Min(0.1f)] private float sweatInterval = 2.5f;

    [Header("머리 옆 표시")]
    [SerializeField] private MoodMark mark;
    [SerializeField] private Sprite questionMark;
    [SerializeField] private Sprite alertMark;
    [SerializeField] private Sprite angerMark;
    [SerializeField] private Sprite sweatMark;

    [Header("입자")]
    [SerializeField] private UiParticles particles;
    [SerializeField] private ParticleStyle hearts;
    [SerializeField] private ParticleStyle sparkles;
    [SerializeField] private ParticleStyle breath;
    [SerializeField] private ParticleStyle tears;
    [SerializeField] private ParticleStyle steam;

    private GuestExpression guest;
    private GuestGaze.State lastGaze;
    private float angerLeft;
    private float nextBlink;
    private float nextSweat;
    private float sighTime;
    private bool isCheatSeen;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        judge.Judged += OnJudged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        judge.Judged -= OnJudged;
    }

    private void OnTargetChanged(Target target)
    {
        StopAllCoroutines();
        guest = target != null ? target.GetComponent<GuestExpression>() : null;
        lastGaze = GuestGaze.State.Looking;
        angerLeft = 0f;
        nextSweat = 0f;
        isCheatSeen = false;
        sighTime = float.PositiveInfinity;
        nextBlink = Random.Range(blinkInterval.x, blinkInterval.y);
        if (guest != null)
        {
            guest.Show(Mood.Neutral);
            guest.Hop(1);
        }
    }

    private void Update()
    {
        if (guest == null || judge.IsReacting)
        {
            return;
        }

        if (gaze.Current != lastGaze)
        {
            lastGaze = gaze.Current;
            OnGazeChanged();
        }

        if (gaze.Current == GuestGaze.State.Looking)
        {
            UpdateLooking();
        }
        else
        {
            UpdateAway();
        }
    }

    private void OnGazeChanged()
    {
        switch (gaze.Current)
        {
            case GuestGaze.State.Away:
                sighTime = Random.value < sighChance ? -Random.Range(sighDelay.x, sighDelay.y) : float.PositiveInfinity;
                break;
            case GuestGaze.State.Warning:
                ShowMark(questionMark, 0.7f);
                break;
            case GuestGaze.State.Looking:
                nextSweat = 0f;
                break;
        }
    }

    private void UpdateLooking()
    {
        if (desk.IsCheating)
        {
            if (!isCheatSeen)
            {
                isCheatSeen = true;
                guest.Shake(0.35f);
                ShowMark(alertMark, 0.8f);
            }
            else if (!mark.IsShown)
            {
                ShowMark(angerMark, 1f);
                Emit(guest.MarkPosition, steam);
            }
            angerLeft = angerLinger;
        }
        else
        {
            isCheatSeen = false;
            angerLeft -= Time.deltaTime;
        }

        if (angerLeft > 0f)
        {
            guest.Show(Mood.Anger);
        }
        else if (timeBar.IsWarning)
        {
            guest.Show(Mood.Sad);
            nextSweat -= Time.deltaTime;
            if (nextSweat <= 0f)
            {
                nextSweat = sweatInterval;
                ShowMark(sweatMark, 1.1f);
            }
        }
        else
        {
            guest.Show(Mood.Neutral);
        }
        Blink();
    }

    private void UpdateAway()
    {
        isCheatSeen = false;
        angerLeft = 0f;

        float before = sighTime;
        sighTime += Time.deltaTime;
        bool isSighing = gaze.Current == GuestGaze.State.Away && sighTime >= 0f && sighTime < sighDuration;
        guest.Show(isSighing ? Mood.Sigh : Mood.EyesClosed);
        if (isSighing && before < 0f)
        {
            Emit(guest.MouthPosition, breath);
        }
    }

    private void Blink()
    {
        nextBlink -= Time.deltaTime;
        guest.SetBlink(nextBlink <= 0f && nextBlink > -BlinkDuration);
        if (nextBlink <= -BlinkDuration)
        {
            nextBlink = Random.Range(blinkInterval.x, blinkInterval.y);
        }
    }

    private void OnJudged(bool isSuccess)
    {
        if (guest == null)
        {
            return;
        }

        StopAllCoroutines();
        if (isSuccess)
        {
            StartCoroutine(Rejoice());
        }
        else if (judge.WasCaught)
        {
            StartCoroutine(Rage());
        }
        else
        {
            StartCoroutine(Despair());
        }
    }

    private IEnumerator Rejoice()
    {
        mark.Hide();
        guest.Show(Mood.Smile);
        guest.Hop(3);
        Emit(guest.MarkPosition, sparkles);
        for (int i = 0; i < 4; i++)
        {
            Emit(i % 2 == 0 ? guest.MarkPosition : guest.OtherSidePosition, hearts);
            yield return new WaitForSeconds(0.35f);
        }
    }

    private IEnumerator Rage()
    {
        guest.Show(Mood.Anger);
        guest.Shake(1.2f);
        ShowMark(angerMark, 3f);
        for (int i = 0; i < 4; i++)
        {
            Emit(guest.MarkPosition, steam);
            yield return new WaitForSeconds(0.3f);
        }
    }

    private IEnumerator Despair()
    {
        guest.Show(Mood.Sad);
        ShowMark(sweatMark, 1.2f);
        Emit(guest.LeftEyePosition, tears);
        Emit(guest.RightEyePosition, tears);
        yield return new WaitForSeconds(0.9f);
        guest.Show(Mood.Sigh);
        Emit(guest.MouthPosition, breath);
    }

    private void ShowMark(Sprite sprite, float duration)
    {
        mark.Show(sprite, ToCanvas(guest.MarkPosition), duration);
    }

    private void Emit(Vector3 worldPosition, ParticleStyle style)
    {
        particles.Emit(ToCanvas(worldPosition), style);
    }

    // 손님은 게임 공간에, 효과는 UI에 있으므로 화면에서 같은 곳에 보이도록 옮긴다.
    private Vector3 ToCanvas(Vector3 worldPosition)
    {
        var area = (RectTransform)particles.transform;
        Canvas canvas = area.GetComponentInParent<Canvas>().rootCanvas;
        Camera uiCamera = canvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : canvas.worldCamera;
        Vector2 screen = Camera.main.WorldToScreenPoint(worldPosition);
        RectTransformUtility.ScreenPointToWorldPointInRectangle(area, screen, uiCamera, out Vector3 position);
        return position;
    }
}
