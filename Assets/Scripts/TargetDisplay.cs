using System;
using System.Collections;
using TMPro;
using UnityEngine;

/// <summary>
/// 방문객 프리팹을 순서대로 화면 중앙에 서서히 등장시키고, 말풍선에 질문과 대사를 표시한다.
/// </summary>
public class TargetDisplay : MonoBehaviour
{
    [Header("등장할 방문객 프리팹 (위에서부터 순서대로)")]
    [SerializeField] private Target[] targetPrefabs;
    [Tooltip("테스트용. 넣어 두면 위의 목록 대신 이 손님들만 순서대로 등장한다. 비우면 원래대로 돌아간다")]
    [SerializeField] private Target[] onlyTargets;
    [SerializeField] private Transform spawnPoint;

    [Header("등장과 퇴장 (초)")]
    [Tooltip("손님이 서서히 나타나는 시간. 다 나타난 뒤에 질문하고 제한 시간이 흐른다")]
    [SerializeField, Min(0f)] private float appearDuration = 2f;
    [Tooltip("손님이 서서히 사라지는 시간")]
    [SerializeField, Min(0f)] private float leaveDuration = 1.8f;

    [Header("말풍선")]
    [SerializeField] private GameObject speechBubble;
    [SerializeField] private TMP_Text speechText;

    private int nextIndex;

    /// <summary>손님이 다 사라졌을 때 호출된다.</summary>
    public event Action TargetLeft;

    /// <summary>새 손님이 다 나타났을 때 호출된다. 남은 손님이 없으면 null을 전달한다.</summary>
    public event Action<Target> TargetChanged;

    /// <summary>지금 질문하고 있는 손님. 없거나 아직 나타나는 중이면 null.</summary>
    public Target Current { get; private set; }

    private IEnumerator Start()
    {
        Say(null);
        return ShowNext();
    }

    /// <summary>지금 손님을 내보내고 다음 손님을 등장시킨다. 남은 손님이 없으면 Current가 null인 채로 끝난다.</summary>
    public IEnumerator ShowNext()
    {
        if (Current != null)
        {
            Say(null);
            yield return Fade(Current, 1f, 0f, leaveDuration);
            Destroy(Current.gameObject);
            Current = null;
            TargetLeft?.Invoke();
        }

        Target[] roster = onlyTargets.Length > 0 ? onlyTargets : targetPrefabs;
        if (nextIndex >= roster.Length)
        {
            TargetChanged?.Invoke(null);
            yield break;
        }

        Target next = Instantiate(roster[nextIndex], spawnPoint.position, Quaternion.identity);
        nextIndex++;
        yield return Fade(next, 0f, 1f, appearDuration);
        Current = next;
        Say(Current.Question);
        TargetChanged?.Invoke(Current);
    }

    private static IEnumerator Fade(Target target, float from, float to, float duration)
    {
        SpriteRenderer body = target.GetComponent<SpriteRenderer>();
        Color color = body.color;
        float fullAlpha = color.a;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            color.a = fullAlpha * Mathf.SmoothStep(from, to, t / duration);
            body.color = color;
            yield return null;
        }
        color.a = fullAlpha * to;
        body.color = color;
    }

    /// <summary>말풍선에 대사를 표시한다. 내용이 없으면 말풍선을 숨긴다.</summary>
    public void Say(string line)
    {
        bool hasLine = !string.IsNullOrWhiteSpace(line);
        speechBubble.SetActive(hasLine);
        if (hasLine)
        {
            speechText.text = line;
        }
    }
}
