using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace RainRunner
{
    /// <summary>
    /// #1: Makes the river channel itself visually dry up as Flow drops and refill as Flow rises.
    /// Places a lightweight 4-tile cracked-earth underlay (sortingOrder = -1) that tracks the camera
    /// on the 5-unit tile grid, and fades/tints Tile_RiverWet based on CurrentFlow / MaxFlow.
    /// Also drives a subtle pulsing low-water warning vignette below 25% Flow.
    /// </summary>
    public class RiverVitalityController : MonoBehaviour
    {
        [SerializeField] private RainRunnerController player;
        [SerializeField] private Sprite dryRiverSprite;
        [SerializeField] private Image lowFlowVignette;

        private readonly List<SpriteRenderer> _wetTiles = new List<SpriteRenderer>();
        private readonly List<Color> _wetBaseColors = new List<Color>();
        private readonly List<Transform> _dryUnderlayTiles = new List<Transform>();
        private Transform _sideCurtainHolder;
        private float _smoothedRatio = 0.55f;

        private void Start()
        {
            if (player == null)
            {
                player = FindFirstObjectByType<RainRunnerController>();
            }

            foreach (var sr in FindObjectsByType<SpriteRenderer>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (sr.sprite != null && sr.sprite.name == "Tile_RiverWet")
                {
                    _wetTiles.Add(sr);
                    _wetBaseColors.Add(sr.color);
                    if (dryRiverSprite == null)
                    {
                        // Fallback: check if any Tile_RiverDry exists in scene
                    }
                }
                else if (dryRiverSprite == null && sr.sprite != null && sr.sprite.name == "Tile_RiverDry")
                {
                    dryRiverSprite = sr.sprite;
                }
            }

            // Build 5 lightweight camera-following cracked-earth underlay tiles at sortingOrder = -1
            if (dryRiverSprite != null)
            {
                GameObject holder = new GameObject("DryUnderlayPool");
                holder.transform.SetParent(transform, false);
                for (int i = 0; i < 5; i++)
                {
                    GameObject tile = new GameObject($"DryUnderlay_{i}");
                    tile.transform.SetParent(holder.transform, false);
                    tile.transform.localScale = new Vector3(1.01f, 1.01f, 1f);
                    SpriteRenderer sr = tile.AddComponent<SpriteRenderer>();
                    sr.sprite = dryRiverSprite;
                    sr.color = new Color(0.60f, 0.54f, 0.46f, 1f);
                    sr.sortingOrder = -1;
                    _dryUnderlayTiles.Add(tile.transform);
                }
            }

            EnsureLowFlowVignette();
            EnsureSideFocusCurtains();
        }

        private void EnsureSideFocusCurtains()
        {
            Camera cam = Camera.main;
            if (cam == null) return;

            GameObject holder = new GameObject("SideFocusCurtains");
            holder.transform.SetParent(cam.transform, false);
            holder.transform.localPosition = new Vector3(0f, 0f, 5f);
            _sideCurtainHolder = holder.transform;

            Sprite curtainSprite = CreateSideCurtainSprite(128);
            // Left curtain: covers x from -16 to -2.85 (inner edge fades to 0 at -2.85)
            CreateCurtainSide(holder.transform, "SideCurtain_L", curtainSprite, xCenter: -9.4f, width: 13.1f, flipX: false);
            // Right curtain: covers x from +2.85 to +16
            CreateCurtainSide(holder.transform, "SideCurtain_R", curtainSprite, xCenter: 9.4f, width: 13.1f, flipX: true);
        }

        private static void CreateCurtainSide(Transform parent, string name, Sprite sp, float xCenter, float width, bool flipX)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(xCenter, 0f, 0f);
            go.transform.localScale = new Vector3(width, 28f, 1f);
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sp;
            sr.flipX = flipX;
            sr.color = new Color(0.03f, 0.08f, 0.14f, 0.72f);
            sr.sortingOrder = 5; // Above banks (2-4), below pickups/player (6-7)
        }

        private static Sprite CreateSideCurtainSprite(int width)
        {
            Texture2D tex = new Texture2D(width, 4, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < width; x++)
            {
                // x=0 is outer screen edge (opaque), x=width-1 is inner river edge (transparent)
                float u = (float)x / (width - 1);
                float t = Mathf.Clamp01((0.98f - u) / 0.16f); // soft feather over outer bank edge
                float alpha = t * t * (3f - 2f * t);
                Color c = new Color(1f, 1f, 1f, alpha);
                for (int y = 0; y < 4; y++) tex.SetPixel(x, y, c);
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, width, 4), new Vector2(0.5f, 0.5f), 1f * width);
        }

        private void EnsureLowFlowVignette()
        {
            if (lowFlowVignette != null) return;

            Canvas canvas = FindFirstObjectByType<Canvas>();
            if (canvas == null) return;

            GameObject go = new GameObject("LowFlowVignette", typeof(RectTransform), typeof(Image));
            go.transform.SetParent(canvas.transform, false);
            go.transform.SetAsFirstSibling();
            RectTransform rt = go.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.sizeDelta = Vector2.zero;

            lowFlowVignette = go.GetComponent<Image>();
            lowFlowVignette.sprite = CreateVignetteSprite(64);
            lowFlowVignette.color = new Color(0.95f, 0.22f, 0.16f, 0f);
            lowFlowVignette.raycastTarget = false;
        }

        private void LateUpdate()
        {
            if (player == null) return;

            if (_sideCurtainHolder != null)
            {
                bool showCurtains = player.GameplayActive && player.Phase == RainRunnerController.PlayerPhase.RiverLane;
                if (_sideCurtainHolder.gameObject.activeSelf != showCurtains)
                {
                    _sideCurtainHolder.gameObject.SetActive(showCurtains);
                }
            }

            // Smoothly scroll the feathered river wake texture so the stream visibly flows into the wave crest
            if (player.GameplayActive && player.Phase == RainRunnerController.PlayerPhase.RiverLane)
            {
                TrailRenderer tr = player.GetComponent<TrailRenderer>();
                if (tr != null && tr.sharedMaterial != null)
                {
                    Vector2 off = tr.sharedMaterial.mainTextureOffset;
                    off.x = Mathf.Repeat(off.x - Time.deltaTime * 1.35f, 1f);
                    tr.sharedMaterial.mainTextureOffset = off;
                }
            }

            // Keep cracked-earth underlay aligned to the 5-unit grid around the main camera
            Camera cam = Camera.main;
            if (cam != null && _dryUnderlayTiles.Count > 0)
            {
                float baseGridY = Mathf.Round(cam.transform.position.y / 5f) * 5f;
                for (int i = 0; i < _dryUnderlayTiles.Count; i++)
                {
                    float y = baseGridY + (i - 2) * 5f;
                    _dryUnderlayTiles[i].position = new Vector3(0f, y, 0.05f);
                }
            }

            float targetRatio = player.MaxFlow > 0f ? Mathf.Clamp01(player.CurrentFlow / player.MaxFlow) : 0f;
            _smoothedRatio = Mathf.Lerp(_smoothedRatio, targetRatio, Time.deltaTime * 5f);

            // Fade & tint wet river tiles so cracked earth shows through when Flow drops!
            // At >= 60% Flow: full water (alpha 1.0). Below 60%: water recedes down to alpha 0.18 at 0% Flow.
            float wetAlpha = Mathf.Lerp(0.18f, 1.0f, Mathf.Clamp01(_smoothedRatio / 0.60f));
            float brightness = Mathf.Lerp(0.68f, 1.05f, _smoothedRatio);

            for (int i = 0; i < _wetTiles.Count; i++)
            {
                SpriteRenderer sr = _wetTiles[i];
                if (sr == null) continue;
                Color baseCol = _wetBaseColors[i];
                sr.color = new Color(
                    Mathf.Clamp01(baseCol.r * brightness),
                    Mathf.Clamp01(baseCol.g * brightness),
                    Mathf.Clamp01(baseCol.b * brightness),
                    wetAlpha
                );
            }

            // Subtle pulsing red danger vignette when Flow < 25%
            if (lowFlowVignette != null)
            {
                if (player.GameplayActive && player.Phase == RainRunnerController.PlayerPhase.RiverLane &&
                    player.State == RainRunnerController.RunState.Playing && targetRatio < 0.25f)
                {
                    float danger = 1f - (targetRatio / 0.25f);
                    float pulse = 0.55f + 0.45f * Mathf.Sin(Time.time * 6.5f);
                    lowFlowVignette.color = new Color(0.95f, 0.20f, 0.14f, danger * pulse * 0.34f);
                }
                else
                {
                    lowFlowVignette.color = new Color(0.95f, 0.20f, 0.14f, 0f);
                }
            }
        }

        private static Sprite CreateVignetteSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float half = size * 0.5f;
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Abs(x + 0.5f - half) / half;
                    float dy = Mathf.Abs(y + 0.5f - half) / half;
                    float edge = Mathf.Max(dx, dy);
                    float alpha = Mathf.Clamp01((edge - 0.58f) / 0.42f);
                    alpha = alpha * alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 64f);
        }
    }
}
