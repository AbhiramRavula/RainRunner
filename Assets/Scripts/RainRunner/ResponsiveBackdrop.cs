using UnityEngine;
using UnityEngine.UI;

namespace RainRunner
{
    /// <summary>
    /// Automatically swaps between landscape and portrait backdrop sprites
    /// based on current screen orientation and updates AspectRatioFitter.
    /// </summary>
    [ExecuteAlways]
    [RequireComponent(typeof(Image), typeof(AspectRatioFitter))]
    public class ResponsiveBackdrop : MonoBehaviour
    {
        [SerializeField] private Sprite landscapeSprite;
        [SerializeField] private Sprite portraitSprite;

        private Image _image;
        private AspectRatioFitter _fitter;
        private int _lastWidth;
        private int _lastHeight;

        public void Configure(Sprite landscape, Sprite portrait)
        {
            landscapeSprite = landscape;
            portraitSprite = portrait;
            _lastWidth = -1;
            _lastHeight = -1;
            ApplyForCurrentAspect();
        }

        private void Awake()
        {
            ApplyForCurrentAspect();
        }

        private void Update()
        {
            if (Screen.width != _lastWidth || Screen.height != _lastHeight)
            {
                ApplyForCurrentAspect();
            }
        }

        private void ApplyForCurrentAspect()
        {
            _lastWidth = Screen.width;
            _lastHeight = Screen.height;

            if (_image == null) _image = GetComponent<Image>();
            if (_fitter == null) _fitter = GetComponent<AspectRatioFitter>();
            if (_image == null || _fitter == null) return;

            bool isPortrait = Screen.height > Screen.width;
            Sprite chosen = isPortrait
                ? (portraitSprite != null ? portraitSprite : landscapeSprite)
                : (landscapeSprite != null ? landscapeSprite : portraitSprite);

            if (chosen != null)
            {
                _image.sprite = chosen;
                if (chosen.rect.height > 0f)
                {
                    _fitter.aspectRatio = chosen.rect.width / chosen.rect.height;
                }
            }
        }
    }
}
