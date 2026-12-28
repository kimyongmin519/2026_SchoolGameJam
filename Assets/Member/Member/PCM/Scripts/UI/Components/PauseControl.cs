using UnityEngine;
using UnityEngine.EventSystems;
namespace PCM.UI.Components
{
    public class PauseControl : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData e)
        {
            if (e.button != PointerEventData.InputButton.Left) return;
            var hud = GetComponentInParent<RuntimeUI>();
            if (hud == null) return;
            if (hud.menuView != null) hud.menuView.PlayClickSound();
            hud.TogglePause();
        }
    }
}
