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

    // 이전 프리팹을 그대로 열 수 있도록 직렬화 이름을 유지한다.
    // CSV가 연결되면 이전 대사는 편집하지 않으며, 오류 시에만 예비로 사용한다.
    [SerializeField, HideInInspector] private string question;
    [SerializeField, HideInInspector] private string[] answerPieces = new string[PieceCount];
    [SerializeField, HideInInspector] private TalkTopic[] topics = Array.Empty<TalkTopic>();
    [SerializeField, HideInInspector] private string successLine;
    [SerializeField, HideInInspector] private string failLine;
    [SerializeField, HideInInspector] private string caughtLine;
    [SerializeField, HideInInspector] private string silenceLine = "현자님… 제 말 듣고 계신가요?";

    public string DialogueKey
    {
        get
        {
            const string suffix = "(Clone)";
            string id = gameObject.name;
            return id.EndsWith(suffix, StringComparison.Ordinal)
                ? id.Substring(0, id.Length - suffix.Length).TrimEnd() : id;
        }
    }

    private DialogueTable Csv => DialogueTable.ForGuest(DialogueKey, targetName);

    public string TargetName => targetName;
    public int Age => age;
    public string Occupation => occupation;
    public Sprite BackSprite => backSprite;
    public string Question => Csv?.Question ?? question;
    public IReadOnlyList<string> AnswerPieces => Csv?.Pieces ?? answerPieces;
    public IReadOnlyList<TalkTopic> Topics => Csv?.Topics ?? topics;
    public string SuccessLine => Csv?.Success ?? successLine;
    public string FailLine => Csv?.Failure ?? failLine;
    public string CaughtLine => Csv?.Caught ?? caughtLine;
    public string SilenceLine => Csv?.Silence ?? silenceLine;
}
