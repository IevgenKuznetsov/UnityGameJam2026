using System;

namespace Features.GameLogic
{
    public class MatchModel
    {
        private MatchSettings _matchSettings;
        private bool _isPlayerTurn;
        private int _playerHealth;
        private int _playerLuck;
        private int _enemyHealth;
        private int _enemyLuck;
        private int _luckyNumber;

        public event Action<int> OnPlayerHealthChanged;
        public event Action<int> OnEnemyHealthChanged;
        public event Action<int> OnPlayerLuckChanged;
        public event Action<int> OnEnmeyLuckChanged;
        public event Action<bool> OnMatchEnd;
        public event Action OnLuckyNumberChanged;


        public void StartMatch(MatchSettings matchSettings)
        {
            _matchSettings = matchSettings;
            _isPlayerTurn = true;
            _playerHealth = matchSettings.DefaultHealth;
            _playerLuck = matchSettings.DefaultLuck;
            _enemyHealth = matchSettings.DefaultHealth;
            _enemyLuck = matchSettings.DefaultLuck;
        }

        public void ReceiveDamage(int amount)
        {
            if (amount == 0)
                return;
            
            _playerHealth = Math.Max(0, _playerHealth - amount);
            OnPlayerHealthChanged?.Invoke(_playerHealth);
            
            if (_playerHealth == 0)
                OnMatchEnd?.Invoke(false);
        }

        public void DoDamage(int amount)
        {
            if (amount == 0)
                return;
            
            _enemyHealth = Math.Max(0, _enemyHealth - amount);
            OnEnemyHealthChanged?.Invoke(_enemyHealth);
            if(_enemyHealth == 0)
                OnMatchEnd?.Invoke(true);
        }

        public void ChangeLuck(bool player, int amount)
        {
            if (player)
            {
                
            }
        }
        
        
    }
}