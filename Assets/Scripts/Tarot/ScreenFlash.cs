using UnityEngine;
using UnityEngine.UI;

/// <summary>저주에 걸려 있으면, 손님이 질문하는 동안 가끔 화면이 번쩍여 앞이 보이지 않는다.</summary>
[RequireComponent(typeof(Image))]
public class ScreenFlash : MonoBehaviour
{
    [SerializeField] private AnswerJudge judge;
    [Tooltip("번쩍임이 가라앉는 시간(초)")]
    [SerializeField, Min(0.1f)] private float fadeDuration = 1.1f;
    [SerializeField, Range(0f, 1f)] private float brightness = 0.9f;
    [Tooltip("다음 번쩍임까지의 시간이 달라지는 비율 (최소, 최대). 눈이 아프지 않도록 너무 잦지 않게 한다")]
    [SerializeField] private Vector2 variation = new Vector2(0.7f, 1.3f);

    private Image image;
    private float wait;
    private float light;

    private void Awake()
    {
        image = GetComponent<Image>();
        Refresh();
    }

    private void Update()
    {
        if (!Debuffs.Has(DebuffKind.Flash) || !judge.IsAsking)
        {
            light = 0f;
            wait = NextWait();
        }
        else
        {
            light = Mathf.MoveTowards(light, 0f, Time.deltaTime / fadeDuration);
            wait -= Time.deltaTime;
            if (wait <= 0f)
            {
                wait = NextWait();
                light = 1f;
            }
        }
        Refresh();
    }

    // 저주의 세기는 번쩍이는 간격(초)이다.
    private float NextWait()
    {
        return Debuffs.Amount(DebuffKind.Flash, 1f) * Random.Range(variation.x, variation.y);
    }

    private void Refresh()
    {
        image.color = new Color(image.color.r, image.color.g, image.color.b, brightness * light);
        image.enabled = light > 0f;
    }
}
