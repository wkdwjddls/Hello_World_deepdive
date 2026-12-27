using UnityEngine;

/// <summary>타로카드 한 장. 고르면 다음 손님부터 축복을 받는다.</summary>
[CreateAssetMenu(menuName = "Tarot Card")]
public class TarotCard : ScriptableObject
{
    [SerializeField] private BlessingKind kind;
    [Tooltip("축복의 세기. 뜻은 아래 메모에 있다. 바꾸면 설명의 숫자도 함께 고친다")]
    [SerializeField] private float amount = 1f;
    [Tooltip("amount의 뜻 (개발자용 메모)")]
    [SerializeField] private string amountNote;

    [Header("카드에 보이는 것")]
    [SerializeField] private string numeral;
    [SerializeField] private string cardName;
    [SerializeField] private Sprite art;
    [Tooltip("점성술에서 이 카드에 대응하는 별자리나 행성의 기호")]
    [SerializeField] private Sprite sign;
    [SerializeField] private string signName;
    [SerializeField] private string title;
    [SerializeField, TextArea(2, 3)] private string description;

    public BlessingKind Kind => kind;
    public float Amount => amount;
    public string Numeral => numeral;
    public string CardName => cardName;
    public Sprite Art => art;
    public Sprite Sign => sign;
    public string SignName => signName;

    /// <summary>카드에 가장 크게 보이는 제목. 받은 축복을 알려주는 아이콘의 설명에도 쓴다.</summary>
    public string Title => title;
    public string Description => description;
}
