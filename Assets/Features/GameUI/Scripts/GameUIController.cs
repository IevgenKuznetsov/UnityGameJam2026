using System.Threading;
using Cysharp.Threading.Tasks;
using DG.Tweening;
using Features.Dices;
using Features.GameLogic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Features.GameUI
{
    public class GameUIController
    {
        private static readonly Color HighlightColor = new Color(1f, 0.9f, 0.3f, 1f);

        private GameUIView _view;
        private DiceFaceArtHolder _playerDiceFaceArt;
        private DiceFaceArtHolder _enemyDiceFaceArt;
        private UniTaskCompletionSource<PlayerDiceAction> _rollActionSource;
        private UniTaskCompletionSource<PlayerSkillChoice> _skillChoiceSource;
        private CancellationTokenSource _liveTrackCts;

        private int _prevPlayerHealth;
        private int _prevPlayerLuck;
        private int _prevEnemyHealth;
        private int _prevEnemyLuck;

        public void Bind(GameUIView view, DiceFaceArtHolder playerDiceArt, DiceFaceArtHolder enemyDiceArt)
        {
            _view = view;
            _playerDiceFaceArt = playerDiceArt;
            _enemyDiceFaceArt = enemyDiceArt;
            _view.BlessButton.onClick.AddListener(OnBlessClicked);
            _view.CurseButton.onClick.AddListener(OnCurseClicked);
            _view.RollButton.onClick.AddListener(OnRollClicked);

            for (int i = 0; i < _view.SkillButtons.Length; i++)
            {
                var index = i;
                _view.SkillButtons[i].onClick.AddListener(() => OnSkillClicked(index));
                AddHoverEvents(_view.SkillButtons[i], index);
            }

            HideRollPanel();
            HideSkillPanel();
            HideDiceResults();
        }

        public void Unbind()
        {
            if (_view == null) return;

            StopLiveTracking();

            _view.BlessButton.onClick.RemoveListener(OnBlessClicked);
            _view.CurseButton.onClick.RemoveListener(OnCurseClicked);
            _view.RollButton.onClick.RemoveListener(OnRollClicked);

            for (int i = 0; i < _view.SkillButtons.Length; i++)
            {
                _view.SkillButtons[i].onClick.RemoveAllListeners();
                RemoveHoverEvents(_view.SkillButtons[i]);
            }

            _rollActionSource?.TrySetCanceled();
            _skillChoiceSource?.TrySetCanceled();
            _view = null;
            _enemyDiceFaceArt = null;
            _playerDiceFaceArt = null;
        }

        public async UniTask<PlayerDiceAction> WaitForPlayerRollAction()
        {
            _view.RollPanel.SetActive(true);
            _view.BlessButton.gameObject.SetActive(true);
            _view.CurseButton.gameObject.SetActive(true);
            _view.RollButton.gameObject.SetActive(true);

            _rollActionSource = new UniTaskCompletionSource<PlayerDiceAction>();
            return await _rollActionSource.Task;
        }

        public async UniTask WaitForRollConfirm()
        {
            _view.RollPanel.SetActive(true);
            _view.BlessButton.gameObject.SetActive(false);
            _view.CurseButton.gameObject.SetActive(false);
            _view.RollButton.gameObject.SetActive(true);

            _rollActionSource = new UniTaskCompletionSource<PlayerDiceAction>();
            await _rollActionSource.Task;
        }

        public async UniTask<PlayerSkillChoice> WaitForPlayerSkillChoice()
        {
            _view.SkillPanel.SetActive(true);

            _skillChoiceSource = new UniTaskCompletionSource<PlayerSkillChoice>();
            return await _skillChoiceSource.Task;
        }

        public void HideRollPanel()
        {
            if (_view != null)
                _view.RollPanel.SetActive(false);
        }

        public void HideSkillPanel()
        {
            if (_view != null)
                _view.SkillPanel.SetActive(false);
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

        public void HideDiceResults()
        {
            if (_view == null || _view.DiceResultPanel == null) return;
            _view.DiceResultPanel.SetActive(false);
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

        private async UniTaskVoid LiveTrackLoop(Dice[] playerDice, Dice[] enemyDice, CancellationToken ct)
        {
            while (!ct.IsCancellationRequested)
            {
                UpdateLiveFaces(playerDice, true);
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

        // --- Skill Hover ---

        private void AddHoverEvents(Button button, int skillIndex)
        {
            var trigger = button.gameObject.AddComponent<EventTrigger>();

            var enterEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enterEntry.callback.AddListener(_ => OnSkillHoverEnter(skillIndex));
            trigger.triggers.Add(enterEntry);

            var exitEntry = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exitEntry.callback.AddListener(_ => OnSkillHoverExit(skillIndex));
            trigger.triggers.Add(exitEntry);
        }

        private void RemoveHoverEvents(Button button)
        {
            var trigger = button.gameObject.GetComponent<EventTrigger>();
            if (trigger != null)
                Object.Destroy(trigger);
        }

        private void OnSkillHoverEnter(int skillIndex)
        {
            if (_view == null) return;

            switch (skillIndex)
            {
                case 0: // RerollLeft
                    HighlightDice(_view.PlayerDice1Image);
                    break;
                case 1: // RerollRight
                    HighlightDice(_view.PlayerDice2Image);
                    break;
                case 2: // KickTable
                    HighlightDice(
                        _view.PlayerDice1Image, _view.PlayerDice2Image,
                        _view.EnemyDice1Image, _view.EnemyDice2Image);
                    break;
                // 3 = Compare — no highlight
            }
        }

        private void OnSkillHoverExit(int skillIndex)
        {
            if (_view == null) return;

            switch (skillIndex)
            {
                case 0:
                    ClearDiceHighlight(_view.PlayerDice1Image);
                    break;
                case 1:
                    ClearDiceHighlight(_view.PlayerDice2Image);
                    break;
                case 2:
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
