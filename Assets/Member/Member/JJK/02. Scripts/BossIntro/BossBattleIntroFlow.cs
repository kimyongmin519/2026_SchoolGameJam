using System.Collections;
using System.Collections.Generic;
using JJK.SceneLoad;
using KYM.Players;
using Member.Member.KYM.Scripts.Enemies.Boss;
using UnityEngine;

namespace JJK.BossIntro
{
    // 액터의 Awake/OnEnable 초기화 뒤, 첫 Update/FixedUpdate 전에 전투를 잠근다.
    [DefaultExecutionOrder(1000)]
    [DisallowMultipleComponent]
    public sealed class BossBattleIntroFlow : MonoBehaviour
    {
        [SerializeField] private BossIntro _intro;

        private readonly List<Behaviour> _disabledBehaviours = new();
        private readonly List<Rigidbody2D> _pausedBodies = new();

        private void Awake()
        {
            if (_intro == null)
            {
                Debug.LogError("Assign the scene's BossIntro on the battle scene's Level.", this);
                enabled = false;
                return;
            }

            foreach (PlayerController player in FindObjectsByType<PlayerController>(FindObjectsSortMode.None))
            {
                if (player.gameObject.scene != gameObject.scene) continue;
                DisableForIntro(player.GetComponent<PlayerInputReader>());
                DisableForIntro(player);
                DisableForIntro(player.GetModule<PlayerMovementModule>());
                PauseBody(player.GetComponent<Rigidbody2D>());
            }

            foreach (Boss boss in FindObjectsByType<Boss>(FindObjectsSortMode.None))
            {
                if (boss.gameObject.scene != gameObject.scene) continue;
                DisableForIntro(boss);
                PauseBody(boss.Body);
            }
        }

        private IEnumerator Start()
        {
            // 씬 전환의 검은 가림막이 열린 뒤 인트로 전체를 보여 준다.
            while (SceneLoader.IsLoading)
                yield return null;
            yield return null;

            _intro.Finished += HandleIntroFinished;
            _intro.Play();
        }

        private void DisableForIntro(Behaviour target)
        {
            if (target == null || !target.enabled) return;
            _disabledBehaviours.Add(target);
            target.enabled = false;
        }

        private void PauseBody(Rigidbody2D body)
        {
            if (body == null || !body.simulated) return;
            _pausedBodies.Add(body);
            body.linearVelocity = Vector2.zero;
            body.angularVelocity = 0f;
            body.simulated = false;
        }

        private void HandleIntroFinished()
        {
            // BossIntro가 Canvas를 숨긴 다음 보내는 신호에서만 전투를 시작한다.
            ReleaseActors();
            StopIntro();
        }

        private void ReleaseActors()
        {
            foreach (Rigidbody2D body in _pausedBodies)
            {
                if (body != null) body.simulated = true;
            }
            _pausedBodies.Clear();

            // 이동 모듈과 컨트롤러를 먼저 복구하고 Input System 액션을 마지막에 켠다.
            for (int index = _disabledBehaviours.Count - 1; index >= 0; index--)
            {
                Behaviour target = _disabledBehaviours[index];
                if (target != null) target.enabled = true;
            }
            _disabledBehaviours.Clear();
        }

        private void StopIntro()
        {
            if (_intro == null) return;
            _intro.Finished -= HandleIntroFinished;
            _intro.Stop();
        }

        private void OnDisable()
        {
            StopAllCoroutines();
            StopIntro();
            ReleaseActors();
        }
    }
}
