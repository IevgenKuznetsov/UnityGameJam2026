using System.Threading;
using Cysharp.Threading.Tasks;
using Features.Dices;
using Features.GameLogic;

namespace Features.GameUI
{
    public class GameUIController
    {
        private GameUIView _view;
        private UniTaskCompletionSource<PlayerDiceAction> _rollActionSource;
        private UniTaskCompletionSource<PlayerSkillChoice> _skillChoiceSource;
        private DiceModifier _selectedModifier;
        private CancellationTokenSource _liveTrackCts;

        public void Bind(GameUIView view)
        {
            _view = view;
            _view.BlessButton.onClick.AddListener(OnBlessClicked);
            _view.CurseButton.onClick.AddListener(OnCurseClicked);
            _view.RollButton.onClick.AddListener(OnRollClicked);
            _view.CompareButton.onClick.AddListener(OnCompareClicked);

            for (int i = 0; i < _view.SkillButtons.Length; i++)
            {
                var index = i;
                _view.SkillButtons[i].onClick.AddListener(() => OnSkillClicked(index));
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
            _view.CompareButton.onClick.RemoveListener(OnCompareClicked);

            for (int i = 0; i < _view.SkillButtons.Length; i++)
            {
                _view.SkillButtons[i].onClick.RemoveAllListeners();
            }

            _rollActionSource?.TrySetCanceled();
            _skillChoiceSource?.TrySetCanceled();
            _view = null;
        }

        public async UniTask<DiceModifier> WaitForPlayerRollAction()
        {
            _selectedModifier = DiceModifier.None;
            _view.RollPanel.SetActive(true);
            _view.BlessButton.gameObject.SetActive(true);
            _view.CurseButton.gameObject.SetActive(true);
            _view.RollButton.gameObject.SetActive(true);

            _rollActionSource = new UniTaskCompletionSource<PlayerDiceAction>();
            var action = await _rollActionSource.Task;

            // If Bless/Curse was selected, wait for Roll
            if (action != PlayerDiceAction.Roll)
            {
                _rollActionSource = new UniTaskCompletionSource<PlayerDiceAction>();
                await _rollActionSource.Task;
            }

            return _selectedModifier;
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

        public void UpdateStats(int playerHealth, int playerLuck, int enemyHealth, int enemyLuck)
        {
            if (_view == null) return;
            _view.PlayerHealthText.text = playerHealth.ToString();
            _view.PlayerLuckText.text = playerLuck.ToString();
            _view.EnemyHealthText.text = enemyHealth.ToString();
            _view.EnemyLuckText.text = enemyLuck.ToString();
        }

        /// <summary>
        /// Starts polling dice top faces every frame and updating UI.
        /// Call when dice are thrown; stop when settled.
        /// </summary>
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

        /// <summary>
        /// Shows final settled dice results and sum.
        /// </summary>
        public void ShowDiceResults(DiceFaceType[] playerResults, int playerSum,
            DiceFaceType[] enemyResults, int enemySum)
        {
            if (_view == null) return;
            _view.DiceResultPanel.SetActive(true);

            SetDiceTexts(playerResults, playerSum, true);
            SetDiceTexts(enemyResults, enemySum, false);
        }

        public void HideDiceResults()
        {
            if (_view == null || _view.DiceResultPanel == null) return;
            _view.DiceResultPanel.SetActive(false);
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
                _view.PlayerDice1Text.text = FormatFace(face1);
                _view.PlayerDice2Text.text = FormatFace(face2);
                _view.PlayerSumText.text = sum.ToString();
            }
            else
            {
                _view.EnemyDice1Text.text = FormatFace(face1);
                _view.EnemyDice2Text.text = FormatFace(face2);
                _view.EnemySumText.text = sum.ToString();
            }
        }

        private void SetDiceTexts(DiceFaceType[] results, int sum, bool isPlayer)
        {
            var face1 = results != null && results.Length > 0 ? results[0] : DiceFaceType.Unset;
            var face2 = results != null && results.Length > 1 ? results[1] : DiceFaceType.Unset;

            if (isPlayer)
            {
                _view.PlayerDice1Text.text = FormatFace(face1);
                _view.PlayerDice2Text.text = FormatFace(face2);
                _view.PlayerSumText.text = sum.ToString();
            }
            else
            {
                _view.EnemyDice1Text.text = FormatFace(face1);
                _view.EnemyDice2Text.text = FormatFace(face2);
                _view.EnemySumText.text = sum.ToString();
            }
        }

        private static string FormatFace(DiceFaceType face)
        {
            return face switch
            {
                DiceFaceType.One => "1",
                DiceFaceType.Two => "2",
                DiceFaceType.Three => "3",
                DiceFaceType.Four => "4",
                DiceFaceType.Five => "5",
                DiceFaceType.Six => "6",
                DiceFaceType.Skull => "\u2620",
                DiceFaceType.Luck => "\u2618",
                DiceFaceType.Heart => "\u2665",
                _ => "?"
            };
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

        private void OnBlessClicked()
        {
            _selectedModifier = DiceModifier.Bless;
            _view.BlessButton.gameObject.SetActive(false);
            _view.CurseButton.gameObject.SetActive(false);
            _rollActionSource?.TrySetResult(PlayerDiceAction.Bless);
        }

        private void OnCurseClicked()
        {
            _selectedModifier = DiceModifier.Curse;
            _view.BlessButton.gameObject.SetActive(false);
            _view.CurseButton.gameObject.SetActive(false);
            _rollActionSource?.TrySetResult(PlayerDiceAction.Curse);
        }

        private void OnRollClicked()
        {
            _rollActionSource?.TrySetResult(PlayerDiceAction.Roll);
        }

        private void OnSkillClicked(int index)
        {
            _skillChoiceSource?.TrySetResult(PlayerSkillChoice.Skill(index));
        }

        private void OnCompareClicked()
        {
            _skillChoiceSource?.TrySetResult(PlayerSkillChoice.Compare());
        }
    }
}
