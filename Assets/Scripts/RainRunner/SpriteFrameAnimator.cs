using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// Lightweight frame-by-frame SpriteRenderer animator for 2D sprites and one-shot FX.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    public class SpriteFrameAnimator : MonoBehaviour
    {
        [SerializeField] private Sprite[] frames;
        [SerializeField] private float fps = 8f;
        [SerializeField] private bool loop = true;
        [SerializeField] private bool destroyOnComplete;

        private SpriteRenderer _sr;
        private float _timer;
        private int _index;

        private void Awake()
        {
            _sr = GetComponent<SpriteRenderer>();
            ApplyFrame();
        }

        public void SetFrames(Sprite[] newFrames, float newFps = 8f, bool shouldLoop = true, bool destroyWhenDone = false)
        {
            frames = newFrames;
            fps = Mathf.Max(1f, newFps);
            loop = shouldLoop;
            destroyOnComplete = destroyWhenDone;
            _index = 0;
            _timer = 0f;
            if (_sr == null)
            {
                _sr = GetComponent<SpriteRenderer>();
            }
            ApplyFrame();
        }

        private void Update()
        {
            if (frames == null || frames.Length <= 1)
            {
                return;
            }

            _timer += Time.deltaTime;
            float frameDuration = 1f / Mathf.Max(1f, fps);
            if (_timer < frameDuration)
            {
                return;
            }

            _timer -= frameDuration;
            _index++;

            if (_index >= frames.Length)
            {
                if (loop)
                {
                    _index = 0;
                }
                else
                {
                    if (destroyOnComplete)
                    {
                        Destroy(gameObject);
                    }
                    else
                    {
                        enabled = false;
                    }
                    return;
                }
            }

            ApplyFrame();
        }

        private void ApplyFrame()
        {
            if (_sr != null && frames != null && frames.Length > 0 && _index < frames.Length)
            {
                _sr.sprite = frames[_index];
            }
        }
    }
}
