using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

/// <summary>설정창. 버튼의 On Click()에 Open / Close를 연결해 사용하고, Esc로도 닫는다.</summary>
public class SettingsWindow : MonoBehaviour
{
    [Tooltip("열고 닫을 창 (배경 가림막 포함)")]
    [SerializeField] private GameObject window;
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeText;
    [SerializeField] private Toggle fullscreenToggle;

    private void Awake()
    {
        window.SetActive(false);
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
    }

    private void Update()
    {
        if (window.activeSelf && Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame)
        {
            Close();
        }
    }

    public void Open()
    {
        volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
        fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        ShowVolume(GameSettings.Volume);
        window.SetActive(true);
    }

    public void Close()
    {
        window.SetActive(false);
        PlayerPrefs.Save();
    }

    private void OnVolumeChanged(float value)
    {
        GameSettings.Volume = value;
        ShowVolume(value);
    }

    private void OnFullscreenChanged(bool isOn)
    {
        GameSettings.Fullscreen = isOn;
    }

    private void ShowVolume(float value)
    {
        volumeText.text = $"{Mathf.RoundToInt(value * 100f)}%";
    }
}
