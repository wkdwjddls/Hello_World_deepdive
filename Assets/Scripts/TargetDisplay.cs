using System;
using TMPro;
using UnityEngine;

/// <summary>
/// 검사 대상 프리팹을 순서대로 화면 중앙에 등장시키고, 말풍선에 대사를 표시한다.
/// </summary>
public class TargetDisplay : MonoBehaviour
{
    [Header("등장할 대상 프리팹 (위에서부터 순서대로)")]
    [SerializeField] private Target[] targetPrefabs;
    [SerializeField] private Transform spawnPoint;

    [Header("말풍선")]
    [SerializeField] private GameObject speechBubble;
    [SerializeField] private TMP_Text speechText;

    private int nextIndex;

    /// <summary>화면의 대상이 바뀔 때 호출된다. 남은 대상이 없으면 null을 전달한다.</summary>
    public event Action<Target> TargetChanged;

    /// <summary>현재 화면에 있는 대상. 없으면 null.</summary>
    public Target Current { get; private set; }

    private void Start()
    {
        ShowNext();
    }

    /// <summary>다음 대상을 등장시킨다. 남은 대상이 없으면 화면을 비우고 false를 반환한다.</summary>
    public bool ShowNext()
    {
        if (Current != null)
        {
            Destroy(Current.gameObject);
            Current = null;
        }

        if (nextIndex >= targetPrefabs.Length)
        {
            Say(null);
            TargetChanged?.Invoke(null);
            return false;
        }

        Current = Instantiate(targetPrefabs[nextIndex], spawnPoint.position, Quaternion.identity);
        nextIndex++;
        Say(Current.AppearLine);
        TargetChanged?.Invoke(Current);
        return true;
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
