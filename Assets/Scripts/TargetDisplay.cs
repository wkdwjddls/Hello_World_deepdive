using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using Random = UnityEngine.Random;

/// <summary>
/// 방문객 프리팹을 하나씩 화면 중앙에 서서히 등장시키고, 말풍선에 질문과 대사를 표시한다.
/// </summary>
public class TargetDisplay : MonoBehaviour
{
    [Header("등장할 방문객 프리팹 ")]
    [SerializeField] private Target[] targetPrefabs;
    [Tooltip("테스트용. 넣어 두면 위의 목록 대신 이 손님들만 등장한다. 비우면 원래대로 돌아간다")]
    [SerializeField] private Target[] onlyTargets;
    [Tooltip("켜면 판마다 등장 순서를 섞는다. 끄면 목록의 위에서부터 등장한다")]
    [SerializeField] private bool isShuffled = true;
    [Tooltip("판마다 첫 손님을 튜토리얼로 진행한다. 끄면 첫 손님부터 바로 실전이다")]
    [SerializeField] private bool startsWithTutorial = true;
    [SerializeField] private Transform spawnPoint;

    [Header("등장과 퇴장 (초)")]
    [Tooltip("손님이 서서히 나타나는 시간. 다 나타난 뒤에 질문하고 제한 시간이 흐른다")]
    [SerializeField, Min(0f)] private float appearDuration = 2f;
    [Tooltip("손님이 서서히 사라지는 시간")]
    [SerializeField, Min(0f)] private float leaveDuration = 1.8f;

    [Header("말풍선")]
    [SerializeField] private GameObject speechBubble;
    [SerializeField] private TypedText speechText;

    private Target[] roster;
    // 테스트 플레이에서 고른 첫 손님. 고르지 않았으면 null.
    private Target firstTarget;
    private int nextIndex;
    private string spokenLine;

    /// <summary>등장할 수 있는 모든 손님의 프리팹.</summary>
    public IReadOnlyList<Target> Guests => onlyTargets.Length > 0 ? onlyTargets : targetPrefabs;

    /// <summary>이번 판에 등장하는 손님의 수.</summary>
    public int GuestCount => roster.Length;

    /// <summary>아직 등장하지 않은 손님이 있는지 여부.</summary>
    public bool HasNext => nextIndex < roster.Length;

    /// <summary>손님이 다 사라졌을 때 호출된다.</summary>
    public event Action TargetLeft;

    /// <summary>새 손님이 다 나타났을 때 호출된다. 남은 손님이 없으면 null을 전달한다.</summary>
    public event Action<Target> TargetChanged;

    /// <summary>지금 질문하고 있는 손님. 없거나 아직 나타나는 중이면 null.</summary>
    public Target Current { get; private set; }

    /// <summary>
    /// 튜토리얼로 진행하는 첫 손님인지 여부. 이 손님은 의심하지 않고 시간이 다 돼도 떠나지 않으며, 컨닝은 모두 튜토리얼로 진행한다.
    /// </summary>
    public bool IsTutorial { get; private set; }

    /// <summary>손님의 말풍선. 할 말이 없으면 꺼져 있다.</summary>
    public RectTransform SpeechBubble => (RectTransform)speechBubble.transform;

    /// <summary>말풍선에 아직 글자가 나타나는 중인지 여부.</summary>
    public bool IsTyping => speechText.IsTyping;

    private IEnumerator Start()
    {
        Say(null);
        roster = isShuffled ? Guests.OrderBy(_ => Random.value).ToArray() : Guests.ToArray();
        if (firstTarget != null)
        {
            roster = roster.Where(each => each != firstTarget).Prepend(firstTarget).ToArray();
        }
        return ShowNext();
    }

    /// <summary>테스트용. 이 손님부터 튜토리얼 없이 시작한다. 첫 손님이 등장하기 전에 부른다.</summary>
    public void StartWith(Target prefab)
    {
        firstTarget = prefab;
        startsWithTutorial = false;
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
            IsTutorial = false;
            TargetLeft?.Invoke();
        }

        if (!HasNext)
        {
            TargetChanged?.Invoke(null);
            yield break;
        }

        IsTutorial = startsWithTutorial && nextIndex == 0;
        // 프리팹의 위치는 손님마다 등장 지점에서 비켜서는 거리이다.
        Target prefab = roster[nextIndex];
        Target next = Instantiate(prefab, spawnPoint.position + prefab.transform.position, Quaternion.identity);
        nextIndex++;
        yield return Fade(next, 0f, 1f, appearDuration);
        Current = next;
        SageAudio.Play("new_customer", 0.6f);
        Say(Current.Question);
        TargetChanged?.Invoke(Current);
    }

    private static IEnumerator Fade(Target target, float from, float to, float duration)
    {
        SpriteRenderer body = target.GetComponent<SpriteRenderer>();
        var expression = target.GetComponent<GuestExpression>();
        Color color = body.color;
        float fullAlpha = color.a;
        for (float t = 0f; t < duration; t += Time.deltaTime)
        {
            float shown = Mathf.SmoothStep(from, to, t / duration);
            color.a = fullAlpha * shown;
            body.color = color;
            if (expression != null)
            {
                expression.Presence = shown;
            }
            yield return null;
        }
        color.a = fullAlpha * to;
        body.color = color;
        if (expression != null)
        {
            expression.Presence = to;
        }
    }

    /// <summary>말풍선에 대사를 한 글자씩 표시한다. 이미 하고 있는 말이면 그대로 두고, 내용이 없으면 말풍선을 숨긴다.</summary>
    public void Say(string line)
    {
        bool hasLine = !string.IsNullOrWhiteSpace(line);
        speechBubble.SetActive(hasLine);
        if (hasLine && line != spokenLine)
        {
            speechText.Show(line);
        }
        spokenLine = hasLine ? line : null;
    }
}
