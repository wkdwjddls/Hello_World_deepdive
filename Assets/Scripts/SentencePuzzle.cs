using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// 찾은 대답 조각을 화면에 띄운다. 조각을 모두 찾으면 누를 수 있게 되고, 문장 순서대로 누르면 아래에 나란히 놓여 현자의 대답이 완성된다.
/// 완성한 방울은 왼쪽부터 터지고, 그 뒤에 현자가 대답을 말한다. (PopAnswer)
/// 순서를 틀리면 의심을 사지만, 손님이 오기 전의 연습에서는 흔들리기만 한다.
/// </summary>
public class SentencePuzzle : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private SuspicionBar suspicion;
    [Tooltip("복제해서 사용할 조각 (비활성 상태로 둔다). 부모의 영역 안에서 떠다닌다")]
    [SerializeField] private FloatingPiece pieceTemplate;
    [Tooltip("순서대로 누른 조각이 왼쪽부터 놓이는 자리")]
    [SerializeField] private RectTransform answerRow;

    [Header("효과")]
    [SerializeField] private UiParticles particles;
    [Tooltip("조각이 문장에 들어맞을 때")]
    [SerializeField] private ParticleStyle settleBurst;
    [Tooltip("문장을 완성했을 때 조각이 차례로 뛰어오르는 간격(초)")]
    [SerializeField, Min(0f)] private float cheerInterval = 0.09f;
    [Tooltip("다 뛰어오른 방울이 왼쪽부터 차례로 터지는 간격(초)")]
    [SerializeField, Min(0f)] private float popInterval = 0.08f;
    [Tooltip("방울이 다 터진 뒤 현자가 말하기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float popRest = 0.3f;

    private readonly List<FloatingPiece> pieces = new List<FloatingPiece>();
    private IReadOnlyList<string> answer = Array.Empty<string>();
    private int nextIndex;
    private bool isPracticing;

    /// <summary>문장을 완성했을 때 호출된다.</summary>
    public event Action Completed;
    public event Action Mistake;

    /// <summary>지금 손님에게서 찾은 조각의 수. 실패해 조각이 터진 뒤에도 남아 있다.</summary>
    public int FoundCount { get; private set; }

    /// <summary>대답을 이루는 조각의 수.</summary>
    public int AnswerLength => answer.Count;

    /// <summary>문장에 놓은 조각의 수.</summary>
    public int SettledCount => nextIndex;

    /// <summary>다음 순서로 눌러야 하는 조각. 아직 다 모으지 못했거나 문장을 완성했으면 null.</summary>
    public FloatingPiece NextPiece => IsReady && nextIndex < answer.Count
        ? pieces.Find(piece => piece.IsClickable && piece.Text == answer[nextIndex])
        : null;

    /// <summary>조각을 다 모았고, 마지막 방울까지 모두 다 자랐는지 여부.</summary>
    public bool IsFullyGrown => IsReady && pieces.TrueForAll(piece => piece.IsGrown);

    private bool IsReady => pieces.Count == answer.Count;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        display.TargetLeft += Clear;
        judge.Judged += OnJudged;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        display.TargetLeft -= Clear;
        judge.Judged -= OnJudged;
    }

    /// <summary>찾은 조각을 더한다. 돌려받은 조각의 Rise()를 부르면 방울이 되어 떠오른다.</summary>
    /// <param name="from">방울이 생겨나는 위치 (월드 좌표).</param>
    /// <param name="tint">방울에 감도는 색.</param>
    public FloatingPiece Add(string text, Vector3 from, Color tint)
    {
        FloatingPiece piece = Instantiate(pieceTemplate, pieceTemplate.transform.parent);
        piece.gameObject.SetActive(true);
        piece.Launch(text, from, tint);
        piece.Clicked += OnPieceClicked;
        pieces.Add(piece);
        FoundCount++;

        // 다 모으기 전에는 뒤에 있는 책상 위 물건을 누를 수 있도록 조각이 클릭을 막지 않는다.
        foreach (FloatingPiece each in pieces)
        {
            each.SetClickable(IsReady);
        }
        return piece;
    }

    // 축복을 받으면 다음에 누를 방울을 알려 준다.
    private void Update()
    {
        bool isGuided = Blessings.Has(BlessingKind.BubbleGuide);
        foreach (FloatingPiece piece in pieces)
        {
            piece.IsHinted = isGuided && piece == NextPiece;
        }
    }

    private void OnPieceClicked(FloatingPiece piece)
    {
        if (!IsReady || nextIndex >= answer.Count)
        {
            return;
        }
        if (piece.Text != answer[nextIndex])
        {
            piece.Refuse();
            if (isPracticing)
            {
                return;
            }
            suspicion.Slip();
            Mistake?.Invoke();
            return;
        }

        Rect row = answerRow.rect;
        float x = row.xMin + row.width * (nextIndex + 0.5f) / answer.Count;
        particles.Emit(piece.transform.position, settleBurst);
        piece.Settle(answerRow.TransformPoint(new Vector3(x, row.center.y)));
        SageUiClick.Play();
        nextIndex++;
        if (nextIndex == answer.Count)
        {
            Cheer();
            Completed?.Invoke();
        }
    }

    // 문장 순서대로 왼쪽부터 뛰어오른다.
    private void Cheer()
    {
        foreach (FloatingPiece piece in pieces)
        {
            piece.Cheer(cheerInterval * (1 + IndexOf(piece.Text)));
        }
    }

    /// <summary>완성한 문장의 방울이 모두 뛰어오르기를 기다렸다가 왼쪽부터 차례로 터뜨린다.</summary>
    public IEnumerator PopAnswer()
    {
        yield return new WaitForSeconds(cheerInterval * answer.Count + FloatingPiece.CheerDuration);
        pieces.Sort((a, b) => IndexOf(a.Text).CompareTo(IndexOf(b.Text)));
        while (pieces.Count > 0)
        {
            FloatingPiece piece = pieces[0];
            pieces.RemoveAt(0);
            piece.Pop();
            yield return new WaitForSeconds(popInterval);
        }
        nextIndex = 0;
        yield return new WaitForSeconds(popRest);
    }

    private int IndexOf(string text)
    {
        for (int i = 0; i < answer.Count; i++)
        {
            if (answer[i] == text)
            {
                return i;
            }
        }
        return -1;
    }

    /// <summary>손님이 오기 전에 맞춰 볼 문장을 정한다.</summary>
    public void BeginPractice(IReadOnlyList<string> sentence)
    {
        SetAnswer(sentence);
        isPracticing = true;
    }

    /// <summary>연습하며 띄운 방울을 모두 터뜨린다.</summary>
    public void EndPractice() => SetAnswer(Array.Empty<string>());

    private void OnTargetChanged(Target target)
    {
        SetAnswer(target != null ? target.AnswerPieces : Array.Empty<string>());
    }

    private void SetAnswer(IReadOnlyList<string> sentence)
    {
        Clear();
        FoundCount = 0;
        answer = sentence;
        isPracticing = false;
    }

    // 성공하면 현자가 대답하기 전에 PopAnswer()가 터뜨린다.
    private void OnJudged(bool isSuccess)
    {
        if (!isSuccess)
        {
            Clear();
        }
    }

    private void Clear()
    {
        foreach (FloatingPiece piece in pieces)
        {
            piece.Pop();
        }
        pieces.Clear();
        nextIndex = 0;
    }
}
