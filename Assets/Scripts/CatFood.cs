using UnityEngine;
using UnityEngine.UI;

/// <summary>탁자 위의 실타래. 손님이 어느 정도 의심하고 있을 때 누르면 잠시 뒤 고양이가 찾아온다. (CatVisit) 고양이가 가지고 놀던 실타래는 시간이 지나면 다시 쓸 수 있다.</summary>
public class CatFood : MonoBehaviour
{
    [Tooltip("의심도가 이만큼 차야 쓸 수 있다 (0.5 = 50%)")]
    [SerializeField, Range(0f, 1f)] private float requiredSuspicion = 0.5f;
    [Tooltip("다시 쓸 수 있을 때까지의 시간(초). 실타래를 쓴 순간부터 잰다")]
    [SerializeField, Min(0f)] private float cooldown = 40f;

    [Header("모습")]
    [SerializeField] private string readyHint = "클릭하면 고양이가 찾아온다";
    [SerializeField] private string waitingHint = "고양이가 오고 있다";
    [SerializeField] private string emptyHint = "고양이가 가지고 놀았다";

    [SerializeField] private Color usableColor = Color.white;
    [Tooltip("의심도가 낮아 아직 쓸 수 없을 때의 색")]
    [SerializeField] private Color lockedColor = Color.gray;
    [Tooltip("고양이가 다녀가 다시 쓸 수 있을 때까지의 색")]
    [SerializeField] private Color usedColor = new Color(1f, 1f, 1f, 0.35f);

    [Header("연결")]
    [SerializeField] private SuspicionBar suspicion;
    [SerializeField] private CatVisit visit;
    [SerializeField] private Button button;
    [SerializeField] private Image icon;
    [SerializeField] private DeskItemMotion motion;
    [SerializeField] private DeskTooltip tooltip;

    [Header("효과")]
    [SerializeField] private UiParticles particles;
    [Tooltip("실타래를 굴릴 때 튀는 실오라기")]
    [SerializeField] private ParticleStyle crumbs;

    private float timeLeft;

    private bool IsReady => timeLeft <= 0f && !visit.IsBusy;

    private bool IsLocked => !IsPracticing && suspicion.Value < requiredSuspicion;

    private bool CanUse => IsReady && !IsLocked && (IsPracticing || visit.CanCall);

    /// <summary>손님이 없고 의심도가 낮아도 한 번 눌러 볼 수 있는지 여부. 누르면 꺼진다.</summary>
    public bool IsPracticing { get; set; }

    /// <summary>실타래를 보고 찾아오는 고양이.</summary>
    public CatVisit Visitor => visit;

    private void Awake()
    {
        readyHint = SageTutorialLines.Read("CatFood", "readyHint", readyHint);
        waitingHint = SageTutorialLines.Read("CatFood", "waitingHint", waitingHint);
        emptyHint = SageTutorialLines.Read("CatFood", "emptyHint", emptyHint);
        lockedLine = SageTutorialLines.Read("CatFood", "locked", "의심도 {0}%부터 쓸 수 있겠어.");
        button.onClick.AddListener(Use);
    }

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        button.interactable = CanUse;
        icon.color = !IsReady && !visit.IsWaiting ? usedColor : IsReady && IsLocked ? lockedColor : usableColor;
        tooltip.Hint = IsReady ? ReadyHint() : visit.IsWaiting ? waitingHint : emptyHint;
    }

    private string lockedLine;

    private string ReadyHint()
    {
        if (IsLocked)
        {
            return lockedLine.Replace("{0}", Mathf.RoundToInt(requiredSuspicion * 100f).ToString());
        }
        return readyHint;
    }

    private void Use()
    {
        if (!CanUse)
        {
            return;
        }

        motion.Hop();
        particles.Emit(icon.transform.position, crumbs);
        if (IsPracticing)
        {
            // 첫 손님에게 쓸 수 있도록 기다리는 시간은 두지 않는다.
            IsPracticing = false;
            visit.CallForPractice();
            return;
        }
        timeLeft = cooldown;
        visit.Call();
    }
}
