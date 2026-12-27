using UnityEngine;
using UnityEngine.UI;
using UnityEngine.EventSystems;

public sealed class SageUiBinding : MonoBehaviour, IPointerUpHandler
{
    private Slider slider;
    private TalkMenu talkBackground;

    public static void MarkBackground(Button button, TalkMenu menu)
    {
        if (!button.TryGetComponent<SageUiBinding>(out var binding))
        {
            binding = button.gameObject.AddComponent<SageUiBinding>();
            binding.Bind(button);
        }
        binding.talkBackground = menu;
    }

    private void OnClick()
    {
        if (!talkBackground) SageUiClick.Play();
    }

    public void Bind(Selectable widget)
    {
        if (widget is Button button)
            button.onClick.AddListener(OnClick);
        else if (widget is Toggle toggle)
            toggle.onValueChanged.AddListener(OnToggle);
        else slider = widget as Slider;
    }

    private void OnToggle(bool value) => SageUiClick.Play();

    public void OnPointerUp(PointerEventData data)
    {
        if (slider && slider.IsInteractable() && data.button == PointerEventData.InputButton.Left)
            SageUiClick.Play();
    }
}
