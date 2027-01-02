using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// 시간 안에, 컨닝을 들키지 않고 현자의 대답을 완성했는지 판정한다. 완성하면 방울이 터진 뒤 현자의 답을 보여주고 타로카드를 고르게 한 뒤 다음 방문객을 부르고,
/// 시간이 다 되거나 들키면 실패 씬으로 이동하고, 모든 방문객에게 답하면 결과 창을 띄운다. 엔딩으로는 결과 창의 버튼으로 넘어간다.
/// </summary>
public class AnswerJudge : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private SentencePuzzle puzzle;
    [Tooltip("답한 뒤 다음 손님을 부르기 전에 펼치는 타로카드")]
    [SerializeField] private TarotDraw tarot;

    [Tooltip("답이나 실패 대사를 보여주는 시간(초)")]
    [SerializeField, Min(0f)] private float reactionTime = 2f;

    [Header("게임 종료")]
    [Tooltip("실패하면 이동할 씬 (Build Settings에 등록되어 있어야 함)")]
    [SerializeField] private string failSceneName = "Fail";
    [Tooltip("모든 방문객에게 답하면 나타나는 결과 창")]
    [SerializeField] private GameObject resultWindow;

    /// <summary>판정이 끝나고 대사를 보여주는 중인지 여부.</summary>
    public bool IsReacting { get; private set; }

    /// <summary>손님이 질문하고 답을 기다리는 중인지 여부.</summary>
    public bool IsAsking => display.Current != null && !IsReacting;

    /// <summary>판정이 끝났을 때 호출된다. 대답을 완성했으면 true, 실패했으면 false를 전달한다.</summary>
    public event Action<bool> Judged;

    /// <summary>컨닝을 들켜서 실패했는지 여부.</summary>
    public bool WasCaught { get; private set; }

    private void Awake()
    {
        puzzle.Completed += OnCompleted;
    }

    private void OnDestroy()
    {
        puzzle.Completed -= OnCompleted;
    }

    /// <summary>시간 초과. TimeBar의 On Time Up에 연결해 사용한다.</summary>
    public void TimeUp() => Finish(false);

    /// <summary>손님의 의심도가 가득 찼다.</summary>
    public void Caught()
    {
        if (!IsReacting)
        {
            WasCaught = true;
            Finish(false);
        }
    }

    private void OnCompleted() => Finish(true);

    private void Finish(bool isSuccess)
    {
        if (IsReacting || display.Current == null)
        {
            return;
        }

        IsReacting = true;
        SageAudio.PlayRoundResult(isSuccess);
        Judged?.Invoke(isSuccess);
        StartCoroutine(ReactAndContinue(isSuccess));
    }

    private IEnumerator ReactAndContinue(bool isSuccess)
    {
        Target target = display.Current;
        if (isSuccess)
        {
            yield return puzzle.PopAnswer();
            string advice = string.Join(" ", target.AnswerPieces);
            if (!string.IsNullOrWhiteSpace(advice))
                yield return display.SpeakSage(advice);
        }
        string failLine = WasCaught ? target.CaughtLine : target.FailLine;
        display.Say(isSuccess ? target.SuccessLine : failLine);
        while (display.IsTyping) yield return null;
        yield return new WaitForSeconds(reactionTime);

        if (!isSuccess)
        {
            SceneManager.LoadScene(failSceneName);
            yield break;
        }

        if (display.HasNext)
        {
            yield return tarot.Draw();
        }
        yield return display.ShowNext();
        if (display.Current != null)
        {
            IsReacting = false;
        }
        else
        {
            resultWindow.SetActive(true);
        }
    }
}

