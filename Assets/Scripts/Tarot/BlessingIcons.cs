using UnityEngine;

/// <summary>지금 받은 축복을 작은 카드로 보여준다. 마우스를 올리면 내용을 알려준다.</summary>
public class BlessingIcons : MonoBehaviour
{
    [Tooltip("복제해서 사용할 카드 (비활성 상태로 둔다)")]
    [SerializeField] private BlessingIcon template;

    private void Awake()
    {
        Blessings.Changed += Refresh;
        Refresh();
    }

    private void OnDestroy()
    {
        Blessings.Changed -= Refresh;
    }

    private void Refresh()
    {
        foreach (Transform child in transform)
        {
            if (child != template.transform)
            {
                Destroy(child.gameObject);
            }
        }
        foreach (TarotCard card in Blessings.Active)
        {
            BlessingIcon icon = Instantiate(template, transform);
            icon.gameObject.SetActive(true);
            icon.Show(card);
        }
    }
}
