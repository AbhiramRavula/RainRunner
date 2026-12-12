using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RainRunner
{
    /// <summary>
    /// Smoothly transitions Global Light 2D and seasonal weather particle effects
    /// (Monsoon rain, Autumn leaves, Winter mist, Summer heat dust, Spring blossoms)
    /// using soft procedural particle textures (no boxy default quads).
    /// </summary>
    public class SeasonAtmosphereController : MonoBehaviour
    {
        [SerializeField] private Transform playerTransform;
        [SerializeField] private Light2D globalLight;
        [SerializeField] private float blendSpeed = 3f;

        private static readonly Color MonsoonColor = new Color(0.82f, 0.91f, 1.00f, 1f);
        private static readonly Color AutumnColor = new Color(1.00f, 0.92f, 0.76f, 1f);
        private static readonly Color WinterColor = new Color(0.84f, 0.90f, 0.98f, 1f);
        private static readonly Color SummerColor = new Color(1.00f, 0.84f, 0.62f, 1f);
        private static readonly Color SpringColor = new Color(0.92f, 1.00f, 0.86f, 1f);
        private static readonly Color CoastColor = new Color(1.00f, 0.97f, 0.90f, 1f);

        private ParticleSystem _monsoonRain;
        private ParticleSystem _autumnLeaves;
        private ParticleSystem _winterMist;
        private ParticleSystem _summerDust;
        private ParticleSystem _springPetals;
        private int _activeSeason = -1;

        public void Configure(Transform player, Light2D light2D)
        {
            playerTransform = player;
            globalLight = light2D;
        }

        private void Start()
        {
            Transform camTransform = Camera.main != null ? Camera.main.transform : transform;
            Shader spriteShader = Shader.Find("Sprites/Default");

            Material rainMat = CreateParticleMaterial(spriteShader, CreateRainStreakTexture(8, 32));
            Material softMat = CreateParticleMaterial(spriteShader, CreateSoftCircleTexture(32));
            Material leafMat = CreateParticleMaterial(spriteShader, CreateLeafTexture(24, 16));

            _monsoonRain = CreateWeatherPS("Season_MonsoonRain", camTransform, rainMat,
                new Vector3(0f, 9f, 5f), new Vector3(14f, 1f, 1f),
                new Color(0.72f, 0.92f, 1f, 0.50f), 0.16f, 1.2f, 45f,
                new Vector2(-1.2f, -14f), stretch: true, lengthScale: 3.5f);

            _autumnLeaves = CreateWeatherPS("Season_AutumnLeaves", camTransform, leafMat,
                new Vector3(0f, 9f, 5f), new Vector3(14f, 1f, 1f),
                new Color(0.92f, 0.58f, 0.18f, 0.85f), 0.30f, 4.0f, 12f,
                new Vector2(1.4f, -3.5f), stretch: false, lengthScale: 1f, spin: true);

            _winterMist = CreateWeatherPS("Season_WinterMist", camTransform, softMat,
                new Vector3(0f, 0f, 5f), new Vector3(14f, 16f, 1f),
                new Color(0.88f, 0.94f, 1f, 0.14f), 2.8f, 3.8f, 7f,
                new Vector2(0.7f, -0.35f), stretch: false, lengthScale: 1f);

            _summerDust = CreateWeatherPS("Season_SummerHeat", camTransform, softMat,
                new Vector3(0f, -6f, 5f), new Vector3(14f, 8f, 1f),
                new Color(1.00f, 0.82f, 0.42f, 0.35f), 0.22f, 2.8f, 16f,
                new Vector2(0.4f, 1.8f), stretch: false, lengthScale: 1f);

            _springPetals = CreateWeatherPS("Season_SpringPetals", camTransform, leafMat,
                new Vector3(0f, 9f, 5f), new Vector3(14f, 1f, 1f),
                new Color(1.00f, 0.80f, 0.88f, 0.85f), 0.24f, 4.2f, 14f,
                new Vector2(-1.1f, -3.2f), stretch: false, lengthScale: 1f, spin: true);
        }

        private void Update()
        {
            if (playerTransform == null || globalLight == null)
            {
                return;
            }

            float y = playerTransform.position.y;
            Color targetColor;
            float targetIntensity;
            int season;

            if (y > -50f)
            {
                targetColor = MonsoonColor;
                targetIntensity = 0.95f;
                season = 0; // Monsoon
            }
            else if (y > -105f)
            {
                targetColor = AutumnColor;
                targetIntensity = 1.02f;
                season = 1; // Autumn
            }
            else if (y > -160f)
            {
                targetColor = WinterColor;
                targetIntensity = 0.90f;
                season = 2; // Winter
            }
            else if (y > -225f)
            {
                targetColor = SummerColor;
                targetIntensity = 1.12f;
                season = 3; // Summer (Dry Stretch)
            }
            else if (y > -280f)
            {
                targetColor = SpringColor;
                targetIntensity = 1.02f;
                season = 4; // Spring
            }
            else
            {
                targetColor = CoastColor;
                targetIntensity = 1.05f;
                season = 5; // Coast
            }

            globalLight.color = Color.Lerp(globalLight.color, targetColor, blendSpeed * Time.deltaTime);
            globalLight.intensity = Mathf.Lerp(globalLight.intensity, targetIntensity, blendSpeed * Time.deltaTime);

            if (season != _activeSeason)
            {
                _activeSeason = season;
                SetEmission(_monsoonRain, season == 0);
                SetEmission(_autumnLeaves, season == 1);
                SetEmission(_winterMist, season == 2);
                SetEmission(_summerDust, season == 3);
                SetEmission(_springPetals, season == 4);
            }
        }

        private static void SetEmission(ParticleSystem ps, bool enabled)
        {
            if (ps == null) return;
            var em = ps.emission;
            em.enabled = enabled;
        }

        private static Material CreateParticleMaterial(Shader shader, Texture2D tex)
        {
            Material mat = new Material(shader);
            mat.mainTexture = tex;
            return mat;
        }

        private static Texture2D CreateSoftCircleTexture(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = size * 0.5f;
            Vector2 center = new Vector2(r, r);
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center) / r;
                    float alpha = Mathf.Clamp01(1f - d);
                    alpha *= alpha;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateRainStreakTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < height; y++)
            {
                float ny = (y + 0.5f) / height;
                float taperY = Mathf.Sin(ny * Mathf.PI);
                for (int x = 0; x < width; x++)
                {
                    float nx = Mathf.Abs((x + 0.5f) / width - 0.5f) * 2f;
                    float alpha = Mathf.Clamp01(1f - nx) * taperY;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static Texture2D CreateLeafTexture(int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < height; y++)
            {
                float ny = ((y + 0.5f) / height - 0.5f) * 2f;
                for (int x = 0; x < width; x++)
                {
                    float nx = ((x + 0.5f) / width - 0.5f) * 2f;
                    float pinch = 1f - Mathf.Abs(nx) * 0.35f;
                    float d = (nx * nx) + (ny * ny) / Mathf.Max(0.15f, pinch * pinch);
                    float alpha = Mathf.Clamp01((1f - d) * 3f);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }
            tex.Apply();
            return tex;
        }

        private static ParticleSystem CreateWeatherPS(
            string name, Transform parent, Material mat,
            Vector3 localPos, Vector3 boxScale, Color color,
            float size, float lifetime, float rate, Vector2 velocity,
            bool stretch, float lengthScale, bool spin = false)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            ParticleSystem ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = lifetime;
            main.startSpeed = 0f;
            main.startSize = size;
            main.startColor = color;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 100;

            var em = ps.emission;
            em.enabled = false;
            em.rateOverTime = rate;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = boxScale;

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = velocity.x;
            vel.y = velocity.y;

            if (spin)
            {
                var rot = ps.rotationOverLifetime;
                rot.enabled = true;
                rot.z = new ParticleSystem.MinMaxCurve(-2.5f, 2.5f);
            }

            var rend = go.GetComponent<ParticleSystemRenderer>();
            rend.material = mat;
            rend.sortingOrder = 10;
            if (stretch)
            {
                rend.renderMode = ParticleSystemRenderMode.Stretch;
                rend.lengthScale = lengthScale;
            }

            return ps;
        }
    }
}
