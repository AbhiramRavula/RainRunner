using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.U2D;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.U2D;
using UnityEngine.UI;
using UnityEngine.Video;

namespace RainRunner.Editor
{
    public static class BuildRainRunnerArtScene
    {
        private const string ScenePath = "Assets/Scenes/RainRunnerMain.unity";
        private const string ConfigPath = "Assets/Settings/RainRunnerConfig.asset";
        private const string AtlasPath = "Assets/Art/Atlas/RainRunnerAtlas.spriteatlas";
        private const string VolumeProfilePath = "Assets/Settings/RainRunnerVolumeProfile.asset";
        private const string IntroVideoPath = "Assets/Videos/rainfall_intro.mp4";

        [MenuItem("RainRunner/Wire Phase 2 & 3 Art + Shell into Main")]
        public static void Build()
        {
            Dictionary<string, Sprite> sprites = LoadAllNamedSprites();
            RainRunnerConfig config = AssetDatabase.LoadAssetAtPath<RainRunnerConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<RainRunnerConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
            }
            config.downhillSign = -1f;
            config.cameraLookAheadY = -3.5f;
            config.leafCameraLookAheadY = -0.5f;
            config.leafCenter = new Vector2(0f, 14f);
            config.startingFlow = 55f;
            config.choiceRowY = -14f;
            config.dryStretchStartY = -24f;
            config.dryStretchEndY = -56f;
            config.bridgeY = -64f;
            EditorUtility.SetDirty(config);

            CreateSpriteAtlas();
            VolumeProfile volumeProfile = EnsureBloomVolumeProfile();
            VideoClip introClip = AssetDatabase.LoadAssetAtPath<VideoClip>(IntroVideoPath);

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Object.DestroyImmediate(root);
            }

            // Camera (URP Post-Processing enabled)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = config.riverCameraSize;
            cam.backgroundColor = new Color(0.11f, 0.16f, 0.22f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, config.cameraLookAheadY, -10f);
            camGo.AddComponent<AudioListener>();
            UniversalAdditionalCameraData camData = camGo.AddComponent<UniversalAdditionalCameraData>();
            camData.renderPostProcessing = true;
            RainRunnerCamera runnerCam = camGo.AddComponent<RainRunnerCamera>();

            // Falling rain streaks attached to camera so gravity is visible from top to bottom
            CreateFallingRainParticles(camGo.transform);

            // Global 2D Light + URP Bloom Volume
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1f;

            GameObject volGo = new GameObject("PostProcessVolume");
            Volume vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.sharedProfile = volumeProfile;

            // World Root
            GameObject world = new GameObject("RainRunnerWorld");

            Sprite miniDrop = GetSprite(sprites, "Pickup_TrickleDrop");

            // Continuous 3-Lane River
            GameObject river = new GameObject("RiverChannel");
            river.transform.SetParent(world.transform, false);

            Sprite wetTile = GetSprite(sprites, "Tile_RiverWet");
            Sprite dryTile = GetSprite(sprites, "Tile_RiverDry");
            Sprite bankL = GetSprite(sprites, "Tile_BankWall_Left");
            Sprite bankR = GetSprite(sprites, "Tile_BankWall_Right");
            Sprite reeds = GetSprite(sprites, "Prop_ReedsFlowers");
            Sprite bushes = GetSprite(sprites, "Prop_BankBushes");
            Sprite pebbles = GetSprite(sprites, "Prop_RiverPebbles");

            // Outer grassy riverbanks filling left & right screen edges
            Sprite dashSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Greybox/Square.png");
            CreateBox("LeftBankGround", river.transform, dashSprite,
                new Vector3(-11.3f, -38f, 0.05f), new Vector3(16f, 110f, 1f),
                new Color(0.19f, 0.33f, 0.17f, 1f), -1);
            CreateBox("RightBankGround", river.transform, dashSprite,
                new Vector3(11.3f, -38f, 0.05f), new Vector3(16f, 110f, 1f),
                new Color(0.19f, 0.33f, 0.17f, 1f), -1);

            // Tile wet river and bank walls from y = +8 (uphill) down to y = -82 (downstream)
            float tileStep = 5.0f;
            for (float y = 8f; y >= -82f; y -= tileStep)
            {
                CreateWorldSprite($"RiverWet_{y:F0}", river.transform, wetTile,
                    new Vector3(0f, y, 0f), 6.8f, Color.white, 0);

                GameObject bL = CreateWorldSprite($"BankL_{y:F0}", river.transform, bankL,
                    new Vector3(-4.1f, y, -0.05f), 5.2f, Color.white, 2);
                bL.transform.rotation = Quaternion.Euler(0f, 0f, -90f);

                GameObject bR = CreateWorldSprite($"BankR_{y:F0}", river.transform, bankR,
                    new Vector3(4.1f, y, -0.05f), 5.2f, Color.white, 2);
                bR.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
            }

            // Tile Dry Stretch over river from y = -24 down to -56
            for (float y = -26.5f; y >= -53.5f; y -= 5.0f)
            {
                CreateWorldSprite($"RiverDry_{y:F0}", river.transform, dryTile,
                    new Vector3(0f, y, -0.01f), 6.7f, Color.white, 1);
            }

            // Decorative bank reeds, bushes, and riverbed pebbles
            for (float y = 2f; y >= -76f; y -= 9f)
            {
                CreateWorldSprite($"ReedsL_{y:F0}", river.transform, reeds,
                    new Vector3(-3.65f, y, -0.1f), 1.6f, Color.white, 3);
                CreateWorldSprite($"BushesR_{y:F0}", river.transform, bushes,
                    new Vector3(3.7f, y - 3.5f, -0.1f), 1.7f, Color.white, 3);
                CreateWorldSprite($"Pebbles_{y:F0}", river.transform, pebbles,
                    new Vector3((Mathf.Abs(y) % 18f < 9f ? -1.4f : 1.5f), y - 1.5f, -0.02f), 1.1f, new Color(1f, 1f, 1f, 0.85f), 2);
            }

            // Dashed lane dividers
            GameObject dividers = new GameObject("DashedLaneDividers");
            dividers.transform.SetParent(river.transform, false);
            for (float y = 6f; y >= -82f; y -= 2.6f)
            {
                CreateBox($"DashL_{y:F0}", dividers.transform, dashSprite,
                    new Vector3(-1.1f, y, -0.02f), new Vector3(0.08f, 1.3f, 1f),
                    new Color(1f, 1f, 1f, 0.5f), 3);
                CreateBox($"DashR_{y:F0}", dividers.transform, dashSprite,
                    new Vector3(1.1f, y, -0.02f), new Vector3(0.08f, 1.3f, 1f),
                    new Color(1f, 1f, 1f, 0.5f), 3);
            }

            // Uphill Ananthagiri hillside source
            CreateWorldSprite("AnanthagiriSource", river.transform, GetSprite(sprites, "Prop_Ananthagiri_Source"),
                new Vector3(0f, 4.5f, -0.08f), 6.8f, Color.white, 3);

            // Visible right-bank seep inlet prop entering the dry stretch
            CreateWorldSprite("RightBankSeepChannel", river.transform, GetSprite(sprites, "Prop_SeepInlet"),
                new Vector3(3.15f, -29f, -0.08f), 2.4f, Color.white, 3);

            // Village crop field edge prop on left bank
            CreateWorldSprite("VillageCropField", river.transform, GetSprite(sprites, "Prop_CropFieldEdge"),
                new Vector3(-3.8f, -8f, -0.08f), 2.4f, Color.white, 3);

            // Hazards & Choice Row along the downhill Musi journey
            GameObject choiceRow = new GameObject("ChoiceRow");
            choiceRow.transform.SetParent(river.transform, false);

            // 1. Villages / Farmland: Fertilizer & pesticide runoff
            CreatePickup("FarmRunoff_Left", choiceRow.transform, GetSprite(sprites, "Hazard_FarmRunoff"),
                new Vector3(-config.laneWidth, -8f, -0.2f), 1.75f, Color.white,
                RiverPickup.PickupKind.DebrisHazard, 18f);

            // 2. Choice Row at Y = -14
            CreatePickup("ImmediateWater_Left", choiceRow.transform, GetSprite(sprites, "Pickup_WaterCluster"),
                new Vector3(-config.laneWidth, config.choiceRowY, -0.2f), 1.6f, Color.white,
                RiverPickup.PickupKind.ImmediateWater, config.immediateWaterGain);

            CreatePickup("DebrisHazard_Center", choiceRow.transform, GetSprite(sprites, "Hazard_LogDebris"),
                new Vector3(0f, config.choiceRowY, -0.2f), 1.85f, Color.white,
                RiverPickup.PickupKind.DebrisHazard, config.debrisDamage);

            CreatePickup("BankInlet_Right", choiceRow.transform, GetSprite(sprites, "Pickup_BankInlet"),
                new Vector3(config.laneWidth, config.choiceRowY, -0.2f), 1.6f, Color.white,
                RiverPickup.PickupKind.BankInlet, config.bankInletStore);

            // 3. Town / Peri-Urban: Open sewage, municipal waste, and boulder
            CreatePickup("SewageDrain_Left", choiceRow.transform, GetSprite(sprites, "Hazard_SewageDrain"),
                new Vector3(-config.laneWidth, -22f, -0.2f), 1.8f, Color.white,
                RiverPickup.PickupKind.DebrisHazard, 22f);

            CreatePickup("MunicipalWaste_Center", choiceRow.transform, GetSprite(sprites, "Hazard_MunicipalWaste"),
                new Vector3(0f, -34f, -0.2f), 1.8f, Color.white,
                RiverPickup.PickupKind.DebrisHazard, 20f);

            CreatePickup("BoulderHazard_Left", choiceRow.transform, GetSprite(sprites, "Hazard_Boulder"),
                new Vector3(-config.laneWidth, -40f, -0.2f), 1.55f, Color.white,
                RiverPickup.PickupKind.DebrisHazard, config.debrisDamage);

            // 4. Industrial / City: Toxic waste & land encroachment before the bridge
            CreatePickup("IndustrialToxic_Center", choiceRow.transform, GetSprite(sprites, "Hazard_IndustrialToxic"),
                new Vector3(0f, -48f, -0.2f), 1.85f, Color.white,
                RiverPickup.PickupKind.DebrisHazard, 30f);

            CreatePickup("LandEncroachment_Left", choiceRow.transform, GetSprite(sprites, "Hazard_LandEncroachment"),
                new Vector3(-config.laneWidth, -58f, -0.2f), 1.85f, Color.white,
                RiverPickup.PickupKind.DebrisHazard, 25f);

            // Bridge at Y = -64 (sortingOrder 8 > player 6)
            CreateWorldSprite("Bridge", river.transform, GetSprite(sprites, "Prop_Bridge"),
                new Vector3(0f, config.bridgeY, -0.6f), 10.4f, Color.white, 8);

            GameObject trickleContainer = new GameObject("TrickleContainer");
            trickleContainer.transform.SetParent(river.transform, false);

            // Dried-up failure marker (animated FX_DryRing)
            Sprite[] dryRingFrames = LoadFrames(sprites, "FX_DryRing", 4);
            GameObject driedMarker = CreateWorldSprite("DriedUpMarker", world.transform, dryRingFrames[0],
                Vector3.zero, 2.2f, Color.white, 4);
            SpriteFrameAnimator dryAnim = driedMarker.AddComponent<SpriteFrameAnimator>();
            dryAnim.SetFrames(dryRingFrames, 6f, true);
            driedMarker.SetActive(false);

            // Player with SpriteFrameAnimator + TrailRenderer
            Sprite[] leafDropFrames = LoadFrames(sprites, "Player_LeafDrop", 4);
            Sprite[] streamFrames = LoadFrames(sprites, "Player_Stream", 4);

            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 0f, -0.4f);
            float streamScale = FitScale(streamFrames[0], 1.65f);
            playerGo.transform.localScale = new Vector3(streamScale, streamScale, 1f);
            playerGo.transform.rotation = Quaternion.Euler(0f, 0f, 180f); // Point stream head downhill (-Y)

            SpriteRenderer playerSr = playerGo.AddComponent<SpriteRenderer>();
            playerSr.sprite = streamFrames[0];
            playerSr.sortingOrder = 6;

            SpriteFrameAnimator playerAnim = playerGo.AddComponent<SpriteFrameAnimator>();
            playerAnim.SetFrames(streamFrames, 10f, true);

            TrailRenderer trail = playerGo.AddComponent<TrailRenderer>();
            trail.time = 1.6f;
            trail.minVertexDistance = 0.12f;
            trail.sortingOrder = 4;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            trail.startColor = new Color(0.22f, 0.88f, 1f, 0.85f);
            trail.endColor = new Color(0.12f, 0.52f, 0.85f, 0f);

            Rigidbody2D playerRb = playerGo.AddComponent<Rigidbody2D>();
            playerRb.bodyType = RigidbodyType2D.Kinematic;
            playerRb.gravityScale = 0f;

            BoxCollider2D playerCol = playerGo.AddComponent<BoxCollider2D>();
            playerCol.size = new Vector2(0.85f, 0.85f);

            RainRunnerController controller = playerGo.AddComponent<RainRunnerController>();
            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("config").objectReferenceValue = config;
            ctrlSo.FindProperty("startInLeafPhase").boolValue = false;
            ctrlSo.FindProperty("riverTrail").objectReferenceValue = trail;
            ctrlSo.FindProperty("spriteAnimator").objectReferenceValue = playerAnim;
            SetSpriteArray(ctrlSo.FindProperty("leafDropFrames"), leafDropFrames);
            SetSpriteArray(ctrlSo.FindProperty("streamFrames"), streamFrames);
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            runnerCam.SetTarget(playerGo.transform);
            runnerCam.SetConfig(config);

            // Audio Manager
            GameObject audioGo = new GameObject("AudioManager");
            RainRunnerAudio audioMgr = audioGo.AddComponent<RainRunnerAudio>();

            // UI Canvas + Intro VideoPlayer + EventSystem
            BuildArtUI(
                sprites,
                introClip,
                out RainRunnerIntroPlayer introPlayer,
                out GameObject titlePanel,
                out Button playButton,
                out GameObject hudRoot,
                out Image flowFill,
                out Text flowValueText,
                out Text storedFlowText,
                out Text statusBannerText,
                out Button pauseButton,
                out Button muteButton,
                out Image muteButtonImage,
                out GameObject pausePanel,
                out Button resumeButton,
                out Button pauseRestartButton,
                out Button pauseHomeButton,
                out GameObject retryPanel,
                out Button retryButton,
                out Button retryHomeButton,
                out GameObject winPanel,
                out Text winDetailsText,
                out Button playAgainButton,
                out Button winHomeButton);

            // Game Manager
            GameObject gmGo = new GameObject("GameManager");
            RainRunnerGameManager gm = gmGo.AddComponent<RainRunnerGameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("config").objectReferenceValue = config;
            gmSo.FindProperty("player").objectReferenceValue = controller;
            gmSo.FindProperty("runnerCamera").objectReferenceValue = runnerCam;
            gmSo.FindProperty("audioManager").objectReferenceValue = audioMgr;
            gmSo.FindProperty("introPlayer").objectReferenceValue = introPlayer;
            gmSo.FindProperty("trickleContainer").objectReferenceValue = trickleContainer.transform;
            gmSo.FindProperty("driedUpMarker").objectReferenceValue = driedMarker;
            gmSo.FindProperty("trickleSprite").objectReferenceValue = miniDrop;
            SetSpriteArray(gmSo.FindProperty("splashFrames"), LoadFrames(sprites, "FX_Splash", 4));
            gmSo.FindProperty("soundOnSprite").objectReferenceValue = GetSprite(sprites, "UI_Icon_SoundOn");
            gmSo.FindProperty("soundOffSprite").objectReferenceValue = GetSprite(sprites, "UI_Icon_SoundOff");
            gmSo.FindProperty("hudRoot").objectReferenceValue = hudRoot;
            gmSo.FindProperty("flowFillImage").objectReferenceValue = flowFill;
            gmSo.FindProperty("flowValueText").objectReferenceValue = flowValueText;
            gmSo.FindProperty("storedFlowText").objectReferenceValue = storedFlowText;
            gmSo.FindProperty("statusBannerText").objectReferenceValue = statusBannerText;
            gmSo.FindProperty("pauseButton").objectReferenceValue = pauseButton;
            gmSo.FindProperty("muteButton").objectReferenceValue = muteButton;
            gmSo.FindProperty("muteButtonImage").objectReferenceValue = muteButtonImage;
            gmSo.FindProperty("titlePanel").objectReferenceValue = titlePanel;
            gmSo.FindProperty("playButton").objectReferenceValue = playButton;
            gmSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            gmSo.FindProperty("resumeButton").objectReferenceValue = resumeButton;
            gmSo.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartButton;
            gmSo.FindProperty("pauseHomeButton").objectReferenceValue = pauseHomeButton;
            gmSo.FindProperty("retryPanel").objectReferenceValue = retryPanel;
            gmSo.FindProperty("retryButton").objectReferenceValue = retryButton;
            gmSo.FindProperty("retryHomeButton").objectReferenceValue = retryHomeButton;
            gmSo.FindProperty("winPanel").objectReferenceValue = winPanel;
            gmSo.FindProperty("winDetailsText").objectReferenceValue = winDetailsText;
            gmSo.FindProperty("playAgainButton").objectReferenceValue = playAgainButton;
            gmSo.FindProperty("winHomeButton").objectReferenceValue = winHomeButton;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            SetMainSceneFirstInBuild(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"RainRunnerMain Phase 2 & 3 wired and saved to {ScenePath}");
        }

        private static void CreateFallingRainParticles(Transform parent)
        {
            GameObject rainGo = new GameObject("RainParticles");
            rainGo.transform.SetParent(parent, false);
            rainGo.transform.localPosition = new Vector3(0f, 8.5f, 5f);

            ParticleSystem ps = rainGo.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = 1.4f;
            main.startSpeed = 0f;
            main.startSize = 0.08f;
            main.startColor = new Color(0.65f, 0.9f, 1f, 0.45f);
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.maxParticles = 120;

            var emission = ps.emission;
            emission.rateOverTime = 45f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(26f, 1f, 1f);

            var velocity = ps.velocityOverLifetime;
            velocity.enabled = true;
            velocity.x = -1.2f;
            velocity.y = -13f;

            var renderer = rainGo.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Stretch;
            renderer.lengthScale = 4.5f;
            renderer.sortingOrder = 10;
            renderer.material = new Material(Shader.Find("Sprites/Default"));
        }

        private static Dictionary<string, Sprite> LoadAllNamedSprites()
        {
            Dictionary<string, Sprite> dict = new Dictionary<string, Sprite>();
            string[] guids = AssetDatabase.FindAssets("t:Texture2D", new[] { "Assets/Sprites" });
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                foreach (Object obj in AssetDatabase.LoadAllAssetsAtPath(path))
                {
                    if (obj is Sprite s && !dict.ContainsKey(s.name))
                    {
                        dict.Add(s.name, s);
                    }
                }
            }
            return dict;
        }

        private static Sprite GetSprite(Dictionary<string, Sprite> dict, string name)
        {
            if (dict.TryGetValue(name, out Sprite s)) return s;
            Debug.LogWarning($"Missing sprite '{name}' in Assets/Sprites");
            return null;
        }

        private static Sprite[] LoadFrames(Dictionary<string, Sprite> dict, string prefix, int count)
        {
            Sprite[] arr = new Sprite[count];
            for (int i = 0; i < count; i++)
            {
                arr[i] = GetSprite(dict, $"{prefix}_{i}");
            }
            return arr;
        }

        private static void SetSpriteArray(SerializedProperty prop, Sprite[] frames)
        {
            prop.arraySize = frames.Length;
            for (int i = 0; i < frames.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = frames[i];
            }
        }

        private static float FitScale(Sprite sprite, float targetWorldSize)
        {
            if (sprite == null) return targetWorldSize;
            float maxDim = Mathf.Max(sprite.bounds.size.x, sprite.bounds.size.y);
            return maxDim > 0.001f ? targetWorldSize / maxDim : targetWorldSize;
        }

        private static GameObject CreateWorldSprite(
            string name, Transform parent, Sprite sprite, Vector3 position, float targetWorldSize, Color color, int sortingOrder, Vector3? multiplier = null)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            float s = FitScale(sprite, targetWorldSize);
            Vector3 mult = multiplier ?? Vector3.one;
            go.transform.localScale = new Vector3(s * mult.x, s * mult.y, 1f);

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static GameObject CreateBox(
            string name, Transform parent, Sprite sprite, Vector3 position, Vector3 scale, Color color, int sortingOrder)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;
            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = sortingOrder;
            return go;
        }

        private static GameObject CreatePickup(
            string name, Transform parent, Sprite sprite, Vector3 position, float targetSize, Color color,
            RiverPickup.PickupKind kind, float amount)
        {
            GameObject go = CreateWorldSprite(name, parent, sprite, position, targetSize, color, 5);
            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            if (sprite != null)
            {
                col.radius = Mathf.Max(sprite.bounds.extents.x, sprite.bounds.extents.y) * 0.7f;
            }
            RiverPickup pickup = go.AddComponent<RiverPickup>();
            pickup.Configure(kind, amount);
            return go;
        }

        private static void BuildArtUI(
            Dictionary<string, Sprite> sprites,
            VideoClip introClip,
            out RainRunnerIntroPlayer introPlayer,
            out GameObject titlePanel,
            out Button playButton,
            out GameObject hudRoot,
            out Image flowFill,
            out Text flowValueText,
            out Text storedFlowText,
            out Text statusBannerText,
            out Button pauseButton,
            out Button muteButton,
            out Image muteButtonImage,
            out GameObject pausePanel,
            out Button resumeButton,
            out Button pauseRestartButton,
            out Button pauseHomeButton,
            out GameObject retryPanel,
            out Button retryButton,
            out Button retryHomeButton,
            out GameObject winPanel,
            out Text winDetailsText,
            out Button playAgainButton,
            out Button winHomeButton)
        {
            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

            GameObject canvasGo = new GameObject("HUDCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // --- HUD ROOT ---
            hudRoot = new GameObject("HUDRoot");
            RectTransform hudRt = hudRoot.AddComponent<RectTransform>();
            hudRt.SetParent(canvasGo.transform, false);
            hudRt.anchorMin = Vector2.zero;
            hudRt.anchorMax = Vector2.one;
            hudRt.offsetMin = Vector2.zero;
            hudRt.offsetMax = Vector2.zero;

            // Flow Meter (Top-Left)
            GameObject meterBg = CreateUiImage("FlowMeterBg", hudRoot.transform, GetSprite(sprites, "UI_FlowBar_Frame"), Color.white);
            RectTransform meterBgRt = meterBg.GetComponent<RectTransform>();
            meterBgRt.anchorMin = new Vector2(0f, 1f);
            meterBgRt.anchorMax = new Vector2(0f, 1f);
            meterBgRt.pivot = new Vector2(0f, 1f);
            meterBgRt.anchoredPosition = new Vector2(24f, -20f);
            meterBgRt.sizeDelta = new Vector2(320f, 44f);

            GameObject meterFillGo = CreateUiImage("FlowMeterFill", meterBg.transform, GetSprite(sprites, "UI_FlowBar_Fill"), new Color(0.2f, 0.82f, 1f, 1f));
            flowFill = meterFillGo.GetComponent<Image>();
            flowFill.type = Image.Type.Filled;
            flowFill.fillMethod = Image.FillMethod.Horizontal;
            flowFill.fillAmount = 0.4f;
            RectTransform fillRt = meterFillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(10f, 8f);
            fillRt.offsetMax = new Vector2(-10f, -8f);

            flowValueText = CreateUiText("FlowValueText", meterBg.transform, font, "FLOW: 40 / 100", 17, TextAnchor.MiddleCenter, Color.white);
            Stretch(flowValueText.GetComponent<RectTransform>());

            storedFlowText = CreateUiText("StoredFlowText", hudRoot.transform, font, "BANK STORED: 0", 17, TextAnchor.UpperLeft, new Color(0.98f, 0.85f, 0.35f, 1f));
            RectTransform storedRt = storedFlowText.GetComponent<RectTransform>();
            storedRt.anchorMin = new Vector2(0f, 1f);
            storedRt.anchorMax = new Vector2(0f, 1f);
            storedRt.pivot = new Vector2(0f, 1f);
            storedRt.anchoredPosition = new Vector2(28f, -68f);
            storedRt.sizeDelta = new Vector2(300f, 28f);

            // Top-Center Banner Pill
            GameObject bannerBg = CreateUiImage("StatusBannerBg", hudRoot.transform, GetSprite(sprites, "UI_Banner_Pill"), Color.white);
            RectTransform bannerBgRt = bannerBg.GetComponent<RectTransform>();
            bannerBgRt.anchorMin = new Vector2(0.5f, 1f);
            bannerBgRt.anchorMax = new Vector2(0.5f, 1f);
            bannerBgRt.pivot = new Vector2(0.5f, 1f);
            bannerBgRt.anchoredPosition = new Vector2(0f, -18f);
            bannerBgRt.sizeDelta = new Vector2(460f, 48f);

            statusBannerText = CreateUiText("StatusBannerText", bannerBg.transform, font, "REACH THE BRIDGE", 19, TextAnchor.MiddleCenter, Color.white);
            Stretch(statusBannerText.GetComponent<RectTransform>());

            // Top-Right Pause & Mute Buttons
            GameObject pauseBtnGo = CreateUiImage("PauseButton", hudRoot.transform, GetSprite(sprites, "UI_Icon_Pause"), Color.white);
            RectTransform pauseBtnRt = pauseBtnGo.GetComponent<RectTransform>();
            pauseBtnRt.anchorMin = new Vector2(1f, 1f);
            pauseBtnRt.anchorMax = new Vector2(1f, 1f);
            pauseBtnRt.pivot = new Vector2(1f, 1f);
            pauseBtnRt.anchoredPosition = new Vector2(-22f, -20f);
            pauseBtnRt.sizeDelta = new Vector2(52f, 52f);
            pauseButton = pauseBtnGo.AddComponent<Button>();

            GameObject muteBtnGo = CreateUiImage("MuteButton", hudRoot.transform, GetSprite(sprites, "UI_Icon_SoundOn"), Color.white);
            RectTransform muteBtnRt = muteBtnGo.GetComponent<RectTransform>();
            muteBtnRt.anchorMin = new Vector2(1f, 1f);
            muteBtnRt.anchorMax = new Vector2(1f, 1f);
            muteBtnRt.pivot = new Vector2(1f, 1f);
            muteBtnRt.anchoredPosition = new Vector2(-84f, -20f);
            muteBtnRt.sizeDelta = new Vector2(52f, 52f);
            muteButton = muteBtnGo.AddComponent<Button>();
            muteButtonImage = muteBtnGo.GetComponent<Image>();

            Text hintText = CreateUiText("ControlsHintText", hudRoot.transform, font, "A / D, Left / Right, or Swipe to switch lanes | Esc: Pause", 16, TextAnchor.LowerCenter, new Color(0.9f, 0.95f, 1f, 0.9f));
            RectTransform hintRt = hintText.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 14f);
            hintRt.sizeDelta = new Vector2(720f, 30f);

            // --- MODALS ---
            Sprite modalSprite = GetSprite(sprites, "UI_Modal_Frame");
            Sprite playBtnSprite = GetSprite(sprites, "UI_Btn_Play");
            Sprite retryBtnSprite = GetSprite(sprites, "UI_Btn_Retry");
            Sprite homeSprite = GetSprite(sprites, "UI_Icon_Home");

            pausePanel = CreateModalPanel("PausePanel", canvasGo.transform, modalSprite, playBtnSprite, homeSprite, font,
                "PAUSED", "Take a breather before continuing downstream.", "Resume",
                out _, out resumeButton, out pauseHomeButton);
            GameObject pRestartGo = CreateUiImage("RestartButton", pausePanel.transform, retryBtnSprite, Color.white);
            RectTransform pRestartRt = pRestartGo.GetComponent<RectTransform>();
            pRestartRt.anchorMin = new Vector2(0.5f, 0f);
            pRestartRt.anchorMax = new Vector2(0.5f, 0f);
            pRestartRt.pivot = new Vector2(0.5f, 0f);
            pRestartRt.anchoredPosition = new Vector2(90f, 26f);
            pRestartRt.sizeDelta = new Vector2(150f, 48f);
            pauseRestartButton = pRestartGo.AddComponent<Button>();
            Text pRestartTxt = CreateUiText("Label", pRestartGo.transform, font, "Restart", 20, TextAnchor.MiddleCenter, Color.white);
            Stretch(pRestartTxt.GetComponent<RectTransform>());
            RectTransform resumeRt = resumeButton.GetComponent<RectTransform>();
            resumeRt.anchoredPosition = new Vector2(-90f, 26f);
            resumeRt.sizeDelta = new Vector2(150f, 48f);
            pausePanel.SetActive(false);

            retryPanel = CreateModalPanel("RetryPanel", canvasGo.transform, modalSprite, retryBtnSprite, homeSprite, font,
                "OUT OF FLOW", "Your river ran dry before reaching the bridge.", "Retry",
                out _, out retryButton, out retryHomeButton);
            retryPanel.SetActive(false);

            winPanel = CreateModalPanel("WinPanel", canvasGo.transform, modalSprite, playBtnSprite, homeSprite, font,
                "BRIDGE REACHED!", "Passed under the bridge with Flow remaining!", "Play Again",
                out winDetailsText, out playAgainButton, out winHomeButton);
            winPanel.SetActive(false);

            // --- TITLE SCREEN ---
            titlePanel = CreateUiImage("TitlePanel", canvasGo.transform, GetSprite(sprites, "UI_Menu_Backdrop_0"), Color.white);
            Stretch(titlePanel.GetComponent<RectTransform>());

            GameObject logoGo = CreateUiImage("TitleLogo", titlePanel.transform, GetSprite(sprites, "UI_Title_Logo"), Color.white);
            logoGo.GetComponent<Image>().preserveAspect = true;
            RectTransform logoRt = logoGo.GetComponent<RectTransform>();
            logoRt.anchorMin = new Vector2(0.5f, 0.7f);
            logoRt.anchorMax = new Vector2(0.5f, 0.7f);
            logoRt.sizeDelta = new Vector2(560f, 220f);
            logoRt.localScale = Vector3.one;
            logoRt.localRotation = Quaternion.identity;

            GameObject playBtnGo = CreateUiImage("PlayButton", titlePanel.transform, playBtnSprite, Color.white);
            RectTransform playBtnRt = playBtnGo.GetComponent<RectTransform>();
            playBtnRt.anchorMin = new Vector2(0.5f, 0.25f);
            playBtnRt.anchorMax = new Vector2(0.5f, 0.25f);
            playBtnRt.sizeDelta = new Vector2(240f, 68f);
            playButton = playBtnGo.AddComponent<Button>();
            Text playTxt = CreateUiText("Label", playBtnGo.transform, font, "PLAY", 28, TextAnchor.MiddleCenter, Color.white);
            Stretch(playTxt.GetComponent<RectTransform>());

            // --- INTRO VIDEO CUTSCENE PANEL ---
            GameObject introPanel = CreateUiImage("IntroPanel", canvasGo.transform, null, Color.black);
            Stretch(introPanel.GetComponent<RectTransform>());
            Object.DestroyImmediate(introPanel.GetComponent<Image>());
            Image blackBg = introPanel.AddComponent<Image>();
            blackBg.color = Color.black;

            GameObject rawGo = new GameObject("VideoSurface");
            rawGo.transform.SetParent(introPanel.transform, false);
            RawImage rawImg = rawGo.AddComponent<RawImage>();
            Stretch(rawGo.GetComponent<RectTransform>());

            VideoPlayer vp = introPanel.AddComponent<VideoPlayer>();
            vp.playOnAwake = false;
            vp.clip = introClip;
            vp.isLooping = false;

            GameObject skipGo = CreateUiImage("SkipButton", introPanel.transform, playBtnSprite, new Color(1f, 1f, 1f, 0.9f));
            RectTransform skipRt = skipGo.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 0f);
            skipRt.anchorMax = new Vector2(1f, 0f);
            skipRt.pivot = new Vector2(1f, 0f);
            skipRt.anchoredPosition = new Vector2(-24f, 24f);
            skipRt.sizeDelta = new Vector2(140f, 46f);
            Button skipBtn = skipGo.AddComponent<Button>();
            Text skipTxt = CreateUiText("Label", skipGo.transform, font, "SKIP >>", 18, TextAnchor.MiddleCenter, Color.white);
            Stretch(skipTxt.GetComponent<RectTransform>());

            introPlayer = introPanel.AddComponent<RainRunnerIntroPlayer>();
            SerializedObject introSo = new SerializedObject(introPlayer);
            introSo.FindProperty("introPanel").objectReferenceValue = introPanel;
            introSo.FindProperty("videoSurface").objectReferenceValue = rawImg;
            introSo.FindProperty("videoPlayer").objectReferenceValue = vp;
            introSo.FindProperty("skipButton").objectReferenceValue = skipBtn;
            introSo.ApplyModifiedPropertiesWithoutUndo();
            introPanel.SetActive(false);
        }

        private static GameObject CreateModalPanel(
            string name, Transform parent, Sprite panelSprite, Sprite btnSprite, Sprite homeSprite, Font font,
            string title, string subtitle, string buttonLabel,
            out Text subtitleText, out Button button, out Button homeButton)
        {
            GameObject panel = CreateUiImage(name, parent, panelSprite, Color.white);
            RectTransform panelRt = panel.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(480f, 250f);

            Text titleTxt = CreateUiText("Title", panel.transform, font, title, 30, TextAnchor.MiddleCenter, Color.white);
            RectTransform titleRt = titleTxt.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -26f);
            titleRt.sizeDelta = new Vector2(420f, 44f);

            subtitleText = CreateUiText("Subtitle", panel.transform, font, subtitle, 18, TextAnchor.MiddleCenter, new Color(0.88f, 0.94f, 1f, 1f));
            RectTransform subRt = subtitleText.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.5f);
            subRt.anchorMax = new Vector2(0.5f, 0.5f);
            subRt.anchoredPosition = new Vector2(0f, 10f);
            subRt.sizeDelta = new Vector2(410f, 54f);

            GameObject btnGo = CreateUiImage("ActionButton", panel.transform, btnSprite, Color.white);
            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0f);
            btnRt.anchorMax = new Vector2(0.5f, 0f);
            btnRt.pivot = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(0f, 26f);
            btnRt.sizeDelta = new Vector2(180f, 48f);
            button = btnGo.AddComponent<Button>();
            Text btnText = CreateUiText("Label", btnGo.transform, font, buttonLabel, 21, TextAnchor.MiddleCenter, Color.white);
            Stretch(btnText.GetComponent<RectTransform>());

            GameObject homeGo = CreateUiImage("HomeButton", panel.transform, homeSprite, Color.white);
            RectTransform homeRt = homeGo.GetComponent<RectTransform>();
            homeRt.anchorMin = new Vector2(1f, 1f);
            homeRt.anchorMax = new Vector2(1f, 1f);
            homeRt.pivot = new Vector2(1f, 1f);
            homeRt.anchoredPosition = new Vector2(-16f, -16f);
            homeRt.sizeDelta = new Vector2(40f, 40f);
            homeButton = homeGo.AddComponent<Button>();

            return panel;
        }

        private static GameObject CreateUiImage(string name, Transform parent, Sprite sprite, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.sprite = sprite;
            img.color = color;
            return go;
        }

        private static Text CreateUiText(string name, Transform parent, Font font, string content, int fontSize, TextAnchor alignment, Color color)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.font = font;
            txt.text = content;
            txt.fontSize = fontSize;
            txt.alignment = alignment;
            txt.color = color;
            return txt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void CreateSpriteAtlas()
        {
            string dir = Path.GetDirectoryName(AtlasPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            SpriteAtlas atlas = AssetDatabase.LoadAssetAtPath<SpriteAtlas>(AtlasPath);
            if (atlas == null)
            {
                atlas = new SpriteAtlas();
                AssetDatabase.CreateAsset(atlas, AtlasPath);
            }

            Object spritesFolder = AssetDatabase.LoadAssetAtPath<Object>("Assets/Sprites");
            if (spritesFolder != null)
            {
                atlas.Add(new[] { spritesFolder });
            }
            EditorUtility.SetDirty(atlas);
        }

        private static VolumeProfile EnsureBloomVolumeProfile()
        {
            VolumeProfile profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }

            if (!profile.TryGet(out Bloom bloom))
            {
                bloom = profile.Add<Bloom>(true);
            }
            bloom.active = true;
            bloom.intensity.Override(0.35f);
            bloom.threshold.Override(0.85f);
            bloom.scatter.Override(0.6f);
            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void SetMainSceneFirstInBuild(string scenePath)
        {
            List<EditorBuildSettingsScene> list = new List<EditorBuildSettingsScene>
            {
                new EditorBuildSettingsScene(scenePath, true)
            };
            foreach (EditorBuildSettingsScene s in EditorBuildSettings.scenes)
            {
                if (s.path != scenePath)
                {
                    list.Add(s);
                }
            }
            EditorBuildSettings.scenes = list.ToArray();
        }
    }
}
