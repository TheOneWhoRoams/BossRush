using UnityEngine;
using UnityEngine.EventSystems;

public class UiButtonHoverSound : MonoBehaviour, IPointerEnterHandler
{
    private UnityEngine.UI.Button _button;

    private void Awake()
    {
        _button = GetComponent<UnityEngine.UI.Button>();
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_button != null && _button.IsInteractable() == false)
        {
            return;
        }

        UiAudioService.PlayHover();
    }
}
