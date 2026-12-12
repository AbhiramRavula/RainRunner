using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// Adds consistent figure-ground separation (soft dark shadow, color-coded pulsing ground ring,
    /// and a crisp zero-audio micro-badge) to lane pickups and hazards.
    /// </summary>
    public class PickupVisualCue : MonoBehaviour
    {
        private static Sprite s_ShadowSprite;
        private static Sprite s_RingSprite;

        private SpriteRenderer _ringRenderer;
        private TextMesh _badgeText;
        private Color _baseRingColor;
        private Vector3 _baseRingScale;
        private float _pulseSpeed = 3.2f;
        private float _phaseOffset;

        public void Initialize(RiverPickup.PickupKind kind)
        {
            if (kind == RiverPickup.PickupKind.LeafDroplet)
            {
                return;
            }

            EnsureSprites();

            SpriteRenderer parentSr = GetComponent<SpriteRenderer>();
            if (parentSr != null && parentSr.sortingOrder < 6)
            {
                parentSr.sortingOrder = 6;
            }

            // Compute inverse scale so shadow/ring/badge stay consistent in world units regardless of sprite scale
            Vector3 pScale = transform.localScale;
            float invX = Mathf.Abs(pScale.x) > 0.01f ? 1f / Mathf.Abs(pScale.x) : 1f;
            float invY = Mathf.Abs(pScale.y) > 0.01f ? 1f / Mathf.Abs(pScale.y) : 1f;

            // Remove previous cue children if reconfigured at runtime
            for (int i = transform.childCount - 1; i >= 0; i--)
            {
                Transform c = transform.GetChild(i);
                if (c.name == "CueShadow" || c.name == "CueRing" || c.name == "CueBadge")
                {
                    Destroy(c.gameObject);
                }
            }

            bool isHazard = kind == RiverPickup.PickupKind.DebrisHazard;
            bool isBank = kind == RiverPickup.PickupKind.BankInlet;

            _baseRingColor = isHazard
                ? new Color(1.00f, 0.28f, 0.24f, 0.88f)
                : (isBank
                    ? new Color(0.36f, 1.00f, 0.56f, 0.92f)
                    : new Color(0.22f, 0.92f, 1.00f, 0.90f));

            // 1. Dark contact shadow under sprite
            GameObject shadowGo = new GameObject("CueShadow");
            shadowGo.transform.SetParent(transform, false);
            shadowGo.transform.localPosition = new Vector3(0f, -0.22f * invY, 0.02f);
            shadowGo.transform.localScale = new Vector3(1.55f * invX, 0.82f * invY, 1f);
            SpriteRenderer shadowSr = shadowGo.AddComponent<SpriteRenderer>();
            shadowSr.sprite = s_ShadowSprite;
            shadowSr.color = new Color(0.02f, 0.05f, 0.08f, 0.55f);
            shadowSr.sortingOrder = 4;

            // 2. Color-coded pulsing ring
            GameObject ringGo = new GameObject("CueRing");
            ringGo.transform.SetParent(transform, false);
            ringGo.transform.localPosition = new Vector3(0f, -0.14f * invY, 0.01f);
            _baseRingScale = new Vector3(1.68f * invX, 1.15f * invY, 1f);
            ringGo.transform.localScale = _baseRingScale;
            _ringRenderer = ringGo.AddComponent<SpriteRenderer>();
            _ringRenderer.sprite = s_RingSprite;
            _ringRenderer.color = _baseRingColor;
            _ringRenderer.sortingOrder = 5;

            // 3. World-space micro-badge above sprite (zero-audio readability)
            GameObject badgeGo = new GameObject("CueBadge");
            badgeGo.transform.SetParent(transform, false);
            badgeGo.transform.localPosition = new Vector3(0f, 0.78f * invY, -0.05f);
            badgeGo.transform.localScale = new Vector3(0.064f * invX, 0.064f * invY, 1f);
            _badgeText = badgeGo.AddComponent<TextMesh>();
            _badgeText.alignment = TextAlignment.Center;
            _badgeText.anchor = TextAnchor.MiddleCenter;
            _badgeText.fontSize = 36;
            _badgeText.fontStyle = FontStyle.Bold;
            _badgeText.text = isHazard ? "!" : (isBank ? "SAVE" : "+FLOW");
            _badgeText.color = isHazard
                ? new Color(1.00f, 0.42f, 0.36f, 0.96f)
                : (isBank
                    ? new Color(0.55f, 1.00f, 0.65f, 0.96f)
                    : new Color(0.55f, 0.96f, 1.00f, 0.96f));

            MeshRenderer mr = badgeGo.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sortingOrder = 8;
            }

            _phaseOffset = (transform.position.y * 0.43f + transform.position.x * 0.71f) % (Mathf.PI * 2f);
        }

        public void DimOnHit()
        {
            if (_ringRenderer != null)
            {
                Color c = _ringRenderer.color;
                c.a = 0.25f;
                _ringRenderer.color = c;
            }
            if (_badgeText != null)
            {
                Color c = _badgeText.color;
                c.a = 0.25f;
                _badgeText.color = c;
            }
            enabled = false;
        }

        private void Update()
        {
            if (_ringRenderer == null)
            {
                return;
            }

            float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * _pulseSpeed + _phaseOffset);
            float scaleMult = Mathf.Lerp(0.95f, 1.08f, pulse);
            _ringRenderer.transform.localScale = _baseRingScale * scaleMult;

            Color c = _baseRingColor;
            c.a = _baseRingColor.a * Mathf.Lerp(0.68f, 1.0f, pulse);
            _ringRenderer.color = c;
        }

        private static void EnsureSprites()
        {
            if (s_ShadowSprite == null)
            {
                s_ShadowSprite = CreateDiscSprite(64, ringOnly: false);
            }
            if (s_RingSprite == null)
            {
                s_RingSprite = CreateDiscSprite(64, ringOnly: true);
            }
        }

        private static Sprite CreateDiscSprite(int size, bool ringOnly)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            float half = size * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f - half) / half;
                    float dy = (y + 0.5f - half) / half;
                    float dist = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha;

                    if (ringOnly)
                    {
                        // Crisp glowing ring at radius ~0.78
                        float band = Mathf.Exp(-Mathf.Pow((dist - 0.78f) / 0.13f, 2f));
                        float innerGlow = dist < 0.78f ? 0.16f * (1f - dist / 0.78f) : 0f;
                        alpha = dist <= 1f ? Mathf.Clamp01(band + innerGlow) : 0f;
                    }
                    else
                    {
                        // Soft radial shadow falloff
                        alpha = dist < 1f ? Mathf.Pow(1f - dist, 1.8f) : 0f;
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}
