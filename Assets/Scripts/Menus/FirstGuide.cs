using UnityEngine;

/// <summary>처음 플레이할 때, 첫 손님이 질문하면 게임을 멈추고 게임 방법을 보여준다.</summary>
public class FirstGuide : MonoBehaviour
{
    [SerializeField] private TargetDisplay display;
    [SerializeField] private HowToPlay guide;

    private void Awake()
    {
        display.TargetChanged += OnTargetChanged;
        guide.Closed += OnClosed;
    }

    private void OnDestroy()
    {
        display.TargetChanged -= OnTargetChanged;
        guide.Closed -= OnClosed;
    }

    private void OnTargetChanged(Target target)
    {
        if (target != null && !GameRecords.IsGuideSeen)
        {
            GameClock.Pause();
            guide.Open();
        }
    }

    private void OnClosed()
    {
        GameRecords.IsGuideSeen = true;
        GameClock.Resume();
    }
}
