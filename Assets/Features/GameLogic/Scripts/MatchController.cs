using System;
using Core.AudioManager;
using Cysharp.Threading.Tasks;
using Features.Dices;
using Features.GameUI;
using Features.Gestures;
using Features.Modifiers;
using UnityEngine;
using Random = UnityEngine.Random;

namespace Features.GameLogic
{
    public class MatchController
    {
        private MatchSettings _matchSettings;
        private ModifierRuntimeData _modifierData;

        private MatchModel _matchModel;
        private GameSceneReferences _refs;
        private GameUIController _gameUIController;
        private AudioManager _audioManager;

        public bool HasRestoredLuckyNumber { get; private set; }

        public int PlayerHealth => _matchModel.PlayerHealth;
        public int EnemyHealth => _matchModel.EnemyHealth;
        public int PlayerLuck => _matchModel.PlayerLuck;
        public int EnemyLuck => _matchModel.EnemyLuck;
        public int LuckyNumber => _matchModel.LuckyNumber;
        public bool SkillsFreeThisTurn => _matchModel.SkillsFreeThisTurn;
        public bool IsMatchOver => _matchModel.IsMatchOver;
        public bool PlayerWon => _matchModel.PlayerWon;
        public int MaxLuck => _matchSettings.MaxLuck;

        public event Action<int> OnPlayerHealthChanged;
        public event Action<int> OnEnemyHealthChanged;
        public event Action<int> OnPlayerLuckChanged;
        public event Action<int> OnEnemyLuckChanged;
        public event Action<bool> OnMatchEnd;

        public void SetMatchSettings(MatchSettings matchSettings)
        {
            _matchSettings = matchSettings;
        }

        public void SetModifierData(ModifierRuntimeData data)
        {
            _modifierData = data;
        }

        public void ApplyModifierStatDeltas()
        {
            if (_modifierData == null || _matchModel == null)
                return;

            if (_modifierData.PlayerHealthDelta != 0)
            {
                int clampedDelta = Mathf.Max(_modifierData.PlayerHealthDelta, -(_matchModel.PlayerHealth - 1));
                _matchModel.ChangeHealth(true, clampedDelta);
            }
            if (_modifierData.EnemyHealthDelta != 0)
            {
                int clampedDelta = Mathf.Max(_modifierData.EnemyHealthDelta, -(_matchModel.EnemyHealth - 1));
                _matchModel.ChangeHealth(false, clampedDelta);
            }
            if (_modifierData.PlayerLuckDelta != 0)
                _matchModel.ChangeLuck(true, _modifierData.PlayerLuckDelta);
            if (_modifierData.EnemyLuckDelta != 0)
                _matchModel.ChangeLuck(false, _modifierData.EnemyLuckDelta);

            if (_modifierData.HasDiceSetOverride)
                ReinitializeDice();
        }
        
        public void Bind(GameSceneReferences refs, GameUIController gameUIController, AudioManager audioManager)
        {
            _refs = refs;
            _gameUIController = gameUIController;
            _audioManager = audioManager;
        }

        public async UniTask LerpLightColor(Color targetColor, float duration)
        {
            if (_refs == null || _refs.DirectionalLight == null) return;

            var light = _refs.DirectionalLight;
            var startColor = light.color;
            var elapsed = 0f;

            while (elapsed < duration)
            {
                elapsed += Time.deltaTime;
                light.color = Color.Lerp(startColor, targetColor, elapsed / duration);
                await UniTask.Yield();
            }

            light.color = targetColor;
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
            _modifierData = null;
            _matchModel = new MatchModel();
            _matchModel.StartMatch(_matchSettings);
            SubscribeModelEvents();
            InitializeAllDice();
        }

        public void RestoreMatchState(int playerHealth, int playerLuck, int enemyHealth, int enemyLuck, int luckyNumber)
        {
            _matchModel.RestoreState(playerHealth, playerLuck, enemyHealth, enemyLuck, luckyNumber);
            HasRestoredLuckyNumber = luckyNumber > 0;
        }

        public void ClearRestoredLuckyNumber()
        {
            HasRestoredLuckyNumber = false;
        }

        private void InitializeAllDice()
        {
            var config = GetActiveDiceConfig();
            var rollZoneCenter = _refs.RollZoneManager.transform.position;
            foreach (var dice in _refs.PlayerDice)
            {
                dice.InitializeDice(config);
                dice.SetAudioManager(_audioManager);
                dice.SetResetPosition(rollZoneCenter);
            }

            foreach (var dice in _refs.EnemyDice)
            {
                dice.InitializeDice(config);
                dice.SetAudioManager(_audioManager);
                dice.SetResetPosition(rollZoneCenter);
            }
        }

        public DiceConfig GetActiveDiceConfig()
        {
            if (_modifierData != null && _modifierData.HasDiceSetOverride)
                return _matchSettings.GetDiceConfig(_modifierData.DiceSetOverride);

            return _matchSettings.DiceConfig;
        }

        public void ReinitializeDice()
        {
            if (_refs == null) return;
            InitializeAllDice();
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

        public DiceFaceType[] GetPlayerRollResults() => _matchModel.PlayerRollResult;
        public DiceFaceType[] GetEnemyRollResults() => _matchModel.EnemyRollResult;

        public void ApplySpecialFaces()
        {
            _matchModel.ApplySpecialFaceEffects(true, _matchModel.PlayerRollResult);
            _matchModel.ApplySpecialFaceEffects(false, _matchModel.EnemyRollResult);
        }

        public void ApplyRoundBonuses(RoundOutcome outcome)
        {
            if (_modifierData == null) return;

            bool playerWon = outcome.Type == OutcomeType.PlayerWin;
            bool playerLost = outcome.Type == OutcomeType.EnemyWin;

            foreach (var bonus in _modifierData.RoundBonuses)
            {
                if (bonus.Trigger == Modifiers.RoundBonusTrigger.OnWin && !playerWon)
                    continue;
                if (bonus.Trigger == Modifiers.RoundBonusTrigger.OnLose && !playerLost)
                    continue;

                switch (bonus.Stat)
                {
                    case Modifiers.RoundBonusStat.DamageToEnemy:
                        outcome.EnemyHpDelta -= bonus.Delta;
                        break;
                    case Modifiers.RoundBonusStat.LuckToEnemy:
                        outcome.EnemyLuckDelta -= bonus.Delta;
                        break;
                    case Modifiers.RoundBonusStat.HealthToSelf:
                        outcome.PlayerHpDelta += bonus.Delta;
                        break;
                    case Modifiers.RoundBonusStat.LuckToSelf:
                        outcome.PlayerLuckDelta += bonus.Delta;
                        break;
                }
            }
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

        public async UniTask<DiceFaceType[]> ThrowPlayerDice(DiceSkill skill)
        {
            return await ThrowDice(_refs.PlayerDice);
        }

        public int GetSkillCost(DiceSkill skill)
        {
            int baseCost = skill switch
            {
                DiceSkill.Bless => _matchSettings.BlessCost,
                DiceSkill.Curse => _matchSettings.CurseCost,
                DiceSkill.RerollLeft => _matchSettings.RerollCost,
                DiceSkill.RerollRight => _matchSettings.RerollCost,
                DiceSkill.KickTable => _matchSettings.KickTableCost,
                _ => 0
            };

            if (_modifierData != null)
            {
                baseCost += skill switch
                {
                    DiceSkill.Bless => _modifierData.BlessCostDelta,
                    DiceSkill.Curse => _modifierData.CurseCostDelta,
                    DiceSkill.RerollLeft => _modifierData.RerollCostDelta,
                    DiceSkill.RerollRight => _modifierData.RerollCostDelta,
                    DiceSkill.KickTable => _modifierData.KickCostDelta,
                    _ => 0
                };
            }

            return Mathf.Max(0, baseCost);
        }

        public bool CanAffordSkill(bool isPlayer, DiceSkill skill)
        {
            int luck = isPlayer ? _matchModel.PlayerLuck : _matchModel.EnemyLuck;
            return luck >= GetSkillCost(skill);
        }

        public void SpendSkillCost(bool isPlayer, DiceSkill skill)
        {
            int cost = GetSkillCost(skill);
            if (cost > 0)
                _matchModel.ChangeLuck(isPlayer, -cost);
        }

        public void SetLuck(bool isPlayer, int value)
        {
            _matchModel.SetLuck(isPlayer, value);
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

        // --- Dice Aura ---

        public async UniTask SetDiceAura(Dice[] dice, AuraPreset preset)
        {
            var tasks = new UniTask[dice.Length];
            for (int i = 0; i < dice.Length; i++)
                tasks[i] = dice[i].SetAura(preset);
            await UniTask.WhenAll(tasks);
        }

        public async UniTask ResetDiceAura(Dice[] dice)
        {
            await SetDiceAura(dice, AuraPreset.Default);
        }

        public async UniTask SetPlayerDiceAura(AuraPreset preset)
        {
            await SetDiceAura(_refs.PlayerDice, preset);
        }

        public async UniTask SetEnemyDiceAura(AuraPreset preset)
        {
            await SetDiceAura(_refs.EnemyDice, preset);
        }

        public async UniTask SetAllDiceAura(AuraPreset preset)
        {
            await UniTask.WhenAll(
                SetDiceAura(_refs.PlayerDice, preset),
                SetDiceAura(_refs.EnemyDice, preset));
        }

        public async UniTask ResetAllDiceAura()
        {
            await SetAllDiceAura(AuraPreset.Default);
        }

        public async UniTask<DiceFaceType> RerollDice(bool isPlayer, int diceIndex)
        {
            var dice = isPlayer ? _refs.PlayerDice : _refs.EnemyDice;
            if (diceIndex < 0 || diceIndex >= dice.Length) return DiceFaceType.Unset;

            // Dice are already in the zone — enable walls immediately
            _refs.RollZoneManager.EnableZone();
            _gameUIController?.StartLiveTracking(_refs.PlayerDice, _refs.EnemyDice);

            // Random horizontal direction + vertical boost
            var angle = Random.Range(0f, 360f);
            var horizontal = new Vector3(Mathf.Cos(angle * Mathf.Deg2Rad), 0f, Mathf.Sin(angle * Mathf.Deg2Rad));
            var direction = (Vector3.up + horizontal * 0.3f).normalized;
            
            await dice[diceIndex].KickDice(direction, _matchSettings.KickVerticalForce, _matchSettings.KickTorque);

            _refs.RollZoneManager.DisableZone();
            _gameUIController?.StopLiveTracking();
            return dice[diceIndex].CurrentFace;
        }

        public async UniTask<DiceFaceType[]> KickTable()
        {
            var allDice = new Dice[_refs.PlayerDice.Length + _refs.EnemyDice.Length];
            _refs.PlayerDice.CopyTo(allDice, 0);
            _refs.EnemyDice.CopyTo(allDice, _refs.PlayerDice.Length);

            // Dice are already in the zone — enable walls immediately
            _refs.RollZoneManager.EnableZone();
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

            _refs.RollZoneManager.DisableZone();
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

        public void InitializeGestures(AudioManager audioManager)
        {
            _refs.EnemyGestures.Initialize(audioManager);
            _refs.PlayerGestures.Initialize(audioManager);
        }

        public async UniTask SetEnemyGesture(GestureType gesture)
        {
            await _refs.EnemyGestures.SetGesture(gesture);
        }

        public async UniTask SetEnemyAura(AuraPreset preset)
        {
            await _refs.EnemyGestures.SetAura(preset);
        }

        public async UniTask ResetEnemyAura()
        {
            await _refs.EnemyGestures.ResetAura();
        }

        public async UniTask PlayEnemySkillGesture(DiceSkill skill)
        {
            var gestures = _refs.EnemyGestures;

            switch (skill)
            {
                case DiceSkill.Bless:
                    _audioManager.PlaySound("Bless");
                    await UniTask.WhenAll(
                        gestures.SetAura(AuraPreset.Bless),
                        SetEnemyDiceAura(AuraPreset.Bless));
                    break;
                case DiceSkill.Curse:
                    _audioManager.PlaySound("Curse");
                    await UniTask.WhenAll(
                        gestures.SetAura(AuraPreset.Curse),
                        SetPlayerDiceAura(AuraPreset.Curse));
                    break;
                case DiceSkill.RerollLeft:
                    _audioManager.PlaySound("Reroll");
                    await UniTask.WhenAll(
                        gestures.SetGesture(GestureType.FingerUp),
                        gestures.SetAura(AuraPreset.Reroll),
                        _refs.EnemyDice[0].SetAura(AuraPreset.Reroll));
                    break;
                case DiceSkill.RerollRight:
                    _audioManager.PlaySound("Reroll");
                    await UniTask.WhenAll(
                        gestures.SetGesture(GestureType.FingerUp),
                        gestures.SetAura(AuraPreset.Reroll),
                        _refs.EnemyDice[1].SetAura(AuraPreset.Reroll));
                    break;
                case DiceSkill.KickTable:
                    _audioManager.PlaySound("Kick");
                    await UniTask.WhenAll(
                        gestures.SetAura(AuraPreset.Kick),
                        SetAllDiceAura(AuraPreset.Kick));
                    break;
            }
        }

        public async UniTask EndEnemySkillGesture(DiceSkill skill)
        {
            var gestures = _refs.EnemyGestures;

            switch (skill)
            {
                case DiceSkill.RerollLeft:
                case DiceSkill.RerollRight:
                    await UniTask.WhenAll(
                        gestures.SetGesture(GestureType.Idle),
                        gestures.ResetAura());
                    break;
                case DiceSkill.KickTable:
                    await gestures.ResetAura();
                    break;
                // Bless/Curse aura persists until throw completes
            }
        }

        // --- Player Gestures ---

        public async UniTask SetPlayerGesture(GestureType gesture)
        {
            await _refs.PlayerGestures.SetGesture(gesture);
        }

        public async UniTask SetPlayerAura(AuraPreset preset)
        {
            await _refs.PlayerGestures.SetAura(preset);
        }

        public async UniTask ResetPlayerAura()
        {
            await _refs.PlayerGestures.ResetAura();
        }

        public async UniTask PlayPlayerSkillGesture(DiceSkill skill)
        {
            var gestures = _refs.PlayerGestures;

            switch (skill)
            {
                case DiceSkill.Bless:
                    _audioManager.PlaySound("Bless");
                    await UniTask.WhenAll(
                        gestures.SetGesture(GestureType.Fist),
                        gestures.SetAura(AuraPreset.Bless),
                        SetPlayerDiceAura(AuraPreset.Bless));
                    break;
                case DiceSkill.Curse:
                    _audioManager.PlaySound("Curse");
                    await UniTask.WhenAll(
                        gestures.SetGesture(GestureType.Fist),
                        gestures.SetAura(AuraPreset.Curse),
                        SetEnemyDiceAura(AuraPreset.Curse));
                    break;
                case DiceSkill.RerollLeft:
                    _audioManager.PlaySound("Reroll");
                    await UniTask.WhenAll(
                        gestures.SetGesture(GestureType.Wave),
                        gestures.SetAura(AuraPreset.Reroll),
                        _refs.PlayerDice[0].SetAura(AuraPreset.Reroll));
                    break;
                case DiceSkill.RerollRight:
                    _audioManager.PlaySound("Reroll");
                    await UniTask.WhenAll(
                        gestures.SetGesture(GestureType.Wave),
                        gestures.SetAura(AuraPreset.Reroll),
                        _refs.PlayerDice[1].SetAura(AuraPreset.Reroll));
                    break;
                case DiceSkill.KickTable:
                    _audioManager.PlaySound("Kick");
                    await UniTask.WhenAll(
                        gestures.SetGesture(GestureType.Fist),
                        gestures.SetAura(AuraPreset.Kick),
                        SetAllDiceAura(AuraPreset.Kick));
                    break;
            }
        }

        public async UniTask EndPlayerSkillGesture(DiceSkill skill)
        {
            var gestures = _refs.PlayerGestures;
            await UniTask.WhenAll(
                gestures.SetGesture(GestureType.Idle),
                gestures.ResetAura());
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

            // Wait for physics to process the state change before launching dice
            await UniTask.WaitForFixedUpdate();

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

            // Dice settled — disable walls so dice can be moved out later
            _refs.RollZoneManager.DisableZone();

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
