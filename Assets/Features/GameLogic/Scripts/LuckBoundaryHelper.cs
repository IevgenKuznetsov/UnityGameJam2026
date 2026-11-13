using Cysharp.Threading.Tasks;
using Features.GameUI;
using Features.MonologSystem;

namespace Features.GameLogic
{
    public static class LuckBoundaryHelper
    {
        private const int LuckResetValue = 4;

        public static async UniTask CheckAndResetLuck(
            MatchController matchController,
            GameUIController gameUIController,
            MonologService monologService,
            MatchSettings matchSettings,
            bool isPlayer)
        {
            int luck = isPlayer ? matchController.PlayerLuck : matchController.EnemyLuck;

            if (luck <= 0)
            {
                matchController.SetLuck(isPlayer, LuckResetValue);
                await monologService.ShowMonolog(MonologuePlace.Unluck, matchSettings);
                gameUIController.UpdateStats(
                    matchController.PlayerHealth,
                    matchController.PlayerLuck,
                    matchController.EnemyHealth,
                    matchController.EnemyLuck);
            }
            else if (luck >= matchController.MaxLuck)
            {
                matchController.SetLuck(isPlayer, LuckResetValue);
                await monologService.ShowMonolog(MonologuePlace.Luck, matchSettings);
                gameUIController.UpdateStats(
                    matchController.PlayerHealth,
                    matchController.PlayerLuck,
                    matchController.EnemyHealth,
                    matchController.EnemyLuck);
            }
        }

        public static async UniTask CheckBothPlayers(
            MatchController matchController,
            GameUIController gameUIController,
            MonologService monologService,
            MatchSettings matchSettings)
        {
            await CheckAndResetLuck(matchController, gameUIController, monologService, matchSettings, true);
            await CheckAndResetLuck(matchController, gameUIController, monologService, matchSettings, false);
        }
    }
}
