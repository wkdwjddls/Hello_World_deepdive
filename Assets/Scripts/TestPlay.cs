using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 임시 테스트 기능. 일시정지 메뉴에서 고른 손님과 단계로 판을 새로 시작한다. 고른 손님이 튜토리얼 없이 먼저 나오고, 나머지 손님은 원래대로 이어진다.
/// 타로카드를 골라 바로 축복으로 더할 수도 있다. 더한 카드는 이 메뉴로 새로 시작해도 이어지고, 다시 시작하기를 누르면 사라진다.
/// 없앨 때는 씬의 TestPanel 오브젝트와 PauseMenu 오브젝트의 이 컴포넌트, 이 파일, TargetDisplay의 StartWith()와 Guests, CheatGame.StartAt(), TarotDraw.Cards를 지운다.
/// </summary>
[DefaultExecutionOrder(-100)]
public class TestPlay : MonoBehaviour
{
    // 씬을 다시 불러온 뒤 고른 대로 시작하도록 기억해 둔다. 다시 시작하기를 누르면 원래대로 시작한다.
    private static bool isRequested;
    private static int guest;
    private static int stage = 1;
    private static int card;
    private static TarotCard[] keptCards = new TarotCard[0];

    [SerializeField] private PauseMenu menu;
    [SerializeField] private TargetDisplay display;
    [SerializeField] private CheatGame[] games;
    [SerializeField] private TarotDraw tarot;

    [Header("UI")]
    [SerializeField] private TMP_Text guestText;
    [SerializeField] private Button previousGuestButton;
    [SerializeField] private Button nextGuestButton;
    [SerializeField] private TMP_Text stageText;
    [SerializeField] private Button previousStageButton;
    [SerializeField] private Button nextStageButton;
    [SerializeField] private Button playButton;
    [SerializeField] private TMP_Text cardText;
    [SerializeField] private TMP_Text cardDescription;
    [SerializeField] private Button previousCardButton;
    [SerializeField] private Button nextCardButton;
    [SerializeField] private Button addCardButton;
    [SerializeField] private TMP_Text addCardText;

    private void Awake()
    {
        previousGuestButton.onClick.AddListener(() => MoveGuest(-1));
        nextGuestButton.onClick.AddListener(() => MoveGuest(1));
        previousStageButton.onClick.AddListener(() => MoveStage(-1));
        nextStageButton.onClick.AddListener(() => MoveStage(1));
        playButton.onClick.AddListener(Play);
        previousCardButton.onClick.AddListener(() => MoveCard(-1));
        nextCardButton.onClick.AddListener(() => MoveCard(1));
        addCardButton.onClick.AddListener(AddCard);
        Blessings.Changed += RefreshCard;
        MoveGuest(0);
        MoveStage(0);
        MoveCard(0);

        // 손님은 모든 Awake()가 끝난 뒤에 등장하므로 여기서 정하면 된다.
        if (!isRequested)
        {
            keptCards = new TarotCard[0];
        }
        else
        {
            isRequested = false;
            display.StartWith(display.Guests[guest]);
            foreach (CheatGame game in games)
            {
                game.StartAt(stage);
            }
        }
    }

    // TarotDraw가 Awake()에서 지난 판의 축복을 지운 뒤, 첫 손님이 등장하기 전에 더한다.
    private void Start()
    {
        foreach (TarotCard kept in keptCards)
        {
            Blessings.Add(kept);
        }
    }

    private void OnDestroy() => Blessings.Changed -= RefreshCard;

    private void MoveGuest(int step)
    {
        guest = Wrap(guest + step, display.Guests.Count);
        guestText.text = display.Guests[guest].TargetName;
    }

    private void MoveStage(int step)
    {
        stage = Wrap(stage - 1 + step, CheatGame.LastStage) + 1;
        stageText.text = $"{stage}단계";
    }

    private void MoveCard(int step)
    {
        if (tarot.Cards.Count > 0)
        {
            card = Wrap(card + step, tarot.Cards.Count);
        }
        RefreshCard();
    }

    // 같은 카드는 한 번만 받을 수 있다.
    private void RefreshCard()
    {
        bool hasCards = card < tarot.Cards.Count;
        addCardButton.gameObject.SetActive(hasCards);
        if (!hasCards)
        {
            return;
        }

        TarotCard shown = tarot.Cards[card];
        bool isAdded = Blessings.Active.Contains(shown);
        cardText.text = shown.Title;
        cardDescription.text = shown.Description;
        addCardText.text = isAdded ? "추가됨" : "카드 추가";
        addCardButton.interactable = !isAdded;
    }

    private void AddCard() => Blessings.Add(tarot.Cards[card]);

    private static int Wrap(int value, int count) => (value + count) % count;

    private void Play()
    {
        isRequested = true;
        keptCards = Blessings.Active.ToArray();
        menu.Leave(SceneManager.GetActiveScene().name);
    }
}
