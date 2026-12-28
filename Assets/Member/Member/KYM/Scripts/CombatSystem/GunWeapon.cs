using UnityEngine;

namespace KYM.CombatSystem
{
    // GunAttackModule can also be used by the transforming MeleeWeapon owner.
    [DisallowMultipleComponent]
    public class GunWeapon : Weapon
    {
        protected override void Awake()
        {
            base.Awake();
            if (GetModule<GunAttackModule>() == null)
                Debug.LogWarning("Add a GunAttackModule on a child object and assign its Fire Point.", this);
        }
    }
}
