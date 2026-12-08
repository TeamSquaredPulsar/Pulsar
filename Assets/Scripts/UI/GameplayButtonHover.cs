using Pulsar.Settings.Input;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Pulsar.UI
{
public class GameplayButtonHover : MonoBehaviour,
    IPointerEnterHandler,
    IPointerExitHandler
{
    private bool _pointerInside;

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (_pointerInside)
        {
            return;
        }

        _pointerInside = true;
        InputReader.PointerEnteredGameplayUI();
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        Release();
    }

    private void OnDisable()
    {
        Release();
    }

    private void Release()
    {
        if (!_pointerInside)
        {
            return;
        }

        _pointerInside = false;
        InputReader.PointerExitedGameplayUI();
    }
}
}
