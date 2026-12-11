using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace RainRunner
{
    /// <summary>
    /// Plays the skippable in-engine soil cutaway between the Leaf phase and the 3-lane River:
    /// - Shows the droplet entering soil pores -> worm burrow -> saturated aquifer cracks -> valley seep.
    /// - Fades the sky/rain tint from storm rain to dry sunlight to show the time jump.
    /// - Displays the required educational caption and hands off to the river center lane.
    /// </summary>
    public class SoilCutawayController : MonoBehaviour
    {
        [Header("UI Overlay")]
        [SerializeField] private GameObject cutawayPanel;
        [SerializeField] private Image skyBackdropImage;
        [SerializeField] private Image rainVeilImage;
        [SerializeField] private RectTransform dropIconRect;
        [SerializeField] private RectTransform[] pathWaypoints;
        [SerializeField] private Text captionText;
        [SerializeField] private Text timeJumpLabel;
        [SerializeField] private Button skipButton;

        [Header("Timing")]
        [SerializeField] private float duration = 5.5f;

        private const string CaptionMessage =
            "Rain starts the river. Healthy soil helps rain soak in and recharge groundwater. That stored water can feed the river long after the rain stops.";

        private Action _onComplete;
        private bool _playing;
        private float _timer;

        private static readonly Color StormSkyColor = new Color(0.18f, 0.24f, 0.32f, 1f);
        private static readonly Color DrySkyColor = new Color(0.55f, 0.78f, 0.92f, 1f);

        private void Awake()
        {
            if (skipButton != null)
            {
                skipButton.onClick.AddListener(FinishCutaway);
            }
        }

        public void PlayCutaway(Action onComplete)
        {
            _onComplete = onComplete;
            _timer = 0f;
            _playing = true;

            if (captionText != null)
            {
                captionText.text = CaptionMessage;
            }

            if (cutawayPanel != null)
            {
                cutawayPanel.SetActive(true);
            }

            UpdateVisuals(0f);
        }

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            Keyboard kb = Keyboard.current;
            bool skipPressed = kb != null
                ? (kb.spaceKey.wasPressedThisFrame || kb.enterKey.wasPressedThisFrame || kb.escapeKey.wasPressedThisFrame)
                : (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.Escape));

            if (skipPressed)
            {
                FinishCutaway();
                return;
            }

            _timer += Time.deltaTime;
            float t = Mathf.Clamp01(_timer / Mathf.Max(0.5f, duration));
            UpdateVisuals(t);

            if (t >= 1f)
            {
                FinishCutaway();
            }
        }

        private void UpdateVisuals(float t)
        {
            // Fade from stormy rain to dry sunlight after t > 0.35
            float weatherT = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.85f, t));
            if (skyBackdropImage != null)
            {
                skyBackdropImage.color = Color.Lerp(StormSkyColor, DrySkyColor, weatherT);
            }
            if (rainVeilImage != null)
            {
                Color c = rainVeilImage.color;
                c.a = Mathf.Lerp(0.45f, 0f, weatherT);
                rainVeilImage.color = c;
            }
            if (timeJumpLabel != null)
            {
                timeJumpLabel.text = weatherT < 0.5f ? "MONSOON RAIN SOAKING IN..." : "WEEKS LATER — DRY SEASON SEEP";
            }

            // Move the glowing drop along soil pores -> worm burrow -> aquifer cracks -> seep
            if (dropIconRect != null && pathWaypoints != null && pathWaypoints.Length >= 2)
            {
                float scaled = t * (pathWaypoints.Length - 1);
                int idx = Mathf.Min(pathWaypoints.Length - 2, Mathf.FloorToInt(scaled));
                float segT = scaled - idx;
                if (pathWaypoints[idx] != null && pathWaypoints[idx + 1] != null)
                {
                    dropIconRect.anchoredPosition = Vector2.Lerp(
                        pathWaypoints[idx].anchoredPosition,
                        pathWaypoints[idx + 1].anchoredPosition,
                        segT);
                }
            }
        }

        public void FinishCutaway()
        {
            if (!_playing)
            {
                return;
            }

            _playing = false;
            if (cutawayPanel != null)
            {
                cutawayPanel.SetActive(false);
            }

            Action cb = _onComplete;
            _onComplete = null;
            cb?.Invoke();
        }
    }
}
