using UnityEngine;
using UnityEngine.UI;

/// <summary>영역 안 곳곳에서 별이 반짝였다 사라진다. 게임이 멈춰 있어도 움직인다.</summary>
public class UiTwinkle : MonoBehaviour
{
    [Tooltip("복제해서 사용할 별 (비활성 상태로 둔다)")]
    [SerializeField] private Image template;
    [SerializeField, Min(1)] private int count = 40;
    [Tooltip("별의 크기 (최소, 최대)")]
    [SerializeField] private Vector2 sizeRange = new Vector2(10f, 34f);
    [Tooltip("한 번 반짝이는 시간 (초: 최소, 최대)")]
    [SerializeField] private Vector2 lifeRange = new Vector2(2f, 5f);
    [Tooltip("떠오르는 속도")]
    [SerializeField, Min(0f)] private float riseSpeed = 8f;

    private Star[] stars;

    private struct Star
    {
        public Image image;
        public float age;
        public float life;
    }

    private void Awake()
    {
        stars = new Star[count];
        for (int i = 0; i < count; i++)
        {
            stars[i].image = Instantiate(template, transform);
            stars[i].image.gameObject.SetActive(true);
            Place(ref stars[i]);
            // 처음부터 저마다 다른 밝기로 보이게 한다.
            stars[i].age = Random.value * stars[i].life;
        }
    }

    private void Update()
    {
        for (int i = 0; i < stars.Length; i++)
        {
            stars[i].age += Time.unscaledDeltaTime;
            if (stars[i].age >= stars[i].life)
            {
                Place(ref stars[i]);
            }

            Image image = stars[i].image;
            image.rectTransform.anchoredPosition += Vector2.up * (riseSpeed * Time.unscaledDeltaTime);
            Color color = template.color;
            color.a *= Mathf.Sin(stars[i].age / stars[i].life * Mathf.PI);
            image.color = color;
        }
    }

    private void Place(ref Star star)
    {
        Rect area = ((RectTransform)transform).rect;
        star.age = 0f;
        star.life = Random.Range(lifeRange.x, lifeRange.y);
        RectTransform rect = star.image.rectTransform;
        rect.anchoredPosition = new Vector2(Random.Range(area.xMin, area.xMax), Random.Range(area.yMin, area.yMax));
        // 작은 별이 더 많게 한다.
        rect.sizeDelta = Vector2.one * Mathf.Lerp(sizeRange.x, sizeRange.y, Random.value * Random.value);
    }
}
