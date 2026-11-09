using System;
using Cysharp.Threading.Tasks;
using Features.Dices;
using UnityEngine;
using VContainer;

namespace Features.GameLogic
{
    public class MatchController
    {
        private readonly MatchSettings _matchSettings;

        private MatchModel _matchModel;
        private GameSceneReferences _refs;

        public int PlayerHealth => _matchModel.PlayerHealth;
        public int EnemyHealth => _matchModel.EnemyHealth;
        public int PlayerLuck => _matchModel.PlayerLuck;
        public int EnemyLuck => _matchModel.EnemyLuck;
        public int LuckyNumber => _matchModel.LuckyNumber;
        public bool SkillsFreeThisTurn => _matchModel.SkillsFreeThisTurn;
        public bool IsMatchOver => _matchModel.IsMatchOver;
        public bool PlayerWon => _matchModel.PlayerWon;

        public event Action<int> OnPlayerHealthChanged;
        public event Action<int> OnEnemyHealthChanged;
        public event Action<int> OnPlayerLuckChanged;
        public event Action<int> OnEnemyLuckChanged;
        public event Action<bool> OnMatchEnd;

        [Inject]
        public MatchController(MatchSettings matchSettings)
        {
            _matchSettings = matchSettings;
        }

        public void Bind(GameSceneReferences refs)
        {
            _refs = refs;
        }

        public void Unbind()
        {
            UnsubscribeModelEvents();
            _refs = null;
        }

        public void StartNewMatch()
        {
            UnsubscribeModelEvents();
            _matchModel = new MatchModel();
            _matchModel.StartMatch(_matchSettings);
            SubscribeModelEvents();
        }

        public void SetLuckyNumber(int value)
        {
            _matchModel.SetLuckyNumber(value);
        }

        public void SetPlayerRollResult(DiceFaceType[] results)
        {
            _matchModel.SetPlayerRollResult(results);
        }

        public void SetEnemyRollResult(DiceFaceType[] results)
        {
            _matchModel.SetEnemyRollResult(results);
        }

        public int GetPlayerRollSum() => _matchModel.GetPlayerRollSum();
        public int GetEnemyRollSum() => _matchModel.GetEnemyRollSum();

        public void ApplySpecialFaces()
        {
            _matchModel.ApplySpecialFaceEffects(true, _matchModel.PlayerRollResult);
            _matchModel.ApplySpecialFaceEffects(false, _matchModel.EnemyRollResult);
        }

        public void ApplyRoundOutcome(RoundOutcome outcome)
        {
            _matchModel.ChangeHealth(true, outcome.PlayerHpDelta);
            _matchModel.ChangeHealth(false, outcome.EnemyHpDelta);
            _matchModel.ChangeLuck(true, outcome.PlayerLuckDelta);
            _matchModel.ChangeLuck(false, outcome.EnemyLuckDelta);
        }

        public void ResetRoundState()
        {
            _matchModel.ResetRoundState();
        }

        public async UniTask MoveEnemyDiceToHand()
        {
            await MoveDiceToHand(_refs.EnemyDice, _refs.EnemyHandTransform);
        }

        public async UniTask MovePlayerDiceToHand()
        {
            await MoveDiceToHand(_refs.PlayerDice, _refs.PlayerHandTransform);
        }

        public async UniTask<DiceFaceType[]> ThrowEnemyDice()
        {
            return await ThrowDice(_refs.EnemyDice);
        }

        public async UniTask<DiceFaceType[]> ThrowPlayerDice(DiceModifier modifier)
        {
            // modifier hook — to be implemented with skill system
            return await ThrowDice(_refs.PlayerDice);
        }

        public async UniTask RevealLuckyNumber(int number)
        {
            await _refs.LuckyNumberDisplay.Show(number);
        }

        public async UniTask HideLuckyNumber()
        {
            await _refs.LuckyNumberDisplay.Hide();
        }

        public async UniTask ShowEnemyComment()
        {
            // placeholder — replace with dialogue/speech bubble system later
            await UniTask.Delay(MatchConstants.EnemySkillDelayMs);
        }

        private async UniTask MoveDiceToHand(Dice[] dice, Transform handTransform)
        {
            var tasks = new UniTask[dice.Length];
            for (int i = 0; i < dice.Length; i++)
            {
                var offset = Vector3.right * (i - (dice.Length - 1) * 0.5f) * 0.5f;
                var targetPos = handTransform.position + handTransform.rotation * offset;
                tasks[i] = LerpDiceToPosition(dice[i], targetPos);
            }
            await UniTask.WhenAll(tasks);
        }

        private async UniTask LerpDiceToPosition(Dice dice, Vector3 target)
        {
            dice.Rigidbody.isKinematic = true;
            var start = dice.transform.position;
            var elapsed = 0f;
            const float duration = 0.5f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                var t = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(elapsed / duration));
                dice.transform.position = Vector3.Lerp(start, target, t);
                await UniTask.Yield();
            }

            dice.transform.position = target;
        }

        private async UniTask<DiceFaceType[]> ThrowDice(Dice[] dice)
        {
            var throwTarget = _refs.ThrowTarget.position;
            var tasks = new UniTask[dice.Length];
            for (int i = 0; i < dice.Length; i++)
            {
                tasks[i] = dice[i].ThrowDiceToward(throwTarget, UnityEngine.Random.Range(10f, 20f));
            }
            await UniTask.WhenAll(tasks);

            var results = new DiceFaceType[dice.Length];
            for (int i = 0; i < dice.Length; i++)
            {
                results[i] = dice[i].CurrentFace;
            }
            return results;
        }

        private void SubscribeModelEvents()
        {
            if (_matchModel == null) return;
            _matchModel.OnPlayerHealthChanged += HandlePlayerHealthChanged;
            _matchModel.OnEnemyHealthChanged += HandleEnemyHealthChanged;
            _matchModel.OnPlayerLuckChanged += HandlePlayerLuckChanged;
            _matchModel.OnEnemyLuckChanged += HandleEnemyLuckChanged;
            _matchModel.OnMatchEnd += HandleMatchEnd;
        }

        private void UnsubscribeModelEvents()
        {
            if (_matchModel == null) return;
            _matchModel.OnPlayerHealthChanged -= HandlePlayerHealthChanged;
            _matchModel.OnEnemyHealthChanged -= HandleEnemyHealthChanged;
            _matchModel.OnPlayerLuckChanged -= HandlePlayerLuckChanged;
            _matchModel.OnEnemyLuckChanged -= HandleEnemyLuckChanged;
            _matchModel.OnMatchEnd -= HandleMatchEnd;
        }

        private void HandlePlayerHealthChanged(int value) => OnPlayerHealthChanged?.Invoke(value);
        private void HandleEnemyHealthChanged(int value) => OnEnemyHealthChanged?.Invoke(value);
        private void HandlePlayerLuckChanged(int value) => OnPlayerLuckChanged?.Invoke(value);
        private void HandleEnemyLuckChanged(int value) => OnEnemyLuckChanged?.Invoke(value);
        private void HandleMatchEnd(bool playerWon) => OnMatchEnd?.Invoke(playerWon);
    }
}
