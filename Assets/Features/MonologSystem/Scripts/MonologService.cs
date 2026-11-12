using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Core.AudioManager;
using Cysharp.Threading.Tasks;
using Features.EnemyFace;
using Features.GameLogic;
using VContainer;
using Random = UnityEngine.Random;

namespace Features.MonologSystem
{
    public class MonologService
    {
        private static readonly Regex TagPattern = new Regex(@"\{(\w+)\}", RegexOptions.Compiled);

        private readonly AudioManager _audioManager;
        private readonly MonologConfig _monologConfig;
        private readonly Dictionary<string, Func<string>> _tagProviders = new();

        private MonologBubble _bubble;
        private EnemyFaceController _faceController;

        [Inject]
        public MonologService(AudioManager audioManager, MonologConfig monologConfig)
        {
            _audioManager = audioManager;
            _monologConfig = monologConfig;
        }

        public void Bind(MonologBubble bubble, EnemyFaceController faceController)
        {
            _bubble = bubble;
            _faceController = faceController;
        }

        public void Unbind()
        {
            _bubble = null;
            _faceController = null;
        }

        public void RegisterTagProvider(string tag, Func<string> valueGetter)
        {
            _tagProviders[tag] = valueGetter;
        }

        public async UniTask ShowMonolog(MonologuePlace place, MatchSettings matchSettings,
            int chance = 100, CancellationToken ct = default)
        {
            if (chance < 100 && Random.Range(0, 100) >= chance)
                return;

            var ids = matchSettings.GetMonologIds(place);
            if (ids == null || ids.Count == 0)
                return;

            var monologId = ids[Random.Range(0, ids.Count)];
            await ShowMonolog(monologId, ct);
        }

        public async UniTask ShowMonolog(string monologId, CancellationToken ct = default)
        {
            var entry = _monologConfig.GetEntry(monologId);
            if (entry == null)
                return;

            var processedText = ReplaceTags(entry.Text);

            _faceController.SetEmotion(entry.Emotion);
            _bubble.Show(processedText);

            var sfxName = _monologConfig.MonologSfxName;
            if (!string.IsNullOrEmpty(sfxName))
                _audioManager.PlaySound(sfxName);

            try
            {
                int totalWords = _bubble.GetTotalWordCount();

                for (int i = 0; i < totalWords; i++)
                {
                    _bubble.RevealNextWord();

                    string word = _bubble.GetWord(i);
                    int syllables = SyllableCounter.CountSyllables(word);
                    float delay = syllables * _monologConfig.SecondsPerSyllable;

                    await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);
                }

                await UniTask.Delay(TimeSpan.FromSeconds(_monologConfig.PostMonologDelaySec), cancellationToken: ct);
            }
            finally
            {
                if (!string.IsNullOrEmpty(sfxName))
                    _audioManager.StopSound(sfxName);

                _bubble.Hide();
                _faceController.SetEmotion(entry.ResetEmotion);
            }
        }

        private string ReplaceTags(string text)
        {
            if (string.IsNullOrEmpty(text))
                return text;

            return TagPattern.Replace(text, match =>
            {
                var tag = match.Groups[1].Value;
                return _tagProviders.TryGetValue(tag, out var provider) ? provider() : "???";
            });
        }
    }
}
