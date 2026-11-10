using System;
using Cysharp.Threading.Tasks;
using Features.Dices;
using Features.GameUI;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Features.GameLogic
{
    public class MatchController
    {
        private MatchSettings _matchSettings;

        private MatchModel _matchModel;
        private GameSceneReferences _refs;
        private GameUIController _gameUIController;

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

        public void SetMatchSettings(MatchSettings matchSettings)
        {
            _matchSettings = matchSettings;
        }
        
        public void Bind(GameSceneReferences refs, GameUIController gameUIController)
        {
            _refs = refs;
            _gameUIController = gameUIController;
        }

        public void Unbind()
        {
            UnsubscribeModelEvents();
            _refs = null;
            _gameUIController = null;
        }

        public void StartNewMatch()
        {
            UnsubscribeModelEvents();
            _matchModel = new MatchModel();
            _matchModel.StartMatch(_matchSettings);
            SubscribeModelEvents();
            InitializeAllDice();
        }

        private void InitializeAllDice()
        {
            var config = _matchSettings.DiceConfig;
            foreach (var dice in _refs.PlayerDice)
                dice.InitializeDice(config);
            foreach (var dice in _refs.EnemyDice)
                dice.InitializeDice(config);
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
            return await ThrowDice(_refs.PlayerDice);
        }

        public int GetSkillCost(DiceModifier skill)
        {
            return skill switch
            {
                DiceModifier.Bless => _matchSettings.BlessCost,
                DiceModifier.Curse => _matchSettings.CurseCost,
                DiceModifier.RerollLeft => _matchSettings.RerollCost,
                DiceModifier.RerollRight => _matchSettings.RerollCost,
                DiceModifier.KickTable => _matchSettings.KickTableCost,
                _ => 0
            };
        }

        public bool CanAffordSkill(bool isPlayer, DiceModifier skill)
        {
            int luck = isPlayer ? _matchModel.PlayerLuck : _matchModel.EnemyLuck;
            return luck >= GetSkillCost(skill);
        }

        public void SpendSkillCost(bool isPlayer, DiceModifier skill)
        {
            int cost = GetSkillCost(skill);
            if (cost > 0)
                _matchModel.ChangeLuck(isPlayer, -cost);
        }

        public void ApplyBless(bool isPlayer)
        {
            var dice = isPlayer ? _refs.PlayerDice : _refs.EnemyDice;
            foreach (var d in dice)
                d.ApplyBless();
        }

        public void ApplyCurse(bool isPlayer)
        {
            // Curse targets the opponent's dice
            var dice = isPlayer ? _refs.EnemyDice : _refs.PlayerDice;
            foreach (var d in dice)
                d.ApplyCurse();
        }

        public async UniTask<DiceFaceType> RerollDice(bool isPlayer, int diceIndex)
        {
            var dice = isPlayer ? _refs.PlayerDice : _refs.EnemyDice;
            if (diceIndex < 0 || diceIndex >= dice.Length) return DiceFaceType.Unset;

            _refs.RollZoneManager.PrepareForThrow(1);
            _gameUIController?.StartLiveTracking(_refs.PlayerDice, _refs.EnemyDice);

            var target = _refs.ThrowTarget.position;
            float force = Random.Range(_matchSettings.ThrowForceMin, _matchSettings.ThrowForceMax);
            await dice[diceIndex].ThrowDiceToward(target, force, _matchSettings.ThrowTorque);

            _gameUIController?.StopLiveTracking();
            return dice[diceIndex].CurrentFace;
        }

        public async UniTask<DiceFaceType[]> KickTable()
        {
            var allDice = new Dice[_refs.PlayerDice.Length + _refs.EnemyDice.Length];
            _refs.PlayerDice.CopyTo(allDice, 0);
            _refs.EnemyDice.CopyTo(allDice, _refs.PlayerDice.Length);

            _refs.RollZoneManager.PrepareForThrow(allDice.Length);
            _gameUIController?.StartLiveTracking(_refs.PlayerDice, _refs.EnemyDice);

            // Random horizontal direction + vertical boost
            var angle = Random.Range(0f, 360f);
            var horizontal = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));
            var direction = (Vector3.up + horizontal * 0.3f).normalized;

            var tasks = new UniTask[allDice.Length];
            for (int i = 0; i < allDice.Length; i++)
            {
                tasks[i] = allDice[i].KickDice(direction, _matchSettings.KickVerticalForce, _matchSettings.KickTorque);
            }
            await UniTask.WhenAll(tasks);

            _gameUIController?.StopLiveTracking();

            var results = new DiceFaceType[allDice.Length];
            for (int i = 0; i < allDice.Length; i++)
                results[i] = allDice[i].CurrentFace;
            return results;
        }

        public async UniTask RevealLuckyNumber(int number)
        {
            await _refs.LuckyNumberDisplay.Appear(number);
        }

        public async UniTask HideLuckyNumber()
        {
            await _refs.LuckyNumberDisplay.Disappear();
        }

        public async UniTask ShowEnemyComment()
        {
            // placeholder — replace with dialogue/speech bubble system later
            await UniTask.Delay(MatchConstants.EnemySkillDelayMs);
        }

        private async UniTask MoveDiceToHand(Dice[] dice, Transform handTransform)
        {
            float separation = _matchSettings.DiceSeparation;
            var tasks = new UniTask[dice.Length];
            for (int i = 0; i < dice.Length; i++)
            {
                var offset = handTransform.rotation * (Vector3.right * (i - (dice.Length - 1) * 0.5f) * separation);
                var targetPos = handTransform.position + offset;
                tasks[i] = LerpDiceToHand(dice[i], targetPos);
            }
            await UniTask.WhenAll(tasks);
        }

        private async UniTask LerpDiceToHand(Dice dice, Vector3 target)
        {
            dice.Rigidbody.isKinematic = true;
            dice.RandomizeRotation();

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
            // Prepare roll zone — disable colliders until all dice enter
            _refs.RollZoneManager.PrepareForThrow(dice.Length);

            // Start live UI tracking
            _gameUIController?.StartLiveTracking(_refs.PlayerDice, _refs.EnemyDice);

            var throwTarget = _refs.ThrowTarget.position;
            float forceMin = _matchSettings.ThrowForceMin;
            float forceMax = _matchSettings.ThrowForceMax;
            float torque = _matchSettings.ThrowTorque;

            var tasks = new UniTask[dice.Length];
            for (int i = 0; i < dice.Length; i++)
            {
                tasks[i] = dice[i].ThrowDiceToward(throwTarget, Random.Range(forceMin, forceMax), torque);
            }
            await UniTask.WhenAll(tasks);

            // Stop live tracking
            _gameUIController?.StopLiveTracking();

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
