using System;
using System.Collections.Generic;
using System.Net.NetworkInformation;
using Core.Utils;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.AddressableAssets;
using UnityEngine.Audio;
using VContainer;

namespace Core.AudioManager
{
    public class AudioManager : MonoBehaviour
    {
        private const string AddressableScope = "AudioManager";
        [SerializeField] private AudioClipsHolder _audioClipsHolder;
        [SerializeField] private AudioMixer _audioMixer;
        
        private Dictionary<string, AudioClipData> _audioSettings = new Dictionary<string, AudioClipData>();
        private Dictionary<AudioType, AudioPlayer> _audioPlayers = new Dictionary<AudioType, AudioPlayer>();
        private Dictionary<string, AudioClip> _audioClips = new Dictionary<string, AudioClip>();
        private bool _isInitialized;
        private IAddressableService _addressableService;

        [Inject]
        public void Construct(IAddressableService addressableService)
        {
            _addressableService = addressableService;
            DontDestroyOnLoad(this);
            InitializeAsync().Forget();
        }

        private async UniTask InitializeAsync()
        {
            _isInitialized = false;

            await UniTask.WhenAll(
                CreateAudioPlayers(),
                PreloadAudioFiles());
            
            _isInitialized = true;
        }

        private void OnDestroy()
        {
            _addressableService.ReleaseScope(AddressableScope);
        }

        public void ChangeVolume(float volume, AudioType audioType)
        {
            _audioPlayers[audioType].SetVolume(volume);
        }
        
        public void PlaySound(string audioName)
        {
            Debug.Log($"Playing {audioName}");
            var audioSettings = _audioSettings[audioName];
            var audioClip = _audioClips[audioName];
            _audioPlayers[audioSettings.AudioType].PlaySound(audioClip, audioSettings);
        }

        public void PlayMusic(string audioName)
        {
            var audioClip = _audioClips[audioName];
            _audioPlayers[AudioType.Music].PlaySound(audioClip, _audioSettings[audioName]);
        }

        private async UniTask PreloadAudioFiles()
        {
            foreach (var clipSettings in _audioClipsHolder.AudioClips)
            {
                var clip =  await _addressableService.LoadAsync<AudioClip>(clipSettings.AudioClipReference, AddressableScope);
                _audioClips.Add(clipSettings.AudioClipName, clip);
                _audioSettings.Add(clipSettings.AudioClipName, clipSettings);
            }
        }

        private async UniTask CreateAudioPlayers()
        {
            _audioPlayers = new Dictionary<AudioType, AudioPlayer>();
            foreach (var playerConfig in _audioClipsHolder.AudioPlayerConfigs)
            {
                var audioPlayerObject = new GameObject($"AudioPlayer_{playerConfig.AudioType.ToString()}");
                DontDestroyOnLoad(audioPlayerObject);
                audioPlayerObject.transform.SetParent(audioPlayerObject.transform);
                
                var player = audioPlayerObject.AddComponent<AudioPlayer>();
                player.Initialize(playerConfig.DefaultSources, playerConfig.AudioMixerGroup);
                _audioPlayers.Add(playerConfig.AudioType, player);
            }

            await UniTask.Yield();
        }
    }
}
