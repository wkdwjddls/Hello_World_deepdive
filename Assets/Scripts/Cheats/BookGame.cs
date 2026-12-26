using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>책 컨닝. 알아볼 수 없는 글자로 가득한 책을 좌우 페이지를 눌러 두 쪽씩 넘기며, 하나뿐인 읽을 수 있는 단어를 찾아 클릭한다.</summary>
public class BookGame : CheatGame
{
    private const int PagesPerSpread = 2;

    [Header("책 설정")]
    [Tooltip("전체 쪽수 (짝수)")]
    [SerializeField, Min(4)] private int pageCount = 10;
    [Tooltip("한 장을 넘기는 데 걸리는 시간(초)")]
    [SerializeField, Min(0f)] private float flipDuration = 0.25f;
    [Tooltip("쪽마다 돌아가며 쓰는 글자 그림")]
    [SerializeField] private Sprite[] scripts;
    [Tooltip("책장을 넘길 때 날리는 먼지")]
    [SerializeField] private ParticleStyle pageDust;

    [Header("연결 (왼쪽, 오른쪽 순서)")]
    [SerializeField] private Image[] pages;
    [SerializeField] private TMP_Text[] pageNumbers;
    [Tooltip("왼쪽 페이지. 누르면 이전 장으로 넘어간다")]
    [SerializeField] private Button previousButton;
    [Tooltip("오른쪽 페이지. 누르면 다음 장으로 넘어간다")]
    [SerializeField] private Button nextButton;
    [Tooltip("넘어가는 종이. 책등을 축으로 접히므로 Pivot X가 0이어야 한다")]
    [SerializeField] private RectTransform flippingSheet;

    [Header("숨은 단어")]
    [SerializeField] private Button wordButton;
    [SerializeField] private TMP_Text wordText;
    [SerializeField] private Color inkColor = Color.black;
    [SerializeField] private Color foundColor = Color.red;

    private int spread;
    private int wordPage;
    private Vector2 wordAnchor;
    private bool isFlipping;

    private int LastSpread => pageCount / PagesPerSpread - 1;

    private void Awake()
    {
        previousButton.onClick.AddListener(() => Flip(-1));
        nextButton.onClick.AddListener(() => Flip(1));
        wordButton.onClick.AddListener(OnWordClicked);
    }

    // 넘기는 도중에 창을 닫으면 코루틴이 멈추므로 상태를 되돌린다.
    private void OnDisable()
    {
        isFlipping = false;
        flippingSheet.gameObject.SetActive(false);
    }

    protected override void OnPrepare()
    {
        spread = 0;
        // 책을 펼치자마자 보이지 않도록 첫 두 쪽은 피한다.
        wordPage = Random.Range(PagesPerSpread, pageCount);
        wordAnchor = new Vector2(Random.Range(0.25f, 0.75f), Random.Range(0.12f, 0.88f));
        wordText.text = Piece;
        wordText.color = inkColor;
        Show();
    }

    private void Flip(int direction)
    {
        int next = spread + direction;
        if (isFlipping || IsFound || next < 0 || next > LastSpread)
        {
            return;
        }
        StartCoroutine(FlipRoutine(next, direction));
    }

    private IEnumerator FlipRoutine(int next, int direction)
    {
        isFlipping = true;
        spring.Punch(0.7f);
        particles.Emit(flippingSheet.position, pageDust);
        wordButton.gameObject.SetActive(false);
        flippingSheet.gameObject.SetActive(true);
        for (float t = 0f; t < flipDuration; t += Time.deltaTime)
        {
            flippingSheet.localScale = new Vector3(Mathf.Cos(t / flipDuration * Mathf.PI) * direction, 1f, 1f);
            yield return null;
        }
        flippingSheet.gameObject.SetActive(false);
        isFlipping = false;

        spread = next;
        Show();
    }

    private void Show()
    {
        for (int side = 0; side < PagesPerSpread; side++)
        {
            int page = spread * PagesPerSpread + side;
            pages[side].sprite = scripts[page % scripts.Length];
            pageNumbers[side].text = (page + 1).ToString();
        }
        previousButton.interactable = spread > 0;
        nextButton.interactable = spread < LastSpread;

        bool isWordHere = wordPage / PagesPerSpread == spread;
        wordButton.gameObject.SetActive(isWordHere);
        if (isWordHere)
        {
            var rect = (RectTransform)wordButton.transform;
            rect.SetParent(pages[wordPage % PagesPerSpread].transform, false);
            rect.anchorMin = rect.anchorMax = wordAnchor;
            rect.anchoredPosition = Vector2.zero;
        }
    }

    private void OnWordClicked()
    {
        wordText.color = foundColor;
        Complete();
    }
}
