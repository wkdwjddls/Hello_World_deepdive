using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 실타래를 보고 찾아온 고양이. 탁자 뒤에서 머리를 내밀고 앞발을 탁자에 얹어 손님의 시선을 끌다가 다시 탁자 아래로 사라진다.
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

    // 꼬리를 살랑거리는 각도와 빠르기
    private const float TailAngle = 6f;
    private const float TailSpeed = 2.1f;

    // 앞발은 탁자 뒤에서 이만큼(전체 움직임에 대한 비율) 올라온 뒤 탁자 위로 내려놓는다.
    private const float PawRiseRatio = 0.6f;
    private const float PawClearance = 6f;
    private const float PawArc = 12f;

    // 올라올 때 살짝 지나쳤다가 돌아오는 정도
    private const float Overshoot = 0.7f;

    [Header("시간 (초)")]
    [Tooltip("실타래를 쓴 뒤 고양이가 나타나기까지")]
    [SerializeField, Min(0f)] private float waitDuration = 1.5f;
    [Tooltip("올라오거나 내려가는 시간")]
    [SerializeField, Min(0.01f)] private float moveDuration = 0.7f;
    [Tooltip("머리를 내밀고 있는 시간")]
    [SerializeField, Min(0f)] private float stayDuration = 8f;

    [Header("모습")]
    [Tooltip("머리를 내민 자리에 두면, 시작할 때 탁자 아래로 숨는다")]
    [SerializeField] private RectTransform cat;
    [Tooltip("고개를 갸웃하는 부분. Pivot은 아래쪽 가운데에 둔다")]
    [SerializeField] private RectTransform body;
    [Tooltip("살랑거리는 꼬리. Pivot은 꼬리가 시작되는 곳에 둔다")]
    [SerializeField] private RectTransform tail;
    [Tooltip("탁자에 얹는 앞발. 얹은 자리에 두고, Pivot은 아래쪽 가운데에 둔다")]
    [SerializeField] private RectTransform[] paws;
    [Tooltip("앞발이 탁자 위로 올라오기 전까지 탁자 아래를 가린다. 아래쪽 변이 탁자의 끝이다")]
    [SerializeField] private RectMask2D pawMask;
    [Tooltip("탁자 아래로 숨을 때 내려가는 거리")]
    [SerializeField, Min(0f)] private float hideDistance = 290f;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private GuestGaze gaze;
    [SerializeField] private GuestTalk talk;

    private Vector2 peekPosition;
    private Vector2 bodyPosition;
    private Vector2[] pawPositions;
    private float height;
    private bool isRising;
    private float tilt;
    private float tiltGoal;
    private float nextTilt;

    /// <summary>실타래를 쓴 뒤 고양이를 기다리는 중인지 여부.</summary>
    public bool IsWaiting { get; private set; }

    /// <summary>고양이가 탁자 위로 보이는지 여부.</summary>
    public bool IsHere { get; private set; }

    public bool IsBusy => IsWaiting || IsHere;
    public bool CanCall => !IsBusy && IsGuestReady;

    private bool IsGuestReady => display.Current != null && !judge.IsReacting;

    private void Awake()
    {
        peekPosition = cat.anchoredPosition;
        bodyPosition = body.anchoredPosition;
        pawPositions = System.Array.ConvertAll(paws, paw => paw.anchoredPosition);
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

    /// <summary>머리를 다 내밀고 앞발을 얹었는지 여부.</summary>
    public bool IsSettled => IsHere && isRising && height >= 1f;

    /// <summary>손님이 없을 때 불러 본다. EndPractice()를 부를 때까지 머무른다.</summary>
    public void CallForPractice()
    {
        IsWaiting = true;
        StartCoroutine(Peek());
    }

    /// <summary>불러 본 고양이를 돌려보낸다. 아직 오는 중이면 오지 않는다.</summary>
    public void EndPractice()
    {
        if (IsWaiting)
        {
            StopAllCoroutines();
            IsWaiting = false;
        }
        Leave();
    }

    private IEnumerator Peek()
    {
        yield return new WaitForSeconds(waitDuration);
        IsWaiting = false;
        IsHere = true;
        yield return Move(1f);
    }

    private IEnumerator Visit()
    {
        // 축복을 받은 고양이는 기다리지 않고 바로 달려온다.
        if (!Blessings.Has(BlessingKind.LoyalCat))
        {
            yield return new WaitForSeconds(waitDuration);
        }

        // 기다리는 사이에 손님이 바뀌었으면 새 손님이 질문할 때 나타난다.
        yield return new WaitUntil(() => IsGuestReady);
        IsWaiting = false;
        IsHere = true;
        DistractGuest();

        yield return Move(1f);
        yield return new WaitForSeconds(stayDuration * Blessings.Amount(BlessingKind.LoyalCat, 1f));
        yield return Move(0f);

        IsHere = false;
        gaze.HasDistraction = false;
        if (gaze.Current == GuestGaze.State.Distracted)
        {
            gaze.TakeOver();
            gaze.Wake();
        }
    }

    // 숨 쉬며 오르내리고, 이따금 고개를 갸웃하고, 꼬리를 살랑거린다.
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
        body.localRotation = Quaternion.Euler(0f, 0f, tilt * height);
        tail.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * TailSpeed) * TailAngle);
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
        float raised = Mathf.Abs(Mathf.Sin(body.localEulerAngles.z * Mathf.Deg2Rad)) * body.rect.width * 0.5f;
        cat.anchoredPosition = peekPosition + new Vector2(0f, bob - hideDistance * (1f - Ease(height)));
        body.anchoredPosition = bodyPosition + Vector2.down * raised;
        PlacePaws();
    }

    // 탁자 뒤에서 올라온 앞발을 탁자 위에 얹는다. 얹은 뒤에는 몸이 움직여도 그 자리에 있다.
    private void PlacePaws()
    {
        bool isBehind = height < PawRiseRatio;
        pawMask.enabled = isBehind;
        float edge = ((RectTransform)pawMask.transform).rect.yMin;
        for (int i = 0; i < paws.Length; i++)
        {
            paws[i].gameObject.SetActive(height > 0f);
            float lifted = edge + PawClearance;
            float y;
            if (isBehind)
            {
                y = Mathf.SmoothStep(edge - paws[i].rect.height, lifted, height / PawRiseRatio);
            }
            else
            {
                float landing = (height - PawRiseRatio) / (1f - PawRiseRatio);
                y = Mathf.Lerp(lifted, pawPositions[i].y, landing * landing) + Mathf.Sin(landing * Mathf.PI) * PawArc;
            }
            paws[i].anchoredPosition = new Vector2(pawPositions[i].x, y);
        }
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
