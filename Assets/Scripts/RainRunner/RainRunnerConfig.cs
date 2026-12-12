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
        public float startForwardSpeed = 4.0f;
        public float forwardSpeed = 7.2f;
        public float touchSwipeThresholdPx = 45f;

        [Header("Flow & Choices")]
        public float maxFlow = 100f;
        public float startingFlow = 55f;
        public float choiceRowY = -80f;
        public float immediateWaterGain = 28f;
        public float bankInletStore = 45f;
        public float debrisDamage = 20f;

        [Header("Dry Stretch, Bridge & Ocean (Downhill Y)")]
        public float dryStretchStartY = -165f;
        public float dryStretchEndY = -215f;
        public float bridgeY = -225f;
        public float oceanY = -320f;
        public float dryStretchDrainPerSecond = 11f;
        public int trickleDropletCount = 5;

        [Header("Trail & Camera")]
        public float minTrailWidth = 0.35f;
        public float maxTrailWidth = 1.65f;
        public float fullChannelMinWidth = 0.8f;
        public float fullChannelMaxWidth = 6.5f;
        public float leafCameraSize = 4.8f;
        public float riverCameraSize = 6.2f;
        public float cameraZoomSpeed = 4f;
        public float shakeDuration = 0.18f;
        public float shakeMagnitude = 0.22f;
    }
}
