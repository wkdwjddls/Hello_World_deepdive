using System.Collections;
using UnityEngine;

/// <summary>
/// 손님의 시선. 손님은 뒤돌아 있다가 가끔 앞을 돌아본다. 돌아보기 직전에는 움찔해서 눈치챌 수 있다.
/// 컨닝하는 모습을 보면 의심하느라, 현자가 멈출 때까지 다시 뒤돌지 않는다.
/// 뒷모습 그림이 없고 표정 그림(GuestExpression)이 있는 손님은 뒤도는 대신 눈을 감는다.
/// </summary>
public class GuestGaze : MonoBehaviour
{
    public enum State
    {
        Away,
        Warning,
        Looking,
        Sleepy,
        Sleeping,
        Distracted,
    }

    private const float TurnDuration = 0.2f;
    private const float WarningShake = 0.06f;

    [Header("시선 (초: 최소, 최대)")]
    [Tooltip("등장한 뒤 질문하느라 앞을 보고 있는 시간")]
    [SerializeField, Min(0f)] private float greetDuration = 2f;
    [Tooltip("뒤돌아 있는 시간")]
    [SerializeField] private Vector2 awayDuration = new Vector2(3f, 6f);
    [Tooltip("앞을 보고 있는 시간")]
    [SerializeField] private Vector2 lookDuration = new Vector2(1.5f, 3f);
    [Tooltip("돌아보기 전에 움찔하는 시간. 이때 창을 닫으면 들키지 않는다")]
    [SerializeField, Min(0f)] private float warningDuration = 0.7f;

    [Header("모습")]
    [Tooltip("뒷모습 그림이 없는 손님은 뒤돌았을 때 이 색으로 어두워진다")]
    [SerializeField] private Color backTint = Color.gray;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private CheatDesk desk;

    private Target target;
    private GuestExpression expression;
    private SpriteRenderer body;
    private Sprite frontSprite;
    private Color frontColor;
    private Vector3 frontScale;
    private Vector3 home;
    private bool isFacingFront = true;

    public State Current { get; private set; }

    /// <summary>현자 말고 볼 것(고양이)이 있는지 여부. 있으면 Resume()과 Wake()를 불렀을 때 그것을 본다.</summary>
    public bool HasDistraction { get; set; }

    /// <summary>졸거나 자거나 다른 것을 보느라 말을 걸 수 없는지 여부.</summary>
    public bool IsOccupied => IsDrowsy || Current == State.Distracted;

    /// <summary>수면초에 취해 졸거나 자고 있는지 여부.</summary>
    public bool IsDrowsy => Current == State.Sleepy || Current == State.Sleeping;

    /// <summary>지금 손님이 뒤도는 대신 눈을 감는지 여부.</summary>
    public bool ClosesEyes => target != null && expression != null && target.BackSprite == null;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        display.TargetLeft += OnTargetLeft;
        judge.Judged += OnJudged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        display.TargetLeft -= OnTargetLeft;
        judge.Judged -= OnJudged;
    }

    /// <summary>스스로 앞뒤를 보는 것을 멈춘다. 다른 스크립트가 시선을 정하는 동안 쓰고, 끝나면 Resume()을 부른다.</summary>
    public void TakeOver() => StopAllCoroutines();

    /// <summary>앞을 본 뒤, 다시 스스로 앞뒤를 본다.</summary>
    public void Resume()
    {
        StartCoroutine(HasDistraction ? Distract() : LookAround(Random.Range(lookDuration.x, lookDuration.y)));
    }

    /// <summary>바로 눈을 돌린 뒤, 다시 스스로 앞뒤를 본다.</summary>
    public void LookElsewhere()
    {
        StopAllCoroutines();
        StartCoroutine(LookAround(0f));
    }

    /// <summary>수면초에 취해 졸거나 잠든다. TakeOver()로 시선을 멈춘 뒤에 부른다.</summary>
    /// <param name="state">Sleepy 또는 Sleeping.</param>
    public void Doze(State state) => Current = state;

    /// <summary>움찔하며 깨어난 뒤, 다시 스스로 앞뒤를 본다.</summary>
    public void Wake()
    {
        StartCoroutine(HasDistraction ? Distract() : WakeUp());
    }

    // 실수로 깨면 경고 대기 없이 고양이 또는 플레이어를 본다.
    public void WakeImmediately()
    {
        TakeOver();
        if (IsDrowsy) Current = State.Looking;
        Resume();
    }

    private IEnumerator Distract()
    {
        Current = State.Distracted;
        yield return Flip(true);
    }

    private IEnumerator WakeUp()
    {
        yield return LookBack();
        yield return LookAround(Random.Range(lookDuration.x, lookDuration.y));
    }

    public IEnumerator FaceFront()
    {
        if (Current != State.Looking)
        {
            yield return Turn(true);
        }
    }

    public IEnumerator LookAway() => Turn(false);

    /// <summary>움찔한 뒤 돌아본다.</summary>
    public IEnumerator LookBack()
    {
        Current = State.Warning;
        yield return new WaitForSeconds(warningDuration * Blessings.Amount(BlessingKind.LongWarning, 1f));
        yield return Turn(true);
    }

    private void OnTargetChanged(Target newTarget)
    {
        StopAllCoroutines();
        target = newTarget;
        Current = State.Away;
        if (target == null)
        {
            return;
        }

        expression = target.GetComponent<GuestExpression>();
        body = target.GetComponent<SpriteRenderer>();
        isFacingFront = true;
        frontSprite = body.sprite;
        frontColor = body.color;
        frontScale = target.transform.localScale;
        home = target.transform.position;
        Current = State.Looking;
        StartCoroutine(LookAround(greetDuration));
    }

    private void OnTargetLeft()
    {
        StopAllCoroutines();
        target = null;
        Current = State.Away;
    }

    // 판정이 끝나면 앞을 보고 말한다.
    private void OnJudged(bool isSuccess)
    {
        StopAllCoroutines();
        StartCoroutine(Turn(true));
    }

    private IEnumerator LookAround(float firstLook)
    {
        yield return FaceFront();
        yield return Look(firstLook);
        while (true)
        {
            yield return Turn(false);
            yield return new WaitForSeconds(Random.Range(awayDuration.x, awayDuration.y));
            yield return LookBack();
            yield return Look(Random.Range(lookDuration.x, lookDuration.y));
        }
    }

    // 컨닝을 보고 있는 동안에는 시간이 흐르지 않아 뒤돌지 않는다.
    public IEnumerator Look(float duration)
    {
        for (float t = 0f; t < duration;)
        {
            yield return null;
            if (!desk.IsCheating)
            {
                t += Time.deltaTime;
            }
        }
    }

    private IEnumerator Turn(bool toFront)
    {
        if (!toFront)
        {
            Current = State.Away;
        }
        yield return Flip(toFront);
        if (toFront)
        {
            Current = State.Looking;
        }
    }

    // 좌우로 납작해졌다 펴지며 앞뒤 그림을 바꿔 돌아서는 것처럼 보이게 한다.
    private IEnumerator Flip(bool toFront)
    {
        // 눈을 뜨고 감는 표정은 GuestMood가 바꾼다.
        for (float t = 0f; t < TurnDuration && !ClosesEyes && isFacingFront != toFront; t += Time.deltaTime)
        {
            if (t >= TurnDuration * 0.5f)
            {
                SetLook(toFront);
            }
            SetWidth(Mathf.Abs(Mathf.Cos(t / TurnDuration * Mathf.PI)));
            yield return null;
        }
        if (!ClosesEyes)
        {
            SetLook(toFront);
            SetWidth(1f);
        }
        isFacingFront = toFront;
    }

    private void SetLook(bool isFront)
    {
        if (expression != null)
        {
            expression.SetBack(isFront ? null : target.BackSprite);
            return;
        }

        bool hasBack = target.BackSprite != null;
        body.sprite = isFront || !hasBack ? frontSprite : target.BackSprite;
        body.color = isFront || hasBack ? frontColor : frontColor * backTint;
    }

    private void SetWidth(float ratio)
    {
        if (expression != null)
        {
            expression.Width = ratio;
            return;
        }
        target.transform.localScale = new Vector3(frontScale.x * ratio, frontScale.y, frontScale.z);
    }

    private void LateUpdate()
    {
        if (target == null)
        {
            return;
        }

        // 표정이 있는 손님은 스스로 움직인다.
        if (expression != null)
        {
            expression.IsNoticing = Current == State.Warning;
            return;
        }

        float shake = Current == State.Warning ? Mathf.Sin(Time.time * 45f) * WarningShake : 0f;
        target.transform.position = home + new Vector3(shake, 0f, 0f);
    }
}
