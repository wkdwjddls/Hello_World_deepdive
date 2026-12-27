using UnityEngine;

/// <summary>설정창. 버튼의 On Click()에 Open / Close를 연결해 사용하고, Esc로도 닫는다. 설정을 바꾸는 일은 창 안의 SettingsControls가 한다.</summary>
public class SettingsWindow : MonoBehaviour
{
    [Tooltip("열고 닫을 창 (배경 가림막 포함)")]
    [SerializeField] private GameObject window;

    public bool IsOpen => window.activeSelf;

    private void Awake()
    {
        window.SetActive(false);
    }

    private void Update()
    {
        if (window.activeSelf && EscapeKey.TryUse())
        {
            Close();
        }
    }

    public void Open() => window.SetActive(true);

    public void Close() => window.SetActive(false);
}
