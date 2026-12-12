using System;
using System.Collections.Generic;
using System.Linq;
using Features.EnemyFace;
using Sirenix.OdinInspector;
using Sirenix.Serialization;
using UnityEngine;

namespace Features.MonologSystem
{
    [CreateAssetMenu(menuName = "Data/MonologConfig", fileName = "MonologConfig")]
    public class MonologConfig : SerializedScriptableObject
    {
        private const string OdsPath = "Assets/Data/Dialogs/Dialogues.ods";
        private const string SheetName = "Monolog";
        
        
        [TabGroup("Monolog")][SerializeField] private string _monologSfxName;
        [TabGroup("Monolog")][SerializeField] private float _secondsPerSyllable = 0.1f;
        [TabGroup("Monolog")][SerializeField] private List<MonologEntry> _entries;
        

        [Title("Default Monologue Mapping")]
        [OdinSerialize][TabGroup("Map")]
        private Dictionary<MonologuePlace, MonologIdList> _defaultMonologueMap = new();

        public string MonologSfxName => _monologSfxName;
        public float SecondsPerSyllable => _secondsPerSyllable;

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

        public List<string> GetMonologIds(MonologuePlace place)
        {
            if (_defaultMonologueMap.TryGetValue(place, out var list))
                return list.Ids;

            return null;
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

#if UNITY_EDITOR
        [Button("Import from ODS", ButtonSizes.Large)]
        [PropertyOrder(-1)]
        private void ImportFromOds()
        {
            var rows = OdsParser.ParseSheet(OdsPath, SheetName);
            if (rows == null)
            {
                Debug.LogError("[MonologConfig] Failed to parse ODS file.");
                return;
            }

            var newEntries = new List<MonologEntry>();
            int skipped = 0;

            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (row.Length < 5)
                {
                    Debug.LogWarning($"[MonologConfig] Row {i + 2} has only {row.Length} columns, skipping.");
                    skipped++;
                    continue;
                }

                string monologId = row[0].Trim();
                string emotionStr = row[1].Trim();
                string resetEmotionStr = row[2].Trim();
                string textEN = row[3].Trim();
                string textUK = row[4].Trim();

                if (string.IsNullOrEmpty(monologId))
                    continue;

                if (!Enum.TryParse<EnemyEmotion>(emotionStr, true, out var emotion))
                {
                    Debug.LogWarning(
                        $"[MonologConfig] Row {i + 2}: Unknown emotion '{emotionStr}', defaulting to Neutral.");
                    emotion = EnemyEmotion.Neutral;
                }

                if (!Enum.TryParse<EnemyEmotion>(resetEmotionStr, true, out var resetEmotion))
                {
                    Debug.LogWarning(
                        $"[MonologConfig] Row {i + 2}: Unknown reset emotion '{resetEmotionStr}', defaulting to Neutral.");
                    resetEmotion = EnemyEmotion.Neutral;
                }

                var entry = new MonologEntry();
                entry.SetData(monologId, emotion, resetEmotion, textEN, textUK);
                newEntries.Add(entry);
            }

            _entries = newEntries;
            UnityEditor.EditorUtility.SetDirty(this);
            Debug.Log($"[MonologConfig] Imported {newEntries.Count} entries from ODS. Skipped: {skipped}.");
        }
#endif
    }
}
