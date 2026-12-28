using PCM.UI.Components;
using UnityEngine;

namespace PCM.UI.Containers
{
    public class VoiceUIContainer : MonoBehaviour
    {
        public HudInk wave, icon;
        VoiceWeapon voice;
        public void Bind(VoiceWeapon source)
        {
            voice=source;
            if(voice)voice.onStartSound.AddListener(SetWeapon);
        }
        public void Unbind()
        {
            if(voice)voice.onStartSound.RemoveListener(SetWeapon);
            voice=null;
        }
        public void SetWeapon(string label)
        {
            icon.weapon=label;
            icon.SetVerticesDirty();
        }
        void LateUpdate()
        {
            if(!voice || !voice.isActiveAndEnabled || Time.timeScale==0)return;
            voice.ReadHudLevels(wave.levels);
            wave.SetVerticesDirty();
        }
    }
}
