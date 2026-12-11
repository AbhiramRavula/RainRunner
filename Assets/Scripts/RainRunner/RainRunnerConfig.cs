using UnityEngine;

namespace RainRunner
{
    /// <summary>
    /// Exposed tuning parameters for Rain Runner (per Game Jam Scope Skill §8).
    /// +Y is uphill (mountains/clouds); -Y is downhill (river toward Hyderabad bridge & sea).
    /// </summary>
    [CreateAssetMenu(fileName = "RainRunnerConfig", menuName = "RainRunner/Config")]
    public class RainRunnerConfig : ScriptableObject
    {
        [Header("World Direction (+Y Up, -Y Downhill)")]
        public float downhillSign = -1f;
        public float cameraLookAheadY = -3.5f;
        public float leafCameraLookAheadY = -0.5f;

        [Header("Leaf Opening Phase")]
        public float leafMoveSpeed = 4.5f;
        public float leafGravityPull = 0.65f;
        public Vector2 leafCenter = new Vector2(0f, 14f);
        public Vector2 leafBoundsHalfSize = new Vector2(2.3f, 1.7f);
        public int dropletsToSpill = 3;
        public float leafDropletFlowBonus = 5f;
        public float chuteDuration = 0.85f;

        [Header("River Movement & Lanes")]
        public float laneWidth = 2.2f;
        public float laneSwitchSpeed = 14f;
        public float forwardSpeed = 6.5f;
        public float touchSwipeThresholdPx = 50f;

        [Header("Flow & Choices")]
        public float maxFlow = 100f;
        public float startingFlow = 40f;
        public float choiceRowY = -14f;
        public float immediateWaterGain = 28f;
        public float bankInletStore = 40f;
        public float debrisDamage = 22f;

        [Header("Dry Stretch, Bridge & Ocean (Downhill Y)")]
        public float dryStretchStartY = -24f;
        public float dryStretchEndY = -56f;
        public float bridgeY = -64f;
        public float oceanY = -96f;
        public float dryStretchDrainPerSecond = 16f;
        public int trickleDropletCount = 4;

        [Header("Trail & Camera")]
        public float minTrailWidth = 0.25f;
        public float maxTrailWidth = 1.45f;
        public float leafCameraSize = 4.8f;
        public float riverCameraSize = 7.5f;
        public float cameraZoomSpeed = 4f;
        public float shakeDuration = 0.18f;
        public float shakeMagnitude = 0.22f;
    }
}
