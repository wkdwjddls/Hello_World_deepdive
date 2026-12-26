using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// YES(허가) / NO(거부) 선택과 시간 초과를 판정하고, 반응 대사를 보여준 뒤 다음 대상을 부른다.
/// 오답이 한도에 이르면 실패 씬으로, 모든 대상을 심사하면 엔딩 씬으로 이동한다.
/// </summary>
public class TargetJudge : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button rejectButton;
    [Tooltip("오답일 때 현자가 화를 내는 연출")]
    [SerializeField] private SageAnger sageAnger;

    [Tooltip("반응 대사를 보여주는 시간(초)")]
    [SerializeField, Min(0f)] private float reactionTime = 2f;

    [Header("게임 종료 (씬은 Build Settings에 등록되어 있어야 함)")]
    [Tooltip("오답이 이 횟수가 되면 실패한다")]
    [SerializeField, Min(1)] private int wrongLimit = 3;
    [SerializeField] private string failSceneName = "Fail";
    [SerializeField] private string endingSceneName = "Ending";

    /// <summary>선택을 마치고 반응 대사를 보여주는 중인지 여부.</summary>
    public bool IsReacting { get; private set; }

    public int CorrectCount { get; private set; }
    public int WrongCount { get; private set; }

    /// <summary>YES(true) / NO(false)를 선택했을 때 호출된다.</summary>
    public event Action<bool> Decided;

    /// <summary>선택하지 못하고 시간이 다 됐을 때 호출된다.</summary>
    public event Action TimedOut;

    /// <summary>판정이 끝났을 때 호출된다. 정답이면 true, 오답이면 false를 전달한다.</summary>
    public event Action<bool> Judged;

    private bool CanJudge => !IsReacting && display.Current != null;

    /// <summary>YES 버튼: 알현을 허가한다.</summary>
    public void Accept() => Decide(true);

    /// <summary>NO 버튼: 알현을 거부한다.</summary>
    public void Reject() => Decide(false);

    /// <summary>시간 초과: 오답으로 처리한다.</summary>
    public void TimeUp()
    {
        if (!CanJudge)
        {
            return;
        }

        TimedOut?.Invoke();
        Finish(false, "시간 초과", null);
    }

    private void Decide(bool accepted)
    {
        if (!CanJudge)
        {
            return;
        }

        Target target = display.Current;
        Decided?.Invoke(accepted);
        Finish(accepted == target.ShouldAccept, accepted ? "허가" : "거부", accepted ? target.AcceptedLine : target.RejectedLine);
    }

    private void Finish(bool isCorrect, string choice, string reactionLine)
    {
        if (isCorrect)
        {
            CorrectCount++;
        }
        else
        {
            WrongCount++;
        }
        Debug.Log($"[판정] {display.Current.TargetName}: {choice} → {(isCorrect ? "정답" : "오답")} (정답 {CorrectCount} / 오답 {WrongCount})");

        Judged?.Invoke(isCorrect);
        StartCoroutine(ReactAndContinue(isCorrect, reactionLine));
    }

    private IEnumerator ReactAndContinue(bool isCorrect, string line)
    {
        IsReacting = true;
        SetButtonsInteractable(false);

        display.Say(line);
        yield return new WaitForSeconds(reactionTime);

        if (WrongCount >= wrongLimit)
        {
            yield return sageAnger.Execute();
            SceneManager.LoadScene(failSceneName);
            yield break;
        }
        if (!isCorrect)
        {
            yield return sageAnger.Scold(WrongCount, WrongCount == wrongLimit - 1);
        }
        if (!display.ShowNext())
        {
            SceneManager.LoadScene(endingSceneName);
            yield break;
        }

        SetButtonsInteractable(true);
        IsReacting = false;
    }

    private void SetButtonsInteractable(bool value)
    {
        acceptButton.interactable = value;
        rejectButton.interactable = value;
    }
}
