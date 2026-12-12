using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// 2D orthographic camera supporting Leaf close-up zoom, smooth pullback
    /// into the 3-lane river, and impact shake on hazard hits.
    /// </summary>
    public class RainRunnerCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private RainRunnerConfig config;
        [SerializeField] private float yOffset = -3.5f;
        [SerializeField] private float leafYOffset = -0.5f;
        [SerializeField] private float smoothSpeed = 10f;

        private Camera _cam;
        private bool _riverMode = true;
        private float _shakeTimer;

        private void Awake()
        {
            _cam = GetComponent<Camera>();
        }

        public void SetTarget(Transform newTarget)
        {
            target = newTarget;
        }

        public void SetConfig(RainRunnerConfig newConfig)
        {
            config = newConfig;
        }

        public void SetRiverMode(bool isRiverMode)
        {
            _riverMode = isRiverMode;
            if (_cam == null)
            {
                _cam = GetComponent<Camera>();
            }
            if (_cam != null && !_riverMode && config != null)
            {
                _cam.orthographicSize = config.leafCameraSize;
            }
        }

        public void TriggerShake()
        {
            _shakeTimer = config != null ? config.shakeDuration : 0.18f;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            float riverOffset = config != null ? config.cameraLookAheadY : yOffset;
            float leafOffset = config != null ? config.leafCameraLookAheadY : leafYOffset;
            float targetOffset = _riverMode ? riverOffset : leafOffset;
            Vector3 pos = transform.position;
            float desiredY = target.position.y + targetOffset;
            // Lock tightly to player Y in river mode to prevent micro-stutter on mobile
            pos.y = _riverMode ? desiredY : Mathf.Lerp(pos.y, desiredY, smoothSpeed * Time.deltaTime);

            if (_shakeTimer > 0f)
            {
                _shakeTimer -= Time.unscaledDeltaTime;
                float mag = config != null ? config.shakeMagnitude : 0.22f;
                Vector2 offset = Random.insideUnitCircle * mag;
                pos.x = offset.x;
                pos.y += offset.y;
            }
            else
            {
                pos.x = Mathf.Lerp(pos.x, 0f, smoothSpeed * Time.deltaTime);
            }

            transform.position = pos;

            if (_cam != null && config != null)
            {
                float desiredSize = _riverMode ? config.riverCameraSize * 0.84f : config.leafCameraSize;
                if (_riverMode && _cam.aspect > 0.01f && _cam.aspect < 1f)
                {
                    // Tightly frame the 3 river lanes (~3.65 units half-width) with a narrow shoreline border
                    desiredSize = Mathf.Clamp(3.65f / _cam.aspect, desiredSize, 8.6f);
                }
                _cam.orthographicSize = Mathf.Lerp(_cam.orthographicSize, desiredSize, config.cameraZoomSpeed * Time.deltaTime);
            }
        }
    }
}
