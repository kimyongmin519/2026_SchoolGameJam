using System.Collections;
using GDH;
using JJK.SceneLoad;
using KYM.CombatSystem;
using Member.Member.KYM.Scripts.Enemies.Boss;
using PCM.UI;
using UnityEngine;

namespace JJK.Progress
{
    [DisallowMultipleComponent]
    public sealed class BossBattleFlow : MonoBehaviour
    {
        private HealthModule _health;
        private BossClearUI _clearUI;
        private string _scenePath;
        private bool _cleared;
        private bool _leaving;
        private readonly WordWeaponInventory _startingWords = new WordWeaponInventory();

        public void RestoreStartingWords() => WordWeaponSession.Inventory.CopyFrom(_startingWords);

        private void Start()
        {
            _scenePath = gameObject.scene.path;
            _startingWords.CopyFrom(WordWeaponSession.Inventory);
            foreach (Boss boss in FindObjectsByType<Boss>(FindObjectsSortMode.None))
            {
                if (boss.gameObject.scene != gameObject.scene) continue;
                _health = boss.Health;
                break;
            }

            foreach (BossClearUI clearUI in FindObjectsByType<BossClearUI>(FindObjectsSortMode.None))
            {
                if (clearUI.gameObject.scene != gameObject.scene) continue;
                _clearUI = clearUI;
                break;
            }

            if (_health) _health.OnDeath += HandleBossDeath;
            if (_clearUI) _clearUI.PresentationFinished += HandlePresentationFinished;
        }

        private void OnDestroy()
        {
            if (_health) _health.OnDeath -= HandleBossDeath;
            if (_clearUI) _clearUI.PresentationFinished -= HandlePresentationFinished;
        }

        private void HandleBossDeath()
        {
            foreach (var player in FindObjectsByType<KYM.Players.PlayerController>(FindObjectsSortMode.None))
                if (player.gameObject.scene == gameObject.scene)
                    player.Health?.GrantInvulnerabilityUntilReset();

            if (_cleared || !StageProgress.TryClearBoss(_scenePath)) return;
            _cleared = true;

            // 개별 보스 클리어에서는 단어를 유지하고, 현재 준비된 마지막 보스에서만 비운다.
            if (!StageProgress.HasNextBoss) WordWeaponSession.GameClear();
            if (!_clearUI || !_clearUI.isActiveAndEnabled)
                StartCoroutine(ReturnAfterDelay());
        }

        private IEnumerator ReturnAfterDelay()
        {
            yield return new WaitForSecondsRealtime(1.2f);
            HandlePresentationFinished();
        }

        private void HandlePresentationFinished()
        {
            if (!_cleared || _leaving) return;
            _leaving = true;
            StartCoroutine(ReturnToProgress());
        }

        private IEnumerator ReturnToProgress()
        {
            while (SceneLoader.IsLoading)
                yield return null;

            SceneLoader.Load(StageProgress.ProgressScene);
        }
    }
}
