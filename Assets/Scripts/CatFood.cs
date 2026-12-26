using UnityEngine;
using UnityEngine.UI;

/// <summary>탁자 위의 고양이 먹이. 누르면 잠시 뒤 고양이가 찾아온다. (CatVisit) 다 먹은 그릇은 시간이 지나면 다시 찬다.</summary>
public class CatFood : MonoBehaviour
{
    [Tooltip("다시 쓸 수 있을 때까지의 시간(초). 먹이를 쓴 순간부터 잰다")]
    [SerializeField, Min(0f)] private float cooldown = 40f;

    [Header("모습")]
    [SerializeField] private Sprite fullSprite;
    [SerializeField] private Sprite emptySprite;
    [SerializeField] private string readyHint = "클릭하면 고양이가 찾아온다";
    [SerializeField] private string waitingHint = "고양이가 오고 있다";
    [SerializeField] private string emptyHint = "그릇이 비었다";

    [Header("연결")]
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

    private bool IsReady => timeLeft <= 0f && !visit.IsBusy;

    private void Awake()
    {
        button.onClick.AddListener(Use);
    }

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        button.interactable = IsReady && visit.CanCall;
        icon.sprite = IsReady || visit.IsWaiting ? fullSprite : emptySprite;
        tooltip.Hint = IsReady ? readyHint : visit.IsWaiting ? waitingHint : emptyHint;
    }

    private void Use()
    {
        if (!IsReady || !visit.CanCall)
        {
            return;
        }

        timeLeft = cooldown;
        motion.Hop();
        particles.Emit(icon.transform.position, crumbs);
        visit.Call();
    }
}
