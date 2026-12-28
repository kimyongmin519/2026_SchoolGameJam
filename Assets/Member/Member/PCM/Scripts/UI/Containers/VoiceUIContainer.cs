using PCM.UI.Components;
using UnityEngine;
using DG.Tweening;

namespace PCM.UI.Containers
{
    public class VoiceUIContainer : MonoBehaviour
    {
        public HudInk wave, icon;
        VoiceWeapon voice;
        Tween iconTween;
        public void Bind(VoiceWeapon source)
        {
            voice=source;
            if(voice)voice.onStartSound.AddListener(SetWeapon);
        }
        public void Unbind()
        {
            iconTween?.Kill();
            if(voice)voice.onStartSound.RemoveListener(SetWeapon);
            voice=null;
        }
        public void SetWeapon(string label)
        {
            if (icon.weapon != label && Application.isPlaying && isActiveAndEnabled)
            {
                iconTween?.Kill();
                var initial = icon.transform.localScale;
                iconTween = DOTween.Sequence()
                    .Append(icon.transform.DOScale(initial * 1.07f, .06f).SetEase(Ease.OutSine))
                    .Append(icon.transform.DOScale(initial, .11f).SetEase(Ease.InOutSine))
                    .OnKill(() => { icon.transform.localScale = initial; iconTween = null; });
            }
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
