using System;
using Features.Dices;

namespace Features.GameLogic
{
    public class MatchModel
    {
        private MatchSettings _matchSettings;
        private int _playerHealth;
        private int _playerLuck;
        private int _enemyHealth;
        private int _enemyLuck;
        private int _luckyNumber;
        private DiceFaceType[] _playerRollResult;
        private DiceFaceType[] _enemyRollResult;

        public DiceFaceType[] PlayerRollResult => _playerRollResult;
        public DiceFaceType[] EnemyRollResult => _enemyRollResult;

        public int PlayerHealth => _playerHealth;
        public int EnemyHealth => _enemyHealth;
        public int PlayerLuck => _playerLuck;
        public int EnemyLuck => _enemyLuck;
        public int LuckyNumber => _luckyNumber;
        public bool SkillsFreeThisTurn { get; private set; }
        public bool IsMatchOver => _playerHealth <= 0 || _enemyHealth <= 0;
        public bool PlayerWon => _enemyHealth <= 0;

        public event Action<int> OnPlayerHealthChanged;
        public event Action<int> OnEnemyHealthChanged;
        public event Action<int> OnPlayerLuckChanged;
        public event Action<int> OnEnemyLuckChanged;
        public event Action<bool> OnMatchEnd;
        public event Action OnLuckyNumberChanged;

        public void StartMatch(MatchSettings matchSettings)
        {
            _matchSettings = matchSettings;
            _playerHealth = matchSettings.DefaultHealth;
            _playerLuck = matchSettings.DefaultLuck;
            _enemyHealth = matchSettings.DefaultHealth;
            _enemyLuck = matchSettings.DefaultLuck;
            _luckyNumber = 0;
            _playerRollResult = null;
            _enemyRollResult = null;
            SkillsFreeThisTurn = false;
        }

        public void SetLuckyNumber(int value)
        {
            _luckyNumber = value;
            OnLuckyNumberChanged?.Invoke();
        }

        public void SetPlayerRollResult(DiceFaceType[] results)
        {
            _playerRollResult = results;
        }

        public void SetEnemyRollResult(DiceFaceType[] results)
        {
            _enemyRollResult = results;
        }

        public int GetPlayerRollSum()
        {
            return CalculateRollSum(_playerRollResult);
        }

        public int GetEnemyRollSum()
        {
            return CalculateRollSum(_enemyRollResult);
        }

        public void ApplySpecialFaceEffects(bool isPlayer, DiceFaceType[] results)
        {
            if (results == null) return;

            foreach (var face in results)
            {
                switch (face)
                {
                    case DiceFaceType.Skull:
                        ChangeHealth(isPlayer, -MatchConstants.SkullDamage);
                        break;
                    case DiceFaceType.Heart:
                        ChangeHealth(isPlayer, MatchConstants.HeartHeal);
                        break;
                    case DiceFaceType.Luck:
                        SkillsFreeThisTurn = true;
                        break;
                }
            }
        }

        public void ChangeHealth(bool player, int amount)
        {
            if (amount == 0) return;

            if (player)
            {
                _playerHealth = Math.Clamp(_playerHealth + amount, 0, _matchSettings.MaxHealth);
                OnPlayerHealthChanged?.Invoke(_playerHealth);
                if (_playerHealth <= 0)
                    OnMatchEnd?.Invoke(false);
            }
            else
            {
                _enemyHealth = Math.Clamp(_enemyHealth + amount, 0, _matchSettings.MaxHealth);
                OnEnemyHealthChanged?.Invoke(_enemyHealth);
                if (_enemyHealth <= 0)
                    OnMatchEnd?.Invoke(true);
            }
        }

        public void ChangeLuck(bool player, int amount)
        {
            if (amount == 0) return;

            if (player)
            {
                _playerLuck = Math.Clamp(_playerLuck + amount, 0, _matchSettings.MaxLuck);
                OnPlayerLuckChanged?.Invoke(_playerLuck);
            }
            else
            {
                _enemyLuck = Math.Clamp(_enemyLuck + amount, 0, _matchSettings.MaxLuck);
                OnEnemyLuckChanged?.Invoke(_enemyLuck);
            }
        }

        public void SetLuck(bool player, int value)
        {
            value = Math.Clamp(value, 0, _matchSettings.MaxLuck);

            if (player)
            {
                _playerLuck = value;
                OnPlayerLuckChanged?.Invoke(_playerLuck);
            }
            else
            {
                _enemyLuck = value;
                OnEnemyLuckChanged?.Invoke(_enemyLuck);
            }
        }

        public void RestoreState(int playerHealth, int playerLuck, int enemyHealth, int enemyLuck, int luckyNumber)
        {
            _playerHealth = Math.Clamp(playerHealth, 0, _matchSettings.MaxHealth);
            _playerLuck = Math.Clamp(playerLuck, 0, _matchSettings.MaxLuck);
            _enemyHealth = Math.Clamp(enemyHealth, 0, _matchSettings.MaxHealth);
            _enemyLuck = Math.Clamp(enemyLuck, 0, _matchSettings.MaxLuck);
            _luckyNumber = luckyNumber;
        }

        public void ResetRoundState()
        {
            _playerRollResult = null;
            _enemyRollResult = null;
            SkillsFreeThisTurn = false;
        }

        private static int CalculateRollSum(DiceFaceType[] results)
        {
            if (results == null) return 0;

            var sum = 0;
            foreach (var face in results)
            {
                sum += GetFaceValue(face);
            }
            return sum;
        }

        public static int GetFaceValue(DiceFaceType face)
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
    }
}
