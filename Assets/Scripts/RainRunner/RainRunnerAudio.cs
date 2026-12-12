using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// Synthesizes procedural background music, rain ambience, and SFX
    /// (with optional Inspector AudioClip overrides) and manages global mute state.
    /// </summary>
    public class RainRunnerAudio : MonoBehaviour
    {
        [Header("Volume")]
        [SerializeField] private float masterVolume = 0.70f;
        [SerializeField] private float musicVolume = 0.28f;
        [SerializeField] private float pausedMusicMultiplier = 0.45f;
        [SerializeField] private float ambienceVolume = 0.14f;

        [Header("Optional Custom Audio Overrides")]
        [SerializeField] private AudioClip customMusicClip;
        [SerializeField] private AudioClip customAmbienceClip;
        [SerializeField] private AudioClip customPickupClip;
        [SerializeField] private AudioClip customInletClip;
        [SerializeField] private AudioClip customHazardClip;
        [SerializeField] private AudioClip customWinClip;
        [SerializeField] private AudioClip customDryUpClip;

        [System.Serializable]
        public struct ReactionEntry
        {
            public string key;
            public AudioClip clip;
        }

        [Header("Narration Clips (Optional TTS)")]
        [SerializeField] private AudioClip introNarrationClip;
        [SerializeField] private AudioClip dryStretchTipClip;
        [SerializeField] private AudioClip bridgeCrossedClip;
        [SerializeField] private AudioClip outroNarrationClip;
        [SerializeField] private AudioClip retryEncouragementClip;
        [SerializeField] private float narrationVolume = 0.95f;

        [Header("Reaction Clips (First Encounter + 4s Cooldown)")]
        [SerializeField] private ReactionEntry[] reactionClips;
        [SerializeField] private float reactionCooldown = 4.0f;

        private AudioSource _musicSource;
        private AudioSource _ambienceSource;
        private AudioSource _sfxSource;
        private AudioSource _voiceSource;
        private readonly System.Collections.Generic.HashSet<string> _playedReactionKeys = new System.Collections.Generic.HashSet<string>();
        private float _lastReactionTime = -99f;

        private AudioClip _pickupClip;
        private AudioClip _inletClip;
        private AudioClip _hazardClip;
        private AudioClip _winClip;
        private AudioClip _dryUpClip;

        private bool _isMusicPausedDuck;

        public bool IsMuted { get; private set; }
        public bool IsNarrationPlaying => _voiceSource != null && _voiceSource.isPlaying;
        public float IntroNarrationDuration => introNarrationClip != null ? introNarrationClip.length : 0f;

        private void Awake()
        {
            _musicSource = gameObject.AddComponent<AudioSource>();
            _musicSource.loop = true;
            _musicSource.ignoreListenerPause = true;
            _musicSource.volume = musicVolume * masterVolume;

            _ambienceSource = gameObject.AddComponent<AudioSource>();
            _ambienceSource.loop = true;
            _ambienceSource.volume = ambienceVolume * masterVolume;

            _sfxSource = gameObject.AddComponent<AudioSource>();
            _sfxSource.playOnAwake = false;
            _sfxSource.volume = masterVolume;

            _voiceSource = gameObject.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.volume = narrationVolume;

            _musicSource.clip = customMusicClip != null ? customMusicClip : CreateBackgroundMusicClip();
            _ambienceSource.clip = customAmbienceClip != null ? customAmbienceClip : CreateRainAmbienceClip();
            _pickupClip = customPickupClip != null ? customPickupClip : CreateToneClip(587.33f, 880f, 0.14f, 0.35f);
            _inletClip = customInletClip != null ? customInletClip : CreateToneClip(440f, 659.25f, 0.22f, 0.35f);
            _hazardClip = customHazardClip != null ? customHazardClip : CreateNoiseThudClip(0.18f, 0.45f);
            _winClip = customWinClip != null ? customWinClip : CreateChordClip(new[] { 523.25f, 659.25f, 783.99f }, 0.55f, 0.35f);
            _dryUpClip = customDryUpClip != null ? customDryUpClip : CreateToneClip(329.63f, 164.81f, 0.35f, 0.32f);
        }

        private void Start()
        {
            StartMusic();
        }

        public void StartMusic()
        {
            if (_musicSource != null && !_musicSource.isPlaying)
            {
                _musicSource.volume = musicVolume * masterVolume;
                _musicSource.Play();
            }
        }

        public void StopMusic()
        {
            if (_musicSource != null && _musicSource.isPlaying)
            {
                _musicSource.Stop();
            }
        }

        public void SetMusicPausedDuck(bool paused)
        {
            _isMusicPausedDuck = paused;
        }

        private void Update()
        {
            if (_musicSource == null || !_musicSource.isPlaying)
            {
                return;
            }

            float targetMult = 1f;
            if (_isMusicPausedDuck)
            {
                targetMult = pausedMusicMultiplier;
            }
            else if (IsNarrationPlaying)
            {
                targetMult = 0.35f;
            }

            float targetVol = musicVolume * masterVolume * targetMult;
            _musicSource.volume = Mathf.Lerp(_musicSource.volume, targetVol, 5f * Time.unscaledDeltaTime);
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
            if (!IsMuted)
            {
                if (_musicSource != null && !_musicSource.isPlaying) _musicSource.Play();
                if (_ambienceSource != null && !_ambienceSource.isPlaying) _ambienceSource.Play();
            }
            return IsMuted;
        }

        public void PlayPickup() => PlayOneShot(_pickupClip);
        public void PlayInlet() => PlayOneShot(_inletClip);
        public void PlayHazard() => PlayOneShot(_hazardClip);
        public void PlayWin() => PlayOneShot(_winClip);
        public void PlayDryUp() => PlayOneShot(_dryUpClip);

        public void PlayIntroNarration() => PlayNarration(introNarrationClip);
        public void PlayDryStretchTip() => PlayNarration(dryStretchTipClip);
        public void PlayBridgeCrossed() => PlayNarration(bridgeCrossedClip);
        public void PlayOutroNarration() => PlayNarration(outroNarrationClip);
        public void PlayRetryEncouragement() => PlayNarration(retryEncouragementClip);

        public void StopNarration()
        {
            if (_voiceSource != null && _voiceSource.isPlaying)
            {
                _voiceSource.Stop();
            }
        }

        public void PlayReaction(string key)
        {
            if (IsMuted || string.IsNullOrEmpty(key) || _voiceSource == null || reactionClips == null) return;
            if (IsNarrationPlaying) return;
            if (_playedReactionKeys.Contains(key)) return;
            if (Time.unscaledTime - _lastReactionTime < reactionCooldown) return;

            for (int i = 0; i < reactionClips.Length; i++)
            {
                if (reactionClips[i].key == key && reactionClips[i].clip != null)
                {
                    _playedReactionKeys.Add(key);
                    _lastReactionTime = Time.unscaledTime;
                    _voiceSource.clip = reactionClips[i].clip;
                    _voiceSource.volume = narrationVolume * 0.9f;
                    _voiceSource.Play();
                    return;
                }
            }
        }

        private void PlayNarration(AudioClip clip)
        {
            if (IsMuted || _voiceSource == null || clip == null) return;
            _voiceSource.Stop();
            _voiceSource.clip = clip;
            _voiceSource.volume = narrationVolume;
            _voiceSource.Play();
        }

        private void PlayOneShot(AudioClip clip)
        {
            if (!IsMuted && _sfxSource != null && clip != null)
            {
                _sfxSource.PlayOneShot(clip);
            }
        }

        /// <summary>
        /// Calm, looping 8-second Indian-pentatonic river theme with soft drone,
        /// shimmer pad, plucked water melody, and gentle tabla-like rhythmic pulse.
        /// </summary>
        private static AudioClip CreateBackgroundMusicClip()
        {
            int sampleRate = 22050;
            float duration = 8.0f;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            // Calm C-major pentatonic / Bhupali-style melody (Hz)
            float[] melody =
            {
                261.63f, 293.66f, 329.63f, 392.00f,
                440.00f, 392.00f, 329.63f, 293.66f,
                329.63f, 392.00f, 523.25f, 440.00f,
                392.00f, 329.63f, 293.66f, 261.63f
            };
            float noteDur = duration / melody.Length; // 0.5s per beat
            System.Random rng = new System.Random(108);

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;

                // Soft tanpura-like C3/G3 drone + airy octave shimmer
                float drone = (Mathf.Sin(2f * Mathf.PI * 130.81f * t) * 0.20f +
                               Mathf.Sin(2f * Mathf.PI * 196.00f * t) * 0.13f +
                               Mathf.Sin(2f * Mathf.PI * 523.25f * t) * 0.03f * (0.5f + 0.5f * Mathf.Sin(2f * Mathf.PI * 0.5f * t))) *
                              (0.84f + 0.16f * Mathf.Sin(2f * Mathf.PI * 0.25f * t));

                // Plucked water-drop melody note
                int noteIdx = Mathf.Min(melody.Length - 1, Mathf.FloorToInt(t / noteDur));
                float localT = t - noteIdx * noteDur;
                float normT = localT / noteDur;
                float env = Mathf.Clamp01(localT * 28f) * Mathf.Pow(1f - normT, 1.8f);
                float freq = melody[noteIdx];
                float note = (Mathf.Sin(2f * Mathf.PI * freq * localT) * 0.72f +
                              Mathf.Sin(2f * Mathf.PI * freq * 2f * localT) * 0.16f) * env * 0.40f;

                // Soft tabla-like rhythmic pulse (warm low hit on beats 0,4,8,12; light tap on 2,6,10,14)
                float perc = 0f;
                if (noteIdx % 4 == 0 && localT < 0.22f)
                {
                    float pEnv = Mathf.Exp(-localT * 18f);
                    float pFreq = Mathf.Lerp(135f, 72f, localT / 0.22f);
                    perc = Mathf.Sin(2f * Mathf.PI * pFreq * localT) * pEnv * 0.22f;
                }
                else if (noteIdx % 2 == 1 && localT < 0.09f)
                {
                    float sEnv = Mathf.Exp(-localT * 42f);
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    perc = (Mathf.Sin(2f * Mathf.PI * 360f * localT) * 0.18f + noise * 0.08f) * sEnv * 0.16f;
                }

                // Gentle loop boundary fade to prevent clicks
                float edgeFade = Mathf.Clamp01(t * 20f) * Mathf.Clamp01((duration - t) * 20f);
                data[i] = (drone + note + perc) * edgeFade * 0.56f;
            }

            AudioClip clip = AudioClip.Create("RainRunnerMusic", samples, 1, sampleRate, false);
            clip.SetData(data, 0);
            return clip;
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
