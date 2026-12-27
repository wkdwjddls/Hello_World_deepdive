using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 현자가 몰래 답을 훔쳐보는 컨닝 미니게임의 공통 부분. 새 컨닝은 이 클래스를 상속하고, 조각을 찾은 순간 Complete()를 호출한다. 조각이 더 남아 있으면 Collect()를 쓴다.
/// 물건이 눈앞에 없는 동안에는 꺼져 있으므로 OnPrepare()에서 코루틴을 시작하지 않는다.
/// </summary>
public abstract class CheatGame : MonoBehaviour
{
    /// <summary>마지막 단계.</summary>
    public const int LastStage = 5;

    [Tooltip("책상 위 물건에 마우스를 올렸을 때 보여줄 이름")]
    [SerializeField] private string title;
    [Tooltip("1단계부터 차례로, 이름 아래에 보여줄 조작 방법. 물건을 집었을 때도 잠시 보인다. {0}에는 성공해야 하는 횟수가 들어간다")]
    [SerializeField] private string[] stageHints;
    [Tooltip("여기서 얻은 조각의 방울에 감도는 색. 알파가 클수록 짙다")]
    [SerializeField] private Color bubbleTint = new Color(1f, 1f, 1f, 0f);

    [Header("첫 플레이 튜토리얼")]
    [Tooltip("튜토리얼 동안 시간이 흐르는 빠르기 (1 = 원래 빠르기, 0.3 = 30%)")]
    [SerializeField, Range(0.05f, 1f)] private float tutorialSpeed = 0.3f;

    [Header("효과")]
    [SerializeField] protected UiParticles particles;
    [Tooltip("건드렸을 때 튕기는 부분")]
    [SerializeField] protected UiSpring spring;
    [Tooltip("조각을 찾았을 때 터지는 빛")]
    [SerializeField] private ParticleStyle foundBurst;
    [Tooltip("조각을 찾았을 때 퍼지는 고리")]
    [SerializeField] private UiRipple foundRipple;

    [Header("소리")]
    [Tooltip("소리를 낼 곳. 물건을 내려놓아도 소리가 끊기지 않도록 항상 켜져 있는 것을 쓴다")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("조각을 다 찾았을 때 나는 소리 (없어도 된다)")]
    [SerializeField] private AudioClip foundSound;

    public string Title => title;
    public string Hint => string.Format(stageHints[Mathf.Min(Stage, stageHints.Length) - 1], Goal);
    public Color BubbleTint => bubbleTint;

    /// <summary>다음에 얻을 문장 조각. 조각을 모두 모아 더 얻을 것이 없으면 null.</summary>
    public string Piece { get; private set; }

    protected bool HasPiece => Piece != null;

    public bool IsFound { get; private set; }

    /// <summary>지금 단계 (1부터). 다 풀 때마다 다음 손님부터 한 단계씩 올라간다.</summary>
    public int Stage { get; private set; } = 1;

    /// <summary>이번 단계에서 성공해야 하는 횟수.</summary>
    protected virtual int Goal => 1;

    /// <summary>아직 답을 찾는 중인지 여부. 손님이 보면 의심한다.</summary>
    public virtual bool IsPlaying => !IsFound;

    /// <summary>손님이 보는 앞에서 하고 있어도 의심받지 않는지 여부. 대신 조각을 얻는 순간을 들키면 의심받는다.</summary>
    public virtual bool IsHarmless => false;

    /// <summary>튜토리얼로 진행하는지 여부. 이때는 실수해도 의심받지 않는다.</summary>
    public bool IsLearning { get; set; }

    public float TutorialSpeed => tutorialSpeed;

    /// <summary>튜토리얼에서 시간을 늦출 때인지 여부. 다 풀고 나서 보기만 하는 연출은 늦추지 않는다.</summary>
    public virtual bool NeedsSlowTime => IsPlaying;

    /// <summary>튜토리얼에서 플레이어가 지금 해야 할 행동. 기다리면 되는 때에는 null.</summary>
    public abstract TutorialStep? Step { get; }

    /// <summary>조각을 찾을 때마다 호출된다.</summary>
    public event Action<CheatGame> Found;

    /// <summary>실수해서 손님의 의심을 살 때 호출된다.</summary>
    public event Action Slipped;

    /// <summary>새 질문에 맞춰 조각을 숨기고 처음 상태로 되돌린다. 지난번에 다 풀었으면 다음 단계가 된다.</summary>
    public void Prepare(string piece)
    {
        if (IsFound && Stage < LastStage)
        {
            Stage++;
        }
        Piece = piece;
        IsFound = false;
        OnPrepare();
        OnPieceChanged();
    }

    /// <summary>테스트용. 이 단계부터 시작한다. 첫 손님이 등장하기 전에 부른다.</summary>
    public void StartAt(int stage) => Stage = Mathf.Clamp(stage, 1, LastStage);

    /// <summary>진행 상황은 그대로 두고 숨긴 조각만 바꾼다.</summary>
    public void SetPiece(string piece)
    {
        Piece = piece;
        OnPieceChanged();
    }

    protected abstract void OnPrepare();

    /// <summary>조각이 바뀌었을 때. 조각을 화면에 보여주는 컨닝은 여기서 글자를 바꾼다.</summary>
    protected virtual void OnPieceChanged()
    {
    }

    /// <summary>조각을 얻고 계속한다.</summary>
    protected void Collect() => Found?.Invoke(this);

    /// <summary>마지막 조각을 얻고 끝낸다.</summary>
    protected void Complete()
    {
        if (IsFound)
        {
            return;
        }

        IsFound = true;
        spring.Punch(1.8f);
        particles.Emit(Center, foundBurst);
        foundRipple.Play(Center);
        PlaySound(foundSound);
        Collect();
    }

    // 우클릭은 물건을 내려놓는 데 쓰므로 컨닝은 왼쪽 버튼으로만 한다.
    protected static bool IsLeft(PointerEventData eventData) => eventData.button == PointerEventData.InputButton.Left;

    /// <summary>답을 찾았을 때 빛과 고리가 퍼지는 곳.</summary>
    protected virtual Vector3 Center => spring.transform.position;

    /// <summary>실수했음을 소리와 움직임으로 보여주고 알린다.</summary>
    protected void Slip(AudioClip sound)
    {
        PlaySound(sound);
        spring.Punch(-1f);
        if (!IsLearning)
        {
            Slipped?.Invoke();
        }
    }

    /// <param name="pitch">1보다 크면 높고 짧은 소리가 난다.</param>
    protected void PlaySound(AudioClip clip, float pitch = 1f)
    {
        if (clip != null)
        {
            audioSource.pitch = pitch;
            audioSource.PlayOneShot(clip);
        }
    }

    /// <summary>화면 좌표를 rect 안의 좌표로 바꾼다.</summary>
    protected static Vector2 ToLocal(RectTransform rect, Vector2 screenPosition, PointerEventData eventData)
    {
        RectTransformUtility.ScreenPointToLocalPointInRectangle(rect, screenPosition, eventData.pressEventCamera, out Vector2 local);
        return local;
    }

    /// <summary>포인터가 가리키는 곳의 월드 좌표.</summary>
    protected static Vector3 PointerPosition(RectTransform rect, PointerEventData eventData)
    {
        return rect.TransformPoint(ToLocal(rect, eventData.position, eventData));
    }

    /// <summary>이번 드래그로 움직인 거리를 rect 기준으로 구한다. 화면 해상도가 달라도 같은 느낌으로 조작된다.</summary>
    protected static Vector2 DragDelta(RectTransform rect, PointerEventData eventData)
    {
        return ToLocal(rect, eventData.position, eventData) - ToLocal(rect, eventData.position - eventData.delta, eventData);
    }
}
