using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>음량과 전체 화면을 바꾸는 조작부. 나타날 때마다 지금 설정을 보여 주고, 사라질 때 저장한다.</summary>
public class SettingsControls : MonoBehaviour
{
    [SerializeField] private Slider volumeSlider;
    [SerializeField] private TMP_Text volumeText;
    [SerializeField] private Toggle fullscreenToggle;

    private void Awake()
    {
        volumeSlider.onValueChanged.AddListener(OnVolumeChanged);
        fullscreenToggle.onValueChanged.AddListener(OnFullscreenChanged);
    }

    private void OnEnable()
    {
        volumeSlider.SetValueWithoutNotify(GameSettings.Volume);
        fullscreenToggle.SetIsOnWithoutNotify(GameSettings.Fullscreen);
        ShowVolume(GameSettings.Volume);
    }

    private void OnDisable() => PlayerPrefs.Save();

    private void OnVolumeChanged(float value)
    {
        GameSettings.Volume = value;
        ShowVolume(value);
    }

    private void OnFullscreenChanged(bool isOn) => GameSettings.Fullscreen = isOn;

    private void ShowVolume(float value) => volumeText.text = $"{Mathf.RoundToInt(value * 100f)}%";
}
