using System.Collections.Generic;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace Features.Modifiers
{
    [CreateAssetMenu(menuName = "Data/ModifierConfig", fileName = "ModifierConfig")]
    public class ModifierConfig : SerializedScriptableObject
    {
        [Title("Identity")]
        [SerializeField] private string _id;
        [SerializeField] private string _displayName;
        [SerializeField] [TextArea(1, 3)] private string _description;
        [SerializeField, PreviewField] private Sprite _icon;

        [Title("Settings")]
        [SerializeField] private ModifierCategory _category;
        [SerializeField] [Tooltip("0 = permanent (whole match), N = lasts N rounds")]
        private int _duration;

        [SerializeField]
        [ValueDropdown("@Features.MonologSystem.MonologConfig.GetAllMonologIds()")]
        private string _monologId;

        [Title("Prerequisites")]
        [OdinSerialize] private List<ModifierPrerequisite> _prerequisites = new();

        [Title("Effects")]
        [OdinSerialize] private List<ModifierEffect> _effects = new();

        public string Id => _id;
        public string DisplayName => _displayName;
        public string Description => _description;
        public Sprite Icon => _icon;
        public ModifierCategory Category => _category;
        public int Duration => _duration;
        public string MonologId => _monologId;
        public IReadOnlyList<ModifierPrerequisite> Prerequisites => _prerequisites;
        public IReadOnlyList<ModifierEffect> Effects => _effects;
    }
}
