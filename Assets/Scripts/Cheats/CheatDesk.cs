using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 책상 위 컨닝 도구들을 관리한다. 도구를 누르면 눈앞에 나타나고, 빈 곳을 누르면 내려놓는다. 질문이 바뀌면 대답 조각을 섞어 컨닝마다 하나씩 숨기고,
/// 조각을 모두 찾으면 문장 조합(SentencePuzzle)을 시작한다.
/// </summary>
public class CheatDesk : MonoBehaviour
{
    private const string PieceToken = "{조각}";

    /// <summary>책상 위의 물건과, 눌렀을 때 눈앞에 나타나는 컨닝.</summary>
    [Serializable]
    private class Cheat
    {
        public Button button;
        public CheatGame game;
    }

    [SerializeField] private Cheat[] cheats;
    [SerializeField] private TargetDisplay display;
    [SerializeField] private AnswerJudge judge;
    [SerializeField] private WordBoard board;
    [SerializeField] private SentencePuzzle puzzle;
    [SerializeField] private PlayerSpeech playerSpeech;

    [Header("눈앞에 나타나는 물건")]
    [SerializeField] private GameObject window;
    [Tooltip("물건 뒤의 빈 곳. 누르면 물건을 내려놓는다")]
    [SerializeField] private Button closeButton;
    [Tooltip("물건이 눈앞에 있는 동안 숨길 것들")]
    [SerializeField] private CanvasGroup[] hiddenWhileOpen;
    [Tooltip("조각을 찾은 뒤 물건을 저절로 내려놓기까지의 시간(초)")]
    [SerializeField, Min(0f)] private float closeDelay = 1f;

    [Header("책상 위 물건")]
    [Tooltip("조각을 이미 찾은 물건의 색")]
    [SerializeField] private Color foundColor = Color.gray;

    [Header("대사")]
    [Tooltip("조각을 찾았을 때. {조각}이라고 쓴 자리에 찾은 조각이 들어간다")]
    [SerializeField, TextArea(1, 3)] private string foundLine = "[TEST - '{조각}' 발견 시 현자의 멘트]";

    private Target target;
    private CheatGame openGame;

    public bool IsWindowOpen => openGame != null;

    /// <summary>손님에게 들킬 수 있는 상태인지 여부. 조각을 찾은 뒤 내려놓기를 기다리는 동안은 제외한다.</summary>
    public bool IsCheating => openGame != null && !openGame.IsFound;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        judge.Judged += OnJudged;
        closeButton.onClick.AddListener(Close);
        foreach (Cheat cheat in cheats)
        {
            cheat.button.onClick.AddListener(() => Open(cheat.game));
            cheat.game.Found += OnFound;
        }
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        judge.Judged -= OnJudged;
    }

    private void OnTargetChanged(Target newTarget)
    {
        target = newTarget;
        StopAllCoroutines();
        Close();

        // 컨닝 순서만 보고 문장 순서를 알 수 없도록 조각을 섞어 나눠 준다.
        string[] pieces = target != null
            ? target.AnswerPieces.OrderBy(_ => UnityEngine.Random.value).ToArray()
            : Array.Empty<string>();
        for (int i = 0; i < cheats.Length; i++)
        {
            bool isUsed = i < pieces.Length;
            cheats[i].button.gameObject.SetActive(isUsed);
            if (isUsed)
            {
                cheats[i].game.Prepare(pieces[i]);
                SetButton(cheats[i], false);
            }
        }
    }

    private void OnJudged(bool isSuccess)
    {
        StopAllCoroutines();
        Close();
        foreach (Cheat cheat in cheats)
        {
            cheat.button.interactable = false;
        }
    }

    private void Open(CheatGame game)
    {
        Close();
        openGame = game;
        window.SetActive(true);
        SetHidden(true);
        game.gameObject.SetActive(true);
    }

    private void Close()
    {
        if (openGame != null)
        {
            openGame.gameObject.SetActive(false);
            openGame = null;
        }
        window.SetActive(false);
        SetHidden(false);
    }

    private void SetHidden(bool isHidden)
    {
        foreach (CanvasGroup group in hiddenWhileOpen)
        {
            group.alpha = isHidden ? 0f : 1f;
            group.blocksRaycasts = !isHidden;
        }
    }

    private void OnFound(CheatGame game)
    {
        SetButton(Array.Find(cheats, cheat => cheat.game == game), true);
        board.Add(game.Piece);
        playerSpeech.Say(foundLine.Replace(PieceToken, game.Piece));
        StartCoroutine(FinishCheat(game));
    }

    private IEnumerator FinishCheat(CheatGame game)
    {
        yield return new WaitForSeconds(closeDelay);

        // 기다리는 동안 직접 닫고 다른 컨닝을 열었을 수도 있다.
        if (openGame == game)
        {
            Close();
        }
        if (board.IsFull)
        {
            puzzle.Begin(target.AnswerPieces);
        }
    }

    private void SetButton(Cheat cheat, bool isFound)
    {
        cheat.button.image.color = isFound ? foundColor : Color.white;
        cheat.button.interactable = !isFound;
    }
}
