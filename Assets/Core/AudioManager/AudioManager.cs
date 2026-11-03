using System.Collections.Generic;
using Cysharp.Threading.Tasks;
using Unity.VisualScripting;
using UnityEngine;
using VContainer;

namespace Core.AudioManager
{
    public class AudioManager
    {
        private AudioClipsHolder _audioClipsHolder;
        private Dictionary<AudioType, AudioPlayer> _audioPlayers = new Dictionary<AudioType, AudioPlayer>();
        private Dictionary<string, AudioClip> _audioClips = new Dictionary<string, AudioClip>();


        [Inject]
        public AudioManager(AudioClipsHolder audioClipsHolder)
        {
            _audioClipsHolder = audioClipsHolder;
        }

        private async UniTask InitializeAudioPlayers()
        {

        }

        public void PlaySound(string audioName)
        {
            var audioSettings = _audioClipsHolder.AudioClips[audioName];
            var audioClip = _audioClips[audioName];
            _audioPlayers[audioSettings.AudioType].PlaySound(audioClip, audioSettings);
        }
    }

    public class AudioPlayer : MonoBehaviour
    { 
        private List<AudioSource> _audioSources;
        private int _currentAudioSourceIndex;


        public void Initialize(int _audioSourcesCount)
        {
            _audioSources = new List<AudioSource>();
            for (var i = 0; i < _audioSourcesCount; i++)
            {
                var audioSource = this.AddComponent<AudioSource>();
                _audioSources.Add(audioSource);
            }
        }

        public void PlaySound(AudioClip audioClip, AudioClipData settings)
        {
            if (_audioSources.Count == 0)
            {
                Debug.LogError("Trying to play an audio clip but there are no audio sources.");
                return;
            }

            var activeAudioSource = _audioSources[_currentAudioSourceIndex];
            activeAudioSource.loop = settings.Loop;
            activeAudioSource.pitch = settings.RandomPitch ? settings.GetRandomPitch() : 1f;
            
            if (settings.Loop == false)
                activeAudioSource.PlayOneShot(audioClip, settings.Volume);
            else
            {
                activeAudioSource.clip = audioClip;
                activeAudioSource.Play();
            }

            _currentAudioSourceIndex++;
        }
        
    }
}
