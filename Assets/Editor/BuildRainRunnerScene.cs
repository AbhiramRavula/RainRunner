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
    public static class BuildRainRunnerScene
    {
        private const string ScenePath = "Assets/Scenes/RainRunnerGreybox.unity";
        private const string ArtDir = "Assets/Art/Greybox";
        private const string SquareSpritePath = ArtDir + "/Square.png";
        private const string CircleSpritePath = ArtDir + "/Circle.png";

        [MenuItem("RainRunner/Build Greybox Scene")]
        public static void Build()
        {
            EnsureSpritesExist(out Sprite squareSprite, out Sprite circleSprite);

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7.5f;
            cam.backgroundColor = new Color(0.11f, 0.16f, 0.22f, 1f);
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(0f, -3.5f, -10f);
            camGo.AddComponent<AudioListener>();
            camGo.AddComponent<UniversalAdditionalCameraData>();
            RainRunnerCamera runnerCam = camGo.AddComponent<RainRunnerCamera>();

            // Global 2D Light for URP 2D
            GameObject lightGo = new GameObject("Global Light 2D");
            Light2D light2D = lightGo.AddComponent<Light2D>();
            light2D.lightType = Light2D.LightType.Global;
            light2D.intensity = 1f;

            // River & Environment
            GameObject riverWorld = new GameObject("RiverWorld");

            // Continuous River (3 lanes, total width 6.6, Y from +10 down to -85)
            CreateBox(
                "ContinuousRiver",
                riverWorld.transform,
                squareSprite,
                new Vector3(0f, -37.5f, 0f),
                new Vector3(6.6f, 95f, 1f),
                new Color(0.15f, 0.38f, 0.52f, 1f),
                0);

            // Banks
            CreateBox(
                "LeftBank",
                riverWorld.transform,
                squareSprite,
                new Vector3(-5.8f, -37.5f, 0f),
                new Vector3(5f, 95f, 1f),
                new Color(0.24f, 0.28f, 0.25f, 1f),
                0);

            CreateBox(
                "RightBank",
                riverWorld.transform,
                squareSprite,
                new Vector3(5.8f, -37.5f, 0f),
                new Vector3(5f, 95f, 1f),
                new Color(0.24f, 0.28f, 0.25f, 1f),
                0);

            // Lane dividers at x = -1.1 and x = +1.1
            CreateBox(
                "LaneDivider_Left",
                riverWorld.transform,
                squareSprite,
                new Vector3(-1.1f, -37.5f, -0.02f),
                new Vector3(0.08f, 95f, 1f),
                new Color(1f, 1f, 1f, 0.22f),
                2);

            CreateBox(
                "LaneDivider_Right",
                riverWorld.transform,
                squareSprite,
                new Vector3(1.1f, -37.5f, -0.02f),
                new Vector3(0.08f, 95f, 1f),
                new Color(1f, 1f, 1f, 0.22f),
                2);

            // Dry Stretch (Y = -24 down to -56)
            CreateBox(
                "DryStretchZone",
                riverWorld.transform,
                squareSprite,
                new Vector3(0f, -40f, -0.01f),
                new Vector3(6.6f, 32f, 1f),
                new Color(0.66f, 0.55f, 0.39f, 1f),
                1);

            // Choice Row at Y = -14: Left = Immediate Water, Right = Bank Inlet
            GameObject choiceRow = new GameObject("ChoiceRow");
            choiceRow.transform.SetParent(riverWorld.transform, false);

            GameObject immediateWater = CreatePickup(
                "ImmediateWater_Left",
                choiceRow.transform,
                circleSprite,
                new Vector3(-2.2f, -14f, -0.2f),
                new Vector3(1.15f, 1.15f, 1f),
                new Color(0.2f, 0.88f, 1f, 1f),
                RiverPickup.PickupKind.ImmediateWater,
                28f);

            GameObject bankInlet = CreatePickup(
                "BankInlet_Right",
                choiceRow.transform,
                squareSprite,
                new Vector3(2.2f, -14f, -0.2f),
                new Vector3(1.35f, 1.15f, 1f),
                new Color(0.95f, 0.72f, 0.22f, 1f),
                RiverPickup.PickupKind.BankInlet,
                40f);

            // Visual channel connecting BankInlet to RightBank
            CreateBox(
                "BankInletChannel",
                bankInlet.transform,
                squareSprite,
                new Vector3(0.95f, 0f, 0.05f),
                new Vector3(1.1f, 0.45f, 1f),
                new Color(0.95f, 0.72f, 0.22f, 0.65f),
                -1);

            // Bridge at Y = -64 (player passes under it: sortingOrder 8 > player 6)
            GameObject bridge = CreateBox(
                "Bridge",
                riverWorld.transform,
                squareSprite,
                new Vector3(0f, -64f, -0.6f),
                new Vector3(8.6f, 1.8f, 1f),
                new Color(0.48f, 0.52f, 0.56f, 1f),
                8);

            CreateBox(
                "BridgeRail_Top",
                bridge.transform,
                squareSprite,
                new Vector3(0f, 0.45f, -0.01f),
                new Vector3(1f, 0.12f, 1f),
                new Color(0.28f, 0.31f, 0.35f, 1f),
                9);

            CreateBox(
                "BridgeRail_Bottom",
                bridge.transform,
                squareSprite,
                new Vector3(0f, -0.45f, -0.01f),
                new Vector3(1f, 0.12f, 1f),
                new Color(0.28f, 0.31f, 0.35f, 1f),
                9);

            GameObject trickleContainer = new GameObject("TrickleContainer");
            trickleContainer.transform.SetParent(riverWorld.transform, false);

            // Player
            GameObject playerGo = new GameObject("Player");
            playerGo.transform.position = new Vector3(0f, 0f, -0.4f);
            playerGo.transform.localScale = new Vector3(0.85f, 1.25f, 1f);

            SpriteRenderer playerSr = playerGo.AddComponent<SpriteRenderer>();
            playerSr.sprite = circleSprite;
            playerSr.color = new Color(0.9f, 0.98f, 1f, 1f);
            playerSr.sortingOrder = 6;

            Rigidbody2D playerRb = playerGo.AddComponent<Rigidbody2D>();
            playerRb.bodyType = RigidbodyType2D.Kinematic;
            playerRb.gravityScale = 0f;

            BoxCollider2D playerCol = playerGo.AddComponent<BoxCollider2D>();
            playerCol.size = new Vector2(0.85f, 0.85f);

            RainRunnerController controller = playerGo.AddComponent<RainRunnerController>();
            runnerCam.SetTarget(playerGo.transform);

            // UI Canvas + EventSystem
            BuildUI(
                squareSprite,
                out Image flowFill,
                out Text flowValueText,
                out Text storedFlowText,
                out Text statusBannerText,
                out GameObject retryPanel,
                out Button retryButton,
                out GameObject winPanel,
                out Text winDetailsText,
                out Button playAgainButton);

            // Game Manager
            GameObject gmGo = new GameObject("GameManager");
            RainRunnerGameManager gm = gmGo.AddComponent<RainRunnerGameManager>();
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("player").objectReferenceValue = controller;
            gmSo.FindProperty("trickleContainer").objectReferenceValue = trickleContainer.transform;
            gmSo.FindProperty("winAtBridge").boolValue = true;
            gmSo.FindProperty("flowFillImage").objectReferenceValue = flowFill;
            gmSo.FindProperty("flowValueText").objectReferenceValue = flowValueText;
            gmSo.FindProperty("storedFlowText").objectReferenceValue = storedFlowText;
            gmSo.FindProperty("statusBannerText").objectReferenceValue = statusBannerText;
            gmSo.FindProperty("retryPanel").objectReferenceValue = retryPanel;
            gmSo.FindProperty("retryButton").objectReferenceValue = retryButton;
            gmSo.FindProperty("winPanel").objectReferenceValue = winPanel;
            gmSo.FindProperty("winDetailsText").objectReferenceValue = winDetailsText;
            gmSo.FindProperty("playAgainButton").objectReferenceValue = playAgainButton;
            gmSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene, ScenePath);
            AddSceneToBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"RainRunner greybox scene built and saved to {ScenePath}");
        }

        private static GameObject CreateBox(
            string name,
            Transform parent,
            Sprite sprite,
            Vector3 position,
            Vector3 scale,
            Color color,
            int sortingOrder)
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
            string name,
            Transform parent,
            Sprite sprite,
            Vector3 position,
            Vector3 scale,
            Color color,
            RiverPickup.PickupKind kind,
            float amount)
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

            // Flow Meter Background (Top-Left)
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
            flowFill.fillAmount = 0.55f;
            RectTransform fillRt = meterFillGo.GetComponent<RectTransform>();
            fillRt.anchorMin = Vector2.zero;
            fillRt.anchorMax = Vector2.one;
            fillRt.offsetMin = new Vector2(4f, 4f);
            fillRt.offsetMax = new Vector2(-4f, -4f);

            flowValueText = CreateUiText("FlowValueText", meterBg.transform, font, "FLOW: 55 / 100", 18, TextAnchor.MiddleCenter, Color.white);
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
            statusBannerText = CreateUiText("StatusBannerText", canvasGo.transform, font, "CHOOSE: LEFT (WATER) OR RIGHT (BANK INLET)", 22, TextAnchor.UpperCenter, Color.white);
            RectTransform bannerRt = statusBannerText.GetComponent<RectTransform>();
            bannerRt.anchorMin = new Vector2(0.5f, 1f);
            bannerRt.anchorMax = new Vector2(0.5f, 1f);
            bannerRt.pivot = new Vector2(0.5f, 1f);
            bannerRt.anchoredPosition = new Vector2(0f, -24f);
            bannerRt.sizeDelta = new Vector2(640f, 40f);

            // Bottom Controls Hint
            Text hintText = CreateUiText("ControlsHintText", canvasGo.transform, font, "A / D or Left / Right Arrow to switch lanes", 18, TextAnchor.LowerCenter, new Color(0.85f, 0.9f, 0.95f, 0.85f));
            RectTransform hintRt = hintText.GetComponent<RectTransform>();
            hintRt.anchorMin = new Vector2(0.5f, 0f);
            hintRt.anchorMax = new Vector2(0.5f, 0f);
            hintRt.pivot = new Vector2(0.5f, 0f);
            hintRt.anchoredPosition = new Vector2(0f, 18f);
            hintRt.sizeDelta = new Vector2(560f, 32f);

            // Retry Panel (Zero Flow)
            retryPanel = CreateModalPanel(
                "RetryPanel",
                canvasGo.transform,
                squareSprite,
                font,
                "OUT OF FLOW",
                "Your river ran dry before reaching the bridge.",
                "Retry",
                new Color(0.85f, 0.28f, 0.28f, 1f),
                out _,
                out retryButton);
            retryPanel.SetActive(false);

            // Win Panel (Bridge Reached)
            winPanel = CreateModalPanel(
                "WinPanel",
                canvasGo.transform,
                squareSprite,
                font,
                "BRIDGE REACHED!",
                "Passed under the bridge with Flow remaining!",
                "Play Again",
                new Color(0.2f, 0.72f, 0.45f, 1f),
                out winDetailsText,
                out playAgainButton);
            winPanel.SetActive(false);
        }

        private static GameObject CreateModalPanel(
            string name,
            Transform parent,
            Sprite squareSprite,
            Font font,
            string title,
            string subtitle,
            string buttonLabel,
            Color buttonColor,
            out Text subtitleText,
            out Button button)
        {
            GameObject panel = CreateUiImage(name, parent, squareSprite, new Color(0.06f, 0.09f, 0.13f, 0.92f));
            RectTransform panelRt = panel.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(0.5f, 0.5f);
            panelRt.anchorMax = new Vector2(0.5f, 0.5f);
            panelRt.sizeDelta = new Vector2(420f, 220f);

            Text titleTxt = CreateUiText("Title", panel.transform, font, title, 32, TextAnchor.MiddleCenter, Color.white);
            RectTransform titleRt = titleTxt.GetComponent<RectTransform>();
            titleRt.anchorMin = new Vector2(0.5f, 1f);
            titleRt.anchorMax = new Vector2(0.5f, 1f);
            titleRt.pivot = new Vector2(0.5f, 1f);
            titleRt.anchoredPosition = new Vector2(0f, -24f);
            titleRt.sizeDelta = new Vector2(380f, 44f);

            subtitleText = CreateUiText("Subtitle", panel.transform, font, subtitle, 18, TextAnchor.MiddleCenter, new Color(0.85f, 0.9f, 0.95f, 1f));
            RectTransform subRt = subtitleText.GetComponent<RectTransform>();
            subRt.anchorMin = new Vector2(0.5f, 0.5f);
            subRt.anchorMax = new Vector2(0.5f, 0.5f);
            subRt.anchoredPosition = new Vector2(0f, 10f);
            subRt.sizeDelta = new Vector2(380f, 54f);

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

        private static void EnsureSpritesExist(out Sprite squareSprite, out Sprite circleSprite)
        {
            if (!Directory.Exists(ArtDir))
            {
                Directory.CreateDirectory(ArtDir);
            }

            if (!File.Exists(SquareSpritePath))
            {
                Texture2D sq = new Texture2D(64, 64, TextureFormat.RGBA32, false);
                Color[] pixels = new Color[64 * 64];
                for (int i = 0; i < pixels.Length; i++)
                {
                    pixels[i] = Color.white;
                }
                sq.SetPixels(pixels);
                sq.Apply();
                File.WriteAllBytes(SquareSpritePath, sq.EncodeToPNG());
            }

            if (!File.Exists(CircleSpritePath))
            {
                int size = 64;
                Texture2D circ = new Texture2D(size, size, TextureFormat.RGBA32, false);
                float r = size * 0.5f;
                Vector2 center = new Vector2(r, r);
                for (int y = 0; y < size; y++)
                {
                    for (int x = 0; x < size; x++)
                    {
                        float dist = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), center);
                        float alpha = Mathf.Clamp01(r - dist);
                        circ.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                    }
                }
                circ.Apply();
                File.WriteAllBytes(CircleSpritePath, circ.EncodeToPNG());
            }

            AssetDatabase.Refresh();
            ConfigureSpriteImporter(SquareSpritePath);
            ConfigureSpriteImporter(CircleSpritePath);

            squareSprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);
            circleSprite = AssetDatabase.LoadAssetAtPath<Sprite>(CircleSpritePath);
        }

        private static void ConfigureSpriteImporter(string assetPath)
        {
            TextureImporter importer = AssetImporter.GetAtPath(assetPath) as TextureImporter;
            if (importer == null)
            {
                return;
            }

            bool dirty = false;
            if (importer.textureType != TextureImporterType.Sprite)
            {
                importer.textureType = TextureImporterType.Sprite;
                dirty = true;
            }
            if (Mathf.Abs(importer.spritePixelsPerUnit - 64f) > 0.01f)
            {
                importer.spritePixelsPerUnit = 64f;
                dirty = true;
            }
            if (dirty)
            {
                importer.SaveAndReimport();
            }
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
