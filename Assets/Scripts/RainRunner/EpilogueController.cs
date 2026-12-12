using UnityEngine;
using UnityEngine.UI;

namespace RainRunner
{
    /// <summary>
    /// Animates a short evaporation-to-cloud water cycle sequence on the Ocean Win screen.
    /// </summary>
    public class EpilogueController : MonoBehaviour
    {
        [SerializeField] private GameObject seaBackdrop;
        [SerializeField] private RectTransform evaporationRect;
        [SerializeField] private Image evaporationImage;
        [SerializeField] private Sprite[] evaporationFrames;
        [SerializeField] private RectTransform cloudRect;
        [SerializeField] private Text epilogueLabel;

        private bool _playing;
        private float _timer;
        private Vector2 _evapStartPos;

        private void Awake()
        {
            if (evaporationRect != null)
            {
                _evapStartPos = evaporationRect.anchoredPosition;
            }
        }

        public void PlayEpilogue()
        {
            _playing = true;
            _timer = 0f;
            if (seaBackdrop != null)
            {
                seaBackdrop.SetActive(true);
            }
            if (evaporationRect != null)
            {
                evaporationRect.anchoredPosition = _evapStartPos;
            }
            if (cloudRect != null)
            {
                cloudRect.localScale = new Vector3(0.75f, 0.75f, 1f);
            }
            if (epilogueLabel != null)
            {
                epilogueLabel.text = "Bay of Bengal reached — water rises to form new clouds.";
            }
        }

        private void Update()
        {
            if (!_playing)
            {
                return;
            }

            _timer += Time.deltaTime;
            // Loop the evaporation-to-cloud cycle smoothly so it remains visible on the Win screen
            float t = (_timer % 3.2f) / 3.2f;

            if (evaporationRect != null)
            {
                evaporationRect.anchoredPosition = _evapStartPos + new Vector2(0f, t * 75f);
            }

            if (evaporationImage != null && evaporationFrames != null && evaporationFrames.Length > 0)
            {
                int frame = Mathf.FloorToInt(_timer * 4f) % evaporationFrames.Length;
                evaporationImage.sprite = evaporationFrames[frame];
                Color c = evaporationImage.color;
                c.a = Mathf.Clamp01(Mathf.Sin(t * Mathf.PI) * 1.35f);
                evaporationImage.color = c;
            }

            if (cloudRect != null)
            {
                float s = Mathf.Lerp(0.75f, 1.08f, t);
                cloudRect.localScale = new Vector3(s, s, 1f);
            }
        }
    }
}
