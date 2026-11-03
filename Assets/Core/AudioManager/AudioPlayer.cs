using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Audio;

namespace Core.AudioManager
{
    public class AudioPlayer : MonoBehaviour
    {
        private AudioMixerGroup _audioMixerGroup;
        private float _volume = 1f;
        private List<AudioSource> _audioSources;
        private int _currentAudioSourceIndex;
        private List<string> _audioClipNames;

        public void Initialize(int audioSourcesCount = 0, AudioMixerGroup audioMixerGroup = null)
        {
            _audioSources = new List<AudioSource>();
            _audioClipNames = new List<string>();
            _audioMixerGroup = audioMixerGroup;
            for (var i = 0; i < audioSourcesCount; i++)
            {
                var audioSource = this.AddComponent<AudioSource>();
                audioSource.outputAudioMixerGroup = _audioMixerGroup;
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
            activeAudioSource.clip = audioClip;
            activeAudioSource.Play();

            _audioClipNames[_currentAudioSourceIndex] = settings.AudioClipName;
            _currentAudioSourceIndex++;
            if (_currentAudioSourceIndex >= _audioClipNames.Count)
                _currentAudioSourceIndex = 0;
        }

        public void StopSound(string audioName)
        {
            for (int i = 0; i < _audioClipNames.Count; i++)
            {
                if (_audioClipNames[i] != audioName) 
                    continue;
                
                _audioSources[i].Stop();
                _audioClipNames[i] = string.Empty;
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