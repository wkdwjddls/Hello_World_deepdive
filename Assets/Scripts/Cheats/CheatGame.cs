using System;
using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// 현자가 몰래 답을 훔쳐보는 컨닝 미니게임의 공통 부분. 새 컨닝은 이 클래스를 상속하고, 조각을 찾은 순간 Complete()를 호출한다.
/// 물건이 눈앞에 없는 동안에는 꺼져 있으므로 OnPrepare()에서 코루틴을 시작하지 않는다.
/// </summary>
public abstract class CheatGame : MonoBehaviour
{
    [Tooltip("책상 위 물건에 마우스를 올렸을 때 보여줄 이름")]
    [SerializeField] private string title;
    [Tooltip("이름 아래에 보여줄 조작 방법")]
    [SerializeField] private string hint;

    [Header("효과")]
    [SerializeField] protected UiParticles particles;
    [Tooltip("건드렸을 때 튕기는 부분")]
    [SerializeField] protected UiSpring spring;
    [Tooltip("조각을 찾았을 때 터지는 빛")]
    [SerializeField] private ParticleStyle foundBurst;

    public string Title => title;
    public string Hint => hint;

    /// <summary>이 컨닝에 숨어 있는 문장 조각.</summary>
    public string Piece { get; private set; }

    public bool IsFound { get; private set; }

    /// <summary>아직 답을 찾는 중인지 여부. 손님이 보면 의심한다.</summary>
    public virtual bool IsPlaying => !IsFound;

    /// <summary>조각을 찾았을 때 호출된다.</summary>
    public event Action<CheatGame> Found;

    /// <summary>새 질문에 맞춰 조각을 숨기고 처음 상태로 되돌린다.</summary>
    public void Prepare(string piece)
    {
        Piece = piece;
        IsFound = false;
        OnPrepare();
    }

    protected abstract void OnPrepare();

    protected void Complete()
    {
        if (IsFound)
        {
            return;
        }

        IsFound = true;
        spring.Punch(1.8f);
        particles.Emit(spring.transform.position, foundBurst);
        Found?.Invoke(this);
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
