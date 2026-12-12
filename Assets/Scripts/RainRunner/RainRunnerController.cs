using UnityEngine;
using UnityEngine.InputSystem;

namespace RainRunner
{
    /// <summary>
    /// Controls the Rain Runner player across three phases:
    /// 1. LeafSteer: free 2D steering on the starting leaf to absorb mini-droplets.
    /// 2. ChuteAuto: short automatic slide into the center river lane.
    /// 3. RiverLane: automatic forward movement (+Y) with 3-lane switching.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(BoxCollider2D))]
    public class RainRunnerController : MonoBehaviour
    {
        public enum RunState
        {
            Playing,
            Won,
            OutOfFlow
        }

        public enum PlayerPhase
        {
            LeafSteer,
            SoilCutaway,
            ChuteAuto,
            RiverLane
        }

        [Header("Configuration (Optional)")]
        [SerializeField] private RainRunnerConfig config;
        [SerializeField] private bool startInLeafPhase;

        [Header("Fallback River Settings")]
        [SerializeField] private float laneWidth = 2.2f;
        [SerializeField] private float laneSwitchSpeed = 14f;
        [SerializeField] private float forwardSpeed = 6.5f;
        [SerializeField] private float downhillSign = -1f;
        [SerializeField] private float touchSwipeThresholdPx = 50f;

        [Header("Fallback Flow Settings")]
        [SerializeField] private float maxFlow = 100f;
        [SerializeField] private float startingFlow = 55f;

        [Header("Visuals & Trail (Optional)")]
        [SerializeField] private TrailRenderer riverTrail;
        [SerializeField] private TrailRenderer fullChannelTrail;
        [SerializeField] private float minTrailWidth = 0.35f;
        [SerializeField] private float maxTrailWidth = 1.65f;
        [SerializeField] private SpriteFrameAnimator spriteAnimator;
        [SerializeField] private Sprite[] leafDropFrames;
        [SerializeField] private Sprite[] streamFrames;

        public int CurrentLane { get; private set; } = 1;
        public float CurrentFlow { get; private set; }
        public float MaxFlow => config != null ? config.maxFlow : maxFlow;
        public float StoredFlow { get; private set; }
        public RunState State { get; private set; } = RunState.Playing;
        public PlayerPhase Phase { get; private set; } = PlayerPhase.RiverLane;
        public int LeafDropletsCollected { get; private set; }
        public int DropletsToSpill => config != null ? config.dropletsToSpill : 3;
        public bool GameplayActive { get; private set; } = true;

        private float _targetX;
        private float _chuteTimer;
        private Vector3 _chuteStartPos;
        private Vector3 _baseScale;
        private Vector2 _touchStartPos;
        private bool _touchSwipeHandled;
        private RainRunnerGameManager _gameManager;
        private RainRunnerCamera _runnerCamera;
        private SpriteRenderer _spriteRenderer;
        private Color _baseSpriteColor = Color.white;
        private float _flashTimer;
        private float _flashDuration;
        private Color _flashColor;

        private void Awake()
        {
            // Unlock smooth 60 FPS on Android (defaults to 30 FPS otherwise)
            QualitySettings.vSyncCount = 0;
            Application.targetFrameRate = 60;

            _baseScale = transform.localScale;
            _spriteRenderer = GetComponent<SpriteRenderer>();
            if (_spriteRenderer != null)
            {
                _baseSpriteColor = _spriteRenderer.color;
            }
            if (riverTrail == null)
            {
                riverTrail = GetComponent<TrailRenderer>();
            }
            if (riverTrail != null)
            {
                riverTrail.minVertexDistance = 0.28f;
            }
            if (fullChannelTrail != null)
            {
                fullChannelTrail.minVertexDistance = 0.35f;
            }

            float initFlow = config != null ? config.startingFlow : startingFlow;
            CurrentFlow = Mathf.Clamp(initFlow, 0f, MaxFlow);

            if (startInLeafPhase)
            {
                Phase = PlayerPhase.LeafSteer;
                transform.localScale = _baseScale * 0.65f;
                if (riverTrail != null)
                {
                    riverTrail.emitting = false;
                    riverTrail.Clear();
                }
                if (spriteAnimator != null && leafDropFrames != null && leafDropFrames.Length > 0)
                {
                    spriteAnimator.SetFrames(leafDropFrames, 8f, true);
                }
            }
            else
            {
                Phase = PlayerPhase.RiverLane;
                CurrentLane = 1;
                _targetX = LaneToX(CurrentLane);
                Vector3 pos = transform.position;
                pos.x = _targetX;
                transform.position = pos;
                if (riverTrail != null)
                {
                    riverTrail.emitting = true;
                }
                if (spriteAnimator != null && streamFrames != null && streamFrames.Length > 0)
                {
                    spriteAnimator.SetFrames(streamFrames, 10f, true);
                }
            }

            UpdateTrailWidth();
        }

        public void Initialize(RainRunnerGameManager gameManager, RainRunnerCamera runnerCamera = null)
        {
            _gameManager = gameManager;
            _runnerCamera = runnerCamera;

            if (_runnerCamera != null)
            {
                _runnerCamera.SetRiverMode(Phase == PlayerPhase.RiverLane);
            }
        }

        public void SetGameplayActive(bool active)
        {
            GameplayActive = active;
        }

        private void Update()
        {
            UpdateSpriteFlash();

            if (!GameplayActive || State != RunState.Playing || Time.timeScale == 0f)
            {
                return;
            }

            switch (Phase)
            {
                case PlayerPhase.LeafSteer:
                    HandleLeafMovement();
                    break;
                case PlayerPhase.SoilCutaway:
                    break;
                case PlayerPhase.ChuteAuto:
                    UpdateChuteTransition();
                    break;
                case PlayerPhase.RiverLane:
                    HandleLaneInput();
                    MovePlayerInRiver();
                    break;
            }
        }

        private void HandleLeafMovement()
        {
            Vector2 input = Vector2.zero;
            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.isPressed || kb.leftArrowKey.isPressed) input.x -= 1f;
                if (kb.dKey.isPressed || kb.rightArrowKey.isPressed) input.x += 1f;
                if (kb.wKey.isPressed || kb.upArrowKey.isPressed) input.y += 1f;
                if (kb.sKey.isPressed || kb.downArrowKey.isPressed) input.y -= 1f;
            }
            else
            {
                if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) input.x -= 1f;
                if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) input.x += 1f;
                if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) input.y += 1f;
                if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) input.y -= 1f;
            }

            // Optional mouse drag support on the leaf
            Mouse mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.isPressed && Camera.main != null)
            {
                Vector3 worldMouse = Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());
                Vector2 toMouse = new Vector2(worldMouse.x - transform.position.x, worldMouse.y - transform.position.y);
                if (toMouse.sqrMagnitude > 0.04f)
                {
                    input = toMouse.normalized;
                }
            }

            if (input.sqrMagnitude > 1f)
            {
                input.Normalize();
            }

            float speed = config != null ? config.leafMoveSpeed : 4.5f;
            float gravPull = config != null ? config.leafGravityPull : 0.65f;
            float sign = config != null ? config.downhillSign : downhillSign;
            Vector2 center = config != null ? config.leafCenter : new Vector2(0f, 14f);
            Vector2 halfSize = config != null ? config.leafBoundsHalfSize : new Vector2(2.3f, 1.7f);

            Vector3 pos = transform.position;
            pos.x = Mathf.Clamp(pos.x + input.x * speed * Time.deltaTime, center.x - halfSize.x, center.x + halfSize.x);
            pos.y = Mathf.Clamp(pos.y + (input.y * speed + sign * gravPull) * Time.deltaTime, center.y - halfSize.y, center.y + halfSize.y);
            transform.position = pos;
        }

        public void CollectLeafDroplet(float flowBonus)
        {
            if (Phase != PlayerPhase.LeafSteer || State != RunState.Playing)
            {
                return;
            }

            LeafDropletsCollected++;
            AddFlow(flowBonus);

            float t = Mathf.Clamp01((float)LeafDropletsCollected / Mathf.Max(1, DropletsToSpill));
            transform.localScale = Vector3.Lerp(_baseScale * 0.65f, _baseScale, t);

            if (LeafDropletsCollected >= DropletsToSpill)
            {
                if (_gameManager != null && _gameManager.HasSoilCutaway)
                {
                    BeginSoilCutaway();
                }
                else
                {
                    BeginChuteTransition();
                }
            }
        }

        public void BeginSoilCutaway()
        {
            if (Phase != PlayerPhase.LeafSteer)
            {
                return;
            }

            Phase = PlayerPhase.SoilCutaway;
            transform.localScale = _baseScale;
            _gameManager?.OnLeafSpilledIntoSoil();
        }

        public void CompleteSoilCutawayToRiver()
        {
            Phase = PlayerPhase.RiverLane;
            CurrentLane = 1;
            _targetX = LaneToX(CurrentLane);
            transform.position = new Vector3(_targetX, 0f, transform.position.z);
            transform.localScale = _baseScale;

            if (spriteAnimator != null && streamFrames != null && streamFrames.Length > 0)
            {
                spriteAnimator.SetFrames(streamFrames, 10f, true);
            }
            if (riverTrail != null)
            {
                riverTrail.Clear();
                riverTrail.emitting = true;
            }
            if (fullChannelTrail != null)
            {
                fullChannelTrail.transform.position = new Vector3(0f, 0f, transform.position.z + 0.15f);
                fullChannelTrail.Clear();
                fullChannelTrail.emitting = true;
            }

            _runnerCamera?.SetRiverMode(true);
            _gameManager?.OnEnteredRiver();
        }

        public void BeginChuteTransition()
        {
            if (Phase != PlayerPhase.LeafSteer)
            {
                return;
            }

            Phase = PlayerPhase.ChuteAuto;
            _chuteTimer = 0f;
            _chuteStartPos = transform.position;
            transform.localScale = _baseScale;

            if (riverTrail != null)
            {
                riverTrail.Clear();
                riverTrail.emitting = true;
            }
            if (fullChannelTrail != null)
            {
                fullChannelTrail.transform.position = new Vector3(0f, 0f, transform.position.z + 0.15f);
                fullChannelTrail.Clear();
                fullChannelTrail.emitting = true;
            }

            if (spriteAnimator != null && streamFrames != null && streamFrames.Length > 0)
            {
                spriteAnimator.SetFrames(streamFrames, 10f, true);
            }

            _runnerCamera?.SetRiverMode(true);
            _gameManager?.OnEnteredChute();
        }

        private void UpdateChuteTransition()
        {
            float duration = config != null ? config.chuteDuration : 0.85f;
            _chuteTimer += Time.deltaTime;
            float t = Mathf.Clamp01(_chuteTimer / Mathf.Max(0.05f, duration));
            float eased = Mathf.SmoothStep(0f, 1f, t);

            Vector3 targetPos = new Vector3(0f, 0f, _chuteStartPos.z);
            transform.position = Vector3.Lerp(_chuteStartPos, targetPos, eased);

            if (t >= 1f)
            {
                Phase = PlayerPhase.RiverLane;
                CurrentLane = 1;
                _targetX = LaneToX(CurrentLane);
                _gameManager?.OnEnteredRiver();
            }
        }

        private void HandleLaneInput()
        {
            int delta = 0;

            Keyboard kb = Keyboard.current;
            if (kb != null)
            {
                if (kb.aKey.wasPressedThisFrame || kb.leftArrowKey.wasPressedThisFrame)
                {
                    delta -= 1;
                }
                if (kb.dKey.wasPressedThisFrame || kb.rightArrowKey.wasPressedThisFrame)
                {
                    delta += 1;
                }
            }
            else
            {
                if (Input.GetKeyDown(KeyCode.A) || Input.GetKeyDown(KeyCode.LeftArrow))
                {
                    delta -= 1;
                }
                if (Input.GetKeyDown(KeyCode.D) || Input.GetKeyDown(KeyCode.RightArrow))
                {
                    delta += 1;
                }
            }

            if (delta != 0)
            {
                SwitchLane(CurrentLane + delta);
                return;
            }

            // Touch swipe support (one lane change per horizontal swipe)
            Touchscreen ts = Touchscreen.current;
            if (ts != null)
            {
                var touch = ts.primaryTouch;
                if (touch.press.wasPressedThisFrame)
                {
                    _touchStartPos = touch.position.ReadValue();
                    _touchSwipeHandled = false;
                }
                else if (touch.press.isPressed && !_touchSwipeHandled)
                {
                    float dx = touch.position.ReadValue().x - _touchStartPos.x;
                    float threshold = config != null ? config.touchSwipeThresholdPx : touchSwipeThresholdPx;
                    if (Mathf.Abs(dx) >= threshold)
                    {
                        _touchSwipeHandled = true;
                        SwitchLane(CurrentLane + (dx > 0f ? 1 : -1));
                    }
                }
            }
        }

        public void SwitchLane(int newLane)
        {
            CurrentLane = Mathf.Clamp(newLane, 0, 2);
            _targetX = LaneToX(CurrentLane);
        }

        private float LaneToX(int laneIndex)
        {
            float width = config != null ? config.laneWidth : laneWidth;
            return (laneIndex - 1) * width;
        }

        private void MovePlayerInRiver()
        {
            float switchSpeed = config != null ? config.laneSwitchSpeed : laneSwitchSpeed;
            float maxSpeed = config != null ? config.forwardSpeed : forwardSpeed;
            float startSpeed = config != null ? config.startForwardSpeed : 4.0f;
            float oceanY = config != null ? config.oceanY : -320f;
            float sign = config != null ? config.downhillSign : downhillSign;

            // Gradually accelerate from a calm start in the forest to full speed downstream
            float progress = Mathf.Abs(oceanY) > 1f ? Mathf.Clamp01(transform.position.y / oceanY) : 0f;
            float currentSpeed = Mathf.Lerp(startSpeed, maxSpeed, Mathf.SmoothStep(0f, 1f, progress));

            Vector3 pos = transform.position;
            float dx = _targetX - pos.x;
            pos.x = Mathf.MoveTowards(pos.x, _targetX, switchSpeed * Time.deltaTime);
            pos.y += sign * currentSpeed * Time.deltaTime;
            transform.position = pos;

            // Gentle banking tilt while switching lanes (Hero_Raindrop has rounded head down, pointed tail up)
            float targetTilt = Mathf.Clamp(dx * -10f, -18f, 18f);
            float nextZ = Mathf.LerpAngle(transform.eulerAngles.z, targetTilt, 12f * Time.deltaTime);
            transform.rotation = Quaternion.Euler(0f, 0f, nextZ);

            if (fullChannelTrail != null)
            {
                // Keep the expanding river surge centered on x=0 while trailing downhill behind the player
                fullChannelTrail.transform.position = new Vector3(0f, pos.y, pos.z + 0.15f);
            }
        }

        public void FlashTint(Color color, float duration = 0.22f)
        {
            _flashColor = color;
            _flashDuration = Mathf.Max(0.05f, duration);
            _flashTimer = _flashDuration;
        }

        private void UpdateSpriteFlash()
        {
            if (_spriteRenderer == null)
            {
                return;
            }

            if (_flashTimer > 0f)
            {
                _flashTimer -= Time.unscaledDeltaTime;
                float t = Mathf.Clamp01(_flashTimer / _flashDuration);
                _spriteRenderer.color = Color.Lerp(_baseSpriteColor, _flashColor, t);
                return;
            }

            // #2: Below 25% Flow in river phase, gently pulse the droplet warning tint
            float ratio = MaxFlow > 0f ? Mathf.Clamp01(CurrentFlow / MaxFlow) : 0f;
            if (Phase == PlayerPhase.RiverLane && State == RunState.Playing && ratio < 0.25f)
            {
                float pulse = 0.5f + 0.5f * Mathf.Sin(Time.time * 7f);
                _spriteRenderer.color = Color.Lerp(_baseSpriteColor, new Color(1f, 0.42f, 0.34f, 1f), pulse * 0.72f);
            }
            else
            {
                _spriteRenderer.color = _baseSpriteColor;
            }
        }

        public void AddFlow(float amount)
        {
            if (State != RunState.Playing || amount <= 0f)
            {
                return;
            }

            CurrentFlow = Mathf.Clamp(CurrentFlow + amount, 0f, MaxFlow);
            UpdateTrailWidth();
            _gameManager?.RefreshHud();
        }

        public void DrainFlow(float amount, bool isHazardHit = false)
        {
            if (State != RunState.Playing || amount <= 0f)
            {
                return;
            }

            CurrentFlow = Mathf.Max(0f, CurrentFlow - amount);
            UpdateTrailWidth();
            _gameManager?.RefreshHud();

            if (isHazardHit)
            {
                _runnerCamera?.TriggerShake();
                _gameManager?.NotifyHazardHit(transform.position);
            }

            if (CurrentFlow <= 0f)
            {
                TriggerOutOfFlow();
            }
        }

        public void StoreFlow(float amount)
        {
            if (State != RunState.Playing || amount <= 0f)
            {
                return;
            }

            StoredFlow += amount;
            _gameManager?.RefreshHud();
        }

        public float ConsumeAllStoredFlow()
        {
            float amount = StoredFlow;
            StoredFlow = 0f;
            _gameManager?.RefreshHud();
            return amount;
        }

        public void TriggerWin()
        {
            if (State != RunState.Playing || CurrentFlow <= 0f)
            {
                return;
            }

            State = RunState.Won;
            _gameManager?.OnPlayerWon();
        }

        private void TriggerOutOfFlow()
        {
            State = RunState.OutOfFlow;
            if (riverTrail != null)
            {
                riverTrail.emitting = false;
            }
            if (fullChannelTrail != null)
            {
                fullChannelTrail.emitting = false;
            }
            _gameManager?.OnOutOfFlow(transform.position);
        }

        private void UpdateTrailWidth()
        {
            float ratio = MaxFlow > 0f ? Mathf.Clamp01(CurrentFlow / MaxFlow) : 0f;

            if (riverTrail != null)
            {
                float minW = config != null ? config.minTrailWidth : minTrailWidth;
                float maxW = config != null ? config.maxTrailWidth : maxTrailWidth;
                riverTrail.widthMultiplier = Mathf.Lerp(minW, maxW, ratio);
            }

            if (fullChannelTrail != null)
            {
                float cMin = config != null ? config.fullChannelMinWidth : 0.8f;
                float cMax = config != null ? config.fullChannelMaxWidth : 6.5f;
                // Smoothly spread across all 3 lanes as Flow approaches MaxFlow
                fullChannelTrail.widthMultiplier = Mathf.Lerp(cMin, cMax, ratio);
            }

            // #2: Visually grow/shrink the Hero Raindrop itself in RiverLane phase so volume is felt immediately
            if (Phase == PlayerPhase.RiverLane)
            {
                float dropScale = Mathf.Lerp(0.66f, 1.34f, ratio);
                transform.localScale = _baseScale * dropScale;
            }
        }
    }
}
