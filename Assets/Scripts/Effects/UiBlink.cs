using UnityEngine;
using UnityEngine.UI;

/// <summary>가끔 눈을 깜빡인다. 원래 그림은 그대로 두고 잠깐 눈 감은 그림을 덮어 보여준다.</summary>
[RequireComponent(typeof(Image))]
public class UiBlink : MonoBehaviour
{
    [SerializeField] private Sprite closedSprite;
    [Tooltip("깜빡이는 간격 (초: 최소, 최대)")]
    [SerializeField] private Vector2 interval = new Vector2(1.5f, 4.5f);
    [SerializeField, Min(0f)] private float closedDuration = 0.13f;

    private Image image;
    private float timeLeft;
    private bool isClosed;

    /// <summary>표정이 바뀌면 눈 감은 그림도 함께 바꾼다.</summary>
    public Sprite ClosedSprite
    {
        set => closedSprite = value;
    }

    private void Awake()
    {
        image = GetComponent<Image>();
    }

    private void OnEnable()
    {
        SetClosed(false);
    }

    private void Update()
    {
        timeLeft -= Time.deltaTime;
        if (timeLeft <= 0f)
        {
            SetClosed(!isClosed);
        }
    }

    private void SetClosed(bool closed)
    {
        isClosed = closed;
        image.overrideSprite = closed ? closedSprite : null;
        timeLeft = closed ? closedDuration : Random.Range(interval.x, interval.y);
    }
}
