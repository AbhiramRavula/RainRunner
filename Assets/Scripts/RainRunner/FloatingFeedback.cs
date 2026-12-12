using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// Lightweight world-space floating text popup (+28, BANKED +45, -20)
    /// that rises and fades out over its lifetime.
    /// </summary>
    public class FloatingFeedback : MonoBehaviour
    {
        private TextMesh _textMesh;
        private float _timer;
        private float _duration = 0.85f;
        private Vector3 _velocity = new Vector3(0f, 2.1f, 0f);
        private Color _baseColor;

        public static void Spawn(Vector3 worldPos, string message, Color color)
        {
            GameObject go = new GameObject($"Popup_{message}");
            go.transform.position = new Vector3(worldPos.x, worldPos.y + 0.5f, -1.2f);

            TextMesh tm = go.AddComponent<TextMesh>();
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                tm.font = font;
                MeshRenderer mr = go.GetComponent<MeshRenderer>();
                if (mr != null)
                {
                    mr.sharedMaterial = font.material;
                    mr.sortingOrder = 15;
                }
            }
            tm.text = message;
            tm.fontSize = 48;
            tm.characterSize = 0.085f;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = color;
            tm.fontStyle = FontStyle.Bold;

            FloatingFeedback ff = go.AddComponent<FloatingFeedback>();
            ff._textMesh = tm;
            ff._baseColor = color;
        }

        private void Update()
        {
            _timer += Time.deltaTime;
            float t = Mathf.Clamp01(_timer / _duration);

            transform.position += _velocity * Time.deltaTime;
            float popScale = t < 0.15f ? Mathf.Lerp(0.75f, 1.15f, t / 0.15f) : Mathf.Lerp(1.15f, 0.95f, (t - 0.15f) / 0.85f);
            transform.localScale = Vector3.one * popScale;

            if (_textMesh != null)
            {
                Color c = _baseColor;
                c.a = Mathf.Clamp01(1f - t * t);
                _textMesh.color = c;
            }

            if (_timer >= _duration)
            {
                Destroy(gameObject);
            }
        }
    }
}
