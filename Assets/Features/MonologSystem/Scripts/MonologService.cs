using System;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using System.Threading;
using Core.AudioManager;
using Core.GameStatsManager;
using Cysharp.Threading.Tasks;
using Features.EnemyFace;
using Features.GameLogic;
using UnityEngine;
using VContainer;
using Random = UnityEngine.Random;

namespace Features.MonologSystem
{
    public class MonologService
    {
        private static readonly string[] SplitSeparator = { "{split}" };
        private static readonly Regex TagPattern = new Regex(@"\{(?!split\})(\w+)\}", RegexOptions.Compiled);

        private readonly AudioManager _audioManager;
        private readonly MonologConfig _monologConfig;
        private readonly IGameStatsManager _gameStatsManager;
        private readonly Dictionary<string, Func<string>> _tagProviders = new();

        private MonologBubble _bubble;
        private EnemyFaceController _faceController;

        [Inject]
        public MonologService(AudioManager audioManager, MonologConfig monologConfig,
            IGameStatsManager gameStatsManager)
        {
            _audioManager = audioManager;
            _monologConfig = monologConfig;
            _gameStatsManager = gameStatsManager;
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
                ids = _monologConfig.GetMonologIds(place);

            if (ids == null || ids.Count == 0)
            {
                Debug.LogWarning($"[MonologService] No monolog IDs configured for {place}.");
                return;
            }

            var monologId = ids[Random.Range(0, ids.Count)];
            await ShowMonolog(monologId, ct);
        }

        public async UniTask ShowMonolog(string monologId, CancellationToken ct = default)
        {
            if (_bubble == null)
            {
                Debug.LogWarning($"[MonologService] Bubble not bound, skipping '{monologId}'.");
                return;
            }

            var entry = _monologConfig.GetEntry(monologId);
            if (entry == null)
                return;

            var locale = _gameStatsManager.Data.Settings.Locale;
            var processedText = ReplaceTags(entry.GetText(locale));
            var parts = processedText.Split(SplitSeparator, StringSplitOptions.RemoveEmptyEntries);

            _faceController.SetEmotion(entry.Emotion);
            _faceController.SetTalking(true);

            try
            {
                var nonEmptyParts = new List<string>();
                for (int p = 0; p < parts.Length; p++)
                {
                    var part = parts[p].Trim();
                    if (!string.IsNullOrEmpty(part))
                        nonEmptyParts.Add(part);
                }

                for (int p = 0; p < nonEmptyParts.Count; p++)
                    await ShowBubblePart(nonEmptyParts[p], _monologConfig.MonologSfxName, ct);
            }
            finally
            {
                _faceController.SetTalking(false);
                _bubble.Hide();
                _faceController.SetEmotion(entry.ResetEmotion);
            }
        }

        private const float AutoAdvanceTimeout = 2f;

        private async UniTask ShowBubblePart(string text, string sfxName, CancellationToken ct)
        {
            _bubble.Show(text);

            if (!string.IsNullOrEmpty(sfxName))
                _audioManager.PlaySound(sfxName);

            try
            {
                int totalWords = _bubble.GetTotalWordCount();

                for (int i = 0; i < totalWords; i++)
                {
                    _bubble.RevealWord(i);

                    string word = _bubble.GetWord(i);
                    int syllables = SyllableCounter.CountSyllables(word);
                    float delay = syllables * _monologConfig.SecondsPerSyllable;

                    await UniTask.Delay(TimeSpan.FromSeconds(delay), cancellationToken: ct);
                }

                if (!string.IsNullOrEmpty(sfxName))
                    _audioManager.StopSound(sfxName);

                await _bubble.WaitForClick(ct, AutoAdvanceTimeout);
            }
            finally
            {
                if (!string.IsNullOrEmpty(sfxName))
                    _audioManager.StopSound(sfxName);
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
