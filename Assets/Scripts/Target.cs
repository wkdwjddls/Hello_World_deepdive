using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 검사 대상(방문객) 한 명의 정보. 대상마다 프리팹을 하나씩 만들고 Inspector에서 값을 수정한다.
/// 이미지는 같은 오브젝트의 Sprite Renderer에서 바꾼다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Target : MonoBehaviour
{
    [Header("신원 정보")]
    [SerializeField] private string targetName = "이름 없음";
    [SerializeField, Min(0)] private int age = 30;
    [SerializeField] private string occupation;
    [Tooltip("현자를 만나려는 이유")]
    [SerializeField, TextArea(2, 4)] private string visitPurpose;

    [Header("정답 (플레이어에게 보여주지 않는 정보)")]
    [Tooltip("체크: 실제 사람 / 해제: 사람으로 위장한 크리처")]
    [SerializeField] private bool isHuman = true;
    [Tooltip("사람이지만 현자에게 위험한 인물이면 체크")]
    [SerializeField] private bool isDangerous;
    [Tooltip("플레이어가 알아챌 수 있는 수상한 점 (제작용 메모)")]
    [SerializeField, TextArea(2, 4)] private string clue;

    [Header("소지품 (Item 프리팹을 드래그)")]
    [SerializeField] private Item[] items;

    [Header("도구 검사 결과")]
    [Tooltip("사용했을 때 이상이 검출되는 도구를 모두 체크")]
    [SerializeField] private InspectionTool detectedBy;

    [Header("대사")]
    [SerializeField, TextArea(2, 5)] private string appearLine = "[TEST - 대상 등장 시 멘트]";
    [SerializeField, TextArea(2, 5)] private string acceptedLine;
    [SerializeField, TextArea(2, 5)] private string rejectedLine;

    public string TargetName => targetName;
    public int Age => age;
    public string Occupation => occupation;
    public string VisitPurpose => visitPurpose;
    public bool IsHuman => isHuman;
    public bool IsDangerous => isDangerous;
    public string Clue => clue;
    public IReadOnlyList<Item> Items => items;
    public string AppearLine => appearLine;
    public string AcceptedLine => acceptedLine;
    public string RejectedLine => rejectedLine;

    /// <summary>해당 도구로 검사했을 때 이상이 검출되는지 여부.</summary>
    public bool IsDetectedBy(InspectionTool tool) => (detectedBy & tool) != 0;

    /// <summary>알현을 허가하는 것이 정답인지 여부.</summary>
    public bool ShouldAccept => isHuman && !isDangerous;
}
