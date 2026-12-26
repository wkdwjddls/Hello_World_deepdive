using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

/// <summary>화면에 떠다니는 문장 조각을 순서대로 눌러 현자의 대답을 완성한다.</summary>
public class SentencePuzzle : MonoBehaviour
{
    [SerializeField] private WordBoard board;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private PlayerSpeech playerSpeech;
    [Tooltip("복제해서 사용할 조각 (비활성 상태로 둔다). 부모의 영역 안에서 떠다닌다")]
    [SerializeField] private FloatingPiece pieceTemplate;

    [Header("대사")]
    [SerializeField, TextArea(1, 3)] private string beginLine = "[TEST - 문장 조합 시작 시 현자의 멘트]";
    [SerializeField, TextArea(1, 3)] private string wrongLine = "[TEST - 조각 순서가 틀렸을 때 현자의 멘트]";

    private readonly List<FloatingPiece> floating = new List<FloatingPiece>();
    private IReadOnlyList<string> answer;
    private int nextIndex;

    /// <summary>문장을 완성했을 때 호출된다.</summary>
    public event Action Completed;

    private void Awake()
    {
        judge.Judged += OnJudged;
    }

    private void OnDestroy()
    {
        judge.Judged -= OnJudged;
    }

    /// <summary>조각들을 화면에 띄우고 조합을 시작한다.</summary>
    /// <param name="pieces">올바른 순서의 조각.</param>
    public void Begin(IReadOnlyList<string> pieces)
    {
        answer = pieces;
        nextIndex = 0;
        board.Clear();
        playerSpeech.Say(beginLine);

        // 놓인 순서로 답을 짐작할 수 없도록 섞고, 처음부터 겹치지 않도록 가로로 고르게 띄운다.
        string[] shuffled = pieces.OrderBy(_ => UnityEngine.Random.value).ToArray();
        for (int i = 0; i < shuffled.Length; i++)
        {
            FloatingPiece piece = Instantiate(pieceTemplate, pieceTemplate.transform.parent);
            piece.gameObject.SetActive(true);
            piece.Launch(shuffled[i], (float)i / Mathf.Max(1, shuffled.Length - 1));
            piece.Clicked += OnPieceClicked;
            floating.Add(piece);
        }
    }

    private void OnPieceClicked(FloatingPiece piece)
    {
        if (piece.Text != answer[nextIndex])
        {
            piece.Refuse();
            playerSpeech.Say(wrongLine);
            return;
        }

        floating.Remove(piece);
        Destroy(piece.gameObject);
        board.Add(piece.Text);
        nextIndex++;
        if (nextIndex == answer.Count)
        {
            Completed?.Invoke();
        }
    }

    // 시간이 다 되면 남은 조각을 치운다.
    private void OnJudged(bool isSuccess)
    {
        foreach (FloatingPiece piece in floating)
        {
            Destroy(piece.gameObject);
        }
        floating.Clear();
    }
}
