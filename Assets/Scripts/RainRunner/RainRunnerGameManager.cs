using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RainRunner
{
    /// <summary>
    /// Coordinates the Rain Runner run:
    /// - Leaf -> Chute -> River HUD prompts.
    /// - Dry Stretch drain and right-lane trickle release.
    /// - Pause toggle (Esc / Pause button).
    /// - Bridge win check (Flow > 0) and readable OutOfFlow marker + Retry.
    /// </summary>
    public class RainRunnerGameManager : MonoBehaviour
    {
        public static RainRunnerGameManager Instance { get; private set; }
        private static bool s_SkipTitleOnReload;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void ResetStaticState()
        {
            s_SkipTitleOnReload = false;
        }

        [Header("Configuration (Optional)")]
        [SerializeField] private RainRunnerConfig config;

        [Header("References")]
        [SerializeField] private RainRunnerController player;
        [SerializeField] private RainRunnerCamera runnerCamera;
        [SerializeField] private RainRunnerAudio audioManager;
        [SerializeField] private RainRunnerIntroPlayer introPlayer;
        [SerializeField] private SoilCutawayController soilCutaway;
        [SerializeField] private EpilogueController epilogueController;
        [SerializeField] private Transform trickleContainer;
        [SerializeField] private GameObject driedUpMarker;

        [Header("Visual FX & Sprites (Optional)")]
        [SerializeField] private Sprite trickleSprite;
        [SerializeField] private Sprite[] splashFrames;
        [SerializeField] private Sprite soundOnSprite;
        [SerializeField] private Sprite soundOffSprite;

        [Header("Fallback Track Layout (Downhill Y Positions)")]
        [SerializeField] private float dryStretchStartY = -24f;
        [SerializeField] private float dryStretchEndY = -56f;
        [SerializeField] private float bridgeY = -64f;
        [SerializeField] private float oceanY = -96f;
        [SerializeField] private bool winAtBridge;
        [SerializeField] private float rightLaneX = 2.2f;

        [Header("Fallback Dry Stretch & Trickle")]
        [SerializeField] private float dryStretchDrainPerSecond = 16f;
        [SerializeField] private int trickleDropletCount = 4;

        [Header("HUD")]
        [SerializeField] private GameObject hudRoot;
        [SerializeField] private Image flowFillImage;
        [SerializeField] private Text flowValueText;
        [SerializeField] private Text storedFlowText;
        [SerializeField] private Text statusBannerText;
        [SerializeField] private GameObject reactionToastPanel;
        [SerializeField] private Text reactionToastText;
        [SerializeField] private RectTransform journeyMarker;
        [SerializeField] private float journeyTrackHeight = 200f;
        [SerializeField] private Button pauseButton;
        [SerializeField] private Button muteButton;
        [SerializeField] private Image muteButtonImage;
        [SerializeField] private Button titleMuteButton;
        [SerializeField] private Image titleMuteButtonImage;
        [SerializeField] private Button pauseMuteButton;
        [SerializeField] private Image pauseMuteButtonImage;

        [Header("Title, End & Pause Panels")]
        [SerializeField] private GameObject titlePanel;
        [SerializeField] private Button playButton;
        [SerializeField] private GameObject pausePanel;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button pauseRestartButton;
        [SerializeField] private Button pauseHomeButton;
        [SerializeField] private GameObject retryPanel;
        [SerializeField] private Button retryButton;
        [SerializeField] private Button retryHomeButton;
        [SerializeField] private GameObject winPanel;
        [SerializeField] private Text winDetailsText;
        [SerializeField] private Button playAgainButton;
        [SerializeField] private Button winHomeButton;

        private bool _trickleReleased;
        private bool _bridgeCrossed;
        private bool _isPaused;
        private int _waterPickupsCollected;
        private int _hazardsHit;
        private int _totalHazardsInScene;
        private float _reactionToastTimer;
        private Sprite _dropletSprite;
        private GameObject _swipeHintGo;
        private float _swipeHintTimer;
        private int _initialLane;
        private const string BestFlowPrefKey = "RainRunner_BestFlow";

        private static readonly System.Collections.Generic.Dictionary<string, string> ReactionTexts =
            new System.Collections.Generic.Dictionary<string, string>
            {
                { "water_cluster", "Small streams build a river!" },
                { "trickle_drop", "Every single drop counts!" },
                { "bank_inlet", "Trees hold the banks steady!" },
                { "log_debris", "Debris chokes the current." },
                { "boulder", "Steer around river rocks." },
                { "silt_bar", "Silt makes rivers shallow." },
                { "eroded_bank", "Trees hold banks together!" },
                { "farm_runoff", "Too much fertilizer harms water." },
                { "sewage_drain", "Stop untreated sewage!" },
                { "municipal_waste", "Keep trash out of rivers!" },
                { "industrial_toxic", "No toxic waste in rivers!" },
                { "land_encroachment", "Rivers need room to flow!" },
            };

        public bool HasSoilCutaway => soilCutaway != null;
        public bool BridgeCrossed => _bridgeCrossed;

        private float DryStartY => config != null ? config.dryStretchStartY : dryStretchStartY;
        private float DryEndY => config != null ? config.dryStretchEndY : dryStretchEndY;
        private float BridgeY => config != null ? config.bridgeY : bridgeY;
        private float OceanY => config != null ? config.oceanY : oceanY;
        private float RightLaneX => config != null ? config.laneWidth : rightLaneX;
        private float DrainRate => config != null ? config.dryStretchDrainPerSecond : dryStretchDrainPerSecond;
        private int TrickleCount => config != null ? config.trickleDropletCount : trickleDropletCount;

        private void Awake()
        {
            Instance = this;
            Time.timeScale = 1f;

            if (runnerCamera != null && config != null)
            {
                runnerCamera.SetConfig(config);
            }

            if (player != null)
            {
                player.Initialize(this, runnerCamera);
            }

            if (playButton != null) playButton.onClick.AddListener(OnPlayClicked);
            if (retryButton != null) retryButton.onClick.AddListener(ResetScene);
            if (playAgainButton != null) playAgainButton.onClick.AddListener(ResetScene);
            if (pauseButton != null) pauseButton.onClick.AddListener(TogglePause);
            if (resumeButton != null) resumeButton.onClick.AddListener(TogglePause);
            if (pauseRestartButton != null) pauseRestartButton.onClick.AddListener(ResetScene);
            if (pauseHomeButton != null) pauseHomeButton.onClick.AddListener(ReturnToTitle);
            if (retryHomeButton != null) retryHomeButton.onClick.AddListener(ReturnToTitle);
            if (winHomeButton != null) winHomeButton.onClick.AddListener(ReturnToTitle);
            if (muteButton != null) muteButton.onClick.AddListener(OnMuteClicked);
            if (titleMuteButton != null) titleMuteButton.onClick.AddListener(OnMuteClicked);
            if (pauseMuteButton != null) pauseMuteButton.onClick.AddListener(OnMuteClicked);

            if (retryPanel != null) retryPanel.SetActive(false);
            if (winPanel != null) winPanel.SetActive(false);
            if (pausePanel != null) pausePanel.SetActive(false);
            if (driedUpMarker != null) driedUpMarker.SetActive(false);
            if (reactionToastPanel != null) reactionToastPanel.SetActive(false);

            // Count hazards placed in the scene for end-of-run "Hazards Dodged" stat
            foreach (RiverPickup rp in FindObjectsByType<RiverPickup>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
            {
                if (rp != null && rp.name.Contains("Debris") || rp.name.Contains("Runoff") || rp.name.Contains("Sewage") ||
                    rp.name.Contains("Waste") || rp.name.Contains("Toxic") || rp.name.Contains("Encroach") ||
                    rp.name.Contains("Boulder") || rp.name.Contains("Silt") || rp.name.Contains("Eroded"))
                {
                    _totalHazardsInScene++;
                }
            }
        }

        private void Start()
        {
            if (runnerCamera != null && player != null)
            {
                runnerCamera.SetRiverMode(player.Phase == RainRunnerController.PlayerPhase.RiverLane);
            }

            RefreshHud();
            UpdateMuteIcon();
            BuildJourneyMilestones();
            CreateSwipeHint();

            if (titlePanel != null && !s_SkipTitleOnReload)
            {
                titlePanel.SetActive(true);
                if (hudRoot != null) hudRoot.SetActive(false);
                if (player != null) player.SetGameplayActive(false);
            }
            else
            {
                s_SkipTitleOnReload = false;
                BeginGameplay();
            }
        }

        private void OnPlayClicked()
        {
            if (titlePanel != null) titlePanel.SetActive(false);

            if (introPlayer != null)
            {
                audioManager?.StopMusic();
                audioManager?.PlayIntroNarration();
                introPlayer.PlayIntro(BeginGameplay, audioManager);
            }
            else
            {
                BeginGameplay();
            }
        }

        private void BeginGameplay()
        {
            if (titlePanel != null) titlePanel.SetActive(false);
            if (hudRoot != null) hudRoot.SetActive(true);
            if (player != null) player.SetGameplayActive(true);
            audioManager?.StopNarration();
            audioManager?.StartMusic();
            audioManager?.SetMusicPausedDuck(false);
            audioManager?.StartAmbience();
            UpdatePhaseBanner();

            if (reactionToastPanel != null && reactionToastText != null)
            {
                reactionToastText.text = "GOAL: REACH THE SEA WITH FLOW > 0!";
                reactionToastText.color = new Color(0.55f, 0.96f, 1f, 1f);
                reactionToastPanel.SetActive(true);
                _reactionToastTimer = 3.5f;
            }
        }

        private void OnMuteClicked()
        {
            if (audioManager == null) return;
            audioManager.ToggleMute();
            UpdateMuteIcon();
        }

        private void UpdateMuteIcon()
        {
            if (audioManager == null) return;
            Sprite target = audioManager.IsMuted ? soundOffSprite : soundOnSprite;
            if (target == null) return;
            if (muteButtonImage != null) muteButtonImage.sprite = target;
            if (titleMuteButtonImage != null) titleMuteButtonImage.sprite = target;
            if (pauseMuteButtonImage != null) pauseMuteButtonImage.sprite = target;
        }

        public void NotifyPickupCollected(Vector3 position, bool isBankInlet)
        {
            _waterPickupsCollected++;
            if (isBankInlet) audioManager?.PlayInlet();
            else audioManager?.PlayPickup();

            SpawnSplash(position);
        }

        public void NotifyReaction(string key, bool isHazard, bool isBankInlet)
        {
            if (reactionToastPanel != null && reactionToastText != null && ReactionTexts.TryGetValue(key, out string msg))
            {
                reactionToastText.text = msg;
                reactionToastText.color = isHazard
                    ? new Color(1f, 0.55f, 0.48f, 1f)
                    : (isBankInlet ? new Color(0.55f, 1f, 0.65f, 1f) : new Color(0.55f, 0.94f, 1f, 1f));
                reactionToastPanel.SetActive(true);
                _reactionToastTimer = 2.4f;
            }

            audioManager?.PlayReaction(key);
        }

        public void NotifyHazardHit(Vector3 position)
        {
            _hazardsHit++;
            audioManager?.PlayHazard();
        }

        private void SpawnSplash(Vector3 position)
        {
            if (splashFrames == null || splashFrames.Length == 0) return;

            GameObject fx = new GameObject("FX_Splash");
            fx.transform.position = new Vector3(position.x, position.y, -0.5f);
            fx.transform.localScale = new Vector3(1.1f, 1.1f, 1f);
            SpriteRenderer sr = fx.AddComponent<SpriteRenderer>();
            sr.sortingOrder = 7;
            SpriteFrameAnimator anim = fx.AddComponent<SpriteFrameAnimator>();
            anim.SetFrames(splashFrames, 14f, shouldLoop: false, destroyWhenDone: true);
        }

        private void Update()
        {
            if (player == null)
            {
                return;
            }

            HandlePauseInput();

            if (!player.GameplayActive || _isPaused || player.State != RainRunnerController.RunState.Playing)
            {
                return;
            }

            if (player.Phase != RainRunnerController.PlayerPhase.RiverLane)
            {
                UpdatePhaseBanner();
                return;
            }

            if (_swipeHintGo != null && _swipeHintGo.activeSelf)
            {
                _swipeHintTimer += Time.deltaTime;
                if (player.CurrentLane != _initialLane || _swipeHintTimer > 4.5f)
                {
                    _swipeHintGo.SetActive(false);
                }
            }

            if (_reactionToastTimer > 0f)
            {
                _reactionToastTimer -= Time.unscaledDeltaTime;
                if (_reactionToastTimer <= 0f && reactionToastPanel != null)
                {
                    reactionToastPanel.SetActive(false);
                }
            }

            float playerY = player.transform.position.y;
            if (journeyMarker != null && !winAtBridge)
            {
                float progress = Mathf.Clamp01(playerY / OceanY); // OceanY is negative (-320)
                journeyMarker.anchoredPosition = new Vector2(0f, -progress * journeyTrackHeight);
            }
            float minDryY = Mathf.Min(DryStartY, DryEndY);
            float maxDryY = Mathf.Max(DryStartY, DryEndY);
            bool inDryStretch = playerY >= minDryY && playerY <= maxDryY;
            bool beforeDryStretch = playerY > maxDryY;

            if (inDryStretch)
            {
                if (!_trickleReleased)
                {
                    _trickleReleased = true;
                    ReleaseStoredTrickle();
                    audioManager?.PlayDryStretchTip();
                }

                player.DrainFlow(DrainRate * Time.deltaTime);
            }

            if (statusBannerText != null && player.State == RainRunnerController.RunState.Playing)
            {
                if (winAtBridge)
                {
                    statusBannerText.text = inDryStretch
                        ? "DRY STRETCH — CATCH THE RIGHT TRICKLE!"
                        : (beforeDryStretch ? "REACH THE BRIDGE" : "HEAD FOR THE BRIDGE!");
                    statusBannerText.color = inDryStretch
                        ? new Color(0.95f, 0.55f, 0.25f, 1f)
                        : new Color(0.85f, 0.94f, 1f, 1f);
                }
                else if (inDryStretch)
                {
                    statusBannerText.text = "SUMMER DRY — CATCH TRICKLE!";
                    statusBannerText.color = new Color(0.95f, 0.55f, 0.25f, 1f);
                }
                else if (playerY > -50f)
                {
                    statusBannerText.text = "FOREST · MONSOON";
                    statusBannerText.color = new Color(0.75f, 0.96f, 0.8f, 1f);
                }
                else if (playerY > -105f)
                {
                    statusBannerText.text = "VILLAGES · AUTUMN";
                    statusBannerText.color = new Color(0.95f, 0.92f, 0.65f, 1f);
                }
                else if (playerY > -160f)
                {
                    statusBannerText.text = "TOWNS · WINTER";
                    statusBannerText.color = new Color(0.82f, 0.90f, 1.00f, 1f);
                }
                else if (!_bridgeCrossed)
                {
                    statusBannerText.text = "HYDERABAD · SUMMER BRIDGE";
                    statusBannerText.color = new Color(1.00f, 0.82f, 0.55f, 1f);
                }
                else if (playerY > -280f)
                {
                    statusBannerText.text = "GHATS · SPRING KRISHNA";
                    statusBannerText.color = new Color(0.55f, 0.95f, 0.78f, 1f);
                }
                else
                {
                    statusBannerText.text = "BAY OF BENGAL COAST";
                    statusBannerText.color = new Color(0.35f, 0.92f, 1f, 1f);
                }
            }

            if (playerY <= BridgeY && player.CurrentFlow > 0f)
            {
                if (winAtBridge)
                {
                    player.TriggerWin();
                }
                else if (!_bridgeCrossed)
                {
                    _bridgeCrossed = true;
                    audioManager?.PlayInlet();
                    audioManager?.PlayBridgeCrossed();
                }
            }

            if (!winAtBridge && playerY <= OceanY && player.CurrentFlow > 0f)
            {
                player.TriggerWin();
            }
        }

        private void HandlePauseInput()
        {
            if (!player.GameplayActive || player.State != RainRunnerController.RunState.Playing)
            {
                return;
            }

            bool escPressed = Keyboard.current != null
                ? Keyboard.current.escapeKey.wasPressedThisFrame
                : Input.GetKeyDown(KeyCode.Escape);

            if (escPressed)
            {
                TogglePause();
            }
        }

        public void TogglePause()
        {
            if (player == null || player.State != RainRunnerController.RunState.Playing)
            {
                return;
            }

            _isPaused = !_isPaused;
            Time.timeScale = _isPaused ? 0f : 1f;
            audioManager?.SetMusicPausedDuck(_isPaused);

            if (pausePanel != null)
            {
                pausePanel.SetActive(_isPaused);
            }
        }

        public void OnLeafSpilledIntoSoil()
        {
            UpdatePhaseBanner();
            if (soilCutaway != null)
            {
                soilCutaway.PlayCutaway(() =>
                {
                    if (player != null)
                    {
                        player.CompleteSoilCutawayToRiver();
                    }
                });
            }
        }

        public void OnEnteredChute()
        {
            UpdatePhaseBanner();
        }

        public void OnEnteredRiver()
        {
            UpdatePhaseBanner();
        }

        private void UpdatePhaseBanner()
        {
            if (statusBannerText == null || player == null || player.State != RainRunnerController.RunState.Playing)
            {
                return;
            }

            if (player.Phase == RainRunnerController.PlayerPhase.LeafSteer)
            {
                int remaining = Mathf.Max(0, player.DropletsToSpill - player.LeafDropletsCollected);
                statusBannerText.text = $"ABSORB {remaining} MORE DROPLETS ON THE LEAF";
                statusBannerText.color = new Color(0.75f, 0.96f, 1f, 1f);
            }
            else if (player.Phase == RainRunnerController.PlayerPhase.SoilCutaway)
            {
                statusBannerText.text = "SOIL & GROUNDWATER RECHARGE";
                statusBannerText.color = new Color(0.55f, 0.92f, 1f, 1f);
            }
            else if (player.Phase == RainRunnerController.PlayerPhase.ChuteAuto)
            {
                statusBannerText.text = "SPILLING INTO THE MUSI RIVER...";
                statusBannerText.color = new Color(0.55f, 0.92f, 1f, 1f);
            }
        }

        private void ReleaseStoredTrickle()
        {
            float stored = player.ConsumeAllStoredFlow();
            if (reactionToastPanel != null && reactionToastText != null)
            {
                reactionToastText.text = stored > 0f
                    ? "SAVED WATER RETURNING -> RIGHT LANE!"
                    : "DRY SEASON — DODGE HAZARDS TO SURVIVE!";
                reactionToastText.color = stored > 0f
                    ? new Color(0.55f, 1f, 0.68f, 1f)
                    : new Color(1f, 0.78f, 0.35f, 1f);
                reactionToastPanel.SetActive(true);
                _reactionToastTimer = 3.2f;
            }

            if (stored <= 0f || TrickleCount <= 0)
            {
                return;
            }

            float perDroplet = stored / TrickleCount;
            float span = DryEndY - DryStartY;
            float step = span / (TrickleCount + 1);

            if (trickleSprite != null)
            {
                _dropletSprite = trickleSprite;
            }
            else if (_dropletSprite == null)
            {
                _dropletSprite = CreateCircleSprite(64);
            }

            for (int i = 1; i <= TrickleCount; i++)
            {
                float dropletY = DryStartY + step * i;
                GameObject droplet = new GameObject($"TrickleDroplet_{i}");
                if (trickleContainer != null)
                {
                    droplet.transform.SetParent(trickleContainer, false);
                }

                droplet.transform.position = new Vector3(RightLaneX, dropletY, -0.2f);
                droplet.transform.localScale = new Vector3(0.75f, 0.75f, 1f);

                SpriteRenderer sr = droplet.AddComponent<SpriteRenderer>();
                sr.sprite = _dropletSprite;
                sr.color = new Color(0.25f, 0.85f, 1f, 1f);
                sr.sortingOrder = 5;

                CircleCollider2D col = droplet.AddComponent<CircleCollider2D>();
                col.isTrigger = true;
                col.radius = 0.5f;

                RiverPickup pickup = droplet.AddComponent<RiverPickup>();
                pickup.Configure(RiverPickup.PickupKind.TrickleDroplet, perDroplet);
            }
        }

        public void RefreshHud()
        {
            if (player == null)
            {
                return;
            }

            float ratio = player.MaxFlow > 0f ? Mathf.Clamp01(player.CurrentFlow / player.MaxFlow) : 0f;

            if (flowFillImage != null)
            {
                flowFillImage.fillAmount = ratio;
                if (ratio > 0.45f)
                {
                    flowFillImage.color = new Color(0.2f, 0.75f, 0.95f, 1f);
                }
                else if (ratio > 0.2f)
                {
                    flowFillImage.color = new Color(0.95f, 0.72f, 0.2f, 1f);
                }
                else
                {
                    flowFillImage.color = new Color(0.9f, 0.25f, 0.25f, 1f);
                }
            }

            if (flowValueText != null)
            {
                int pct = Mathf.RoundToInt(ratio * 100f);
                flowValueText.text = $"RIVER WATER: {pct}%";
            }

            if (storedFlowText != null)
            {
                storedFlowText.text = $"SAVED IN BANK: {Mathf.RoundToInt(player.StoredFlow)}";
            }
        }

        public void OnOutOfFlow()
        {
            OnOutOfFlow(player != null ? player.transform.position : Vector3.zero);
        }

        public void OnOutOfFlow(Vector3 dryPosition)
        {
            audioManager?.PlayDryUp();
            audioManager?.PlayRetryEncouragement();
            audioManager?.StopAmbience();
            RefreshHud();
            if (statusBannerText != null)
            {
                statusBannerText.text = "OUT OF FLOW";
                statusBannerText.color = new Color(0.95f, 0.3f, 0.3f, 1f);
            }

            if (driedUpMarker != null)
            {
                driedUpMarker.transform.position = new Vector3(dryPosition.x, dryPosition.y, -0.35f);
                driedUpMarker.SetActive(true);
            }

            if (retryPanel != null)
            {
                retryPanel.SetActive(true);
            }
        }

        public void OnPlayerWon()
        {
            audioManager?.PlayWin();
            audioManager?.PlayOutroNarration();
            audioManager?.StopAmbience();
            RefreshHud();
            if (statusBannerText != null)
            {
                statusBannerText.text = winAtBridge ? "BRIDGE REACHED!" : "BAY OF BENGAL REACHED!";
                statusBannerText.color = new Color(0.45f, 0.95f, 0.55f, 1f);
            }

            if (winDetailsText != null && player != null)
            {
                int flowLeft = Mathf.CeilToInt(player.CurrentFlow);
                int bestFlow = PlayerPrefs.GetInt(BestFlowPrefKey, 0);
                if (flowLeft > bestFlow)
                {
                    bestFlow = flowLeft;
                    PlayerPrefs.SetInt(BestFlowPrefKey, bestFlow);
                    PlayerPrefs.Save();
                }
                int dodged = Mathf.Max(0, _totalHazardsInScene - _hazardsHit);
                winDetailsText.text = winAtBridge
                    ? $"Flow: {flowLeft} (Best: {bestFlow})\nPickups: {_waterPickupsCollected}  |  Dodged: {dodged}"
                    : $"Flow: {flowLeft}  |  Best Flow: {bestFlow}\nWater Pickups: {_waterPickupsCollected}  |  Dodged: {dodged}";
            }

            if (winPanel != null)
            {
                winPanel.SetActive(true);
            }

            epilogueController?.PlayEpilogue();
        }

        public void ResetScene()
        {
            s_SkipTitleOnReload = true;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void ReturnToTitle()
        {
            s_SkipTitleOnReload = false;
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        private void BuildJourneyMilestones()
        {
            if (journeyMarker == null || journeyMarker.parent == null || winAtBridge || Mathf.Abs(OceanY) < 1f)
            {
                return;
            }

            Transform track = journeyMarker.parent;
            if (track.Find("MilestoneTicks") != null) return;

            GameObject holder = new GameObject("MilestoneTicks", typeof(RectTransform));
            holder.transform.SetParent(track, false);
            holder.transform.SetAsFirstSibling();
            RectTransform hrt = holder.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(1f, 1f);
            hrt.pivot = new Vector2(0.5f, 1f);
            hrt.anchoredPosition = Vector2.zero;
            hrt.sizeDelta = new Vector2(0f, journeyTrackHeight);

            (string label, float yPos, Color col)[] ticks =
            {
                ("Choice", -80f, new Color(0.55f, 1f, 0.65f, 0.95f)),
                ("Dry", -165f, new Color(1f, 0.72f, 0.32f, 0.95f)),
                ("Bridge", BridgeY, new Color(1f, 0.88f, 0.45f, 0.95f)),
                ("Sea", OceanY, new Color(0.35f, 0.92f, 1f, 0.95f)),
            };

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            foreach (var (label, yPos, col) in ticks)
            {
                float norm = Mathf.Clamp01(yPos / OceanY);
                GameObject tick = new GameObject($"Tick_{label}", typeof(RectTransform), typeof(Image));
                tick.transform.SetParent(holder.transform, false);
                RectTransform trt = tick.GetComponent<RectTransform>();
                trt.anchorMin = new Vector2(0.5f, 1f);
                trt.anchorMax = new Vector2(0.5f, 1f);
                trt.pivot = new Vector2(0.5f, 0.5f);
                trt.anchoredPosition = new Vector2(0f, -norm * journeyTrackHeight);
                trt.sizeDelta = new Vector2(20f, 3f);
                tick.GetComponent<Image>().color = col;

                GameObject lbl = new GameObject("LabelBg", typeof(RectTransform), typeof(Image));
                lbl.transform.SetParent(tick.transform, false);
                RectTransform lrt = lbl.GetComponent<RectTransform>();
                lrt.anchorMin = new Vector2(0f, 0.5f);
                lrt.anchorMax = new Vector2(0f, 0.5f);
                lrt.pivot = new Vector2(1f, 0.5f);
                lrt.anchoredPosition = new Vector2(-14f, 0f);
                lrt.sizeDelta = new Vector2(88f, 26f);
                Image lbg = lbl.GetComponent<Image>();
                lbg.color = new Color(0.03f, 0.09f, 0.16f, 0.78f);
                lbg.raycastTarget = false;

                GameObject txtGo = new GameObject("Label", typeof(RectTransform), typeof(Text));
                txtGo.transform.SetParent(lbl.transform, false);
                RectTransform trt2 = txtGo.GetComponent<RectTransform>();
                trt2.anchorMin = Vector2.zero;
                trt2.anchorMax = Vector2.one;
                trt2.sizeDelta = new Vector2(-8f, -2f);
                Text t = txtGo.GetComponent<Text>();
                t.font = font;
                t.text = label;
                t.fontSize = 19;
                t.fontStyle = FontStyle.Bold;
                t.alignment = TextAnchor.MiddleCenter;
                t.resizeTextForBestFit = true;
                t.resizeTextMinSize = 14;
                t.resizeTextMaxSize = 20;
                t.color = col;
                Shadow sh = txtGo.AddComponent<Shadow>();
                sh.effectColor = new Color(0f, 0f, 0f, 0.9f);
                sh.effectDistance = new Vector2(1f, -1f);
            }
        }

        private void CreateSwipeHint()
        {
            if (hudRoot == null || player == null) return;
            _initialLane = player.CurrentLane;

            _swipeHintGo = new GameObject("SwipeOnboardingHint", typeof(RectTransform), typeof(Image));
            _swipeHintGo.transform.SetParent(hudRoot.transform, false);
            RectTransform rt = _swipeHintGo.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.34f);
            rt.anchorMax = new Vector2(0.5f, 0.34f);
            rt.pivot = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = Vector2.zero;
            rt.sizeDelta = new Vector2(380f, 48f);
            Image bg = _swipeHintGo.GetComponent<Image>();
            bg.color = new Color(0.03f, 0.12f, 0.22f, 0.86f);
            bg.raycastTarget = false;

            GameObject txtGo = new GameObject("Text", typeof(RectTransform), typeof(Text));
            txtGo.transform.SetParent(_swipeHintGo.transform, false);
            RectTransform trt = txtGo.GetComponent<RectTransform>();
            trt.anchorMin = Vector2.zero;
            trt.anchorMax = Vector2.one;
            trt.sizeDelta = new Vector2(-16f, -4f);
            Text txt = txtGo.GetComponent<Text>();
            txt.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            txt.text = "<-  A / D  or  SWIPE TO STEER  ->";
            txt.fontSize = 18;
            txt.fontStyle = FontStyle.Bold;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.color = new Color(0.68f, 0.96f, 1f, 1f);
        }

        private static Sprite CreateCircleSprite(int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            tex.filterMode = FilterMode.Bilinear;
            float r = size * 0.5f;
            Vector2 center = new Vector2(r, r);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                    float alpha = Mathf.Clamp01(r - dist);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            return Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), size);
        }
    }
}
