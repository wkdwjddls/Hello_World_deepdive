using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// YES(허가) / NO(거부) 선택을 판정하고, 대상의 반응 대사를 보여준 뒤 다음 대상을 부른다.
/// </summary>
public class TargetJudge : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private Button acceptButton;
    [SerializeField] private Button rejectButton;

    [Tooltip("반응 대사를 보여주는 시간(초)")]
    [SerializeField, Min(0f)] private float reactionTime = 2f;

    private bool isReacting;

    public int CorrectCount { get; private set; }
    public int WrongCount { get; private set; }

    /// <summary>YES 버튼: 알현을 허가한다.</summary>
    public void Accept() => Judge(true);

    /// <summary>NO 버튼: 알현을 거부한다.</summary>
    public void Reject() => Judge(false);

    private void Judge(bool accepted)
    {
        Target target = display.Current;
        if (isReacting || target == null)
        {
            return;
        }

        bool isCorrect = accepted == target.ShouldAccept;
        if (isCorrect)
        {
            CorrectCount++;
        }
        else
        {
            WrongCount++;
        }
        Debug.Log($"[판정] {target.TargetName}: {(accepted ? "허가" : "거부")} → {(isCorrect ? "정답" : "오답")} (정답 {CorrectCount} / 오답 {WrongCount})");

        StartCoroutine(ReactAndShowNext(accepted ? target.AcceptedLine : target.RejectedLine));
    }

    private IEnumerator ReactAndShowNext(string line)
    {
        isReacting = true;
        SetButtonsInteractable(false);

        display.Say(line);
        yield return new WaitForSeconds(reactionTime);

        bool hasNext = display.ShowNext();
        acceptButton.gameObject.SetActive(hasNext);
        rejectButton.gameObject.SetActive(hasNext);
        SetButtonsInteractable(true);
        isReacting = false;
    }

    private void SetButtonsInteractable(bool value)
    {
        acceptButton.interactable = value;
        rejectButton.interactable = value;
    }
}
