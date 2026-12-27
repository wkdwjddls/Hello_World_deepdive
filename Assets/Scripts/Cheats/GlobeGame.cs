using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// 지구본 컨닝. 한 번 드래그해 돌리면 스스로 계속 돈다. 도는 동안 나오는 스킬 체크를 정해진 횟수만큼 맞히면(놓치거나 틀려도 이어진다)
/// 느려지면서 뒤쪽에서 단어가 나타나 앞으로 돌아온다.
/// </summary>
public class GlobeGame : CheatGame, IPointerDownHandler, IBeginDragHandler, IDragHandler
{
    private static readonly int RotationId = Shader.PropertyToID("_Rotation");

    // 단어가 이만큼 앞을 향하면 읽은 것으로 본다. (1이면 정면)
    private const float ReadableFacing = 0.9f;

    // 찾은 뒤 단어가 정면으로 돌아오는 속도 (초당 각도)
    private const float CenteringSpeed = 60f;

    // 가장 빠르게 돌 때 덜컹거리는 각도와, 바람이 날리는 간격(초)
    private const float RattleAngle = 0.8f;
    private const float WindInterval = 0.07f;

    // 돌리는 방향을 알려 주는 안내가 흔들리는 너비와 빠르기
    private const float HintSway = 26f;
    private const float HintSpeed = 3.2f;

    // 스킬 체크의 고리까지 담는 크기
    private const float RingRadius = 290f;

    // 멈춘 그림이 도는 지구본으로 바뀔 때까지 돌리는 각도
    private const float StillDegrees = 12f;

    // 이만큼(도) 끌면 스스로 돌기 시작한다.
    private const float StartDegrees = 25f;

    [Tooltip("스스로 도는 속도 (초당 각도, 360 = 1초에 한 바퀴)")]
    [SerializeField, Min(1f)] private float spinSpeed = 864f;
    [Tooltip("단어가 앞으로 돌아올 때의 속도 (초당 각도)")]
    [SerializeField, Min(1f)] private float revealSpeed = 270f;
    [Tooltip("빨라지거나 느려지는 정도 (초당 속도의 변화)")]
    [SerializeField, Min(1f)] private float acceleration = 2400f;
    [Tooltip("빠르게 돌 때 옆으로 날리는 바람")]
    [SerializeField] private ParticleStyle wind;
    [Tooltip("UI/Globe 셰이더를 쓰는 지구본 그림")]
    [SerializeField] private RawImage globe;
    [Tooltip("멈춰 있을 때의 지구본 그림. 돌리기 시작하면 도는 지구본으로 바뀐다")]
    [SerializeField] private Image still;
    [Tooltip("지구본에 새겨져 함께 도는 단어")]
    [SerializeField] private TMP_Text wordText;
    [Tooltip("단어를 한 글자씩 지구본의 둥근 면에 놓는다")]
    [SerializeField] private LooseLetters letters;

    [Header("스킬 체크")]
    [SerializeField] private SkillCheck skillCheck;
    [Tooltip("단어가 나타날 때까지 맞혀야 하는 횟수")]
    [SerializeField, Min(0)] private int checkCount = 3;
    [Tooltip("돌기 시작한 뒤 첫 스킬 체크가 나오기까지의 시간(초). 성공하면 다음 것은 바로 이어서 나온다")]
    [SerializeField, Min(0f)] private float checkInterval = 1f;
    [Tooltip("성공했을 때 터지는 빛")]
    [SerializeField] private ParticleStyle checkBurst;
    [Tooltip("맞힌 횟수를 보여주는 구슬. 맞힐 때마다 하나씩 켜진다")]
    [SerializeField] private Image[] checkMarks;
    [SerializeField] private Sprite passedSprite;
    [SerializeField] private Sprite waitingSprite;

    [Header("안내와 소리")]
    [Tooltip("아직 돌리지 않았을 때 좌우로 흔들리며 돌리는 방향을 알려 준다")]
    [SerializeField] private RectTransform dragHint;
    [SerializeField] private LoopSound spinSound;
    [Tooltip("스킬 체크를 맞힌 소리. 맞힐수록 높아진다")]
    [SerializeField] private AudioClip hitSound;
    [SerializeField] private AudioClip missSound;

    [Header("튜토리얼 안내")]
    [SerializeField] private string spinGuide = "지구본을 누른 채 옆으로 끌어 돌리세요";
    [SerializeField] private string pressGuide = "바늘이 붉은 칸에 있을 때 클릭!";

    private Material material;
    private float rotation;
    private float speed;
    private float dragged;
    private float nextCheck;
    // 도는 방향 (1 또는 -1). 돌고 있지 않으면 0.
    private float direction;
    private float shownSpeed;
    private float nextWind;
    private float wordAngle;
    private int passedChecks;
    private bool isWordOut;

    protected override int Goal => checkCount;

    // 스킬 체크를 다 맞히면 단어가 돌아오기만 기다리면 된다.
    public override bool NeedsSlowTime => base.NeedsSlowTime && passedChecks < checkCount;

    public override TutorialStep? Step
    {
        get
        {
            if (IsFound || passedChecks >= checkCount)
            {
                return null;
            }
            Vector3 center = globe.transform.position;
            if (!IsSpinning)
            {
                return TutorialStep.Circle(0, spinGuide, center, Radius + 20f, 0.3f);
            }
            return skillCheck.IsRunning && skillCheck.IsInZone
                ? TutorialStep.Circle(1 + passedChecks, $"{pressGuide} ({passedChecks + 1}/{checkCount})", center, RingRadius, 0.15f)
                : null;
        }
    }

    private bool IsSpinning => direction != 0f;
    private float Radius => globe.rectTransform.rect.width * 0.5f;

    private void Awake()
    {
        // 원본 머티리얼 파일이 바뀌지 않도록 복사해서 쓴다.
        material = new Material(globe.material);
        globe.material = material;
        skillCheck.Passed += OnCheckPassed;
        skillCheck.Missed += OnCheckMissed;
        Refresh();
    }

    private void OnDestroy()
    {
        Destroy(material);
    }

    private void OnDisable()
    {
        skillCheck.Cancel();
        Stop();
        shownSpeed = 0f;
        transform.localRotation = Quaternion.identity;
    }

    protected override void OnPrepare()
    {
        spinGuide = SageTutorialLines.Read("GlobeGame", "spinGuide", spinGuide);
        pressGuide = SageTutorialLines.Read("GlobeGame", "pressGuide", pressGuide);
        rotation = 0f;
        Stop();
        passedChecks = 0;
        RefreshMarks();
        skillCheck.Cancel();
        isWordOut = false;
        Refresh();
    }

    protected override void OnPieceChanged() => wordText.text = Piece;

    private void Stop()
    {
        direction = 0f;
        speed = 0f;
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (IsLeft(eventData))
        {
            skillCheck.Press();
        }
    }

    private void OnCheckPassed()
    {
        passedChecks++;
        RefreshMarks();
        checkMarks[Mathf.Min(passedChecks, checkMarks.Length) - 1].GetComponent<UiSpring>().Punch(8f);
        PlaySound(hitSound, 1f + 0.15f * (passedChecks - 1));
        spring.Punch(1f);
        particles.Emit(globe.transform.position, checkBurst);
        if (passedChecks < checkCount)
        {
            skillCheck.Continue();
        }
    }

    private void OnCheckMissed()
    {
        Slip(SageAudio.Clip("wrong_skill_check_globe", missSound));
    }

    public void OnBeginDrag(PointerEventData eventData)
    {
        dragged = 0f;
    }

    public void OnDrag(PointerEventData eventData)
    {
        if (!IsLeft(eventData) || GameClock.IsPaused || IsFound || IsSpinning)
        {
            return;
        }

        float degrees = -DragDelta(globe.rectTransform, eventData).x / Radius * Mathf.Rad2Deg;
        dragged += degrees;
        Rotate(degrees);
        if (Mathf.Abs(dragged) >= StartDegrees)
        {
            direction = Mathf.Sign(dragged);
            nextCheck = checkInterval;
        }
    }

    private void RefreshMarks()
    {
        for (int i = 0; i < checkMarks.Length; i++)
        {
            checkMarks[i].gameObject.SetActive(i < checkCount);
            checkMarks[i].sprite = i < passedChecks ? passedSprite : waitingSprite;
        }
    }

    private void Update()
    {
        // 튜토리얼에서는 안내가 같은 말을 한다.
        dragHint.gameObject.SetActive(!IsSpinning && !IsFound && !IsLearning);
        dragHint.anchoredPosition = new Vector2(Mathf.Sin(Time.time * HintSpeed) * HintSway, dragHint.anchoredPosition.y);
        if (IsFound)
        {
            rotation = Mathf.MoveTowardsAngle(rotation, wordAngle, CenteringSpeed * Time.deltaTime);
            Refresh();
            return;
        }
        if (!IsSpinning)
        {
            return;
        }

        bool isPassed = passedChecks >= checkCount;
        speed = Mathf.MoveTowards(speed, isPassed ? revealSpeed : spinSpeed, acceleration * Time.deltaTime);
        if (isPassed)
        {
            RevealWord();
        }
        else if (!skillCheck.IsRunning)
        {
            UpdateNextCheck();
        }
        Rotate(direction * speed * Time.deltaTime);
    }

    private void UpdateNextCheck()
    {
        nextCheck -= Time.deltaTime;
        if (nextCheck <= 0f)
        {
            skillCheck.Begin(Stage);
        }
    }

    // 충분히 느려지면 보이지 않는 뒤쪽에 단어를 놓는다.
    private void RevealWord()
    {
        if (!isWordOut && speed <= revealSpeed)
        {
            isWordOut = true;
            wordAngle = rotation + 180f;
        }
    }

    // 빠르게 돌수록 받침대가 덜컹거리고 바람이 인다.
    private void LateUpdate()
    {
        float ratio = IsFound ? 0f : speed / spinSpeed;
        shownSpeed = Mathf.MoveTowards(shownSpeed, ratio, Time.deltaTime * 4f);
        // 튜토리얼에서 시간이 멈춘 동안에는 도는 소리도 멈춘다.
        spinSound.Level = Time.timeScale > 0f ? shownSpeed : 0f;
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
        rotation += degrees;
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

        Color color = still.color;
        color.a = 1f - Mathf.Clamp01(Mathf.Abs(rotation) / StillDegrees);
        still.color = color;

        wordText.gameObject.SetActive(isWordOut);
        letters.Turn = (wordAngle - rotation) * Mathf.Deg2Rad;
    }
}
