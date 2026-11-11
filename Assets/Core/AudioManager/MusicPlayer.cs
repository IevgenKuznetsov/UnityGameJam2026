using System.Threading;
using Cysharp.Threading.Tasks;
using UnityEngine;
using UnityEngine.Audio;

namespace Core.AudioManager
{
    public class MusicPlayer : MonoBehaviour
    {
        private const float CrossfadeDuration = 1f;

        private AudioSource _sourceA;
        private AudioSource _sourceB;
        private AudioSource _activeSource;
        private float _volume = 1f;
        private CancellationTokenSource _crossfadeCts;

        public void Initialize(AudioMixerGroup mixerGroup)
        {
            _sourceA = gameObject.AddComponent<AudioSource>();
            _sourceB = gameObject.AddComponent<AudioSource>();

            _sourceA.outputAudioMixerGroup = mixerGroup;
            _sourceB.outputAudioMixerGroup = mixerGroup;

            _sourceA.volume = 0f;
            _sourceB.volume = 0f;

            _activeSource = _sourceA;
        }

        public void SetVolume(float volume)
        {
            _volume = volume;
            if (_activeSource != null && _activeSource.isPlaying)
                _activeSource.volume = _volume;
        }

        public void Play(AudioClip clip, AudioClipData settings)
        {
            _crossfadeCts?.Cancel();
            _crossfadeCts = new CancellationTokenSource();

            var outgoing = _activeSource;
            var incoming = outgoing == _sourceA ? _sourceB : _sourceA;
            _activeSource = incoming;

            incoming.clip = clip;
            incoming.loop = settings.Loop;
            incoming.pitch = settings.RandomPitch ? settings.GetRandomPitch() : 1f;
            incoming.volume = 0f;
            incoming.Play();

            CrossfadeAsync(outgoing, incoming, _crossfadeCts.Token).Forget();
        }

        private async UniTask CrossfadeAsync(AudioSource outgoing, AudioSource incoming, CancellationToken ct)
        {
            var elapsed = 0f;
            var outStartVolume = outgoing.volume;

            while (elapsed < CrossfadeDuration)
            {
                if (ct.IsCancellationRequested)
                    return;

                elapsed += Time.deltaTime;
                var t = Mathf.Clamp01(elapsed / CrossfadeDuration);

                outgoing.volume = Mathf.Lerp(outStartVolume, 0f, t);
                incoming.volume = Mathf.Lerp(0f, _volume, t);

                await UniTask.Yield(ct);
            }

            outgoing.volume = 0f;
            outgoing.Stop();
            incoming.volume = _volume;
        }

        public void StopAll()
        {
            _crossfadeCts?.Cancel();
            _sourceA.Stop();
            _sourceB.Stop();
            _sourceA.volume = 0f;
            _sourceB.volume = 0f;
        }

        private void OnDestroy()
        {
            _crossfadeCts?.Cancel();
            _crossfadeCts?.Dispose();
        }
    }
}
