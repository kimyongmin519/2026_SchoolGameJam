using System;
using KYM.CombatSystem;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossBouncingShotSkill : BossAnimationAttackSkill
    {
        [SerializeField] private Projectile _projectilePrefab;
        [SerializeField] private Transform _firePoint;
        [Tooltip("-1은 수명이 끝날 때까지 반사합니다.")]
        [SerializeField, Min(-1)] private int _wallBounces = -1;

        public event Action ProjectileFired;

        protected override float PatternDuration => 0f;
        protected override bool CanExecute(Boss boss) => base.CanExecute(boss) && _projectilePrefab != null;

        protected override void OnExecute()
        {
            Vector2 position = _firePoint != null ? (Vector2)_firePoint.position : Owner.Body.position;
            Projectile shot = Instantiate(_projectilePrefab, position, Quaternion.identity);
            shot.gameObject.SetActive(true);
            shot.SetWallBounces(_wallBounces);
            shot.Launch(Owner.transform, (Vector2)Owner.Target.position - position);
            ProjectileFired?.Invoke();
        }
    }
}
