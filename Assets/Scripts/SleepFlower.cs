using System;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 탁자 위의 수면초. 활짝 피었을 때 누르면 꽃잎이 지며 손님을 재운다. (GuestSleep)
/// 낙화와 꽃봉오리를 거쳐 다시 피며, 손님이 바뀌어도 이어서 자란다. 축복을 받으면 더 빨리 자라고, 새 손님이 올 때마다 활짝 핀다.
/// </summary>
public class SleepFlower : MonoBehaviour
{
    public enum State
    {
        Bloom,
        Withered,
        Bud,
    }

    /// <summary>한 상태의 그림과 설명.</summary>
    [Serializable]
    private class Look
    {
        public Sprite sprite;
        [Tooltip("마우스를 올렸을 때 이름 아래에 보여줄 말")]
        public string hint;
    }

    [Header("재사용 대기시간 (초). 둘을 더한 만큼 기다린다")]
    [SerializeField, Min(0f)] private float witheredDuration = 55f;
    [SerializeField, Min(0f)] private float budDuration = 5f;

    [Header("모습")]
    [SerializeField] private Look bloom;
    [SerializeField] private Look withered;
    [SerializeField] private Look bud;

    [Header("연결")]
    [SerializeField] private TargetDisplay display;
    [SerializeField] private GuestSleep sleep;
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private DeskItemMotion motion;
    [SerializeField] private DeskTooltip tooltip;

    [Header("효과")]
    [SerializeField] private UiParticles particles;
    [Tooltip("꽃송이가 있는 곳")]
    [SerializeField] private Transform blossom;
    [SerializeField] private ParticleStyle petals;
    [SerializeField] private ParticleStyle pollen;
    [Tooltip("다시 활짝 필 때")]
    [SerializeField] private ParticleStyle bloomBurst;

    private float timeLeft;

    public State Current { get; private set; }

    private void Awake()
    {
        bloom.hint = SageTutorialLines.Read("SleepFlower", "bloom", bloom.hint);
        withered.hint = SageTutorialLines.Read("SleepFlower", "withered", withered.hint);
        bud.hint = SageTutorialLines.Read("SleepFlower", "bud", bud.hint);
        button.onClick.AddListener(Use);
        display.TargetChanged += OnTargetChanged;
        Refresh();
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
    }

    private void Update()
    {
        if (Current != State.Bloom)
        {
            timeLeft -= Time.deltaTime * Blessings.Amount(BlessingKind.FastFlower, 1f);
            if (timeLeft <= 0f)
            {
                Grow();
            }
        }
        button.interactable = Current == State.Bloom && sleep.CanSleep;
    }

    private void OnTargetChanged(Target target)
    {
        if (target != null && Current != State.Bloom && Blessings.Has(BlessingKind.FastFlower))
        {
            Bloom();
        }
    }

    private void Use()
    {
        if (Current != State.Bloom || !sleep.CanSleep)
        {
            return;
        }

        SetState(State.Withered, witheredDuration);
        particles.Emit(blossom.position, petals);
        particles.Emit(blossom.position, pollen);
        sleep.FallAsleep();
    }

    private void Grow()
    {
        if (Current == State.Withered)
        {
            SetState(State.Bud, budDuration);
            return;
        }

        Bloom();
    }

    private void Bloom()
    {
        SetState(State.Bloom, 0f);
        particles.Emit(blossom.position, bloomBurst);
    }

    private void SetState(State state, float duration)
    {
        Current = state;
        timeLeft = duration;
        Refresh();
        motion.Hop();
    }

    private void Refresh()
    {
        Look look = CurrentLook();
        icon.sprite = look.sprite;
        tooltip.Hint = look.hint;
    }

    private Look CurrentLook() => Current switch
    {
        State.Withered => withered,
        State.Bud => bud,
        _ => bloom,
    };
}
