using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Features.Dices;
using Features.GameLogic;
using Features.Modifiers;
using Features.MonologSystem;
using Features.Popups.ConfirmPopup;
using UnityEngine;
using UnityEngine.UI;
using VContainer;

namespace Features.GameUI
{
    public class GameUIController
    {
        private static readonly Color HighlightColor = new Color(1f, 0.9f, 0.3f, 1f);
        private static readonly Color WinColor = new Color(0.2f, 0.9f, 0.2f, 1f);
        private static readonly Color LoseColor = new Color(0.9f, 0.2f, 0.2f, 1f);

        private readonly MatchSettingsHolder _settingsHolder;
        private readonly SkillDescriptions _skillDescriptions;
        private readonly MonologService _monologService;
        private readonly ConfirmPopupController _confirmPopupController;

        private MatchSettings _matchSettings;

        private GameUIView _view;
        private DiceFaceArtHolder _playerDiceFaceArt;
        private DiceFaceArtHolder _enemyDiceFaceArt;
        private UniTaskCompletionSource<PlayerDiceAction> _rollActionSource;
        private UniTaskCompletionSource<PlayerSkillChoice> _skillChoiceSource;
        private CancellationTokenSource _liveTrackCts;

        private readonly List<ModifierIconDisplay> _modifierIcons = new();

        private ModifierRuntimeData _modifierData;
        private bool _forfeitInProgress;

        public bool ForfeitConfirmed { get; private set; }

        private bool _playerDiceVisible;
        private bool _enemyDiceVisible;

        private int _prevPlayerHealth;
        private int _prevPlayerLuck;
        private int _prevEnemyHealth;
        private int _prevEnemyLuck;

        [Inject]
        public GameUIController(
            MatchSettingsHolder settingsHolder,
            SkillDescriptions skillDescriptions,
            MonologService monologService,
            ConfirmPopupController confirmPopupController)
        {
            _settingsHolder = settingsHolder;
            _skillDescriptions = skillDescriptions;
            _monologService = monologService;
            _confirmPopupController = confirmPopupController;
        }

        public void Bind(GameUIView view, DiceFaceArtHolder playerDiceArt, DiceFaceArtHolder enemyDiceArt)
        {
            _view = view;
            _playerDiceFaceArt = playerDiceArt;
            _enemyDiceFaceArt = enemyDiceArt;
            _matchSettings = _settingsHolder.Current;

            ConfigureAndSubscribeButton(_view.BlessButton, DiceSkill.Bless, _matchSettings.BlessCost);
            ConfigureAndSubscribeButton(_view.CurseButton, DiceSkill.Curse, _matchSettings.CurseCost);
            ConfigureAndSubscribeButton(_view.RollButton, DiceSkill.Roll, 0);

            var skillMapping = new[] { DiceSkill.RerollLeft, DiceSkill.RerollRight, DiceSkill.KickTable };
            for (int i = 0; i < _view.SkillButtons.Length && i < skillMapping.Length; i++)
            {
                var skill = skillMapping[i];
                int cost = _matchSettings != null ? GetSkillCost(skill) : 0;
                ConfigureAndSubscribeButton(_view.SkillButtons[i], skill, cost);
            }

            _view.BlessButton.OnClick += OnBlessClicked;
            _view.CurseButton.OnClick += OnCurseClicked;
            _view.RollButton.OnClick += OnRollClicked;

            for (int i = 0; i < _view.SkillButtons.Length; i++)
            {
                var index = i;
                _view.SkillButtons[i].OnClick += () => OnSkillClicked(index);
                _view.SkillButtons[i].OnHoverEnter += () => OnSkillHoverEnter(_view.SkillButtons[index]);
                _view.SkillButtons[i].OnHoverExit += () => OnSkillHoverExit(_view.SkillButtons[index]);
            }

            if (_view.CompareButton != null)
            {
                ConfigureAndSubscribeButton(_view.CompareButton, DiceSkill.Next, 0);
                _view.CompareButton.OnClick += OnCompareClicked;
            }

            _view.OnClose += OnCloseClicked;

            ForfeitConfirmed = false;
            _forfeitInProgress = false;
            HideRollPanel();
            HideSkillPanel();
            HideDiceResults();
        }

        public void Unbind()
        {
            if (_view == null) return;

            StopLiveTracking();

            _view.OnClose -= OnCloseClicked;
            _view.BlessButton.OnClick -= OnBlessClicked;
            _view.CurseButton.OnClick -= OnCurseClicked;
            _view.RollButton.OnClick -= OnRollClicked;

            if (_view.CompareButton != null)
                _view.CompareButton.OnClick -= OnCompareClicked;

            _rollActionSource?.TrySetCanceled();
            _skillChoiceSource?.TrySetCanceled();
            ClearModifierIcons();
            ForfeitConfirmed = false;
            _forfeitInProgress = false;
            _modifierData = null;
            _view = null;
            _enemyDiceFaceArt = null;
            _playerDiceFaceArt = null;
        }

        public void SetModifierData(ModifierRuntimeData data)
        {
            _modifierData = data;
            RefreshSkillCosts();
        }

        public void AddModifierIcon(ModifierConfig config)
        {
            if (_view == null || _view.ModifierPanel == null || _view.ModifierIconPrefab == null)
                return;

            var icon = Object.Instantiate(_view.ModifierIconPrefab, _view.ModifierPanel);
            icon.Configure(config);
            icon.PlayAppearAnimation();
            _modifierIcons.Add(icon);
        }

        public void RemoveModifierIcon(ModifierConfig config)
        {
            for (int i = _modifierIcons.Count - 1; i >= 0; i--)
            {
                if (_modifierIcons[i].ModifierId == config.Id)
                {
                    var icon = _modifierIcons[i];
                    _modifierIcons.RemoveAt(i);
                    icon.PlayRemoveAnimation(() => Object.Destroy(icon.gameObject));
                    return;
                }
            }
        }

        public void ClearModifierIcons()
        {
            foreach (var icon in _modifierIcons)
            {
                if (icon != null)
                    Object.Destroy(icon.gameObject);
            }
            _modifierIcons.Clear();
        }

        public async UniTask<PlayerDiceAction> WaitForPlayerRollAction(int playerLuck)
        {
            _view.RollPanel.SetActive(true);
            _view.BlessButton.gameObject.SetActive(true);
            _view.CurseButton.gameObject.SetActive(true);
            _view.RollButton.gameObject.SetActive(true);

            UpdateRollButtonAvailability(playerLuck);

            await UniTask.Yield();

            _rollActionSource = new UniTaskCompletionSource<PlayerDiceAction>();
            return await _rollActionSource.Task;
        }

        public async UniTask WaitForRollConfirm()
        {
            _view.RollPanel.SetActive(true);
            _view.BlessButton.gameObject.SetActive(false);
            _view.CurseButton.gameObject.SetActive(false);
            _view.RollButton.gameObject.SetActive(true);

            await UniTask.Yield();

            _rollActionSource = new UniTaskCompletionSource<PlayerDiceAction>();
            await _rollActionSource.Task;
        }

        public async UniTask<PlayerSkillChoice> WaitForPlayerSkillChoice(int playerLuck)
        {
            UpdateSkillButtonAvailability(playerLuck);
            _view.SkillPanel.SetActive(true);

            await UniTask.Yield();

            _skillChoiceSource = new UniTaskCompletionSource<PlayerSkillChoice>();
            return await _skillChoiceSource.Task;
        }

        public void HideRollPanel()
        {
            if (_view == null) return;
            _view.BlessButton.HideTooltip();
            _view.CurseButton.HideTooltip();
            _view.RollButton.HideTooltip();
            _view.RollPanel.SetActive(false);
        }

        public void HideSkillPanel()
        {
            if (_view == null) return;
            foreach (var btn in _view.SkillButtons)
                btn.HideTooltip();
            _view.CompareButton?.HideTooltip();
            _view.SkillPanel.SetActive(false);
        }

        public void UpdateRollButtonAvailability(int playerLuck)
        {
            if (_view == null) return;
            _view.BlessButton.SetAvailability(playerLuck >= GetSkillCost(DiceSkill.Bless));
            _view.CurseButton.SetAvailability(playerLuck >= GetSkillCost(DiceSkill.Curse));
        }

        public void UpdateSkillButtonAvailability(int playerLuck)
        {
            if (_view == null) return;

            var skillMapping = new[] { DiceSkill.RerollLeft, DiceSkill.RerollRight, DiceSkill.KickTable };
            for (int i = 0; i < _view.SkillButtons.Length && i < skillMapping.Length; i++)
                _view.SkillButtons[i].SetAvailability(playerLuck >= GetSkillCost(skillMapping[i]));
        }

        public void InitializeStats(int playerHealth, int playerLuck, int enemyHealth, int enemyLuck)
        {
            _prevPlayerHealth = playerHealth;
            _prevPlayerLuck = playerLuck;
            _prevEnemyHealth = enemyHealth;
            _prevEnemyLuck = enemyLuck;
            UpdateStatsText(playerHealth, playerLuck, enemyHealth, enemyLuck);
        }

        public void UpdateStats(int playerHealth, int playerLuck, int enemyHealth, int enemyLuck)
        {
            if (_view == null) return;

            if (playerHealth != _prevPlayerHealth)
                BounceText(_view.PlayerHealthText.transform);
            if (playerLuck != _prevPlayerLuck)
                BounceText(_view.PlayerLuckText.transform);
            if (enemyHealth != _prevEnemyHealth)
                BounceText(_view.EnemyHealthText.transform);
            if (enemyLuck != _prevEnemyLuck)
                BounceText(_view.EnemyLuckText.transform);

            _prevPlayerHealth = playerHealth;
            _prevPlayerLuck = playerLuck;
            _prevEnemyHealth = enemyHealth;
            _prevEnemyLuck = enemyLuck;

            UpdateStatsText(playerHealth, playerLuck, enemyHealth, enemyLuck);
        }

        public void StartLiveTracking(Dice[] playerDice, Dice[] enemyDice)
        {
            StopLiveTracking();

            if (_view == null) return;
            _view.DiceResultPanel.SetActive(true);

            _liveTrackCts = new CancellationTokenSource();
            LiveTrackLoop(playerDice, enemyDice, _liveTrackCts.Token).Forget();
        }

        public void StopLiveTracking()
        {
            _liveTrackCts?.Cancel();
            _liveTrackCts?.Dispose();
            _liveTrackCts = null;
        }

        public void ShowDiceResults(DiceFaceType[] playerResults, int playerSum,
            DiceFaceType[] enemyResults, int enemySum)
        {
            if (_view == null) return;
            _view.DiceResultPanel.SetActive(true);

            SetDiceImages(playerResults, playerSum, true);
            SetDiceImages(enemyResults, enemySum, false);
        }

        public void ShowPlayerDiceResults()
        {
            if (_view == null) return;
            _playerDiceVisible = true;
            _view.DiceResultPanel.SetActive(true);
            SetDiceSideVisible(true, true);
        }

        public void ShowEnemyDiceResults()
        {
            if (_view == null) return;
            _enemyDiceVisible = true;
            _view.DiceResultPanel.SetActive(true);
            SetDiceSideVisible(false, true);
        }

        public void HideAllDiceResults()
        {
            if (_view == null || _view.DiceResultPanel == null) return;
            _playerDiceVisible = false;
            _enemyDiceVisible = false;
            ResetSumColors();
            SetDiceSideVisible(true, false);
            SetDiceSideVisible(false, false);
            _view.DiceResultPanel.SetActive(false);
        }

        public void HideDiceResults()
        {
            HideAllDiceResults();
        }

        private void SetDiceSideVisible(bool isPlayer, bool visible)
        {
            if (_view == null) return;

            if (isPlayer)
            {
                _view.PlayerDice1Image.enabled = visible;
                _view.PlayerDice2Image.enabled = visible;
                _view.PlayerSumText.enabled = visible;
            }
            else
            {
                _view.EnemyDice1Image.enabled = visible;
                _view.EnemyDice2Image.enabled = visible;
                _view.EnemySumText.enabled = visible;
            }
        }

        public void ShowRoundOutcome(OutcomeType outcome)
        {
            if (_view == null) return;

            switch (outcome)
            {
                case OutcomeType.PlayerWin:
                    BounceTextColor(_view.PlayerSumText, WinColor);
                    BounceTextColor(_view.EnemySumText, LoseColor);
                    break;
                case OutcomeType.EnemyWin:
                    BounceTextColor(_view.PlayerSumText, LoseColor);
                    BounceTextColor(_view.EnemySumText, WinColor);
                    break;
                case OutcomeType.LuckyTie:
                    BounceTextColor(_view.PlayerSumText, WinColor);
                    BounceTextColor(_view.EnemySumText, WinColor);
                    break;
                case OutcomeType.NormalTie:
                    BounceTextColor(_view.PlayerSumText, LoseColor);
                    BounceTextColor(_view.EnemySumText, LoseColor);
                    break;
            }
        }

        private void ResetSumColors()
        {
            if (_view == null) return;
            _view.PlayerSumText.color = Color.white;
            _view.EnemySumText.color = Color.white;
        }

        // --- Dice Highlight ---

        public void HighlightDice(params Image[] images)
        {
            foreach (var img in images)
            {
                if (img == null) continue;
                img.color = HighlightColor;
                img.transform.DOKill();
                img.transform.localScale = Vector3.one;
                img.transform.DOPunchScale(Vector3.one * 0.15f, 0.3f, 6, 0.5f);
            }
        }

        public void ClearDiceHighlight(params Image[] images)
        {
            foreach (var img in images)
            {
                if (img == null) continue;
                img.transform.DOKill();
                img.transform.localScale = Vector3.one;
                img.color = Color.white;
            }
        }

        // --- Private ---

        private void RefreshSkillCosts()
        {
            if (_view == null) return;

            ConfigureButtonCost(_view.BlessButton, DiceSkill.Bless);
            ConfigureButtonCost(_view.CurseButton, DiceSkill.Curse);

            var skillMapping = new[] { DiceSkill.RerollLeft, DiceSkill.RerollRight, DiceSkill.KickTable };
            for (int i = 0; i < _view.SkillButtons.Length && i < skillMapping.Length; i++)
                ConfigureButtonCost(_view.SkillButtons[i], skillMapping[i]);
        }

        private void ConfigureButtonCost(SkillButton button, DiceSkill skill)
        {
            int cost = GetSkillCost(skill);
            string description = _skillDescriptions != null ? _skillDescriptions.Get(skill) : string.Empty;
            button.Configure(skill, cost, description);
        }

        private void ConfigureAndSubscribeButton(SkillButton button, DiceSkill skill, int cost)
        {
            string description = _skillDescriptions != null ? _skillDescriptions.Get(skill) : string.Empty;
            button.Configure(skill, cost, description);
        }

        private int GetSkillCost(DiceSkill skill)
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

        private void UpdateStatsText(int playerHealth, int playerLuck, int enemyHealth, int enemyLuck)
        {
            _view.PlayerHealthText.text = playerHealth.ToString();
            _view.PlayerLuckText.text = playerLuck.ToString();
            _view.EnemyHealthText.text = enemyHealth.ToString();
            _view.EnemyLuckText.text = enemyLuck.ToString();
        }

        private static void BounceText(Transform t)
        {
            t.DOKill();
            t.localScale = Vector3.one;
            t.DOPunchScale(Vector3.one * 0.3f, 0.3f, 6, 0.5f);
        }

        private static void BounceTextColor(TMPro.TextMeshProUGUI text, Color color)
        {
            text.color = color;
            var t = text.transform;
            t.DOKill();
            t.localScale = Vector3.one;
            t.DOPunchScale(Vector3.one * 0.4f, 0.4f, 6, 0.5f);
        }

        private async UniTaskVoid LiveTrackLoop(Dice[] playerDice, Dice[] enemyDice, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                if (_playerDiceVisible)
                    UpdateLiveFaces(playerDice, true);
                if (_enemyDiceVisible)
                    UpdateLiveFaces(enemyDice, false);
                await UniTask.Yield(ct);
            }
        }

        private void UpdateLiveFaces(Dice[] dice, bool isPlayer)
        {
            if (_view == null || dice == null) return;

            var face1 = dice.Length > 0 ? dice[0].GetTopFaceLive() : DiceFaceType.Unset;
            var face2 = dice.Length > 1 ? dice[1].GetTopFaceLive() : DiceFaceType.Unset;
            int sum = GetFaceDisplayValue(face1) + GetFaceDisplayValue(face2);

            if (isPlayer)
            {
                SetFaceImage(_view.PlayerDice1Image, face1, true);
                SetFaceImage(_view.PlayerDice2Image, face2, true);
                _view.PlayerSumText.text = sum.ToString();
            }
            else
            {
                SetFaceImage(_view.EnemyDice1Image, face1, false);
                SetFaceImage(_view.EnemyDice2Image, face2, false);
                _view.EnemySumText.text = sum.ToString();
            }
        }

        private void SetDiceImages(DiceFaceType[] results, int sum, bool isPlayer)
        {
            var face1 = results != null && results.Length > 0 ? results[0] : DiceFaceType.Unset;
            var face2 = results != null && results.Length > 1 ? results[1] : DiceFaceType.Unset;

            if (isPlayer)
            {
                SetFaceImage(_view.PlayerDice1Image, face1, true);
                SetFaceImage(_view.PlayerDice2Image, face2, true);
                _view.PlayerSumText.text = sum.ToString();
            }
            else
            {
                SetFaceImage(_view.EnemyDice1Image, face1, false);
                SetFaceImage(_view.EnemyDice2Image, face2, false);
                _view.EnemySumText.text = sum.ToString();
            }
        }

        private void SetFaceImage(Image image, DiceFaceType face, bool isPlayer)
        {
            if (face == DiceFaceType.Unset)
            {
                image.enabled = false;
                return;
            }

            image.enabled = true;
            image.sprite = isPlayer ? _playerDiceFaceArt.GetFace(face) : _enemyDiceFaceArt.GetFace(face);
        }

        private static int GetFaceDisplayValue(DiceFaceType face)
        {
            return face switch
            {
                DiceFaceType.One => 1,
                DiceFaceType.Two => 2,
                DiceFaceType.Three => 3,
                DiceFaceType.Four => 4,
                DiceFaceType.Five => 5,
                DiceFaceType.Six => 6,
                DiceFaceType.Skull => MatchConstants.SkullFaceValue,
                DiceFaceType.Heart => MatchConstants.HeartFaceValue,
                DiceFaceType.Luck => MatchConstants.LuckFaceValue,
                _ => 0
            };
        }

        // --- Button Handlers ---

        private void OnBlessClicked()
        {
            HideAllRollButtons();
            _rollActionSource?.TrySetResult(PlayerDiceAction.Bless);
        }

        private void OnCurseClicked()
        {
            HideAllRollButtons();
            _rollActionSource?.TrySetResult(PlayerDiceAction.Curse);
        }

        private void OnRollClicked()
        {
            HideAllRollButtons();
            _rollActionSource?.TrySetResult(PlayerDiceAction.Roll);
        }

        private void HideAllRollButtons()
        {
            _view.BlessButton.HideTooltip();
            _view.CurseButton.HideTooltip();
            _view.RollButton.HideTooltip();
            _view.BlessButton.gameObject.SetActive(false);
            _view.CurseButton.gameObject.SetActive(false);
            _view.RollButton.gameObject.SetActive(false);
        }

        private void OnSkillClicked(int index)
        {
            HideSkillPanel();
            ClearAllDiceHighlights();
            _skillChoiceSource?.TrySetResult(PlayerSkillChoice.Skill(index));
        }

        private void OnCompareClicked()
        {
            HideSkillPanel();
            ClearAllDiceHighlights();
            _skillChoiceSource?.TrySetResult(PlayerSkillChoice.Compare());
        }

        private void OnCloseClicked()
        {
            if (_forfeitInProgress) return;
            HandleForfeitFlow().Forget();
        }

        private async UniTaskVoid HandleForfeitFlow()
        {
            _forfeitInProgress = true;

            // Block all interactive buttons immediately
            SetAllButtonsInteractable(false);
            HideCloseButton();

            // Show exit monolog before the confirmation popup
            await _monologService.ShowMonolog(MonologuePlace.Exit, _settingsHolder.Current);

            var confirmed = await _confirmPopupController.Show("Forfeit game?");

            if (confirmed)
            {
                ForfeitConfirmed = true;
                // Cancel any pending player input awaits so the current state can proceed
                _rollActionSource?.TrySetCanceled();
                _skillChoiceSource?.TrySetCanceled();
            }
            else
            {
                // Declined — restore UI
                _forfeitInProgress = false;
                SetAllButtonsInteractable(true);
                ShowCloseButton();
            }
        }

        private void SetAllButtonsInteractable(bool interactable)
        {
            if (_view == null) return;

            _view.BlessButton.SetAvailability(interactable);
            _view.CurseButton.SetAvailability(interactable);
            _view.RollButton.SetAvailability(interactable);
            foreach (var btn in _view.SkillButtons)
                btn.SetAvailability(interactable);
            if (_view.CompareButton != null)
                _view.CompareButton.SetAvailability(interactable);
        }

        public void ClearForfeitRequest()
        {
            ForfeitConfirmed = false;
            _forfeitInProgress = false;
        }

        public void ShowCloseButton()
        {
            if (_view != null) _view.SetCloseButtonVisible(true);
        }

        public void HideCloseButton()
        {
            if (_view != null) _view.SetCloseButtonVisible(false);
        }

        // --- Skill Hover (dice highlight) ---

        private void OnSkillHoverEnter(SkillButton button)
        {
            if (_view == null) return;

            switch (button.SkillType)
            {
                case DiceSkill.RerollLeft:
                    HighlightDice(_view.PlayerDice1Image);
                    break;
                case DiceSkill.RerollRight:
                    HighlightDice(_view.PlayerDice2Image);
                    break;
                case DiceSkill.KickTable:
                    HighlightDice(
                        _view.PlayerDice1Image, _view.PlayerDice2Image,
                        _view.EnemyDice1Image, _view.EnemyDice2Image);
                    break;
            }
        }

        private void OnSkillHoverExit(SkillButton button)
        {
            if (_view == null) return;

            switch (button.SkillType)
            {
                case DiceSkill.RerollLeft:
                    ClearDiceHighlight(_view.PlayerDice1Image);
                    break;
                case DiceSkill.RerollRight:
                    ClearDiceHighlight(_view.PlayerDice2Image);
                    break;
                case DiceSkill.KickTable:
                    ClearAllDiceHighlights();
                    break;
            }
        }

        private void ClearAllDiceHighlights()
        {
            if (_view == null) return;
            ClearDiceHighlight(
                _view.PlayerDice1Image, _view.PlayerDice2Image,
                _view.EnemyDice1Image, _view.EnemyDice2Image);
        }
    }
}
