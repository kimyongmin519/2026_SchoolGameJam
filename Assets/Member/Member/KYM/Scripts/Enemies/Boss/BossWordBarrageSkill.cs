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
        [Tooltip("준비 모션 종료 후 AreaSweep 또는 Clap을 시작하기 전 대기 시간입니다.")]
        [SerializeField, Min(0f)] private float _concurrentSkillDelay = 0.5f;
        [Header("화면 밖 생성")]
        [Tooltip("미지정 시 Main Camera를 사용합니다. 맵 오른쪽과 화면 오른쪽 중 더 먼 위치에서 생성합니다.")]
        [SerializeField] private Camera _spawnCamera;
        [SerializeField, Min(0f)] private float _spawnOffset = 1f;
        [Header("비행 가속")]
        [SerializeField, Min(0.01f)] private float _initialSpeed = 2f;
        [SerializeField, Min(0f)] private float _acceleration = 6f;
        [SerializeField, Min(0.01f)] private float _maximumSpeed = 22f;

        private readonly List<string> _availableWords = new List<string>();
        private Rect _area;
        private int _spawned;
        private float _barrageElapsed;
        protected override float PatternDuration => Mathf.Max(0, _count - 1) * Mathf.Max(0.01f, _interval);
        internal bool CanContinueInBackground => IsRunning && HasFinishedPreparation;
        internal float ConcurrentSkillDelay => Mathf.Max(0f, _concurrentSkillDelay);
        internal void ContinueInBackground() => ReleaseAnimationControl();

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
            _barrageElapsed = 0f;
        }

        protected override void OnExecute() => Spawn();

        protected override void OnPatternTick(float deltaTime)
        {
            _barrageElapsed += deltaTime;
            while (_spawned < Mathf.Max(1, _count) && _barrageElapsed >= _spawned * Mathf.Max(0.01f, _interval))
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
            // Place the left edge of the entire word beyond both the arena and the camera.
            Vector2 size = Vector2.Scale(word.GetComponent<BoxCollider2D>().size,
                new Vector2(Mathf.Abs(word.transform.lossyScale.x), Mathf.Abs(word.transform.lossyScale.y)));
            GetHorizontalBounds(word.transform.position.z, out float left, out float right);
            position.x = right + Mathf.Max(0f, _spawnOffset) + size.x * 0.5f;
            float clearance = Mathf.Min(_area.height * 0.5f, Mathf.Max(padding, size.y * 0.5f + 0.02f));
            position.y = Mathf.Clamp(position.y, _area.yMin + clearance, _area.yMax - clearance);
            word.transform.position = position;
            Projectile projectile = word.GetComponent<Projectile>();
            projectile.Launch(Owner.transform, Vector2.left);
            float distance = position.x + size.x * 0.5f - left + Mathf.Max(0f, _spawnOffset);
            projectile.ConfigureFlight(Mathf.Max(0.01f, _initialSpeed), _acceleration,
                _maximumSpeed, GetFlightTime(distance) + 1f);
            _spawned++;
        }

        private void GetHorizontalBounds(float z, out float left, out float right)
        {
            left = _area.xMin;
            right = _area.xMax;
            Camera camera = _spawnCamera != null ? _spawnCamera : Camera.main;
            if (camera == null)
                return;
            var plane = new Plane(Vector3.forward, new Vector3(0f, 0f, z));
            for (int i = 0; i < 4; i++)
            {
                Ray ray = camera.ViewportPointToRay(new Vector3(i % 2, i / 2, 0f));
                if (!plane.Raycast(ray, out float distance))
                    continue;
                float x = ray.GetPoint(distance).x;
                left = Mathf.Min(left, x);
                right = Mathf.Max(right, x);
            }
        }

        private float GetFlightTime(float distance)
        {
            float start = Mathf.Max(0.01f, _initialSpeed);
            float maximum = Mathf.Max(start, _maximumSpeed);
            float acceleration = Mathf.Max(0f, _acceleration);
            if (acceleration <= 0.0001f || maximum <= start)
                return distance / start;
            float accelerationTime = (maximum - start) / acceleration;
            float accelerationDistance = (start + maximum) * 0.5f * accelerationTime;
            if (distance <= accelerationDistance)
                return (Mathf.Sqrt(start * start + 2f * acceleration * distance) - start) / acceleration;
            return accelerationTime + (distance - accelerationDistance) / maximum;
        }
    }
}
