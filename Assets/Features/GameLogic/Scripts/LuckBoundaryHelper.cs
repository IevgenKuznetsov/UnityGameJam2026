using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Features.GameUI;
using Features.Modifiers;
using Features.MonologSystem;

namespace Features.GameLogic
{
    public static class LuckBoundaryHelper
    {
        private const int LuckResetValue = 4;
        private const string MisfortuneModifierId = "Misfortune";

        public static async UniTask CheckAndResetLuck(
            MatchController matchController,
            GameUIController gameUIController,
            MonologService monologService,
            MatchSettings matchSettings,
            bool isPlayer,
            ModifierService modifierService = null,
            IReadOnlyList<ModifierConfig> dynamicPool = null)
        {
            int luck = isPlayer ? matchController.PlayerLuck : matchController.EnemyLuck;

            if (luck <= 0)
            {
                var modifier = FindModifier(dynamicPool, MisfortuneModifierId);
                if (modifier != null && modifierService != null)
                {
                    matchController.SetLuck(isPlayer, LuckResetValue);
                    bool alreadyActive = modifierService.IsAlreadyActive(modifier.Id);
                    modifierService.ActivateModifier(modifier);

                    if (!alreadyActive)
                    {
                        gameUIController.AddModifierIcon(modifier);

                        if (!string.IsNullOrEmpty(modifier.MonologId))
                            await monologService.ShowMonolog(modifier.MonologId);
                    }
                }
                else
                {
                    matchController.SetLuck(isPlayer, LuckResetValue);
                    await monologService.ShowMonolog(MonologuePlace.Unluck, matchSettings);
                }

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
            MatchSettings matchSettings,
            ModifierService modifierService = null,
            IReadOnlyList<ModifierConfig> dynamicPool = null)
        {
            await CheckAndResetLuck(matchController, gameUIController, monologService, matchSettings, true,
                modifierService, dynamicPool);
            await CheckAndResetLuck(matchController, gameUIController, monologService, matchSettings, false,
                modifierService, dynamicPool);
        }

        private static ModifierConfig FindModifier(IReadOnlyList<ModifierConfig> pool, string id)
        {
            if (pool == null) return null;
            foreach (var mod in pool)
            {
                if (mod.Id == id)
                    return mod;
            }
            return null;
        }
    }
}
