using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Video;

namespace RainRunner
{
    /// <summary>
    /// Plays the opening rainfall_intro.mp4 cutscene in a full-screen RawImage
    /// with a Skip button and keyboard skip (Space/Enter/Esc).
    /// </summary>
    public class RainRunnerIntroPlayer : MonoBehaviour
    {
        [SerializeField] private GameObject introPanel;
        [SerializeField] private RawImage videoSurface;
        [SerializeField] private AspectRatioFitter videoAspectFitter;
        [SerializeField] private VideoPlayer videoPlayer;
        [SerializeField] private Button skipButton;

        private Action _onFinished;
        private RainRunnerAudio _audioManager;
        private RenderTexture _rt;
        private bool _playing;
        private bool _waitingForNarration;

        private void Awake()
        {
            if (skipButton != null)
            {
                skipButton.onClick.AddListener(FinishIntro);
            }
        }

        public void PlayIntro(Action onFinished, RainRunnerAudio audioManager = null)
        {
            _onFinished = onFinished;
            _audioManager = audioManager;
            _waitingForNarration = false;

            if (videoPlayer == null || videoPlayer.clip == null)
            {
                FinishIntro();
                return;
            }

            if (introPanel != null)
            {
                introPanel.SetActive(true);
            }

            videoPlayer.enabled = true;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;

            _playing = true;
            StopAllCoroutines();
            StartCoroutine(PrepareAndPlayNextFrame());
        }

        private System.Collections.IEnumerator PrepareAndPlayNextFrame()
        {
            yield return null;

            if (!_playing || videoPlayer == null)
            {
                yield break;
            }

            videoPlayer.enabled = true;
            videoPlayer.isLooping = true;
            videoPlayer.loopPointReached -= OnVideoEnded;
            videoPlayer.loopPointReached += OnVideoEnded;
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.prepareCompleted += OnVideoPrepared;
            videoPlayer.Prepare();
        }

        private void OnVideoPrepared(VideoPlayer vp)
        {
            if (vp != null)
            {
                int w = vp.width > 0 ? (int)vp.width : 1280;
                int h = vp.height > 0 ? (int)vp.height : 720;

                if (_rt == null || _rt.width != w || _rt.height != h)
                {
                    if (_rt != null)
                    {
                        _rt.Release();
                        Destroy(_rt);
                    }
                    _rt = new RenderTexture(w, h, 0);
                    vp.targetTexture = _rt;
                    if (videoSurface != null)
                    {
                        videoSurface.texture = _rt;
                    }
                }

                if (videoAspectFitter != null && h > 0)
                {
                    videoAspectFitter.aspectRatio = (float)w / h;
                }

                // Match video playback speed smoothly to narration length so it never freezes
                float narrationLen = (_audioManager != null && !_audioManager.IsMuted)
                    ? _audioManager.IntroNarrationDuration
                    : 0f;
                if (narrationLen > 0.1f && vp.length > 0.1)
                {
                    vp.playbackSpeed = Mathf.Clamp((float)(vp.length / narrationLen), 0.45f, 1.0f);
                    vp.isLooping = true;
                    _waitingForNarration = true;
                }
                else
                {
                    vp.playbackSpeed = 1f;
                    vp.isLooping = false;
                }
            }

            if (_playing && vp != null)
            {
                vp.Play();
            }
        }

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            bool skipKey = kb != null
                ? (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                : (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape));

            if (skipKey)
            {
                FinishIntro();
                return;
            }

            // Wait until the intro narration audio finishes completely before starting gameplay
            if (_waitingForNarration && (_audioManager == null || !_audioManager.IsNarrationPlaying))
            {
                CompleteIntro();
            }
        }

        private void OnVideoEnded(VideoPlayer vp)
        {
            if (_audioManager != null && _audioManager.IsNarrationPlaying)
            {
                _waitingForNarration = true;
                return;
            }

            if (!_waitingForNarration)
            {
                CompleteIntro();
            }
        }

        public void FinishIntro()
        {
            // Explicit skip stops narration immediately
            _audioManager?.StopNarration();
            CompleteIntro();
        }

        private void CompleteIntro()
        {
            if (!_playing && !_waitingForNarration && introPanel != null && !introPanel.activeSelf)
            {
                _onFinished?.Invoke();
                _onFinished = null;
                return;
            }

            _playing = false;
            _waitingForNarration = false;
            if (videoPlayer != null)
            {
                videoPlayer.loopPointReached -= OnVideoEnded;
                videoPlayer.prepareCompleted -= OnVideoPrepared;
                videoPlayer.Stop();
            }

            if (introPanel != null)
            {
                introPanel.SetActive(false);
            }

            Action cb = _onFinished;
            _onFinished = null;
            cb?.Invoke();
        }

        private void OnDestroy()
        {
            if (_rt != null)
            {
                _rt.Release();
                Destroy(_rt);
            }
        }
    }
}
