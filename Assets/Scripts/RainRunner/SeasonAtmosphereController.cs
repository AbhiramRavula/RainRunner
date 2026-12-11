using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace RainRunner
{
    /// <summary>
    /// Smoothly transitions Global Light 2D color/intensity across Indian seasons
    /// as the player descends through the 6 geographic zones.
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

        public void Configure(Transform player, Light2D light2D)
        {
            playerTransform = player;
            globalLight = light2D;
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

            if (y > -50f)
            {
                targetColor = MonsoonColor;
                targetIntensity = 0.95f;
            }
            else if (y > -105f)
            {
                targetColor = AutumnColor;
                targetIntensity = 1.02f;
            }
            else if (y > -160f)
            {
                targetColor = WinterColor;
                targetIntensity = 0.90f;
            }
            else if (y > -225f)
            {
                targetColor = SummerColor;
                targetIntensity = 1.12f;
            }
            else if (y > -280f)
            {
                targetColor = SpringColor;
                targetIntensity = 1.02f;
            }
            else
            {
                targetColor = CoastColor;
                targetIntensity = 1.05f;
            }

            globalLight.color = Color.Lerp(globalLight.color, targetColor, blendSpeed * Time.deltaTime);
            globalLight.intensity = Mathf.Lerp(globalLight.intensity, targetIntensity, blendSpeed * Time.deltaTime);
        }
    }
}
