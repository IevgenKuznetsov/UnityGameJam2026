using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;

namespace Core.AudioManager
{
    public class AudioPlayer : MonoBehaviour
    { 
        private float _volume;
        private List<AudioSource> _audioSources;
        private int _currentAudioSourceIndex;
        private List<string> _audioClipNames;

        public void Initialize(int audioSourcesCount = 0)
        {
            _audioSources = new List<AudioSource>();
            _audioClipNames = new List<string>();
            for (var i = 0; i < audioSourcesCount; i++)
            {
                var audioSource = this.AddComponent<AudioSource>();
                _audioSources.Add(audioSource);
                _audioClipNames.Add(string.Empty);
            }
        }

        public void SetVolume(float volume)
        {
            _volume = volume;
            foreach (var source in _audioSources)
            {
                source.volume = _volume;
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
                activeAudioSource.PlayOneShot(audioClip, _volume);
            else
            {
                activeAudioSource.clip = audioClip;
                activeAudioSource.Play();
            }

            _audioClipNames[_currentAudioSourceIndex] = settings.AudioClipName;
            _currentAudioSourceIndex++;
        }

        public void StopSound(string audioName)
        {
            for (int i = 0; i < _audioClipNames.Count; i++)
            {
                if (_audioClipNames[i] == audioName)
                {
                    _audioSources[i].Stop();
                    _audioClipNames[i] = string.Empty;
                }
                    
            }
        }

        public void StopAllSounds()
        {
            for (int i = 0; i < _audioClipNames.Count; i++)
            {
                _audioSources[i].Stop();
                _audioClipNames[i] = string.Empty;
            }
        }
        
    }
}