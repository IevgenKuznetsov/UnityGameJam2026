using System;
using System.Collections.Generic;
using Core.Utils;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;
using VContainer;

namespace Core.AudioManager
{
    public class AudioManager : MonoBehaviour
    {
        private const string AddressableScope = "AudioManager";
        [SerializeField] private AudioClipsHolder _audioClipsHolder;
        [SerializeField] private AudioMixer _audioMixer;
        
        private const string MasterVolumeParam = "MasterVolume";

        private Dictionary<string, AudioClipData> _audioSettings = new Dictionary<string, AudioClipData>();
        private Dictionary<AudioType, AudioPlayer> _audioPlayers = new Dictionary<AudioType, AudioPlayer>();
        private MusicPlayer _musicPlayer;
        private Dictionary<string, AudioClip> _audioClips = new Dictionary<string, AudioClip>();
        private Dictionary<AudioType, float> _volumes = new Dictionary<AudioType, float>();
        private float _masterVolume = 1f;
        private bool _isInitialized;
        private IAddressableService _addressableService;

        [Inject]
        public void Construct(IAddressableService addressableService)
        {
            _addressableService = addressableService;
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
        private void Awake() =>
            DontDestroyOnLoad(this);

        private void OnDestroy() =>
            _addressableService.ReleaseScope(AddressableScope);

        public void ChangeMasterVolume(float volume)
        {
            _masterVolume = volume;
            _audioMixer.SetFloat(MasterVolumeParam, Mathf.Log10(Mathf.Clamp(volume, 0.0001f, 1f)) * 20f);
        }

        public float GetMasterVolume() => _masterVolume;

        public float GetVolume(AudioType audioType) =>
            _volumes.TryGetValue(audioType, out var v) ? v : 1f;

        public void ChangeVolume(float volume, AudioType audioType)
        {
            _volumes[audioType] = volume;
            if (audioType == AudioType.Music)
                _musicPlayer.SetVolume(volume);
            else
                _audioPlayers[audioType].SetVolume(volume);
        }
        
        public void PlaySound(string audioName)
        {
            var audioSettings = _audioSettings[audioName];
            var audioClip = _audioClips[audioName];
            _audioPlayers[audioSettings.AudioType].PlaySound(audioClip, audioSettings);
        }

        public void PlayMusic(string audioName)
        {
            var audioClip = _audioClips[audioName];
            _musicPlayer.Play(audioClip, _audioSettings[audioName]);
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

                if (playerConfig.AudioType == AudioType.Music)
                {
                    _musicPlayer = audioPlayerObject.AddComponent<MusicPlayer>();
                    _musicPlayer.Initialize(playerConfig.AudioMixerGroup);
                }
                else
                {
                    var player = audioPlayerObject.AddComponent<AudioPlayer>();
                    player.Initialize(playerConfig.DefaultSources, playerConfig.AudioMixerGroup);
                    _audioPlayers.Add(playerConfig.AudioType, player);
                }
            }

            await UniTask.Yield();
        }

        public void PlayClick() =>
            PlaySound("Click");
    }
}
