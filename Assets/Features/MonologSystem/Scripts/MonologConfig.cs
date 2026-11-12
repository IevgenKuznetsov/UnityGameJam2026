using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace Features.MonologSystem
{
    [CreateAssetMenu(menuName = "Data/MonologConfig", fileName = "MonologConfig")]
    public class MonologConfig : ScriptableObject
    {
        [SerializeField] private List<MonologEntry> _entries;
        [SerializeField] private string _monologSfxName;
        [SerializeField] private float _secondsPerSyllable = 0.1f;
        [SerializeField] private float _postMonologDelaySec = 0.5f;

        public string MonologSfxName => _monologSfxName;
        public float SecondsPerSyllable => _secondsPerSyllable;
        public float PostMonologDelaySec => _postMonologDelaySec;

        public static IEnumerable<string> GetAllMonologIds()
        {
#if UNITY_EDITOR
            var guids = UnityEditor.AssetDatabase.FindAssets("t:MonologConfig");
            if (guids.Length > 0)
            {
                var path = UnityEditor.AssetDatabase.GUIDToAssetPath(guids[0]);
                var config = UnityEditor.AssetDatabase.LoadAssetAtPath<MonologConfig>(path);
                if (config != null && config._entries != null)
                    return config._entries.Select(e => e.MonologId);
            }
#endif
            return Enumerable.Empty<string>();
        }

        public MonologEntry GetEntry(string monologId)
        {
            for (int i = 0; i < _entries.Count; i++)
            {
                if (_entries[i].MonologId == monologId)
                    return _entries[i];
            }

            Debug.LogWarning($"MonologEntry '{monologId}' not found.");
            return null;
        }
    }
}
