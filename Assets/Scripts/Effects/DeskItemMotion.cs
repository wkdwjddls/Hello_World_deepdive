using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 책상 위 물건의 움직임. 가만히 있을 때도 조금씩 움직이고 가끔 들썩이며, 마우스를 올리면 커지고 누르면 눌린다.
/// 이미 조각을 찾은 물건은 움직이지 않는다.
/// </summary>
public class DeskItemMotion : MonoBehaviour,
    IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    private enum Idle
    {
        None,
        [InspectorName("숨쉬기")] Breathe,
        [InspectorName("흔들리기")] Sway,
        [InspectorName("부글부글 떨기")] Tremble,
    }

    private const float MaxStep = 1f / 30f;
    private const float Stiffness = 380f;
    private const float Damping = 18f;
    private const float HopDuration = 0.35f;
    private const float LandingPunch = -1.4f;

    [SerializeField] private Button button;
    [Tooltip("움직일 그림. 바닥에 놓인 것처럼 보이도록 Pivot Y는 0으로 둔다")]
    [SerializeField] private RectTransform icon;
    [SerializeField] private Idle idle = Idle.None;
    [Tooltip("조각을 찾기 전에만 켜 둘 효과 (김, 빛 등)")]
    [SerializeField] private GameObject[] liveEffects;

    [Header("마우스 반응")]
    [SerializeField, Min(0f)] private float hoverScale = 1.15f;
    [SerializeField, Min(0f)] private float pressedScale = 0.95f;

    [Header("가끔 들썩이기")]
    [Tooltip("간격 (초: 최소, 최대)")]
    [SerializeField] private Vector2 hopInterval = new Vector2(4f, 10f);
    [SerializeField] private float hopHeight = 16f;

    private Vector2 home;
    private float scale = 1f;
    private float scaleVelocity;
    private float hopTime = HopDuration;
    private float nextHop;
    private float phase;
    private bool isHovered;
    private bool isPressed;

    private void Awake()
    {
        home = icon.anchoredPosition;
        phase = Random.value * 10f;
        nextHop = Random.Range(hopInterval.x, hopInterval.y);
    }

    private void OnDisable()
    {
        isHovered = false;
        isPressed = false;
    }

    /// <summary>폴짝 뛰었다가 내려앉는다. 물건을 책상에 내려놓을 때도 쓴다.</summary>
    public void Hop()
    {
        hopTime = 0f;
        nextHop = Random.Range(hopInterval.x, hopInterval.y);
    }

    public void OnPointerEnter(PointerEventData eventData) => isHovered = true;

    public void OnPointerExit(PointerEventData eventData)
    {
        isHovered = false;
        isPressed = false;
    }

    public void OnPointerDown(PointerEventData eventData) => isPressed = true;

    public void OnPointerUp(PointerEventData eventData) => isPressed = false;

    private void Update()
    {
        bool isLive = button.interactable;
        foreach (GameObject effect in liveEffects)
        {
            if (effect.activeSelf != isLive)
            {
                effect.SetActive(isLive);
            }
        }

        UpdateScale(isLive);
        float height = UpdateHop(isLive);

        float squash = 0f;
        float tilt = 0f;
        if (isLive)
        {
            float time = Time.time + phase;
            switch (idle)
            {
                case Idle.Breathe:
                    squash = Mathf.Sin(time * 2.2f) * 0.025f;
                    break;
                case Idle.Sway:
                    tilt = Mathf.Sin(time * 1.3f) * 3f;
                    break;
                case Idle.Tremble:
                    squash = Mathf.Sin(time * 17f) * 0.008f;
                    tilt = Mathf.Sin(time * 23f) * 0.6f;
                    break;
            }
        }

        icon.anchoredPosition = home + Vector2.up * height;
        icon.localScale = new Vector3(scale * (1f + squash), scale * (1f - squash), 1f);
        icon.localRotation = Quaternion.Euler(0f, 0f, tilt);
    }

    private void UpdateScale(bool isLive)
    {
        float goal = 1f;
        if (isLive && isHovered)
        {
            goal = isPressed ? pressedScale : hoverScale;
        }

        float step = Mathf.Min(Time.deltaTime, MaxStep);
        scaleVelocity += ((goal - scale) * Stiffness - scaleVelocity * Damping) * step;
        scale += scaleVelocity * step;
    }

    private float UpdateHop(bool isLive)
    {
        nextHop -= Time.deltaTime;
        if (isLive && !isHovered && nextHop <= 0f)
        {
            Hop();
        }
        if (hopTime >= HopDuration)
        {
            return 0f;
        }

        hopTime += Time.deltaTime;
        if (hopTime >= HopDuration)
        {
            scaleVelocity += LandingPunch;
            return 0f;
        }
        return Mathf.Sin(hopTime / HopDuration * Mathf.PI) * hopHeight;
    }
}
