using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 현자에게 질문하러 온 손님 한 명의 정보. 손님마다 프리팹을 하나씩 만들고 Inspector에서 값을 수정한다.
/// 이미지는 같은 오브젝트의 Sprite Renderer에서 바꾼다.
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class Target : MonoBehaviour
{
    // 컨닝이 다섯 가지이고 하나에 조각이 하나씩 숨는다.
    private const int PieceCount = 5;

    [Header("손님 정보")]
    [SerializeField] private string targetName = "이름 없음";
    [SerializeField, Min(0)] private int age = 30;
    [SerializeField] private string occupation;

    [Tooltip("뒤돌아 있을 때의 그림. 비워 두면 앞모습이 어두워진다")]
    [SerializeField] private Sprite backSprite;

    [Header("질문과 대답")]
    [Tooltip("손님이 현자에게 묻는 질문. 화면 오른쪽 위에 계속 표시된다")]
    [SerializeField, TextArea(2, 4)] private string question;
    [Tooltip("현자의 올바른 대답을 나눈 다섯 조각. 위에서부터 이으면 대답 전체가 된다. 어느 컨닝에 숨을지는 매번 섞인다")]
    [SerializeField] private string[] answerPieces = new string[PieceCount];

    [Header("대사")]
    [SerializeField, TextArea(2, 5)] private string appearLine = "[TEST - 손님 등장 시 멘트]";
    [Tooltip("현자의 대답을 들은 손님의 말")]
    [SerializeField, TextArea(2, 5)] private string successLine;
    [Tooltip("시간 안에 대답을 듣지 못한 손님의 말")]
    [SerializeField, TextArea(2, 5)] private string failLine;
    [Tooltip("현자의 컨닝을 알아챈 손님의 말")]
    [SerializeField, TextArea(2, 5)] private string caughtLine;

    public string TargetName => targetName;
    public int Age => age;
    public string Occupation => occupation;
    public Sprite BackSprite => backSprite;
    public string Question => question;
    public IReadOnlyList<string> AnswerPieces => answerPieces;

    /// <summary>조각을 순서대로 이은 현자의 올바른 대답.</summary>
    public string Answer => string.Join(" ", answerPieces);

    public string AppearLine => appearLine;
    public string SuccessLine => successLine;
    public string FailLine => failLine;
    public string CaughtLine => caughtLine;

    // 조각이 모자라거나 비어 있으면 완성할 수 없는 문장이 되므로 미리 알려준다.
    private void OnValidate()
    {
        if (answerPieces.Length != PieceCount || Array.Exists(answerPieces, string.IsNullOrWhiteSpace))
        {
            Debug.LogWarning($"{name}: 대답 조각 {PieceCount}개를 모두 채워야 합니다.", this);
        }
    }
}
