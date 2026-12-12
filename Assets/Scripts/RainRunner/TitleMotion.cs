using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// Adds subtle idle micro-motion to TitleLogo (gentle vertical bob)
    /// and PlayButton (soft breathing scale pulse) using unscaled time.
    /// </summary>
    public class TitleMotion : MonoBehaviour
    {
        [SerializeField] private float bobAmplitude = 0f;
        [SerializeField] private float bobSpeed = 1.6f;
        [SerializeField] private float pulseAmplitude = 0f;
        [SerializeField] private float pulseSpeed = 2.2f;

        private RectTransform _rt;
        private Vector2 _basePos;
        private Vector3 _baseScale;

        public void Configure(float bobAmp, float bobSpd, float pulseAmp, float pulseSpd)
        {
            bobAmplitude = bobAmp;
            bobSpeed = bobSpd;
            pulseAmplitude = pulseAmp;
            pulseSpeed = pulseSpd;
        }

        private void Awake()
        {
            _rt = GetComponent<RectTransform>();
            if (_rt != null)
            {
                _basePos = _rt.anchoredPosition;
                _baseScale = _rt.localScale;
            }
        }

        private void Update()
        {
            if (_rt == null) return;
            float t = Time.unscaledTime;

            if (bobAmplitude > 0.001f)
            {
                _rt.anchoredPosition = new Vector2(_basePos.x, _basePos.y + Mathf.Sin(t * bobSpeed) * bobAmplitude);
            }

            if (pulseAmplitude > 0.001f)
            {
                float s = 1f + Mathf.Sin(t * pulseSpeed) * pulseAmplitude;
                _rt.localScale = _baseScale * s;
            }
        }
    }
}
