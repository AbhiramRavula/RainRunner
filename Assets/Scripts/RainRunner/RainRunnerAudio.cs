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
        [SerializeField] private float masterVolume = 0.90f;
        [SerializeField] private float musicVolume = 0.62f;
        [SerializeField] private float pausedMusicMultiplier = 0.35f;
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
        /// Upbeat, high-energy 136 BPM Indian-pentatonic runner theme with driving octave bass,
        /// crisp plucked lead melody, and punchy kick + tabla/shaker percussion.
        /// </summary>
        private static AudioClip CreateBackgroundMusicClip()
        {
            int sampleRate = 22050;
            float stepDur = 60f / 136f * 0.5f; // 136 BPM eighth-note (~0.2206s)
            int steps = 32;                    // 4 bars of 4/4 (7.06s seamless loop)
            float duration = steps * stepDur;
            int samples = Mathf.RoundToInt(sampleRate * duration);
            float[] data = new float[samples];

            // Upbeat Bhupali / C-major pentatonic runner hook (Hz)
            float[] melody =
            {
                523.25f, 0f,      587.33f, 659.25f, 783.99f, 0f,      659.25f, 587.33f,
                523.25f, 659.25f, 783.99f, 0f,      880.00f, 783.99f, 659.25f, 587.33f,
                523.25f, 0f,      659.25f, 783.99f, 1046.50f,0f,      880.00f, 783.99f,
                659.25f, 783.99f, 880.00f, 783.99f, 659.25f, 587.33f, 523.25f, 392.00f
            };
            // Driving bass root per bar (C3 -> A2 -> F2 -> G2)
            float[] bassRoots = { 130.81f, 110.00f, 87.31f, 98.00f };
            System.Random rng = new System.Random(108);

            for (int i = 0; i < samples; i++)
            {
                float t = (float)i / sampleRate;
                int stepIdx = Mathf.Min(steps - 1, Mathf.FloorToInt(t / stepDur));
                float localT = t - stepIdx * stepDur;
                float normT = localT / stepDur;
                int bar = stepIdx / 8;

                // 1. Driving octave bass pulse on every eighth note
                float root = bassRoots[bar];
                float bassFreq = (stepIdx % 2 == 1) ? root * 2f : root;
                float bassEnv = Mathf.Clamp01(localT * 45f) * Mathf.Pow(1f - normT, 1.3f);
                float bass = (Mathf.Sin(2f * Mathf.PI * bassFreq * localT) * 0.65f +
                              Mathf.Sin(2f * Mathf.PI * bassFreq * 2f * localT) * 0.25f) * bassEnv * 0.42f;

                // 2. Crisp plucked pentatonic lead + bright shimmer pad
                float lead = 0f;
                float freq = melody[stepIdx];
                if (freq > 0f)
                {
                    float env = Mathf.Clamp01(localT * 55f) * Mathf.Pow(1f - normT, 1.45f);
                    lead = (Mathf.Sin(2f * Mathf.PI * freq * localT) * 0.68f +
                            Mathf.Sin(2f * Mathf.PI * freq * 2f * localT) * 0.24f +
                            Mathf.Sin(2f * Mathf.PI * freq * 3f * localT) * 0.08f) * env * 0.44f;
                }
                float pad = Mathf.Sin(2f * Mathf.PI * root * 2f * t) * 0.08f +
                            Mathf.Sin(2f * Mathf.PI * (root * 3f) * t) * 0.05f;

                // 3. Punchy kick on quarter beats (even steps), snappy tabla/snare on backbeats (2, 6), crisp hat on off-beats
                float perc = 0f;
                if (stepIdx % 2 == 0 && localT < 0.14f)
                {
                    float kEnv = Mathf.Exp(-localT * 24f);
                    float kFreq = Mathf.Lerp(155f, 52f, localT / 0.14f);
                    perc += Mathf.Sin(2f * Mathf.PI * kFreq * localT) * kEnv * 0.42f;
                }
                if (stepIdx % 4 == 2 && localT < 0.10f)
                {
                    float snEnv = Mathf.Exp(-localT * 34f);
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    perc += (Mathf.Sin(2f * Mathf.PI * 240f * localT) * 0.35f + noise * 0.45f) * snEnv * 0.34f;
                }
                if (stepIdx % 2 == 1 && localT < 0.045f)
                {
                    float hEnv = Mathf.Exp(-localT * 70f);
                    float noise = (float)(rng.NextDouble() * 2.0 - 1.0);
                    perc += noise * hEnv * 0.14f;
                }

                // Soft-clip saturation + clean loop boundary fade
                float edgeFade = Mathf.Clamp01(t * 30f) * Mathf.Clamp01((duration - t) * 30f);
                float mixed = (bass + lead + pad + perc) * 0.92f;
                data[i] = Mathf.Clamp(mixed, -0.95f, 0.95f) * edgeFade;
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
