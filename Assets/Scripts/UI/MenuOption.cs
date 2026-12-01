using System;
using UnityEngine;
using UnityEngine.EventSystems;

// Lets the mouse use a text of a runtime menu: the pointer highlights it while it is over it, and a left click picks it.
// It is not a Button on purpose. A Button is a Selectable, so a click would select it, and the Submit action of the event system
// would then press it again on Enter or Space. The menus are for the mouse only, so no key may pick a choice.
public class MenuOption : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerClickHandler
{
    public Action Entered;
    public Action Exited;
    public Action Clicked;

    public void OnPointerEnter(PointerEventData eventData) => Entered?.Invoke();

    public void OnPointerExit(PointerEventData eventData) => Exited?.Invoke();

    public void OnPointerClick(PointerEventData eventData)
    {
        // Only the left button picks, so a right click does not start a level or quit by accident.
        if (eventData.button == PointerEventData.InputButton.Left) Clicked?.Invoke();
    }
}
