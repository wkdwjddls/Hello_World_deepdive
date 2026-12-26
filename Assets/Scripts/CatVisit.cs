using System.Collections;
using UnityEngine;

/// <summary>
/// 먹이를 보고 찾아온 고양이. 탁자 뒤에서 머리를 내밀어 손님의 시선을 끌다가 다시 탁자 아래로 사라진다.
/// 잠든 손님은 고양이를 보지 못하고, 고양이가 남아 있을 때 깨어나면 그때부터 본다.
/// </summary>
public class CatVisit : MonoBehaviour
{
    private const float BobHeight = 3f;
    private const float BreathSpeed = 2.2f;

    // 고개를 갸웃하는 각도와 간격(초), 따라가는 빠르기
    private const float TiltAngle = 3.5f;
    private const float TiltSpeed = 5f;
    private static readonly Vector2 TiltInterval = new Vector2(0.9f, 2.2f);

    // 올라올 때 살짝 지나쳤다가 돌아오는 정도
    private const float Overshoot = 0.7f;

    [Header("시간 (초)")]
    [Tooltip("먹이를 쓴 뒤 고양이가 나타나기까지")]
    [SerializeField, Min(0f)] private float waitDuration = 3f;
    [Tooltip("올라오거나 내려가는 시간")]
    [SerializeField, Min(0.01f)] private float moveDuration = 0.7f;
    [Tooltip("머리를 내밀고 있는 시간")]
    [SerializeField, Min(0f)] private float stayDuration = 8f;

    [Header("모습")]
    [Tooltip("머리를 내민 자리에 두면, 시작할 때 탁자 아래로 숨는다")]
    [SerializeField] private RectTransform cat;
    [Tooltip("탁자 아래로 숨을 때 내려가는 거리")]
    [SerializeField, Min(0f)] private float hideDistance = 290f;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private GuestGaze gaze;
    [SerializeField] private GuestTalk talk;

    private Vector2 peekPosition;
    private float height;
    private bool isRising;
    private float tilt;
    private float tiltGoal;
    private float nextTilt;

    /// <summary>먹이를 쓴 뒤 고양이를 기다리는 중인지 여부.</summary>
    public bool IsWaiting { get; private set; }

    /// <summary>고양이가 탁자 위로 보이는지 여부.</summary>
    public bool IsHere { get; private set; }

    public bool IsBusy => IsWaiting || IsHere;
    public bool CanCall => !IsBusy && IsGuestReady;

    private bool IsGuestReady => display.Current != null && !judge.IsReacting;

    private void Awake()
    {
        peekPosition = cat.anchoredPosition;
        SetHeight(0f);
        judge.Judged += OnJudged;
        talk.Startled += Leave;
    }

    private void OnDestroy()
    {
        judge.Judged -= OnJudged;
        talk.Startled -= Leave;
    }

    public void Call()
    {
        IsWaiting = true;
        StartCoroutine(Visit());
    }

    private IEnumerator Visit()
    {
        yield return new WaitForSeconds(waitDuration);

        // 기다리는 사이에 손님이 바뀌었으면 새 손님이 질문할 때 나타난다.
        yield return new WaitUntil(() => IsGuestReady);
        IsWaiting = false;
        IsHere = true;
        DistractGuest();

        yield return Move(1f);
        yield return new WaitForSeconds(stayDuration);
        yield return Move(0f);

        IsHere = false;
        gaze.HasDistraction = false;
        if (gaze.Current == GuestGaze.State.Distracted)
        {
            gaze.TakeOver();
            gaze.Wake();
        }
    }

    // 숨 쉬며 오르내리고, 이따금 고개를 갸웃한다.
    private void Update()
    {
        if (!IsHere)
        {
            return;
        }

        nextTilt -= Time.deltaTime;
        if (nextTilt <= 0f)
        {
            nextTilt = Random.Range(TiltInterval.x, TiltInterval.y);
            tiltGoal = Random.Range(-1, 2) * TiltAngle;
        }
        tilt = Mathf.Lerp(tilt, tiltGoal, 1f - Mathf.Exp(-TiltSpeed * Time.deltaTime));
        cat.localRotation = Quaternion.Euler(0f, 0f, tilt * height);
        Place();
    }

    // 졸거나 자는 손님은 깨어난 뒤에, 꼭 골라야 하는 질문이 떠 있으면 고른 뒤에 고양이를 본다.
    private void DistractGuest()
    {
        gaze.HasDistraction = true;
        if (!gaze.IsDrowsy && !talk.MustChoose)
        {
            talk.Interrupt();
            gaze.Resume();
        }
    }

    private void OnJudged(bool isSuccess) => Leave();

    // 손님이 시선을 거두면 바로 내려간다. 아직 오는 중이면 그대로 온다.
    private void Leave()
    {
        if (!IsHere)
        {
            return;
        }

        StopAllCoroutines();
        gaze.HasDistraction = false;
        StartCoroutine(GoDown());
    }

    private IEnumerator GoDown()
    {
        yield return Move(0f);
        IsHere = false;
    }

    private IEnumerator Move(float goal)
    {
        isRising = goal > height;
        while (!Mathf.Approximately(height, goal))
        {
            SetHeight(Mathf.MoveTowards(height, goal, Time.deltaTime / moveDuration));
            yield return null;
        }
    }

    // 0이면 탁자 아래에 숨은 자리, 1이면 머리를 내민 자리
    private void SetHeight(float value)
    {
        height = value;
        cat.gameObject.SetActive(height > 0f);
        Place();
    }

    private void Place()
    {
        float bob = Mathf.Sin(Time.time * BreathSpeed) * BobHeight * height;
        // 기울인 만큼 내려서, 들린 쪽 모서리가 탁자 위로 드러나지 않게 한다.
        float raised = Mathf.Abs(Mathf.Sin(cat.localEulerAngles.z * Mathf.Deg2Rad)) * cat.rect.width * 0.5f;
        cat.anchoredPosition = peekPosition + new Vector2(0f, bob - raised - hideDistance * (1f - Ease(height)));
    }

    // 올라올 때는 쏙 튀어나와 살짝 지나쳤다 돌아오고, 내려갈 때는 천천히 움직이기 시작한다.
    private float Ease(float value)
    {
        if (!isRising)
        {
            return Mathf.SmoothStep(0f, 1f, value);
        }

        float left = value - 1f;
        return 1f + left * left * ((Overshoot + 1f) * left + Overshoot);
    }
}
