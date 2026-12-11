using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// Synthesizes lightweight procedural SFX and rain ambience so the game
    /// has immediate audio feedback without external audio asset dependencies,
    /// with a HUD mute/unmute toggle.
    /// </summary>
    public class RainRunnerAudio : MonoBehaviour
    {
        [SerializeField] private float masterVolume = 0.65f;

        private AudioSource _ambienceSource;
        private AudioSource _sfxSource;

        private AudioClip _pickupClip;
        private AudioClip _inletClip;
        private AudioClip _hazardClip;
        private AudioClip _winClip;
        private AudioClip _dryUpClip;

        public bool IsMuted { get; private set; }

        private void Awake()
        {
            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.loop = true;
            _ambienceSource.volume = 0.16f * masterVolume;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = masterVolume;

            _ambienceSource.clip = CreateRainAmbienceClip();
            _pickupClip = CreateToneClip(587.33f, 880f, 0.14f, 0.35f);
            _inletClip = CreateToneClip(440f, 659.25f, 0.22f, 0.35f);
            _hazardClip = CreateNoiseThudClip(0.18f, 0.45f);
            _winClip = CreateChordClip(new[] { 523.25f, 659.25f, 783.99f }, 0.55f, 0.35f);
            _dryUpClip = CreateToneClip(329.63f, 164.81f, 0.35f, 0.32f);
        }

        public void StartAmbience()
        {
            if (_ambienceSource != null && !_ambienceSource.isPlaying && !IsMuted)
            {
                _ambienceSource.Play();
            }
        }

        public void StopAmbience()
        {
            if (_ambienceSource != null && _ambienceSource.isPlaying)
            {
                _ambienceSource.Stop();
            }
        }

        public bool ToggleMute()
        {
            IsMuted = !IsMuted;
            AudioListener.volume = IsMuted ? 0f : 1f;
            if (!IsMuted && _ambienceSource != null && !_ambienceSource.isPlaying)
            {
                _ambienceSource.Play();
            }
            return IsMuted;
        }

        public void PlayPickup() => PlayOneShot(_pickupClip);
        public void PlayInlet() => PlayOneShot(_inletClip);
        public void PlayHazard() => PlayOneShot(_hazardClip);
        public void PlayWin() => PlayOneShot(_winClip);
        public void PlayDryUp() => PlayOneShot(_dryUpClip);

        private void PlayOneShot(AudioClip clip)
        {
            if (!IsMuted && _sfxSource != null && clip != null)
            {
                _sfxSource.PlayOneShot(clip);
            }
        }

        private static AudioClip CreateRainAmbienceClip()
        {
            int sampleRate = 22050;
            int samples = sampleRate * 2;
            float[] data = new float[samples];
            System.Random rng = new System.Random(42);
            float prev = 0f;
            for (int i = 0; i < samples; i++)
            {
                float white = (float)(rng.NextDouble() * 2.0 - 1.0);
                prev = prev * 0.85f + white * 0.15f;
                data[i] = prev * 0.4f;
            }
            AudioClip clip = AudioClip.Create("RainAmbience", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateToneClip(float startHz, float endHz, float duration, float gain)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float freq = Mathf.Lerp(startHz, endHz, t);
                phase += 2f * Mathf.PI * freq / sampleRate;
                float env = (1f - t) * Mathf.Clamp01(t * 15f);
                data[i] = Mathf.Sin(phase) * env * gain;
            }
            AudioClip clip = AudioClip.Create("ToneSFX", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateNoiseThudClip(float duration, float gain)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            System.Random rng = new System.Random(7);
            float phase = 0f;
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                phase += 2f * Mathf.PI * Mathf.Lerp(140f, 55f, t) / sampleRate;
                float noise = (float)(rng.NextDouble() * 2.0 - 1.0) * 0.35f;
                float env = 1f - t;
                data[i] = (Mathf.Sin(phase) * 0.65f + noise) * env * env * gain;
            }
            AudioClip clip = AudioClip.Create("ThudSFX", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }

        private static AudioClip CreateChordClip(float[] freqs, float duration, float gain)
        {
            int sampleRate = 22050;
            int samples = Mathf.Max(1, Mathf.RoundToInt(sampleRate * duration));
            float[] data = new float[samples];
            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / samples;
                float env = (1f - t) * Mathf.Clamp01(t * 12f);
                float sum = 0f;
                for (int f = 0; f < freqs.Length; f++)
                {
                    sum += Mathf.Sin(2f * Mathf.PI * freqs[f] * i / sampleRate);
                }
                data[i] = (sum / freqs.Length) * env * gain;
            }
            AudioClip clip = AudioClip.Create("ChordSFX", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
        }
    }
}
