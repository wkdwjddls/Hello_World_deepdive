using UnityEngine;
using UnityEngine.UI;

/// <summary>탁자 위의 고양이 먹이. 손님이 어느 정도 의심하고 있을 때 누르면 잠시 뒤 고양이가 찾아온다. (CatVisit) 다 먹은 그릇은 시간이 지나면 다시 찬다.</summary>
public class CatFood : MonoBehaviour
{
    [Tooltip("의심도가 이만큼 차야 쓸 수 있다 (0.5 = 50%)")]
    [SerializeField, Range(0f, 1f)] private float requiredSuspicion = 0.5f;
    [Tooltip("다시 쓸 수 있을 때까지의 시간(초). 먹이를 쓴 순간부터 잰다")]
    [SerializeField, Min(0f)] private float cooldown = 40f;

    [Tooltip("여러 번 줘야 할 때, 한 번 먹인 뒤 다시 줄 수 있을 때까지의 시간(초)")]
    [SerializeField, Min(0f)] private float refillDuration = 1.2f;

    [Header("모습")]
    [SerializeField] private Sprite fullSprite;
    [SerializeField] private Sprite emptySprite;
    [SerializeField] private string readyHint = "클릭하면 고양이가 찾아온다";
    [SerializeField] private string waitingHint = "고양이가 오고 있다";
    [SerializeField] private string emptyHint = "그릇이 비었다";

    [SerializeField] private Color usableColor = Color.white;
    [Tooltip("의심도가 낮아 아직 쓸 수 없을 때의 색")]
    [SerializeField] private Color lockedColor = Color.gray;

    [Header("연결")]
    [SerializeField] private SuspicionBar suspicion;
    [SerializeField] private CatVisit visit;
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private DeskItemMotion motion;
    [SerializeField] private DeskTooltip tooltip;

    [Header("효과")]
    [SerializeField] private UiParticles particles;
    [Tooltip("먹이를 흔들 때 튀는 알갱이")]
    [SerializeField] private ParticleStyle crumbs;

    private float timeLeft;
    private int fedCount;

    // 고양이를 부르려면 먹이를 줘야 하는 횟수
    private static int RequiredCount => Mathf.RoundToInt(Debuffs.Amount(DebuffKind.HungryCat, 1f));

    private bool IsReady => timeLeft <= 0f && !visit.IsBusy;

    private bool IsLocked => suspicion.Value < requiredSuspicion;

    private void Awake()
    {
        button.onClick.AddListener(Use);
    }

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        button.interactable = IsReady && !IsLocked && visit.CanCall;
        icon.sprite = IsReady || visit.IsWaiting ? fullSprite : emptySprite;
        icon.color = IsReady && IsLocked ? lockedColor : usableColor;
        tooltip.Hint = IsReady ? ReadyHint() : visit.IsWaiting ? waitingHint : emptyHint;
    }

    private string ReadyHint()
    {
        if (IsLocked)
        {
            return $"의심도가 {Mathf.RoundToInt(requiredSuspicion * 100f)}% 이상일 때 쓸 수 있다";
        }
        return RequiredCount > 1 ? $"{readyHint} ({fedCount}/{RequiredCount})" : readyHint;
    }

    private void Use()
    {
        if (!IsReady || IsLocked || !visit.CanCall)
        {
            return;
        }

        motion.Hop();
        particles.Emit(icon.transform.position, crumbs);
        fedCount++;
        if (fedCount < RequiredCount)
        {
            timeLeft = refillDuration;
            return;
        }

        fedCount = 0;
        timeLeft = cooldown;
        visit.Call();
    }
}
