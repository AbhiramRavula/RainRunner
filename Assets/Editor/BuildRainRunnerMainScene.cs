using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace RainRunner.Editor
{
    public static class BuildRainRunnerMainScene
    {
        private const string ScenePath = "Assets/Scenes/RainRunnerMain.unity";
        private const string ConfigPath = "Assets/Settings/RainRunnerConfig.asset";
        private const string SquareSpritePath = "Assets/Art/Greybox/Square.png";
        private const string CircleSpritePath = "Assets/Art/Greybox/Circle.png";

        [MenuItem("RainRunner/Build Main First Playable Scene")]
        public static void Build()
        {
            Sprite squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
            Sprite circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            if (squareSprite == null || circleSprite == null)
            {
                BuildRainRunnerScene.Build();
                squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
                circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
            }

            RainRunnerConfig config = EnsureConfigAsset();

            Scene scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                Object.DestroyImmediate(root);
            }

            // Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = config.leafCameraSize;
            cam.backgroundColor = new Color(0.11f, 0.16f, 0.22f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, config.leafCenter.y + 0.5f, -10f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            RainRunnerCamera runnerCam = camGo.AddComponent<RainRunnerCamera>();

            // Global 2D Light
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1f;

            // World Root
            GameObject world = new GameObject("RainRunnerWorld");

            // Leaf Opening Zone (centered at 0, -14)
            GameObject leafZone = new GameObject("LeafOpeningZone");
            leafZone.transform.SetParent(world.transform, false);

            CreateSpriteBox("StartingLeaf", leafZone.transform, circleSprite,
                new Vector3(config.leafCenter.x, config.leafCenter.y, 0.1f),
                new Vector3(6.2f, 4.6f, 1f),
                new Color(0.24f, 0.56f, 0.30f, 1f), 0);

            // Chute connecting Leaf (-11.7) to River Start (0)
            CreateSpriteBox("LeafChute", leafZone.transform, squareSprite,
                new Vector3(0f, -6.0f, 0.05f),
                new Vector3(1.5f, 12.2f, 1f),
                new Color(0.16f, 0.44f, 0.52f, 1f), 0);

            // 3 Mini-droplets on the leaf
            CreatePickup("LeafDroplet_1", leafZone.transform, circleSprite,
                new Vector3(-1.4f, -13.1f, -0.2f), new Vector3(0.55f, 0.55f, 1f),
                new Color(0.3f, 0.9f, 1f, 1f), RiverPickup.PickupKind.LeafDroplet, config.leafDropletFlowBonus);
            CreatePickup("LeafDroplet_2", leafZone.transform, circleSprite,
                new Vector3(1.5f, -13.4f, -0.2f), new Vector3(0.55f, 0.55f, 1f),
                new Color(0.3f, 0.9f, 1f, 1f), RiverPickup.PickupKind.LeafDroplet, config.leafDropletFlowBonus);
            CreatePickup("LeafDroplet_3", leafZone.transform, circleSprite,
                new Vector3(0.15f, -12.3f, -0.2f), new Vector3(0.55f, 0.55f, 1f),
                new Color(0.3f, 0.9f, 1f, 1f), RiverPickup.PickupKind.LeafDroplet, config.leafDropletFlowBonus);

            // Continuous 3-Lane River (Y = -2 to 85)
            GameObject river = new GameObject("RiverChannel");
            river.transform.SetParent(world.transform, false);

            CreateSpriteBox("ContinuousRiver", river.transform, squareSprite,
                new Vector3(0f, 41.5f, 0f), new Vector3(6.6f, 87f, 1f),
                new Color(0.15f, 0.38f, 0.52f, 1f), 0);
            CreateSpriteBox("LeftBank", river.transform, squareSprite,
                new Vector3(-5.8f, 41.5f, 0f), new Vector3(5f, 87f, 1f),
                new Color(0.24f, 0.28f, 0.25f, 1f), 0);
            CreateSpriteBox("RightBank", river.transform, squareSprite,
                new Vector3(5.8f, 41.5f, 0f), new Vector3(5f, 87f, 1f),
                new Color(0.24f, 0.28f, 0.25f, 1f), 0);

            // Dashed white lane dividers matching gameplay_Demo_image
            GameObject dividers = new GameObject("DashedLaneDividers");
            dividers.transform.SetParent(river.transform, false);
            for (float y = 0f; y <= 82f; y += 2.6f)
            {
                CreateSpriteBox($"DashL_{y:F0}", dividers.transform, squareSprite,
                    new Vector3(-1.1f, y, -0.02f), new Vector3(0.08f, 1.3f, 1f),
                    new Color(1f, 1f, 1f, 0.45f), 2);
                CreateSpriteBox($"DashR_{y:F0}", dividers.transform, squareSprite,
                    new Vector3(1.1f, y, -0.02f), new Vector3(0.08f, 1.3f, 1f),
                    new Color(1f, 1f, 1f, 0.45f), 2);
            }

            // Dry Stretch (Y = 24 to 56)
            CreateSpriteBox("DryStretchZone", river.transform, squareSprite,
                new Vector3(0f, 40f, -0.01f), new Vector3(6.6f, 32f, 1f),
                new Color(0.66f, 0.55f, 0.39f, 1f), 1);

            // Visible right-bank seep channel entering the dry stretch
            CreateSpriteBox("RightBankSeepChannel", river.transform, squareSprite,
                new Vector3(3.15f, 29f, -0.02f), new Vector3(1.6f, 0.55f, 1f),
                new Color(0.22f, 0.78f, 0.96f, 0.85f), 2);

            // Choice Row at Y = 14 (Left: Water, Center: Debris Hazard, Right: Bank Inlet)
            GameObject choiceRow = new GameObject("ChoiceRow");
            choiceRow.transform.SetParent(river.transform, false);

            CreatePickup("ImmediateWater_Left", choiceRow.transform, circleSprite,
                new Vector3(-config.laneWidth, 14f, -0.2f), new Vector3(1.15f, 1.15f, 1f),
                new Color(0.2f, 0.88f, 1f, 1f), RiverPickup.PickupKind.ImmediateWater, config.immediateWaterGain);

            CreatePickup("DebrisHazard_Center", choiceRow.transform, squareSprite,
                new Vector3(0f, 14f, -0.2f), new Vector3(1.45f, 0.95f, 1f),
                new Color(0.45f, 0.30f, 0.18f, 1f), RiverPickup.PickupKind.DebrisHazard, config.debrisDamage);

            GameObject bankInlet = CreatePickup("BankInlet_Right", choiceRow.transform, circleSprite,
                new Vector3(config.laneWidth, 14f, -0.2f), new Vector3(1.25f, 1.25f, 1f),
                new Color(0.28f, 0.86f, 0.42f, 1f), RiverPickup.PickupKind.BankInlet, config.bankInletStore);

            CreateSpriteBox("BankInletChannel", bankInlet.transform, squareSprite,
                new Vector3(0.95f, 0f, 0.05f), new Vector3(1.1f, 0.45f, 1f),
                new Color(0.28f, 0.86f, 0.42f, 0.65f), -1);

            // Bridge at Y = 64 (sortingOrder 8 > player 6)
            GameObject bridge = CreateSpriteBox("Bridge", river.transform, squareSprite,
                new Vector3(0f, config.bridgeY, -0.6f), new Vector3(8.6f, 1.8f, 1f),
                new Color(0.48f, 0.52f, 0.56f, 1f), 8);
            CreateSpriteBox("BridgeRail_Top", bridge.transform, squareSprite,
                new Vector3(0f, 0.45f, -0.01f), new Vector3(1f, 0.12f, 1f),
                new Color(0.28f, 0.31f, 0.35f, 1f), 9);
            CreateSpriteBox("BridgeRail_Bottom", bridge.transform, squareSprite,
                new Vector3(0f, -0.45f, -0.01f), new Vector3(1f, 0.12f, 1f),
                new Color(0.28f, 0.31f, 0.35f, 1f), 9);

            GameObject trickleContainer = new GameObject("TrickleContainer");
            trickleContainer.transform.SetParent(river.transform, false);

            // Dried-up failure marker (inactive until OutOfFlow)
            GameObject driedMarker = CreateSpriteBox("DriedUpMarker", world.transform, circleSprite,
                Vector3.zero, new Vector3(1.6f, 1.6f, 1f),
                new Color(0.85f, 0.25f, 0.2f, 0.75f), 4);
            driedMarker.SetActive(false);

            // Player with TrailRenderer
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(config.leafCenter.x, config.leafCenter.y - 0.8f, -0.4f);
            playerGo.transform.localScale = new Vector3(0.85f, 1.25f, 1f);

            SpriteRenderer playerSr = playerGo.AddComponent<SpriteRenderer>();
            playerSr.sprite = circleSprite;
            playerSr.color = new Color(0.85f, 0.98f, 1f, 1f);
            playerSr.sortingOrder = 6;

            TrailRenderer trail = playerGo.AddComponent<TrailRenderer>();
            trail.time = 1.6f;
            trail.minVertexDistance = 0.12f;
            trail.sortingOrder = 4;
            trail.material = new Material(Shader.Find("Sprites/Default"));
            trail.startColor = new Color(0.25f, 0.85f, 1f, 0.85f);
            trail.endColor = new Color(0.15f, 0.55f, 0.85f, 0f);

            Rigidbody2D playerRb = playerGo.AddComponent<Rigidbody2D>();
            playerRb.bodyType = RigidbodyType2D.Kinematic;
            playerRb.gravityScale = 0f;

            BoxCollider2D playerCol = playerGo.AddComponent<BoxCollider2D>();
            playerCol.size = new Vector2(0.85f, 0.85f);

            RainRunnerController controller = playerGo.AddComponent<RainRunnerController>();
            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("config").objectReferenceValue = config;
            ctrlSo.FindProperty("startInLeafPhase").boolValue = true;
            ctrlSo.FindProperty("riverTrail").objectReferenceValue = trail;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            runnerCam.SetTarget(playerGo.transform);
            runnerCam.SetConfig(config);

            // UI Canvas + EventSystem
            BuildUI(
                squareSprite,
                out Image flowFill,
                out Text flowValueText,
                out Text storedFlowText,
                out Text statusBannerText,
                out Button pauseButton,
                out GameObject pausePanel,
                out Button resumeButton,
                out Button pauseRestartButton,
                out GameObject retryPanel,
                out Button retryButton,
                out GameObject winPanel,
                out Text winDetailsText,
                out Button playAgainButton);

            // Game Manager
            GameObject gmGo = new GameObject("GameManager");
            RainRunnerGameManager gm = gmGo.AddComponent<RainRunnerGameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("config").objectReferenceValue = config;
            gmSo.FindProperty("player").objectReferenceValue = controller;
            gmSo.FindProperty("runnerCamera").objectReferenceValue = runnerCam;
            gmSo.FindProperty("trickleContainer").objectReferenceValue = trickleContainer.transform;
            gmSo.FindProperty("driedUpMarker").objectReferenceValue = driedMarker;
            gmSo.FindProperty("flowFillImage").objectReferenceValue = flowFill;
            gmSo.FindProperty("flowValueText").objectReferenceValue = flowValueText;
            gmSo.FindProperty("storedFlowText").objectReferenceValue = storedFlowText;
            gmSo.FindProperty("statusBannerText").objectReferenceValue = statusBannerText;
            gmSo.FindProperty("pauseButton").objectReferenceValue = pauseButton;
            gmSo.FindProperty("pausePanel").objectReferenceValue = pausePanel;
            gmSo.FindProperty("resumeButton").objectReferenceValue = resumeButton;
            gmSo.FindProperty("pauseRestartButton").objectReferenceValue = pauseRestartButton;
            gmSo.FindProperty("retryPanel").objectReferenceValue = retryPanel;
            gmSo.FindProperty("retryButton").objectReferenceValue = retryButton;
            gmSo.FindProperty("winPanel").objectReferenceValue = winPanel;
            gmSo.FindProperty("winDetailsText").objectReferenceValue = winDetailsText;
            gmSo.FindProperty("playAgainButton").objectReferenceValue = playAgainButton;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"RainRunnerMain First Playable built and saved to {ScenePath}");
        }

        private static RainRunnerConfig EnsureConfigAsset()
        {
            RainRunnerConfig config = AssetDatabase.LoadAssetAtPath<RainRunnerConfig>(ConfigPath);
            if (config == null)
            {
                config = ScriptableObject.CreateInstance<RainRunnerConfig>();
                AssetDatabase.CreateAsset(config, ConfigPath);
                AssetDatabase.SaveAssets();
            }
            return config;
        }

        private static GameObject CreateSpriteBox(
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
            string name, Transform parent, Sprite sprite, Vector3 position, Vector3 scale, Color color,
            RiverPickup.PickupKind kind, float amount)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = position;
            go.transform.localScale = scale;

            SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.color = color;
            sr.sortingOrder = 5;

            CircleCollider2D col = go.AddComponent<CircleCollider2D>();
            col.isTrigger = true;
            col.radius = 0.5f;

            RiverPickup pickup = go.AddComponent<RiverPickup>();
            pickup.Configure(kind, amount);
            return go;
        }

        private static void BuildUI(
            Sprite squareSprite,
            out Image flowFill,
            out Text flowValueText,
            out Text storedFlowText,
            out Text statusBannerText,
            out Button pauseButton,
            out GameObject pausePanel,
            out Button resumeButton,
            out Button pauseRestartButton,
            out GameObject retryPanel,
            out Button retryButton,
            out GameObject winPanel,
            out Text winDetailsText,
            out Button playAgainButton)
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

            // Flow Meter (Top-Left)
            GameObject meterBg = CreateUiImage("FlowMeterBg", canvasGo.transform, squareSprite, new Color(0.08f, 0.1f, 0.14f, 0.85f));
            RectTransform meterBgRt = meterBg.GetComponent<RectTransform>();
            meterBgRt.anchorMin = new Vector2(0f, 1f);
            meterBgRt.anchorMax = new Vector2(0f, 1f);
            meterBgRt.pivot = new Vector2(0f, 1f);
            meterBgRt.anchoredPosition = new Vector2(24f, -24f);
            meterBgRt.sizeDelta = new Vector2(300f, 34f);

            GameObject meterFillGo = CreateUiImage("FlowMeterFill", meterBg.transform, squareSprite, new Color(0.2f, 0.75f, 0.95f, 1f));
            flowFill = meterFillGo.GetComponent<Image>();
            flowFill.type = Image.Type.Filled;
            flowFill.fillMethod = Image.FillMethod.Horizontal;
            flowFill.fillAmount = 0.40f;
            RectTransform fillRt = meterFillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);

            flowValueText = CreateUiText("FlowValueText", meterBg.transform, font, "FLOW: 40 / 100", 18, TextAnchor.MiddleCenter, Color.white);
            RectTransform flowTxtRt = flowValueText.GetComponent<RectTransform>();
            flowTxtRt.anchorMin = Vector2.zero;
            flowTxtRt.anchorMax = Vector2.one;
            flowTxtRt.offsetMin = Vector2.zero;
            flowTxtRt.offsetMax = Vector2.zero;

            storedFlowText = CreateUiText("StoredFlowText", canvasGo.transform, font, "BANK STORED: 0", 18, TextAnchor.UpperLeft, new Color(0.98f, 0.82f, 0.35f, 1f));
            RectTransform storedRt = storedFlowText.GetComponent<RectTransform>();
            storedRt.anchorMin = new Vector2(0f, 1f);
            storedRt.anchorMax = new Vector2(0f, 1f);
            storedRt.pivot = new Vector2(0f, 1f);
            storedRt.anchoredPosition = new Vector2(24f, -66f);
            storedRt.sizeDelta = new Vector2(300f, 28f);

            // Top-Center Status Banner
            statusBannerText = CreateUiText("StatusBannerText", canvasGo.transform, font, "ABSORB DROPLETS ON THE LEAF", 22, TextAnchor.UpperCenter, Color.white);
            RectTransform bannerRt = statusBannerText.GetComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0.5f, 1f);
            bannerRt.anchorMax = new Vector2(0.5f, 1f);
            bannerRt.pivot = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0f, -24f);
            bannerRt.sizeDelta = new Vector2(640f, 40f);

            // Top-Right Pause Button
            GameObject pauseBtnGo = CreateUiImage("PauseButton", canvasGo.transform, squareSprite, new Color(0.08f, 0.1f, 0.14f, 0.85f));
            RectTransform pauseBtnRt = pauseBtnGo.GetComponent<RectTransform>();
            pauseBtnRt.anchorMin = new Vector2(1f, 1f);
            pauseBtnRt.anchorMax = new Vector2(1f, 1f);
            pauseBtnRt.pivot = new Vector2(1f, 1f);
            pauseBtnRt.anchoredPosition = new Vector2(-24f, -24f);
            pauseBtnRt.sizeDelta = new Vector2(46f, 46f);
            pauseButton = pauseBtnGo.AddComponent<Button>();
            Text pauseLbl = CreateUiText("Label", pauseBtnGo.transform, font, "||", 22, TextAnchor.MiddleCenter, Color.white);
            RectTransform pauseLblRt = pauseLbl.GetComponent<RectTransform>();
            pauseLblRt.anchorMin = Vector2.zero;
            pauseLblRt.anchorMax = Vector2.one;
            pauseLblRt.offsetMin = Vector2.zero;
            pauseLblRt.offsetMax = Vector2.zero;

            // Bottom Controls Hint
            Text hintText = CreateUiText("ControlsHintText", canvasGo.transform, font, "Leaf: WASD / Drag | River: A / D or Left / Right | Esc: Pause", 16, TextAnchor.LowerCenter, new Color(0.85f, 0.9f, 0.95f, 0.85f));
            RectTransform hintRt = hintText.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 18f);
            hintRt.sizeDelta = new Vector2(720f, 32f);

            // Pause Panel
            pausePanel = CreateModalPanel("PausePanel", canvasGo.transform, squareSprite, font,
                "PAUSED", "Take a breather before continuing downstream.", "Resume",
                new Color(0.2f, 0.62f, 0.85f, 1f), out _, out resumeButton);
            GameObject restartBtnGo = CreateUiImage("RestartButton", pausePanel.transform, squareSprite, new Color(0.45f, 0.48f, 0.54f, 1f));
            RectTransform restartRt = restartBtnGo.GetComponent<RectTransform>();
            restartRt.anchorMin = new Vector2(0.5f, 0f);
            restartRt.anchorMax = new Vector2(0.5f, 0f);
            restartRt.pivot = new Vector2(0.5f, 0f);
            restartRt.anchoredPosition = new Vector2(100f, 24f);
            restartRt.sizeDelta = new Vector2(150f, 48f);
            pauseRestartButton = restartBtnGo.AddComponent<Button>();
            Text restartTxt = CreateUiText("Label", restartBtnGo.transform, font, "Restart", 20, TextAnchor.MiddleCenter, Color.white);
            RectTransform restartTxtRt = restartTxt.GetComponent<RectTransform>();
            restartTxtRt.anchorMin = Vector2.zero;
            restartTxtRt.anchorMax = Vector2.one;
            restartTxtRt.offsetMin = Vector2.zero;
            restartTxtRt.offsetMax = Vector2.zero;
            RectTransform resumeRt = resumeButton.GetComponent<RectTransform>();
            resumeRt.anchoredPosition = new Vector2(-100f, 24f);
            resumeRt.sizeDelta = new Vector2(150f, 48f);
            pausePanel.SetActive(false);

            // Retry Panel
            retryPanel = CreateModalPanel("RetryPanel", canvasGo.transform, squareSprite, font,
                "OUT OF FLOW", "Your river ran dry before reaching the bridge.", "Retry",
                new Color(0.85f, 0.28f, 0.28f, 1f), out _, out retryButton);
            retryPanel.SetActive(false);

            // Win Panel
            winPanel = CreateModalPanel("WinPanel", canvasGo.transform, squareSprite, font,
                "BRIDGE REACHED!", "Passed under the bridge with Flow remaining!", "Play Again",
                new Color(0.2f, 0.72f, 0.45f, 1f), out winDetailsText, out playAgainButton);
            winPanel.SetActive(false);
        }

        private static GameObject CreateModalPanel(
            string name, Transform parent, Sprite squareSprite, Font font,
            string title, string subtitle, string buttonLabel, Color buttonColor,
            out Text subtitleText, out Button button)
        {
            GameObject panel = CreateUiImage(name, parent, squareSprite, new Color(0.06f, 0.09f, 0.13f, 0.92f));
            RectTransform panelRt = panel.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(440f, 220f);

            Text titleTxt = CreateUiText("Title", panel.transform, font, title, 32, TextAnchor.MiddleCenter, Color.white);
            RectTransform titleRt = titleTxt.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -24f);
            titleRt.sizeDelta = new Vector2(400f, 44f);

            subtitleText = CreateUiText("Subtitle", panel.transform, font, subtitle, 18, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 0.95f, 1f));
            RectTransform subRt = subtitleText.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.5f);
            subRt.anchorMax = new Vector2(0.5f, 0.5f);
            subRt.anchoredPosition = new Vector2(0f, 10f);
            subRt.sizeDelta = new Vector2(400f, 54f);

            GameObject btnGo = CreateUiImage("ActionButton", panel.transform, squareSprite, buttonColor);
            RectTransform btnRt = btnGo.GetComponent<RectTransform>();
            btnRt.anchorMin = new Vector2(0.5f, 0f);
            btnRt.anchorMax = new Vector2(0.5f, 0f);
            btnRt.pivot = new Vector2(0.5f, 0f);
            btnRt.anchoredPosition = new Vector2(0f, 24f);
            btnRt.sizeDelta = new Vector2(180f, 48f);

            button = btnGo.AddComponent<Button>();
            Text btnText = CreateUiText("Label", btnGo.transform, font, buttonLabel, 22, TextAnchor.MiddleCenter, Color.white);
            RectTransform btnTxtRt = btnText.GetComponent<RectTransform>();
            btnTxtRt.anchorMin = Vector2.zero;
            btnTxtRt.anchorMax = Vector2.one;
            btnTxtRt.offsetMin = Vector2.zero;
            btnTxtRt.offsetMax = Vector2.zero;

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

        private static void AddSceneToBuildSettings(string scenePath)
        {
            EditorBuildSettingsScene[] existing = EditorBuildSettings.scenes;
            foreach (EditorBuildSettingsScene s in existing)
            {
                if (s.path == scenePath)
                {
                    return;
                }
            }

            EditorBuildSettingsScene[] updated = new EditorBuildSettingsScene[existing.Length + 1];
            for (int i = 0; i < existing.Length; i++)
            {
                updated[i] = existing[i];
            }
            updated[existing.Length] = new EditorBuildSettingsScene(scenePath, true);
            EditorBuildSettings.scenes = updated;
        }
    }
}
