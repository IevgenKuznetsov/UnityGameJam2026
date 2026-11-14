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

        private const string MasterVolumeParam = "Master";

        // Music
        private MusicPlayer _musicPlayer;
        private Dictionary<string, AudioClip> _musicClips = new Dictionary<string, AudioClip>();

        // Sfx
        private Dictionary<string, SfxClipData> _sfxSettings = new Dictionary<string, SfxClipData>();
        private Dictionary<string, AudioClip> _sfxClips = new Dictionary<string, AudioClip>();

        // SfxGroup
        private Dictionary<string, SfxGroupData> _sfxGroupSettings = new Dictionary<string, SfxGroupData>();
        private Dictionary<string, List<AudioClip>> _sfxGroupClips = new Dictionary<string, List<AudioClip>>();

        private Dictionary<AudioType, AudioPlayer> _audioPlayers = new Dictionary<AudioType, AudioPlayer>();
        private Dictionary<AudioType, float> _volumes = new Dictionary<AudioType, float>();
        private float _masterVolume = 1f;
        private bool _isInitialized;
        private IAddressableService _addressableService;
        
        public bool IsInitialized => _isInitialized;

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
                PreloadAllAudio());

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

        public void PlayMusic(string name)
        {
            if (_musicClips.TryGetValue(name, out var clip))
                _musicPlayer.Play(clip);
            else
                Debug.LogError($"Music clip '{name}' not found.");
        }

        public void PlaySound(string name)
        {
            if (_sfxClips.TryGetValue(name, out var clip))
            {
                var settings = _sfxSettings[name];
                _audioPlayers[settings.PlayerType].PlaySfx(clip, settings);
                return;
            }

            if (_sfxGroupClips.TryGetValue(name, out var clips))
            {
                var settings = _sfxGroupSettings[name];
                var randomClip = clips[Random.Range(0, clips.Count)];
                _audioPlayers[settings.PlayerType].PlayGroupSfx(randomClip, settings);
                return;
            }

            Debug.LogError($"Sound '{name}' not found in Sfx or SfxGroup.");
        }

        public void StopSound(string name)
        {
            if (_sfxSettings.TryGetValue(name, out var sfxSettings))
            {
                _audioPlayers[sfxSettings.PlayerType].StopSound(name);
                return;
            }

            if (_sfxGroupSettings.TryGetValue(name, out var groupSettings))
            {
                _audioPlayers[groupSettings.PlayerType].StopSound(name);
                return;
            }

            // Fallback: try stopping on all players
            foreach (var player in _audioPlayers.Values)
                player.StopSound(name);
        }


        public void StopMusic() =>
            _musicPlayer.StopAll();

        public void PlayClick() =>
            PlaySound("Click");

        private async UniTask PreloadAllAudio()
        {
            var tasks = new List<UniTask>();

            foreach (var music in _audioClipsHolder.MusicClips)
            {
                if (music.Name == "MainMenu")
                    tasks.Add(LoadMusicClip(music));
            }

            foreach (var sfx in _audioClipsHolder.SfxClips)
            {
                tasks.Add(LoadSfxClip(sfx));
            }

            foreach (var group in _audioClipsHolder.SfxGroups)
            {
                tasks.Add(LoadSfxGroup(group));
            }

            await UniTask.WhenAll(tasks);
        }

        public async UniTask PreloadRemainingMusic()
        {
            var tasks = new List<UniTask>();

            foreach (var music in _audioClipsHolder.MusicClips)
            {
                if (music.Name != "MainMenu" && !_musicClips.ContainsKey(music.Name))
                    tasks.Add(LoadMusicClip(music));
            }

            await UniTask.WhenAll(tasks);
        }

        private async UniTask LoadMusicClip(MusicClipData data)
        {
            var clip = await _addressableService.LoadAsync<AudioClip>(data.ClipReference, AddressableScope);
            _musicClips[data.Name] = clip;
        }

        private async UniTask LoadSfxClip(SfxClipData data)
        {
            var clip = await _addressableService.LoadAsync<AudioClip>(data.ClipReference, AddressableScope);
            _sfxClips[data.Name] = clip;
            _sfxSettings[data.Name] = data;
        }

        private async UniTask LoadSfxGroup(SfxGroupData data)
        {
            var clips = new List<AudioClip>(data.ClipReferences.Count);
            foreach (var reference in data.ClipReferences)
            {
                var clip = await _addressableService.LoadAsync<AudioClip>(reference, AddressableScope);
                clips.Add(clip);
            }
            _sfxGroupClips[data.Name] = clips;
            _sfxGroupSettings[data.Name] = data;
        }

        private async UniTask CreateAudioPlayers()
        {
            _audioPlayers = new Dictionary<AudioType, AudioPlayer>();
            foreach (var playerConfig in _audioClipsHolder.AudioPlayerConfigs)
            {
                var audioPlayerObject = new GameObject($"AudioPlayer_{playerConfig.AudioType}");
                DontDestroyOnLoad(audioPlayerObject);
                audioPlayerObject.transform.SetParent(transform);

                if (playerConfig.AudioType == AudioType.Music)
                {
                    _musicPlayer = audioPlayerObject.AddComponent<MusicPlayer>();
                    _musicPlayer.Initialize(playerConfig.AudioMixerGroup);
                }
                else
                {
                    var player = audioPlayerObject.AddComponent<AudioPlayer>();
                    player.Initialize(playerConfig.DefaultSources, playerConfig.AudioMixerGroup);
                    _audioPlayers[playerConfig.AudioType] = player;
                }
            }

            await UniTask.Yield();
        }
    }
}
