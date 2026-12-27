using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>크레딧을 화면 아래에서 위로 올린다. 다 올라가면 다음 씬으로 넘어간다.</summary>
public class CreditsRoll : MonoBehaviour
{
    [Tooltip("올릴 크레딧. 기준점(Pivot)이 위쪽이어야 한다")]
    [SerializeField] private RectTransform credits;
    [Tooltip("올라가는 속도")]
    [SerializeField, Min(1f)] private float speed = 110f;
    [Tooltip("크레딧이 끝난 뒤 이동할 씬")]
    [SerializeField] private string nextSceneName = "Main";

    private IEnumerator Start()
    {
        LayoutRebuilder.ForceRebuildLayoutImmediate(credits);
        // 화면 바로 아래에서 시작해 위로 완전히 지나간다. 도중에 화면 크기가 바뀔 수 있어 매번 다시 잰다.
        var screen = (RectTransform)credits.parent;
        for (float moved = 0f; moved < screen.rect.height + credits.rect.height; moved += speed * Time.deltaTime)
        {
            credits.localPosition = new Vector3(0f, moved - screen.rect.height * 0.5f, 0f);
            yield return null;
        }
        SceneFader.Load(nextSceneName);
    }
}
