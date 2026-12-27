using System.Collections;
using UnityEngine;

/// <summary>
/// 상황에 맞춰 손님의 표정과 효과를 정한다. GuestExpression이 붙어 있는 손님에게만 적용된다.
/// 안 볼 때는 시선을 돌리고(가끔 한숨), 의심도가 높거나 수상한 짓을 봤으면 의심하고, 시간이 얼마 없으면 생각에 잠기고, 답을 들으면 웃는다.
/// 말을 걸어 털어놓는 동안에는 한숨과 생각에 잠긴 표정을 짓는다.
/// 수면초에 취하면 꾸벅꾸벅 졸다가 잠들고, 고양이가 오면 웃으며 바라본다.
/// </summary>
public class GuestMood : MonoBehaviour
{
    private const float BlinkDuration = 0.12f;

    // 가끔은 연달아 두 번 깜빡인다.
    private const float DoubleBlinkChance = 0.2f;
    private const float DoubleBlinkGap = 0.14f;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private GuestGaze gaze;
    [SerializeField] private CheatDesk desk;
    [SerializeField] private TimeBar timeBar;
    [SerializeField] private SuspicionBar suspicion;
    [SerializeField] private GuestTalk talk;

    [Header("시간 (초: 최소, 최대)")]
    [SerializeField] private Vector2 blinkInterval = new Vector2(1.8f, 4.5f);
    [Tooltip("눈을 감은 뒤 한숨을 쉬기까지")]
    [SerializeField] private Vector2 sighDelay = new Vector2(0.8f, 1.6f);
    [SerializeField, Min(0f)] private float sighDuration = 1.3f;
    [Tooltip("눈을 감고 있을 때 한숨을 쉴 확률")]
    [SerializeField, Range(0f, 1f)] private float sighChance = 0.6f;
    [Tooltip("시간이 얼마 없을 때 땀을 흘리는 간격")]
    [SerializeField, Min(0.1f)] private float sweatInterval = 2.5f;
    [Tooltip("잠든 동안 Z가 떠오르는 간격")]
    [SerializeField, Min(0.1f)] private float snoreInterval = 0.9f;
    [Tooltip("고양이를 보는 동안 하트가 떠오르는 간격")]
    [SerializeField, Min(0.1f)] private float fondInterval = 1.1f;

    [Header("의심하는 표정")]
    [Tooltip("의심도가 이보다 높으면 현자를 보는 동안 의심하는 표정을 짓는다 (0.5 = 50%)")]
    [SerializeField, Range(0f, 1f)] private float suspiciousLevel = 0.5f;
    [Tooltip("수상한 짓을 본 뒤, 그만둬도 의심하는 표정이 남는 시간 (초: 최소, 최대)")]
    [SerializeField] private Vector2 suspiciousLinger = new Vector2(1f, 3f);

    [Header("머리 옆 표시")]
    [SerializeField] private MoodMark mark;
    [SerializeField] private Sprite questionMark;
    [SerializeField] private Sprite alertMark;
    [SerializeField] private Sprite angerMark;
    [SerializeField] private Sprite sweatMark;
    [SerializeField] private Sprite thinkMark;
    [SerializeField] private Sprite sleepMark;

    [Header("입자")]
    [SerializeField] private UiParticles particles;
    [SerializeField] private ParticleStyle hearts;
    [SerializeField] private ParticleStyle sparkles;
    [SerializeField] private ParticleStyle breath;
    [SerializeField] private ParticleStyle tears;
    [SerializeField] private ParticleStyle steam;
    [Tooltip("졸기 시작할 때 머리 위에 내려앉는 꽃가루")]
    [SerializeField] private ParticleStyle pollen;
    [Tooltip("잠든 동안 떠오르는 Z")]
    [SerializeField] private ParticleStyle snore;
    [Tooltip("고양이를 보는 동안 떠오르는 하트")]
    [SerializeField] private ParticleStyle fond;

    private GuestExpression guest;
    private GuestGaze.State lastGaze;
    private GuestTalk.Phase lastPhase;
    private float nextBlink;
    private bool isDoubleBlink;
    private float nextSweat;
    private float nextPuff;
    private float sighTime;
    private bool isCheatSeen;
    private float suspiciousUntil;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        judge.Judged += OnJudged;
        talk.Asked += OnAsked;
        talk.Startled += OnStartled;
        suspicion.Witnessed += StaySuspicious;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        judge.Judged -= OnJudged;
        talk.Asked -= OnAsked;
        talk.Startled -= OnStartled;
        suspicion.Witnessed -= StaySuspicious;
    }

    private void OnTargetChanged(Target target)
    {
        StopAllCoroutines();
        guest = target != null ? target.GetComponent<GuestExpression>() : null;
        lastGaze = GuestGaze.State.Looking;
        lastPhase = GuestTalk.Phase.None;
        nextSweat = 0f;
        isCheatSeen = false;
        suspiciousUntil = 0f;
        sighTime = float.PositiveInfinity;
        nextBlink = Random.Range(blinkInterval.x, blinkInterval.y);
        if (guest != null)
        {
            guest.Show(Mood.Idle);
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

        if (talk.Current != lastPhase)
        {
            lastPhase = talk.Current;
            OnPhaseChanged();
        }

        switch (gaze.Current)
        {
            case GuestGaze.State.Looking:
                UpdateLooking();
                break;
            case GuestGaze.State.Sleepy:
                guest.Show(Mood.Sleepy);
                guest.SetBlink(guest.IsNodding);
                break;
            case GuestGaze.State.Sleeping:
                guest.Show(Mood.Sleep);
                Puff(snore, snoreInterval);
                break;
            case GuestGaze.State.Distracted:
                guest.Show(Mood.Happy);
                Puff(fond, fondInterval);
                break;
            default:
                UpdateAway();
                break;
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
            case GuestGaze.State.Sleepy:
                isCheatSeen = false;
                ShowMark(sleepMark, 1.6f);
                Emit(guest.MarkPosition, pollen);
                Emit(guest.OtherSidePosition, pollen);
                break;
            case GuestGaze.State.Sleeping:
                nextPuff = 0f;
                break;
            case GuestGaze.State.Distracted:
                isCheatSeen = false;
                nextPuff = 0f;
                mark.Hide();
                guest.Hop(1);
                break;
        }
    }

    private void OnPhaseChanged()
    {
        switch (talk.Current)
        {
            case GuestTalk.Phase.Sigh:
                Exhale();
                break;
            case GuestTalk.Phase.Thinking:
                ShowMark(thinkMark, 2.4f);
                break;
        }
    }

    private void OnAsked(bool isRight)
    {
        if (guest == null)
        {
            return;
        }

        if (isRight)
        {
            Emit(guest.MarkPosition, sparkles);
        }
        else
        {
            ShowMark(questionMark, 1.2f);
        }
    }

    private void OnStartled()
    {
        if (guest != null)
        {
            StaySuspicious();
            guest.Shake(0.5f);
            ShowMark(alertMark, 1.2f);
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
        }
        else if (isCheatSeen)
        {
            isCheatSeen = false;
            StaySuspicious();
        }

        if (isCheatSeen || Time.time < suspiciousUntil || suspicion.Value > suspiciousLevel)
        {
            guest.Show(Mood.Suspicious);
        }
        else if (timeBar.IsWarning)
        {
            guest.Show(Mood.Thinking);
            nextSweat -= Time.deltaTime;
            if (nextSweat <= 0f)
            {
                nextSweat = sweatInterval;
                ShowMark(sweatMark, 1.1f);
            }
        }
        else
        {
            guest.Show(Mood.Idle);
        }
        Blink();
    }

    // 손님이 본 행동을 그만둬도, 의심하는 표정은 잠시 남는다.
    private void StaySuspicious()
    {
        suspiciousUntil = Time.time + Random.Range(suspiciousLinger.x, suspiciousLinger.y);
    }

    private void UpdateAway()
    {
        isCheatSeen = false;

        if (gaze.Current == GuestGaze.State.Away && talk.Current != GuestTalk.Phase.None)
        {
            guest.Show(talk.Current == GuestTalk.Phase.Sigh ? Mood.Sigh : Mood.Thinking);
            return;
        }

        float before = sighTime;
        sighTime += Time.deltaTime;
        bool isSighing = gaze.Current == GuestGaze.State.Away && sighTime >= 0f && sighTime < sighDuration;
        guest.Show(isSighing ? Mood.Sigh : Mood.Away);
        if (isSighing && before < 0f)
        {
            Exhale();
        }
    }

    // 뒤돌아 있으면 입이 보이지 않는다.
    private void Exhale()
    {
        if (gaze.ClosesEyes)
        {
            Emit(guest.MouthPosition, breath);
        }
    }

    // 머리 옆에서 일정한 간격으로 떠오르게 한다.
    private void Puff(ParticleStyle style, float interval)
    {
        nextPuff -= Time.deltaTime;
        if (nextPuff <= 0f)
        {
            nextPuff = interval;
            Emit(guest.MarkPosition, style);
        }
    }

    private void Blink()
    {
        nextBlink -= Time.deltaTime;
        guest.SetBlink(nextBlink <= 0f && nextBlink > -BlinkDuration);
        if (nextBlink <= -BlinkDuration)
        {
            bool isDouble = !isDoubleBlink && Random.value < DoubleBlinkChance;
            nextBlink = isDouble ? DoubleBlinkGap : Random.Range(blinkInterval.x, blinkInterval.y);
            isDoubleBlink = isDouble;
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
        guest.Show(Mood.Happy);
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
        guest.Show(Mood.Suspicious);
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
        guest.Show(Mood.Sigh);
        ShowMark(sweatMark, 1.2f);
        Emit(guest.LeftEyePosition, tears);
        Emit(guest.RightEyePosition, tears);
        yield return new WaitForSeconds(0.9f);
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
