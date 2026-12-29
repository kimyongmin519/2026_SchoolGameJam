using System;
using System.Collections.Generic;
using KYM.CombatSystem;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace KYM.Enemies.Bosses
{
    public class BossWordBarrageSkill : BossAnimationAttackSkill
    {
        [SerializeField] private WordProjectileVisual _projectilePrefab;
        [SerializeField] private string[] _words = Array.Empty<string>();
        [SerializeField, Min(1)] private int _count = 8;
        [SerializeField, Min(0.01f)] private float _interval = 0.25f;
        [SerializeField, Min(0f)] private float _verticalPadding = 0.5f;

        private readonly List<string> _availableWords = new List<string>();
        private Rect _area;
        private int _spawned;
        private float _elapsed;
        protected override float PatternDuration => Mathf.Max(0, _count - 1) * Mathf.Max(0.01f, _interval);

        protected override bool CanExecute(Boss boss) => base.CanExecute(boss) &&
            _projectilePrefab != null && boss.GetModule<BossArenaModule>() != null &&
            _words != null && Array.Exists(_words, word => !string.IsNullOrWhiteSpace(word));

        protected override void OnPreparing()
        {
            _area = Owner.GetModule<BossArenaModule>().Area;
            _availableWords.Clear();
            foreach (string word in _words)
                if (!string.IsNullOrWhiteSpace(word))
                    _availableWords.Add(word);
            _spawned = 0;
            _elapsed = 0f;
        }

        protected override void OnExecute() => Spawn();

        protected override void OnPatternTick(float deltaTime)
        {
            _elapsed += deltaTime;
            while (_spawned < Mathf.Max(1, _count) && _elapsed >= _spawned * Mathf.Max(0.01f, _interval))
                Spawn();
        }

        private void Spawn()
        {
            float padding = Mathf.Clamp(_verticalPadding, 0f, _area.height * 0.5f);
            Vector2 position = new Vector2(_area.xMax,
                UnityEngine.Random.Range(_area.yMin + padding, _area.yMax - padding));
            WordProjectileVisual word = Instantiate(_projectilePrefab, position, Quaternion.identity);
            word.gameObject.SetActive(true);
            word.SetWord(_availableWords[UnityEngine.Random.Range(0, _availableWords.Count)]);
            // Keep the whole word inside the right boundary so the spawn wall does not consume it.
            Vector2 size = Vector2.Scale(word.GetComponent<BoxCollider2D>().size,
                new Vector2(Mathf.Abs(word.transform.lossyScale.x), Mathf.Abs(word.transform.lossyScale.y)));
            position.x -= Mathf.Min(_area.width * 0.5f, size.x * 0.5f + 0.02f);
            float clearance = Mathf.Min(_area.height * 0.5f, Mathf.Max(padding, size.y * 0.5f + 0.02f));
            position.y = Mathf.Clamp(position.y, _area.yMin + clearance, _area.yMax - clearance);
            word.transform.position = position;
            word.GetComponent<Projectile>().Launch(Owner.transform, Vector2.left);
            _spawned++;
        }
    }
}
