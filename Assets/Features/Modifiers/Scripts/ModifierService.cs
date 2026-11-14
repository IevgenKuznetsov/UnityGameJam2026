using System.Collections.Generic;
using Core.GameStatsManager;
using UnityEngine;
using VContainer;

namespace Features.Modifiers
{
    public class ModifierService
    {
        private readonly List<ActiveModifier> _activeModifiers = new();
        private ModifierRuntimeData _runtimeData;

        public IReadOnlyList<ActiveModifier> ActiveModifiers => _activeModifiers;
        public ModifierRuntimeData RuntimeData => _runtimeData;

        [Inject]
        public ModifierService()
        {
        }

        public void Reset()
        {
            _activeModifiers.Clear();
            _runtimeData = new ModifierRuntimeData();
        }

        public ModifierRuntimeData GetOrCreateRuntimeData()
        {
            _runtimeData ??= new ModifierRuntimeData();
            return _runtimeData;
        }

        public List<ModifierConfig> EvaluateMatchStart(
            List<ModifierConfig> persistentModifiers,
            List<ModifierConfig> randomPool,
            int randomCount,
            LifetimeStatsData lifetime)
        {
            var result = new List<ModifierConfig>();
            var pickedIds = new HashSet<string>();

            bool diceSetTaken = false;

            // Add all persistent modifiers whose prerequisites are met
            foreach (var mod in persistentModifiers)
            {
                if (pickedIds.Contains(mod.Id))
                    continue;
                if (!ArePrerequisitesMet(mod, lifetime, null, null))
                    continue;
                if (ContainsDiceSetEffect(mod))
                {
                    if (diceSetTaken) continue;
                    diceSetTaken = true;
                }
                result.Add(mod);
                pickedIds.Add(mod.Id);
            }

            // Collect eligible random modifiers (exclude already picked)
            var eligible = new List<ModifierConfig>();
            foreach (var mod in randomPool)
            {
                if (pickedIds.Contains(mod.Id))
                    continue;
                if (ArePrerequisitesMet(mod, lifetime, null, null))
                    eligible.Add(mod);
            }

            // Pick N random ones, respecting dice set exclusivity and uniqueness
            int count = Mathf.Min(randomCount, eligible.Count);
            for (int i = 0; i < count; i++)
            {
                int index = Random.Range(i, eligible.Count);
                (eligible[i], eligible[index]) = (eligible[index], eligible[i]);

                if (ContainsDiceSetEffect(eligible[i]) && diceSetTaken)
                {
                    count = Mathf.Min(count + 1, eligible.Count);
                    continue;
                }

                if (ContainsDiceSetEffect(eligible[i]))
                    diceSetTaken = true;

                result.Add(eligible[i]);
                pickedIds.Add(eligible[i].Id);
            }

            return result;
        }

        public List<ModifierConfig> EvaluateDynamic(
            List<ModifierConfig> dynamicPool,
            LifetimeStatsData lifetime,
            MatchStatsData match,
            RoundSnapshotData round)
        {
            var result = new List<ModifierConfig>();

            foreach (var mod in dynamicPool)
            {
                if (IsAlreadyActive(mod.Id))
                    continue;

                if (ContainsDiceSetEffect(mod) && HasActiveDiceSetOverride())
                    continue;

                if (ArePrerequisitesMet(mod, lifetime, match, round))
                    result.Add(mod);
            }

            return result;
        }

        public void ActivateModifier(ModifierConfig config)
        {
            if (IsAlreadyActive(config.Id))
                return;

            var active = new ActiveModifier(config);
            _activeModifiers.Add(active);

            var data = GetOrCreateRuntimeData();
            foreach (var effect in config.Effects)
                effect.Apply(data);
        }

        /// <summary>
        /// Ticks all temporal modifiers down by one round.
        /// Returns the list of modifiers that expired this tick.
        /// </summary>
        public List<ModifierConfig> TickRound()
        {
            var expired = new List<ModifierConfig>();
            var data = GetOrCreateRuntimeData();

            for (int i = _activeModifiers.Count - 1; i >= 0; i--)
            {
                var active = _activeModifiers[i];
                if (active.IsPermanent)
                    continue;

                active.RemainingRounds--;
                if (active.RemainingRounds <= 0)
                {
                    foreach (var effect in active.Config.Effects)
                        effect.Revert(data);

                    expired.Add(active.Config);
                    _activeModifiers.RemoveAt(i);
                }
            }

            return expired;
        }

        private bool HasActiveDiceSetOverride()
        {
            var data = GetOrCreateRuntimeData();
            return data.HasDiceSetOverride;
        }

        private static bool ContainsDiceSetEffect(ModifierConfig config)
        {
            foreach (var effect in config.Effects)
            {
                if (effect is DiceSetEffect)
                    return true;
            }
            return false;
        }

        public ModifierConfig RemoveNormalDiceModifier()
        {
            for (int i = _activeModifiers.Count - 1; i >= 0; i--)
            {
                foreach (var effect in _activeModifiers[i].Config.Effects)
                {
                    if (effect is DiceSetEffect diceEffect && diceEffect.DiceSet == DiceSetType.Normal)
                    {
                        var config = _activeModifiers[i].Config;
                        _activeModifiers.RemoveAt(i);
                        return config;
                    }
                }
            }
            return null;
        }

        public bool IsAlreadyActive(string modifierId)
        {
            for (int i = 0; i < _activeModifiers.Count; i++)
            {
                if (_activeModifiers[i].Config.Id == modifierId)
                    return true;
            }
            return false;
        }

        private static bool ArePrerequisitesMet(
            ModifierConfig config,
            LifetimeStatsData lifetime,
            MatchStatsData match,
            RoundSnapshotData round)
        {
            foreach (var prereq in config.Prerequisites)
            {
                if (!prereq.IsMet(lifetime, match, round))
                    return false;
            }
            return true;
        }
    }
}
