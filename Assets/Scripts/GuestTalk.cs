using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>
/// 말 걸기. 손님의 사연에 맞는 질문을 고르면 손님이 이야기에 빠져들어 한동안 현자를 덜 본다.
/// 지구본이나 수정구를 다루다 실수하면 손님이 바로 돌아보며 의심한다. 오래 말을 걸지 않으면 의심도가 오르다가,
/// 침묵이 아주 길어지면 크게 의심받으며 강제로 말을 걸게 된다.
/// </summary>
public class GuestTalk : MonoBehaviour
{
    /// <summary>손님이 털어놓는 동안의 상태. 한숨과 생각 중에는 현자를 보지 않는다.</summary>
    public enum Phase
    {
        None,
        Sigh,
        Thinking,
        Idle,
    }

    [Header("의심도 (0.1 = 10%)")]
    [Tooltip("올바른 질문을 했을 때 줄어드는 양")]
    [SerializeField, Range(0f, 1f)] private float rightRelief = 0.3f;
    [Tooltip("지구본의 초록 칸 밖을 누르거나, 수정구에서 틀린 키를 누르거나, 가짜 불씨를 받았을 때 늘어나는 양")]
    [SerializeField, Range(0f, 1f)] private float missPenalty = 0.2f;

    [Header("침묵")]
    [Tooltip("이만큼(초) 말을 걸지 않으면 의심도가 오르기 시작한다")]
    [SerializeField, Min(0f)] private float silenceLimit = 20f;
    [Tooltip("침묵이 길어진 뒤 1초에 늘어나는 의심도")]
    [SerializeField, Range(0f, 1f)] private float silencePerSecond = 0.02f;

    [Tooltip("이만큼(초) 말을 걸지 않으면 강제로 말을 걸게 된다")]
    [SerializeField, Min(0f)] private float forcedTalkLimit = 40f;
    [Tooltip("그때 의심도가 여기까지 찬다. 이미 더 높으면 그대로 둔다 (0.5 = 50%)")]
    [SerializeField, Range(0f, 1f)] private float forcedTalkSuspicion = 0.5f;

    [Header("털어놓는 동안의 시간 (초)")]
    [SerializeField, Min(0f)] private float sighDuration = 3f;
    [SerializeField, Min(0f)] private float thinkDuration = 3f;
    [Tooltip("평소 모습(의심도가 높으면 의심하는 모습)으로 현자를 보는 시간")]
    [SerializeField, Min(0f)] private float idleDuration = 1.5f;
    [Tooltip("엉뚱한 질문에 반응하는 시간")]
    [SerializeField, Min(0f)] private float reactionDuration = 2f;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private GuestGaze gaze;
    [SerializeField] private CheatDesk desk;
    [SerializeField] private SuspicionBar suspicion;
    [SerializeField] private GlobeGame globe;
    [SerializeField] private CrystalBallGame crystalBall;
    [SerializeField] private CandleGame candles;
    [SerializeField] private TalkMenu menu;

    private readonly List<string> questions = new List<string>();
    private Target target;
    private int topicIndex;
    private float silence;
    private bool isTalking;
    private bool warned;
    private float warningLeft;

    private void ResetSilence()
    {
        silence = 0f;
        warned = false;
    }

    /// <summary>지금 털어놓고 있는 상태. 털어놓는 중이 아니면 None.</summary>
    public Phase Current { get; private set; }

    /// <summary>침묵이 너무 길어 의심받고 있는지 여부.</summary>
    public bool IsSilent => silence >= silenceLimit * Patience && CanTalk && !display.IsTutorial;

    /// <summary>질문을 고르거나 이야기를 듣는 중인지 여부.</summary>
    public bool IsBusy => isTalking || menu.IsOpen;

    /// <summary>질문 선택지가 떠 있는지 여부.</summary>
    public bool IsChoosing => menu.IsOpen;

    /// <summary>강제로 말을 거는 중이라 꼭 질문을 골라야 하는지 여부.</summary>
    public bool MustChoose => menu.IsForced;

    public float SilencePerSecond => silencePerSecond;

    /// <summary>질문을 골랐을 때 호출된다. 올바른 질문이면 true를 전달한다.</summary>
    public event Action<bool> Asked;

    /// <summary>컨닝 중의 실수나 긴 침묵으로 손님을 놀라게 했을 때 호출된다.</summary>
    public event Action Startled;

    // 축복을 받으면 손님이 침묵을 더 오래 참는다.
    private static float Patience => Blessings.Amount(BlessingKind.Patient, 1f);
    private bool HasTopic => target != null && target.Topics.Count > 0;
    /// <summary>지금 말을 걸 수 있는지 여부. 이 동안 말을 걸지 않으면 침묵이 길어진다.</summary>
    public bool CanTalk => HasTopic && !isTalking && !menu.IsOpen && !judge.IsReacting && !gaze.IsOccupied;
    private TalkTopic Topic => target.Topics[topicIndex];

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        judge.Judged += OnJudged;
        globe.Slipped += OnSlipped;
        crystalBall.Slipped += OnSlipped;
        candles.Slipped += OnSlipped;
        menu.TalkClicked += OnTalkClicked;
        menu.Chosen += OnChosen;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        judge.Judged -= OnJudged;
        globe.Slipped -= OnSlipped;
        crystalBall.Slipped -= OnSlipped;
        candles.Slipped -= OnSlipped;
        menu.TalkClicked -= OnTalkClicked;
        menu.Chosen -= OnChosen;
    }

    private void Update()
    {
        if (warningLeft > 0f)
        {
            warningLeft -= Time.deltaTime;
            if (warningLeft <= 0f && !isTalking && !judge.IsReacting)
                display.Say(null);
        }
        // 튜토리얼 손님은 아무리 조용해도 기다려 준다.
        if (CanTalk && !display.IsTutorial)
        {
            silence += Time.deltaTime;
            if (silence >= forcedTalkLimit * Patience && !desk.IsRevealing)
            {
                BreakSilence();
            }
            else if (!warned && IsSilent)
            {
                warned = true;
                warningLeft = 4f;
                display.Say(string.IsNullOrWhiteSpace(target.SilenceLine)
                    ? "현자님… 제 말 듣고 계신가요?" : target.SilenceLine);
            }
        }
        menu.SetButton(CanTalk, IsSilent);
    }

    private void OnTargetChanged(Target newTarget)
    {
        StopTalking();
        target = newTarget;
        topicIndex = 0;
        ResetSilence();
    }

    private void OnJudged(bool isSuccess)
    {
        StopTalking();
    }

    /// <summary>
    /// 대화 중이면 해당 말풍선도 함께 닫는다. 시선도 멈추므로, 부른 쪽에서 다음 시선을 정해야 한다.
    /// </summary>
    public void Interrupt()
    {
        if ((isTalking || warningLeft > 0f) && !judge.IsReacting)
        {
            display.Say(null);
        }
        StopTalking();
        gaze.TakeOver();
    }

    private void StopTalking()
    {
        display.HideSage();
        warningLeft = 0f;
        StopAllCoroutines();
        menu.Hide();
        isTalking = false;
        Current = Phase.None;
    }

    private void OnTalkClicked()
    {
        if (CanTalk)
        {
            ShowQuestions(TalkReason.Clicked);
        }
    }

    private void ShowQuestions(TalkReason reason)
    {
        // 올바른 질문의 자리를 외울 수 없도록 매번 섞는다.
        questions.Clear();
        questions.AddRange(Topic.Mistakes.Select(mistake => mistake.question)
            .Append(Topic.RightQuestion)
            .OrderBy(_ => UnityEngine.Random.value));
        menu.Show(questions, reason);
    }

    // 하던 이야기나 딴짓을 멈추고 돌아보며 의심한다. 자고 있는 손님은 알아채지 못한다.
    private void OnSlipped()
    {
        if (target == null || judge.IsReacting || gaze.Current == GuestGaze.State.Sleeping)
        {
            return;
        }

        suspicion.Add(missPenalty * Blessings.Amount(BlessingKind.SoftSlip, 1f));
        Interrupt();
        Startled?.Invoke();
        gaze.Resume();
    }

    private void BreakSilence()
    {
        ResetSilence();
        suspicion.RaiseTo(forcedTalkSuspicion);
        ForceTalk();
    }

    // 하던 일을 멈추고, 손님이 보는 앞에서 질문을 골라야 한다.
    private void ForceTalk()
    {
        Interrupt();
        desk.PutDown();
        Startled?.Invoke();
        StartCoroutine(gaze.FaceFront());
        ShowQuestions(TalkReason.Silence);
    }

    private void OnChosen(int index)
    {
        // 닫힌 선택지에서 늦게 들어온 입력은 다음 화제에 적용하지 않는다.
        if (!menu.IsOpen || isTalking || judge.IsReacting || !HasTopic ||
            index < 0 || index >= questions.Count)
        {
            return;
        }

        StopTalking();
        isTalking = true;
        gaze.TakeOver();

        TalkTopic.Mistake mistake = Topic.Mistakes.FirstOrDefault(each => each.question == questions[index]);
        if (mistake != null)
        {
            StartCoroutine(React(mistake.reaction));
            Asked?.Invoke(false);
            return;
        }

        suspicion.Add(-rightRelief);
        ResetSilence();
        var lines = Topic.Confession;
        topicIndex = (topicIndex + 1) % target.Topics.Count;
        StartCoroutine(Confess(lines));
        Asked?.Invoke(true);
    }

    private IEnumerator React(string reaction)
    {
        display.Say(reaction);
        yield return gaze.FaceFront();
        yield return new WaitForSeconds(reactionDuration);
        Finish();
    }

    // 한숨, 생각, 평소 모습을 한 줄씩 돌아가며 말한다.
    private IEnumerator Confess(IReadOnlyList<string> lines)
    {
        for (int i = 0; i < lines.Count; i++)
        {
            switch (i % 3)
            {
                case 0:
                    display.Say(lines[i]);
                    Current = Phase.Sigh;
                    yield return gaze.LookAway();
                    yield return new WaitForSeconds(sighDuration);
                    break;
                case 1:
                    display.Say(lines[i]);
                    Current = Phase.Thinking;
                    yield return new WaitForSeconds(thinkDuration);
                    break;
                default:
                    yield return gaze.LookBack();
                    display.Say(lines[i]);
                    Current = Phase.Idle;
                    yield return gaze.Look(idleDuration);
                    break;
            }
        }
        ResetSilence();
        Finish();
    }

    private void Finish()
    {
        isTalking = false;
        Current = Phase.None;
        display.Say(null);
        gaze.Resume();
    }
}


