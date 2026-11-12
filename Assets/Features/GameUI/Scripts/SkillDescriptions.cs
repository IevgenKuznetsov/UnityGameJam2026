using System;
using System.Collections.Generic;
using Features.GameLogic;
using UnityEngine;

namespace Features.GameUI
{
    [CreateAssetMenu(menuName = "Data/SkillDescriptions", fileName = "SkillDescriptions")]
    public class SkillDescriptions : ScriptableObject
    {
        [Serializable]
        public class Entry
        {
            [SerializeField] private DiceSkill _skill;
            [SerializeField] [TextArea] private string _description;

            public DiceSkill Skill => _skill;
            public string Description => _description;
        }

        [SerializeField] private List<Entry> _entries = new List<Entry>();

        private Dictionary<DiceSkill, string> _lookup;

        public string Get(DiceSkill skill)
        {
            BuildLookup();
            return _lookup.TryGetValue(skill, out var desc) ? desc : string.Empty;
        }

        private void BuildLookup()
        {
            if (_lookup != null) return;
            _lookup = new Dictionary<DiceSkill, string>();
            foreach (var entry in _entries)
                _lookup[entry.Skill] = entry.Description;
        }

        private void OnValidate() => _lookup = null;
    }
}
