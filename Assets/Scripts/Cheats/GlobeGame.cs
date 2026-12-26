using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 지구본 컨닝. 지구본을 드래그해 계속 돌리다 보면 뒤쪽에서 단어가 나타나 앞으로 돌아온다.
/// 돌리는 도중에 스킬 체크가 나오며, 통과해야 계속 돌릴 수 있다.
/// </summary>
public class GlobeGame : CheatGame, IPointerDownHandler, IBeginDragHandler, IDragHandler, IEndDragHandler
{
    private static readonly int RotationId = Shader.PropertyToID("_Rotation");

    // 단어가 이만큼 앞을 향하면 읽은 것으로 본다. (1이면 정면)
    private const float ReadableFacing = 0.9f;

    // 찾은 뒤 쪽지가 정면으로 돌아오는 속도 (초당 각도)
    private const float CenteringSpeed = 60f;

    // 가장 빠르게 돌 때 덜컹거리는 각도와, 바람이 날리는 간격(초)
    private const float RattleAngle = 1.6f;
    private const float WindInterval = 0.07f;

    [Tooltip("단어가 나타날 때까지 돌려야 하는 각도 (360 = 한 바퀴)")]
    [SerializeField, Min(0f)] private float requiredDegrees = 720f;
    [Tooltip("손을 뗀 뒤 회전이 느려지는 정도. 클수록 빨리 멈춘다")]
    [SerializeField, Min(0f)] private float friction = 1.2f;
    [SerializeField, Min(0f)] private float maxSpeed = 720f;
    [Tooltip("빠르게 돌 때 옆으로 날리는 바람")]
    [SerializeField] private ParticleStyle wind;
    [Tooltip("UI/Globe 셰이더를 쓰는 지구본 그림")]
    [SerializeField] private RawImage globe;
    [Tooltip("지구본에 붙어 함께 도는 쪽지")]
    [SerializeField] private CanvasGroup note;
    [SerializeField] private TMP_Text wordText;

    [Header("스킬 체크")]
    [SerializeField] private SkillCheck skillCheck;
    [Tooltip("단어가 나타날 때까지 나오는 횟수")]
    [SerializeField, Min(0)] private int checkCount = 2;
    [Tooltip("실패했을 때 다시 돌려야 하는 각도")]
    [SerializeField, Min(0f)] private float missSetback = 90f;
    [Tooltip("성공했을 때 터지는 빛")]
    [SerializeField] private ParticleStyle checkBurst;

    private Material material;
    private float rotation;
    private float speed;
    private float turned;
    private float shownSpeed;
    private float nextWind;
    private float wordAngle;
    private int passedChecks;
    private bool isWordOut;
    private bool isDragging;

    /// <summary>스킬 체크에 실패했을 때 호출된다.</summary>
    public event Action CheckMissed;

    private float NextCheckAt => requiredDegrees * (passedChecks + 1) / (checkCount + 1);
    private float Radius => globe.rectTransform.rect.width * 0.5f;

    private void Awake()
    {
        // 원본 머티리얼 파일이 바뀌지 않도록 복사해서 쓴다.
        material = new Material(globe.material);
        globe.material = material;
        skillCheck.Finished += OnCheckFinished;
        Refresh();
    }

    private void OnDestroy()
    {
        Destroy(material);
    }

    private void OnDisable()
    {
        skillCheck.Cancel();
        isDragging = false;
        speed = 0f;
        shownSpeed = 0f;
        transform.localRotation = Quaternion.identity;
    }

    protected override void OnPrepare()
    {
        rotation = 0f;
        speed = 0f;
        turned = 0f;
        passedChecks = 0;
        skillCheck.Cancel();
        isWordOut = false;
        Refresh();
    }

    protected override void OnPieceChanged() => wordText.text = Piece;

    public void OnPointerDown(PointerEventData eventData)
    {
        skillCheck.Press();
    }

    private void OnCheckFinished(bool isSuccess)
    {
        if (isSuccess)
        {
            passedChecks++;
            spring.Punch(1f);
            particles.Emit(globe.transform.position, checkBurst);
        }
        else
        {
            turned = Mathf.Max(0f, turned - missSetback);
            CheckMissed?.Invoke();
        }
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        isDragging = true;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (GameClock.IsPaused || skillCheck.IsRunning)
        {
            return;
        }

        float degrees = -DragDelta(globe.rectTransform, eventData).x / Radius * Mathf.Rad2Deg;
        speed = Mathf.Clamp(degrees / Mathf.Max(Time.deltaTime, 0.001f), -maxSpeed, maxSpeed);
        Rotate(degrees);
    }

    public void OnEndDrag(PointerEventData eventData)
    {
        isDragging = false;
    }

    private void Update()
    {
        if (IsFound)
        {
            rotation = Mathf.MoveTowardsAngle(rotation, wordAngle, CenteringSpeed * Time.deltaTime);
            Refresh();
            return;
        }
        if (isDragging)
        {
            // 누른 채 멈춰 있으면 손을 떼도 돌지 않게 한다.
            speed = Mathf.MoveTowards(speed, 0f, maxSpeed * 4f * Time.deltaTime);
            return;
        }

        speed *= Mathf.Exp(-friction * Time.deltaTime);
        Rotate(speed * Time.deltaTime);
    }

    // 빠르게 돌수록 받침대가 덜컹거리고 바람이 인다.
    private void LateUpdate()
    {
        float ratio = IsFound ? 0f : Mathf.Abs(speed) / maxSpeed;
        shownSpeed = Mathf.MoveTowards(shownSpeed, ratio, Time.deltaTime * 4f);
        transform.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(Time.time * 38f) * RattleAngle * shownSpeed);

        nextWind -= Time.deltaTime;
        if (shownSpeed > 0.4f && nextWind <= 0f)
        {
            nextWind = WindInterval;
            Vector2 rim = UnityEngine.Random.insideUnitCircle.normalized * Radius;
            particles.Emit(globe.transform.TransformPoint(rim), wind);
        }
    }

    private void Rotate(float degrees)
    {
        // 다 찾은 뒤에는 쪽지를 읽을 수 있게 더 돌지 않는다.
        if (IsFound || skillCheck.IsRunning)
        {
            return;
        }

        rotation += degrees;
        turned += Mathf.Abs(degrees);
        if (passedChecks < checkCount && turned >= NextCheckAt)
        {
            turned = NextCheckAt;
            speed = 0f;
            skillCheck.Begin();
        }
        if (!isWordOut && turned >= requiredDegrees)
        {
            isWordOut = true;
            wordAngle = rotation + 180f;
        }
        Refresh();
        if (isWordOut && WordFacing() >= ReadableFacing)
        {
            Complete();
        }
    }

    private float WordFacing()
    {
        return Mathf.Cos((wordAngle - rotation) * Mathf.Deg2Rad);
    }

    private void Refresh()
    {
        if (material != null)
        {
            material.SetFloat(RotationId, rotation / 360f);
        }

        float facing = isWordOut ? WordFacing() : -1f;
        note.gameObject.SetActive(facing > 0f);
        if (facing > 0f)
        {
            float side = Mathf.Sin((wordAngle - rotation) * Mathf.Deg2Rad);
            var rect = (RectTransform)note.transform;
            rect.anchoredPosition = new Vector2(side * Radius, 0f);
            rect.localScale = new Vector3(facing, 1f, 1f);
            note.alpha = facing;
        }
    }
}
