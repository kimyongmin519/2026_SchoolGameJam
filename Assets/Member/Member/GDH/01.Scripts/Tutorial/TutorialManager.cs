using GGMLib.SoundSystem;
using JJK.SceneLoad;
using KYM.AudioSystem;
using KYM.CombatSystem;
using KYM.Players;
using System;
using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using static PCM.WordBoard;

namespace GDH
{
    /// <summary>튜토리얼을 순서대로 진행한다. 단어판 단계를 모두 끝내면 고른 단어를 무기로 써 보는 연습이 이어진다.</summary>
    public class TutorialManager : MonoBehaviour
    {
        private const int PracticeCount = 7;

        [SerializeField] private TutorialGuideUI guide;
        [Tooltip("끝나거나 Esc를 누르면 넘어갈 씬. Build Profiles의 씬 목록에 있어야 한다.")]
        [SerializeField] private string nextScene = "Assets/Member/Member/JJK/01. Scenes/Title.unity";

        [Header("단어판")]
        [SerializeField] private TutorialBoardView boardView;
        [Tooltip("위에서부터 순서대로 진행한다. 마지막 판에서 고른 단어가 연습용 무기가 된다.")]
        [SerializeField] private TutorialBoardSO[] boards;

        [Header("무기 연습")]
        [Tooltip("단어판이 끝날 때까지 꺼 둘 연습장")]
        [SerializeField] private GameObject practiceRoot;
        [SerializeField] private Transform player;
        [SerializeField] private TextWeaponModule weapon;
        [SerializeField] private TutorialDummy dummy;
        [SerializeField] private TutorialShooter shooter;
        [SerializeField, Min(0.1f)] private float moveDistance = 3f;
        [SerializeField, Min(1)] private int swingCount = 3;
        [Tooltip("연습을 하나 끝낸 뒤 다음으로 넘어가기까지 기다리는 시간")]
        [SerializeField, Min(0f)] private float practiceDelay = 1.8f;
        [SerializeField] private TutorialGuideText moveGuide;
        [SerializeField] private TutorialGuideText dashGuide;
        [SerializeField] private TutorialGuideText swingGuide;
        [SerializeField] private TutorialGuideText chargeGuide;
        [SerializeField] private TutorialGuideText reflectGuide;
        [SerializeField] private TutorialGuideText throwGuide;
        [SerializeField] private TutorialGuideText pickUpGuide;
        [SerializeField] private TutorialGuideText finishGuide;
        [SerializeField] private SoundClipSO tutorialBGMClip;
        [SerializeField] private BGMManager bgmPlayer;

        private PlayerMovementModule _movement;
        private HealthModule _playerHealth;
        private TutorialBoardSO _board;
        private Cell _selected;
        private bool _cleared;
        private bool _timeEnded;
        private int _step;
        private int _dashes;
        private int _swingHits;
        private int _chargeHits;
        private int _reflections;
        private int _throwHits;

        private string Progress => $"{_step} / {boards.Length + PracticeCount}";

        [ContextMenu("튜토리얼 기록 지우기")]
        private void ForgetTutoHistory()
        {
            PlayerPrefs.SetFloat("Tutorial", 0);
            PlayerPrefs.Save();
        }
        private void Awake()
        {
            practiceRoot.SetActive(false);
            _movement = player.GetComponentInChildren<PlayerMovementModule>(true);
            _playerHealth = player.GetComponentInChildren<HealthModule>(true);
            bgmPlayer.PlayBGM(tutorialBGMClip);
        }

        private void OnEnable()
        {
            boardView.OnWordSelected += HandleWordSelected;
            boardView.OnWordRejected += HandleWordRejected;
            boardView.OnTimeEnded += HandleTimeEnded;
            dummy.OnHit += HandleDummyHit;
            shooter.OnReflected += HandleReflected;
            _movement.DashFinished += HandleDashFinished;
            _playerHealth.OnDamaged += HandlePlayerDamaged;
        }

        private void OnDisable()
        {
            boardView.OnWordSelected -= HandleWordSelected;
            boardView.OnWordRejected -= HandleWordRejected;
            boardView.OnTimeEnded -= HandleTimeEnded;
            dummy.OnHit -= HandleDummyHit;
            shooter.OnReflected -= HandleReflected;
            _movement.DashFinished -= HandleDashFinished;
            _playerHealth.OnDamaged -= HandlePlayerDamaged;
        }

        // 연습에 쓴 단어가 실제 게임으로 넘어가지 않게 한다.
        private void OnDestroy() => WordWeaponSession.GameClear();

        private IEnumerator Start()
        {
            WordWeaponSession.GameClear();
            foreach (TutorialBoardSO board in boards)
                yield return PlayBoard(board);

            guide.Hide();
            yield return boardView.PlayWalls(StartPractice);

            Vector3 lastPosition = player.position;
            float moved = 0f;
            yield return PlayPractice(moveGuide, () => moveGuide.Task, () =>
            {
                moved += Vector3.Distance(player.position, lastPosition);
                lastPosition = player.position;
                return moved >= moveDistance;
            });

            _dashes = 0;
            yield return PlayPractice(dashGuide, () => dashGuide.Task, () => _dashes > 0);

            _swingHits = 0;
            yield return PlayPractice(swingGuide,
                () => weapon.IsUnarmed ? pickUpGuide.Task : $"{swingGuide.Task} ({_swingHits}/{swingCount})",
                () => _swingHits >= swingCount);

            _chargeHits = 0;
            yield return PlayPractice(chargeGuide,
                () => weapon.IsUnarmed ? pickUpGuide.Task : chargeGuide.Task, () => _chargeHits > 0);

            _reflections = 0;
            shooter.StartShooting(player);
            yield return PlayPractice(reflectGuide, GetReflectTask, () => _reflections > 0);

            _throwHits = 0;
            yield return PlayPractice(throwGuide,
                () => weapon.IsUnarmed ? pickUpGuide.Task : throwGuide.Task, () => _throwHits > 0);

            yield return PlayPractice(pickUpGuide, () => pickUpGuide.Task, () => !weapon.IsUnarmed);

            guide.Show("", finishGuide);
            while (!IsSpacePressed()) yield return null;
            PlayerPrefs.SetInt("Tutorial", 1);
            SceneLoader.Load(nextScene);
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.backspaceKey.wasPressedThisFrame)
            {
                PlayerPrefs.SetInt("Tutorial", 1);
                SceneLoader.Load(nextScene);
            }
        }

        private IEnumerator PlayBoard(TutorialBoardSO board)
        {
            _step++;
            _board = board;
            _cleared = false;
            _timeEnded = false;
            guide.Show(Progress, board.Guide);
            boardView.ShowBoard(board);
            if (board.IsTimed)
            {
                yield return WaitForContinue("클릭해서 시작 ▶");
                boardView.StartRound();
            }

            while (!_cleared)
            {
                yield return null;
                if (!_timeEnded) continue;

                guide.ShowBad("시간이 끝나면 단어를 얻지 못해요. 한 번 더 해 봐요!", true);
                yield return WaitForContinue("클릭해서 다시 도전 ▶");
                _timeEnded = false;
                guide.ShowTask(board.Guide.Task);
                boardView.ShowBoard(board);
                boardView.StartRound();
            }

            guide.ShowGood(string.Format(board.Guide.Success, _selected.Word.text, $"{_selected.Power:0.##}"));
            yield return WaitForContinue("클릭해서 계속 ▶");
        }

        private IEnumerator PlayPractice(TutorialGuideText text, Func<string> getTask, Func<bool> isDone)
        {
            _step++;
            guide.Show(Progress, text);
            while (!isDone())
            {
                guide.ShowTask(getTask());
                yield return null;
            }

            // 던진 단어는 바로 주울 수 있으므로, 칭찬할 말이 없는 단계는 기다리지 않고 넘어간다.
            if (string.IsNullOrEmpty(text.Success)) yield break;
            guide.ShowGood(text.Success);
            yield return new WaitForSeconds(practiceDelay);
        }

        private void StartPractice()
        {
            // 플레이어가 켜질 때 이미 단어를 쥐고 있도록 먼저 넣는다.
            WordWeaponSession.Inventory.Acquire(_selected.Word.text);
            practiceRoot.SetActive(true);
        }

        private void HandleWordSelected(Cell result)
        {
            _selected = result;
            bool matched = boardView.IsConditionMatched(result.Word.text);
            _cleared = _board.ClearGoal switch
            {
                TutorialBoardSO.Goal.MatchCondition => matched,
                TutorialBoardSO.Goal.AvoidCondition => !matched,
                TutorialBoardSO.Goal.MinPower => result.Power >= _board.MinPower,
                _ => true
            };

            if (_cleared)
            {
                boardView.CompleteBoard();
                return;
            }
            guide.ShowBad(string.Format(_board.WrongWord, result.Word.text, $"{result.Power:0.##}"));
            boardView.ShowHint();
        }

        private void HandleWordRejected(bool singleCell)
        {
            guide.ShowBad(singleCell ? "누른 채로 다음 글자까지 끌어야 해요." : "사전에 없는 단어예요. 다른 글자를 이어 보세요.");
            if (!singleCell) boardView.ShowHint();
        }

        private void HandleTimeEnded() => _timeEnded = true;

        private string GetReflectTask()
        {
            if (weapon.IsUnarmed) return pickUpGuide.Task;
            return shooter.IsTargetTooClose ? "허수아비에게서 멀리 떨어지면 탄환이 날아와요." : reflectGuide.Task;
        }

        private void HandleDashFinished() => _dashes++;

        private void HandleReflected()
        {
            _reflections++;
            shooter.StopShooting();
        }

        // 연습 중에는 탄환에 계속 맞아도 쓰러지지 않게 한다.
        private void HandlePlayerDamaged(float damage, Vector2 knockback) => _playerHealth.Heal(damage);

        private void HandleDummyHit()
        {
            if (!weapon.IsAttacking)
            {
                // 박힌 단어가 계속 주는 피해는 던지기로 세지 않는다.
                var thrown = FindAnyObjectByType<ThrownWord>();
                if (thrown != null && !thrown.IsStuck) _throwHits++;
            }
            else if (weapon.IsUnarmed) return;
            else if (weapon.IsChargedMeleeAttack) _chargeHits++;
            else _swingHits++;
        }

        private IEnumerator WaitForContinue(string prompt)
        {
            guide.ShowPrompt(prompt);
            do yield return null;
            while (!IsSpacePressed() && !(Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame));
            guide.ShowPrompt("");
        }

        private static bool IsSpacePressed() => Keyboard.current != null && Keyboard.current.spaceKey.wasPressedThisFrame;
    }
}
