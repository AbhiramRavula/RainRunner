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
        [SerializeField] private string webGlVideoFileName = "combined_video.mp4";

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

            if (videoPlayer == null)
            {
                FinishIntro();
                return;
            }
#if !(UNITY_WEBGL && !UNITY_EDITOR)
            if (videoPlayer.clip == null)
            {
                FinishIntro();
                return;
            }
#endif

            if (introPanel != null)
            {
                introPanel.SetActive(true);
            }
            if (videoSurface != null)
            {
                // Keep RawImage hidden until video is ready (prevents white box flash)
                videoSurface.enabled = false;
            }

            videoPlayer.enabled = true;
            videoPlayer.renderMode = VideoRenderMode.RenderTexture;
#if UNITY_WEBGL && !UNITY_EDITOR
            videoPlayer.source = VideoSource.Url;
            string basePath = Application.streamingAssetsPath.TrimEnd('/');
            videoPlayer.url = $"{basePath}/{webGlVideoFileName}";
            // Mute video track on WebGL so browser autoplay never blocks playback (narration plays via AudioManager)
            videoPlayer.audioOutputMode = VideoAudioOutputMode.None;
#endif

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
            videoPlayer.isLooping = false;
            videoPlayer.loopPointReached -= OnVideoEnded;
            videoPlayer.loopPointReached += OnVideoEnded;
            videoPlayer.prepareCompleted -= OnVideoPrepared;
            videoPlayer.prepareCompleted += OnVideoPrepared;
            videoPlayer.errorReceived -= OnVideoError;
            videoPlayer.errorReceived += OnVideoError;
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
                    RenderTexture prev = RenderTexture.active;
                    RenderTexture.active = _rt;
                    GL.Clear(true, true, Color.black);
                    RenderTexture.active = prev;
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

                // Play video at natural 1.0x speed (narration is sized to match clip length)
                vp.playbackSpeed = 1f;
                vp.isLooping = false;
                _waitingForNarration = false;
            }

            if (_playing && vp != null)
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                // WebGL HTML5 <video> does not emit frameReady; reveal RawImage once prepared
                if (videoSurface != null)
                {
                    videoSurface.enabled = true;
                }
#else
                vp.sendFrameReadyEvents = true;
                vp.frameReady -= OnFirstFrameReady;
                vp.frameReady += OnFirstFrameReady;
#endif
                vp.Play();
            }
        }

        private void OnVideoError(VideoPlayer vp, string message)
        {
            Debug.LogWarning($"[RainRunnerIntroPlayer] Video error: {message}");
            if (_playing && (_audioManager == null || !_audioManager.IsNarrationPlaying))
            {
                CompleteIntro();
            }
        }

        private void OnFirstFrameReady(VideoPlayer vp, long frameIdx)
        {
            if (vp != null)
            {
                vp.frameReady -= OnFirstFrameReady;
                vp.sendFrameReadyEvents = false;
            }
            if (videoSurface != null)
            {
                videoSurface.enabled = true;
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
