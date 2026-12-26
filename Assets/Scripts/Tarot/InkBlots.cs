using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>저주에 걸려 있으면, 손님이 질문하는 동안 화면 곳곳에 먹물이 튀어 앞을 가린다. 클릭은 막지 않는다.</summary>
public class InkBlots : MonoBehaviour
{
    private const float SplashDuration = 0.18f;
    private const float FadeDuration = 1.5f;

    [SerializeField] private AnswerJudge judge;
    [Tooltip("복제해서 사용할 얼룩 (비활성 상태로 둔다)")]
    [SerializeField] private Image template;
    [Tooltip("얼룩의 크기 (최소, 최대)")]
    [SerializeField] private Vector2 size = new Vector2(320f, 520f);
    [Tooltip("얼룩 하나가 남아 있는 시간(초)")]
    [SerializeField, Min(2f)] private float lifetime = 8f;
    [Tooltip("1초에 흘러내리는 거리")]
    [SerializeField, Min(0f)] private float dripSpeed = 9f;

    private readonly List<Blot> blots = new List<Blot>();
    private float wait;

    private class Blot
    {
        public Image image;
        public float age;
    }

    private void Update()
    {
        if (!Debuffs.Has(DebuffKind.Ink) || !judge.IsAsking)
        {
            Clear();
            return;
        }

        wait -= Time.deltaTime;
        if (wait <= 0f)
        {
            // 저주의 세기는 한꺼번에 남아 있는 얼룩의 수다.
            wait = lifetime / Debuffs.Amount(DebuffKind.Ink, 1f);
            Splash();
        }
        for (int i = blots.Count - 1; i >= 0; i--)
        {
            Age(blots[i]);
            if (blots[i].age >= lifetime)
            {
                Destroy(blots[i].image.gameObject);
                blots.RemoveAt(i);
            }
        }
    }

    private void Splash()
    {
        Image image = Instantiate(template, transform);
        Rect area = ((RectTransform)transform).rect;
        image.rectTransform.sizeDelta = Vector2.one * Random.Range(size.x, size.y);
        image.rectTransform.anchoredPosition = new Vector2(
            Random.Range(area.xMin, area.xMax) * 0.85f,
            Random.Range(area.yMin, area.yMax) * 0.8f);
        image.rectTransform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-35f, 35f));
        image.gameObject.SetActive(true);
        blots.Add(new Blot { image = image });
    }

    private void Age(Blot blot)
    {
        blot.age += Time.deltaTime;
        float splash = Mathf.Clamp01(blot.age / SplashDuration);
        blot.image.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.4f, 1f, 1f - (1f - splash) * (1f - splash));
        blot.image.rectTransform.anchoredPosition += Vector2.down * (dripSpeed * Time.deltaTime);
        Color color = blot.image.color;
        color.a = template.color.a * Mathf.Min(splash, Mathf.Clamp01((lifetime - blot.age) / FadeDuration));
        blot.image.color = color;
    }

    private void Clear()
    {
        foreach (Blot blot in blots)
        {
            Destroy(blot.image.gameObject);
        }
        blots.Clear();
        wait = 1f;
    }
}
