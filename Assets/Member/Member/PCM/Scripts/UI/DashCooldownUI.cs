using KYM.Players;
using PCM.UI.Components;
using UnityEngine;
using UnityEngine.UI;

namespace PCM.UI
{
    public sealed class DashCooldownUI : MonoBehaviour
    {
        [SerializeField] private PlayerDashSkill skill;
        [SerializeField] private Image art;
        [SerializeField] private Image cooldownShade;
        [SerializeField] private Text timer;
        private int lastTenths = -1;

        public void Bind(PlayerDashSkill source) => skill = source;

        private void LateUpdate()
        {
            bool available = skill && skill.isActiveAndEnabled;
            art.color = available ? Color.white : new Color32(115, 115, 115, 255);
            if (!available)
            {
                cooldownShade.fillAmount = 0f;
                timer.text = "";
                lastTenths = -1;
                return;
            }

            float remaining = skill.CooldownNormalized;
            cooldownShade.fillAmount = remaining;
            int tenths = Mathf.CeilToInt(skill.CooldownRemaining * 10f);
            if (tenths == lastTenths) return;
            lastTenths = tenths;
            timer.text = tenths > 0 ? $"{tenths / 10f:0.0}" : "";
        }
    }
}
