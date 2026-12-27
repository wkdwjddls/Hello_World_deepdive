using TMPro;
using UnityEngine;

/// <summary>물건을 집었을 때 몇 단계인지와 달라진 점을 잠시 보여준다.</summary>
[RequireComponent(typeof(TMP_Text))]
public class StageBanner : MonoBehaviour
{
    [Tooltip("다 나타난 뒤 사라지기 시작할 때까지의 시간(초)")]
    [SerializeField, Min(0f)] private float showDuration = 2.6f;
    [SerializeField, Min(0.01f)] private float fadeDuration = 0.35f;

    private TMP_Text label;
    private float time;

    public void Show(CheatGame game)
    {
        label = GetComponent<TMP_Text>();
        label.text = $"{game.Stage}단계\n<size=75%>{game.Hint}</size>";
        time = 0f;
        gameObject.SetActive(true);
        Refresh();
    }

    public void Hide() => gameObject.SetActive(false);

    private void Update()
    {
        time += Time.deltaTime;
        if (time >= showDuration + fadeDuration * 2f)
        {
            Hide();
            return;
        }
        Refresh();
    }

    private void Refresh()
    {
        float leaving = (time - showDuration - fadeDuration) / fadeDuration;
        label.alpha = Mathf.Min(Mathf.Clamp01(time / fadeDuration), 1f - Mathf.Clamp01(leaving));
    }
}
