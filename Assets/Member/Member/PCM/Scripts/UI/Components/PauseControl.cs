using UnityEngine;
using UnityEngine.EventSystems;
namespace PCM.UI.Components
{
    public class PauseControl : MonoBehaviour, IPointerClickHandler
    {
        public void OnPointerClick(PointerEventData e)
        {
            if(e.button==PointerEventData.InputButton.Left)GetComponentInParent<RuntimeUI>().TogglePause();
        }
    }
}
