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
        private const string IntroVideoPath = "Assets/Videos/combined_video.mp4";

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
            config.forwardSpeed = 7.0f;
            config.startingFlow = 55f;
            config.choiceRowY = -80f;
            config.immediateWaterGain = 28f;
            config.bankInletStore = 45f;
            config.debrisDamage = 20f;
            config.dryStretchStartY = -165f;
            config.dryStretchEndY = -215f;
            config.bridgeY = -225f;
            config.oceanY = -320f;
            config.dryStretchDrainPerSecond = 11f;
            config.trickleDropletCount = 5;
            config.riverCameraSize = 6.2f;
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

            // Leaf Opening Zone (uphill at y = +14)
            GameObject leafZone = new GameObject("LeafOpeningZone");
            leafZone.transform.SetParent(world.transform, false);
            CreateWorldSprite("StartingLeaf", leafZone.transform, GetSprite(sprites, "Prop_StartingLeaf"),
                new Vector3(config.leafCenter.x, config.leafCenter.y, 0.1f), 7.5f, Color.white, 0);

            Sprite miniDrop = GetSprite(sprites, "Pickup_TrickleDrop");
            CreatePickup("LeafDroplet_1", leafZone.transform, miniDrop,
                new Vector3(-1.4f, config.leafCenter.y + 0.9f, -0.2f), 0.7f, Color.white, RiverPickup.PickupKind.LeafDroplet, config.leafDropletFlowBonus);
            CreatePickup("LeafDroplet_2", leafZone.transform, miniDrop,
                new Vector3(1.5f, config.leafCenter.y + 0.6f, -0.2f), 0.7f, Color.white, RiverPickup.PickupKind.LeafDroplet, config.leafDropletFlowBonus);
            CreatePickup("LeafDroplet_3", leafZone.transform, miniDrop,
                new Vector3(0.15f, config.leafCenter.y - 0.5f, -0.2f), 0.7f, Color.white, RiverPickup.PickupKind.LeafDroplet, config.leafDropletFlowBonus);

            // Continuous 3-Lane River (320-unit 6-zone journey down to Bay of Bengal)
            GameObject river = new GameObject("RiverChannel");
            river.transform.SetParent(world.transform, false);

            Sprite wetTile = GetSprite(sprites, "Tile_RiverWet");
            Sprite dryTile = GetSprite(sprites, "Tile_RiverDry");
            Sprite bankL = GetSprite(sprites, "Tile_BankWall_Left");
            Sprite bankR = GetSprite(sprites, "Tile_BankWall_Right");
            Sprite reeds = GetSprite(sprites, "Prop_ReedsFlowers");
            Sprite bushes = GetSprite(sprites, "Prop_BankBushes");
            Sprite pebbles = GetSprite(sprites, "Prop_RiverPebbles");
            Sprite dashSprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/Art/Greybox/Square.png");

            // 6 Zone Bank Ground Strips (changing background colors as player descends)
            BuildZoneBankStrips(river.transform, dashSprite);

            // Tile wet river and zone-specific bank walls from y = +8 (uphill) down to y = -332 (Bay of Bengal)
            Sprite edgeForest = GetSprite(sprites, "BankEdge_Forest");
            Sprite edgeVillage = GetSprite(sprites, "BankEdge_Village");
            Sprite edgeTown = GetSprite(sprites, "BankEdge_Town");
            Sprite edgeHills = GetSprite(sprites, "BankEdge_Hills");
            Sprite edgeCoast = GetSprite(sprites, "BankEdge_Coast");

            float tileStep = 5.0f;
            for (float y = 8f; y >= -332f; y -= tileStep)
            {
                CreateWorldSprite($"RiverWet_{y:F0}", river.transform, wetTile,
                    new Vector3(0f, y, 0f), 6.8f, Color.white, 0);

                bool isCity = y <= -160f && y > -225f;
                if (isCity)
                {
                    GameObject bL = CreateWorldSprite($"BankL_{y:F0}", river.transform, bankL,
                        new Vector3(-4.1f, y, -0.05f), 5.2f, Color.white, 2);
                    bL.transform.rotation = Quaternion.Euler(0f, 0f, -90f);

                    GameObject bR = CreateWorldSprite($"BankR_{y:F0}", river.transform, bankR,
                        new Vector3(4.1f, y, -0.05f), 5.2f, Color.white, 2);
                    bR.transform.rotation = Quaternion.Euler(0f, 0f, 90f);
                }
                else
                {
                    Sprite zoneEdge = y > -50f ? edgeForest
                        : (y > -105f ? edgeVillage
                        : (y > -160f ? edgeTown
                        : (y > -280f ? edgeHills : edgeCoast)));

                    CreateWorldSprite($"BankL_{y:F0}", river.transform, zoneEdge,
                        new Vector3(-4.2f, y, -0.05f), 5.75f, Color.white, 2);

                    GameObject bR = CreateWorldSprite($"BankR_{y:F0}", river.transform, zoneEdge,
                        new Vector3(4.2f, y, -0.05f), 5.75f, Color.white, 2);
                    bR.GetComponent<SpriteRenderer>().flipX = true;
                }
            }

            // Tile Dry Stretch over river from y = -165 down to -215
            for (float y = -167.5f; y >= -212.5f; y -= 5.0f)
            {
                CreateWorldSprite($"RiverDry_{y:F0}", river.transform, dryTile,
                    new Vector3(0f, y, -0.01f), 6.7f, Color.white, 1);
            }

            // Decorative bank reeds, bushes, riverbed pebbles, and zone-specific side scenery
            for (float y = 2f; y >= -312f; y -= 12f)
            {
                CreateWorldSprite($"ReedsL_{y:F0}", river.transform, reeds,
                    new Vector3(-3.65f, y, -0.1f), 1.6f, Color.white, 3);
                CreateWorldSprite($"BushesR_{y:F0}", river.transform, bushes,
                    new Vector3(3.7f, y - 4f, -0.1f), 1.7f, Color.white, 3);
                CreateWorldSprite($"Pebbles_{y:F0}", river.transform, pebbles,
                    new Vector3((Mathf.Abs(y) % 24f < 12f ? -1.4f : 1.5f), y - 2f, -0.02f), 1.1f, new Color(1f, 1f, 1f, 0.85f), 2);
            }

            PlaceZoneSideScenery(river.transform, sprites);

            // Dashed lane dividers down past Krishna to Ocean
            GameObject dividers = new GameObject("DashedLaneDividers");
            dividers.transform.SetParent(river.transform, false);
            for (float y = 6f; y >= -316f; y -= 2.6f)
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

            // Restored bank roots & visible right-bank seep inlet entering Dry Stretch
            CreateWorldSprite("RestoredBankRoots", river.transform, GetSprite(sprites, "Prop_RestoredBank_Roots"),
                new Vector3(3.7f, config.choiceRowY, -0.08f), 2.8f, Color.white, 3);
            CreateWorldSprite("RightBankSeepChannel", river.transform, GetSprite(sprites, "Prop_SeepInlet"),
                new Vector3(3.15f, -170f, -0.08f), 2.4f, Color.white, 3);

            // Village crop field edge prop on left bank
            CreateWorldSprite("VillageCropField", river.transform, GetSprite(sprites, "Prop_CropFieldEdge"),
                new Vector3(-3.8f, -62f, -0.08f), 2.6f, Color.white, 3);

            // Hazards & Pickups across all 6 zones (uses ALL 9 hazard sprites + generous powerups)
            GameObject choiceRow = new GameObject("ChoiceRow");
            choiceRow.transform.SetParent(river.transform, false);

            Sprite waterCluster = GetSprite(sprites, "Pickup_WaterCluster");
            Sprite bankInletSp = GetSprite(sprites, "Pickup_BankInlet");
            Sprite trickleSp = GetSprite(sprites, "Pickup_TrickleDrop");
            Sprite logSp = GetSprite(sprites, "Hazard_LogDebris");
            Sprite boulderSp = GetSprite(sprites, "Hazard_Boulder");
            Sprite siltSp = GetSprite(sprites, "Hazard_SiltBar");
            Sprite erodedSp = GetSprite(sprites, "Hazard_ErodedBank");
            Sprite farmSp = GetSprite(sprites, "Hazard_FarmRunoff");
            Sprite sewageSp = GetSprite(sprites, "Hazard_SewageDrain");
            Sprite wasteSp = GetSprite(sprites, "Hazard_MunicipalWaste");
            Sprite toxicSp = GetSprite(sprites, "Hazard_IndustrialToxic");
            Sprite encroachSp = GetSprite(sprites, "Hazard_LandEncroachment");

            // Zone 1: Ananthagiri Forest (y = 0 to -50) — Monsoon
            CreatePickup("ForestWater_1", choiceRow.transform, waterCluster,
                new Vector3(-config.laneWidth, -14f, -0.2f), 1.6f, Color.white, RiverPickup.PickupKind.ImmediateWater, 18f);
            CreatePickup("ForestDebris_1", choiceRow.transform, logSp,
                new Vector3(0f, -14f, -0.2f), 1.85f, Color.white, RiverPickup.PickupKind.DebrisHazard, 18f);
            CreatePickup("ForestDrop_1", choiceRow.transform, trickleSp,
                new Vector3(config.laneWidth, -24f, -0.2f), 1.1f, Color.white, RiverPickup.PickupKind.ImmediateWater, 10f);
            CreatePickup("ForestBoulder_1", choiceRow.transform, boulderSp,
                new Vector3(-config.laneWidth, -24f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.DebrisHazard, 16f);
            CreateWorldSprite("ForestTributary", river.transform, GetSprite(sprites, "Prop_Tributary_Stream"),
                new Vector3(-3.2f, -36f, -0.06f), 4.0f, Color.white, 3);
            CreatePickup("ForestWater_2", choiceRow.transform, waterCluster,
                new Vector3(0f, -36f, -0.2f), 1.6f, Color.white, RiverPickup.PickupKind.ImmediateWater, 18f);
            CreatePickup("ForestDebris_2", choiceRow.transform, logSp,
                new Vector3(config.laneWidth, -44f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 16f);

            // Zone 2: Rural Villages & Farmland (y = -50 to -105) — Autumn
            CreatePickup("FarmRunoff_Left", choiceRow.transform, farmSp,
                new Vector3(-config.laneWidth, -58f, -0.2f), 1.75f, Color.white, RiverPickup.PickupKind.DebrisHazard, 18f);
            CreatePickup("VillageWater_1", choiceRow.transform, waterCluster,
                new Vector3(config.laneWidth, -58f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.ImmediateWater, 16f);
            CreatePickup("VillageSilt_Center", choiceRow.transform, siltSp,
                new Vector3(0f, -68f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 16f);
            CreatePickup("VillageDrop_Left", choiceRow.transform, trickleSp,
                new Vector3(-config.laneWidth, -68f, -0.2f), 1.1f, Color.white, RiverPickup.PickupKind.ImmediateWater, 10f);

            CreatePickup("ImmediateWater_Left", choiceRow.transform, waterCluster,
                new Vector3(-config.laneWidth, config.choiceRowY, -0.2f), 1.6f, Color.white, RiverPickup.PickupKind.ImmediateWater, config.immediateWaterGain);
            CreatePickup("ErodedBank_Center", choiceRow.transform, erodedSp,
                new Vector3(0f, config.choiceRowY, -0.2f), 1.85f, Color.white, RiverPickup.PickupKind.DebrisHazard, config.debrisDamage);
            CreatePickup("BankInlet_Right", choiceRow.transform, bankInletSp,
                new Vector3(config.laneWidth, config.choiceRowY, -0.2f), 1.6f, Color.white, RiverPickup.PickupKind.BankInlet, config.bankInletStore);

            CreatePickup("VillageFarmRunoff_Right", choiceRow.transform, farmSp,
                new Vector3(config.laneWidth, -94f, -0.2f), 1.75f, Color.white, RiverPickup.PickupKind.DebrisHazard, 18f);
            CreatePickup("VillageBoulder_Left", choiceRow.transform, boulderSp,
                new Vector3(-config.laneWidth, -94f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.DebrisHazard, 20f);
            CreatePickup("VillageWater_Center", choiceRow.transform, waterCluster,
                new Vector3(0f, -100f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.ImmediateWater, 16f);

            // Zone 3: Growing Towns (y = -105 to -160) — Winter
            CreatePickup("SewageDrain_Left", choiceRow.transform, sewageSp,
                new Vector3(-config.laneWidth, -114f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 20f);
            CreatePickup("TownWater_Right", choiceRow.transform, waterCluster,
                new Vector3(config.laneWidth, -114f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.ImmediateWater, 18f);
            CreatePickup("TownDrop_Center", choiceRow.transform, trickleSp,
                new Vector3(0f, -126f, -0.2f), 1.1f, Color.white, RiverPickup.PickupKind.ImmediateWater, 10f);
            CreatePickup("TownSewage_Right", choiceRow.transform, sewageSp,
                new Vector3(config.laneWidth, -126f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 20f);
            CreatePickup("MunicipalWaste_Center", choiceRow.transform, wasteSp,
                new Vector3(0f, -138f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 20f);
            CreatePickup("TownWater_Left", choiceRow.transform, waterCluster,
                new Vector3(-config.laneWidth, -138f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.ImmediateWater, 16f);
            CreatePickup("TownSiltBar_Left", choiceRow.transform, siltSp,
                new Vector3(-config.laneWidth, -152f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 18f);
            CreatePickup("TownWaste_Right", choiceRow.transform, wasteSp,
                new Vector3(config.laneWidth, -152f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 20f);

            // Zone 4: Hyderabad City & Dry Stretch (y = -165 to -215; Right lane stays clear for trickle!)
            CreatePickup("IndustrialToxic_Center", choiceRow.transform, toxicSp,
                new Vector3(0f, -174f, -0.2f), 1.85f, Color.white, RiverPickup.PickupKind.DebrisHazard, 28f);
            CreatePickup("CitySewage_Left", choiceRow.transform, sewageSp,
                new Vector3(-config.laneWidth, -184f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 22f);
            CreatePickup("LandEncroachment_Left", choiceRow.transform, encroachSp,
                new Vector3(-config.laneWidth, -196f, -0.2f), 1.85f, Color.white, RiverPickup.PickupKind.DebrisHazard, 22f);
            CreatePickup("CityWater_Center", choiceRow.transform, waterCluster,
                new Vector3(0f, -196f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.ImmediateWater, 18f);
            CreatePickup("CityToxic_Left", choiceRow.transform, toxicSp,
                new Vector3(-config.laneWidth, -208f, -0.2f), 1.85f, Color.white, RiverPickup.PickupKind.DebrisHazard, 26f);
            CreatePickup("CityWater_Center2", choiceRow.transform, waterCluster,
                new Vector3(0f, -208f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.ImmediateWater, 16f);

            // Bridge at Y = -225 (run continues downstream!)
            CreateWorldSprite("Bridge", river.transform, GetSprite(sprites, "Prop_Bridge"),
                new Vector3(0f, config.bridgeY, -0.6f), 10.4f, Color.white, 8);

            // Zone 5: Downstream Villages & Eastern Ghats (y = -225 to -280) — Spring
            CreateWorldSprite("KrishnaTributary", river.transform, GetSprite(sprites, "Prop_Tributary_Stream"),
                new Vector3(-3.2f, -238f, -0.06f), 4.2f, Color.white, 3);
            CreatePickup("KrishnaWater_Left", choiceRow.transform, waterCluster,
                new Vector3(-config.laneWidth, -238f, -0.2f), 1.6f, Color.white, RiverPickup.PickupKind.ImmediateWater, 20f);
            CreatePickup("GhatsLog_Right", choiceRow.transform, logSp,
                new Vector3(config.laneWidth, -238f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 18f);
            CreatePickup("GhatsEroded_Center", choiceRow.transform, erodedSp,
                new Vector3(0f, -252f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 18f);
            CreatePickup("GhatsWater_Left", choiceRow.transform, waterCluster,
                new Vector3(-config.laneWidth, -252f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.ImmediateWater, 18f);
            CreatePickup("GhatsBoulder_Right", choiceRow.transform, boulderSp,
                new Vector3(config.laneWidth, -264f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.DebrisHazard, 18f);
            CreatePickup("GhatsEncroach_Left", choiceRow.transform, encroachSp,
                new Vector3(-config.laneWidth, -264f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 20f);
            CreatePickup("GhatsWater_Center", choiceRow.transform, waterCluster,
                new Vector3(0f, -274f, -0.2f), 1.55f, Color.white, RiverPickup.PickupKind.ImmediateWater, 18f);

            // Zone 6: Bay of Bengal Coast (y = -280 to -320)
            CreatePickup("CoastSiltBar_Left", choiceRow.transform, siltSp,
                new Vector3(-config.laneWidth, -290f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 15f);
            CreatePickup("CoastWater_Right", choiceRow.transform, waterCluster,
                new Vector3(config.laneWidth, -290f, -0.2f), 1.6f, Color.white, RiverPickup.PickupKind.ImmediateWater, 18f);
            CreatePickup("CoastWaste_Center", choiceRow.transform, wasteSp,
                new Vector3(0f, -304f, -0.2f), 1.8f, Color.white, RiverPickup.PickupKind.DebrisHazard, 18f);
            CreatePickup("CoastDrop_Left", choiceRow.transform, trickleSp,
                new Vector3(-config.laneWidth, -304f, -0.2f), 1.1f, Color.white, RiverPickup.PickupKind.ImmediateWater, 12f);
            CreateWorldSprite("BayOfBengalDelta", river.transform, GetSprite(sprites, "Prop_Coast_Delta"),
                new Vector3(0f, config.oceanY - 4f, -0.03f), 18f, Color.white, 3);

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

            // Centered full-channel river surge trail (grows up to 6.5 units wide to cover all 3 lanes at max Flow)
            GameObject channelTrailGo = new GameObject("FullChannelFlowTrail");
            channelTrailGo.transform.position = new Vector3(0f, 0f, -0.25f);
            TrailRenderer fullTrail = channelTrailGo.AddComponent<TrailRenderer>();
            fullTrail.time = 2.6f;
            fullTrail.minVertexDistance = 0.15f;
            fullTrail.sortingOrder = 1;
            fullTrail.material = new Material(Shader.Find("Sprites/Default"));
            fullTrail.startColor = new Color(0.14f, 0.78f, 0.96f, 0.42f);
            fullTrail.endColor = new Color(0.10f, 0.50f, 0.80f, 0f);

            RainRunnerController controller = playerGo.AddComponent<RainRunnerController>();
            SerializedObject ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("config").objectReferenceValue = config;
            ctrlSo.FindProperty("startInLeafPhase").boolValue = false;
            ctrlSo.FindProperty("riverTrail").objectReferenceValue = trail;
            ctrlSo.FindProperty("fullChannelTrail").objectReferenceValue = fullTrail;
            ctrlSo.FindProperty("spriteAnimator").objectReferenceValue = playerAnim;
            SetSpriteArray(ctrlSo.FindProperty("leafDropFrames"), leafDropFrames);
            SetSpriteArray(ctrlSo.FindProperty("streamFrames"), streamFrames);
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            runnerCam.SetTarget(playerGo.transform);
            runnerCam.SetConfig(config);

            // Audio Manager
            GameObject audioGo = new GameObject("AudioManager");
            RainRunnerAudio audioMgr = audioGo.AddComponent<RainRunnerAudio>();

            // UI Canvas + Intro VideoPlayer + Soil Cutaway + Epilogue + EventSystem
            BuildArtUI(
                sprites,
                introClip,
                out RainRunnerIntroPlayer introPlayer,
                out SoilCutawayController soilCutaway,
                out EpilogueController epilogueController,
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
            SeasonAtmosphereController seasonCtrl = gmGo.AddComponent<SeasonAtmosphereController>();
            seasonCtrl.Configure(playerGo.transform, light2D);
            SerializedObject gmSo = new SerializedObject(gm);
            gmSo.FindProperty("config").objectReferenceValue = config;
            gmSo.FindProperty("player").objectReferenceValue = controller;
            gmSo.FindProperty("runnerCamera").objectReferenceValue = runnerCam;
            gmSo.FindProperty("audioManager").objectReferenceValue = audioMgr;
            gmSo.FindProperty("introPlayer").objectReferenceValue = introPlayer;
            gmSo.FindProperty("soilCutaway").objectReferenceValue = soilCutaway;
            gmSo.FindProperty("epilogueController").objectReferenceValue = epilogueController;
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

        private static void BuildZoneBankStrips(Transform parent, Sprite squareSprite)
        {
            var zones = new (string name, float startY, float endY, Color color)[]
            {
                ("Zone1_Forest", 12f, -50f, new Color(0.14f, 0.30f, 0.14f, 1f)),
                ("Zone2_Villages", -50f, -105f, new Color(0.28f, 0.36f, 0.16f, 1f)),
                ("Zone3_Towns", -105f, -160f, new Color(0.34f, 0.32f, 0.25f, 1f)),
                ("Zone4_Hyderabad", -160f, -225f, new Color(0.36f, 0.34f, 0.32f, 1f)),
                ("Zone5_HillsVillages", -225f, -280f, new Color(0.18f, 0.34f, 0.23f, 1f)),
                ("Zone6_Coast", -280f, -340f, new Color(0.54f, 0.48f, 0.32f, 1f)),
            };

            foreach (var z in zones)
            {
                float height = Mathf.Abs(z.startY - z.endY) + 0.5f;
                float centerY = (z.startY + z.endY) * 0.5f;
                CreateBox($"{z.name}_L", parent, squareSprite, new Vector3(-11.3f, centerY, 0.05f), new Vector3(16f, height, 1f), z.color, -1);
                CreateBox($"{z.name}_R", parent, squareSprite, new Vector3(11.3f, centerY, 0.05f), new Vector3(16f, height, 1f), z.color, -1);
            }
        }

        private static void PlaceZoneSideScenery(Transform parent, Dictionary<string, Sprite> sprites)
        {
            Sprite forest = GetSprite(sprites, "Bank_Forest_Trees");
            Sprite village = GetSprite(sprites, "Bank_Village_Huts");
            Sprite town = sprites.ContainsKey("Bank_Town_Buildings") ? sprites["Bank_Town_Buildings"] : GetSprite(sprites, "Zone_Banks_Sheet_2");
            Sprite city = GetSprite(sprites, "Bank_City_Hyderabad");
            Sprite hills = GetSprite(sprites, "Bank_Hills_Ghats");
            Sprite coast = GetSprite(sprites, "Bank_Coastal_Palms");

            PlacePair(parent, "ForestProps", forest, new[] { -10f, -28f, -44f }, 3.4f);
            PlacePair(parent, "VillageProps", village, new[] { -58f, -76f, -94f }, 3.4f);
            PlacePair(parent, "TownProps", town, new[] { -114f, -132f, -150f }, 3.4f);
            PlacePair(parent, "CityProps", city, new[] { -170f, -190f, -210f }, 3.6f);
            PlacePair(parent, "HillsProps", hills, new[] { -236f, -254f, -272f }, 3.6f);
            PlacePair(parent, "CoastProps", coast, new[] { -288f, -304f }, 3.6f);

            // Outer scenery rows (2nd & 3rd layers for landscape fill with depth tinting)
            Sprite bushes = GetSprite(sprites, "Prop_BankBushes");
            Sprite reeds = GetSprite(sprites, "Prop_ReedsFlowers");
            Sprite crop = GetSprite(sprites, "Prop_CropFieldEdge");

            PlaceOuterZone(parent, "OuterForest", forest, bushes, 2f, -48f, 11f);
            PlaceOuterZone(parent, "OuterVillage", village, crop ?? bushes, -52f, -104f, 11.5f);
            PlaceOuterZone(parent, "OuterTown", town, bushes, -106f, -158f, 11.5f);
            PlaceOuterZone(parent, "OuterCity", city, bushes, -162f, -222f, 12f);
            PlaceOuterZone(parent, "OuterHills", hills, bushes ?? reeds, -226f, -278f, 12f);
            PlaceOuterZone(parent, "OuterCoast", coast, reeds ?? bushes, -282f, -326f, 11.5f);
        }

        private static void PlaceOuterZone(Transform parent, string prefix, Sprite mainSp, Sprite accentSp, float startY, float endY, float stepY)
        {
            if (mainSp == null) return;
            Color midTint = new Color(0.84f, 0.86f, 0.84f, 1f);
            Color farTint = new Color(0.70f, 0.74f, 0.72f, 1f);
            int idx = 0;

            for (float y = startY; y >= endY; y -= stepY)
            {
                bool flip = (idx % 2) == 1;
                Sprite s2 = (idx % 3 == 2 && accentSp != null) ? accentSp : mainSp;
                Sprite s3 = (idx % 2 == 0 && accentSp != null) ? accentSp : mainSp;

                var l2 = CreateWorldSprite($"{prefix}_M_L_{idx}", parent, s2, new Vector3(-7.4f, y - (idx % 2) * 2.5f, 0.01f), 4.6f + (idx % 2) * 0.5f, midTint, 1);
                var r2 = CreateWorldSprite($"{prefix}_M_R_{idx}", parent, s2, new Vector3(7.4f, y - 3.5f, 0.01f), 4.6f + ((idx + 1) % 2) * 0.5f, midTint, 1);
                l2.GetComponent<SpriteRenderer>().flipX = flip;
                r2.GetComponent<SpriteRenderer>().flipX = !flip;

                var l3 = CreateWorldSprite($"{prefix}_F_L_{idx}", parent, s3, new Vector3(-11.0f, y - 4.5f, 0.02f), 5.3f, farTint, 0);
                var r3 = CreateWorldSprite($"{prefix}_F_R_{idx}", parent, s3, new Vector3(11.0f, y - 1.5f, 0.02f), 5.3f, farTint, 0);
                l3.GetComponent<SpriteRenderer>().flipX = !flip;
                r3.GetComponent<SpriteRenderer>().flipX = flip;

                idx++;
            }
        }

        private static void PlacePair(Transform parent, string prefix, Sprite sprite, float[] yPositions, float size)
        {
            if (sprite == null) return;
            foreach (float y in yPositions)
            {
                CreateWorldSprite($"{prefix}_L_{y:F0}", parent, sprite, new Vector3(-4.15f, y, -0.06f), size, Color.white, 4);
                CreateWorldSprite($"{prefix}_R_{y:F0}", parent, sprite, new Vector3(4.15f, y - 3f, -0.06f), size, Color.white, 4);
            }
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
            out SoilCutawayController soilCutaway,
            out EpilogueController epilogueController,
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
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // --- HUD ROOT ---
            hudRoot = new GameObject("HUDRoot");
            RectTransform hudRt = hudRoot.AddComponent<RectTransform>();
            hudRt.SetParent(canvasGo.transform, false);
            Stretch(hudRt);
            hudRoot.AddComponent<SafeAreaFitter>();

            // Flow Meter (Top-Left, Row 1)
            GameObject meterBg = CreateUiImage("FlowMeterBg", hudRoot.transform, GetSprite(sprites, "UI_FlowBar_Frame"), Color.white);
            RectTransform meterBgRt = meterBg.GetComponent<RectTransform>();
            meterBgRt.anchorMin = new Vector2(0f, 1f);
            meterBgRt.anchorMax = new Vector2(0f, 1f);
            meterBgRt.pivot = new Vector2(0f, 1f);
            meterBgRt.anchoredPosition = new Vector2(16f, -12f);
            meterBgRt.sizeDelta = new Vector2(260f, 40f);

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

            flowValueText = CreateUiText("FlowValueText", meterBg.transform, font, "FLOW: 55 / 100", 16, TextAnchor.MiddleCenter, Color.white);
            Stretch(flowValueText.GetComponent<RectTransform>());

            storedFlowText = CreateUiText("StoredFlowText", hudRoot.transform, font, "BANK STORED: 0", 16, TextAnchor.UpperLeft, new Color(0.98f, 0.85f, 0.35f, 1f));
            RectTransform storedRt = storedFlowText.GetComponent<RectTransform>();
            storedRt.anchorMin = new Vector2(0f, 1f);
            storedRt.anchorMax = new Vector2(0f, 1f);
            storedRt.pivot = new Vector2(0f, 1f);
            storedRt.anchoredPosition = new Vector2(20f, -56f);
            storedRt.sizeDelta = new Vector2(260f, 24f);

            // Top-Center Banner Pill (Row 2 so it never overlaps notch or Flow/Pause in portrait)
            GameObject bannerBg = CreateUiImage("StatusBannerBg", hudRoot.transform, GetSprite(sprites, "UI_Banner_Pill"), Color.white);
            RectTransform bannerBgRt = bannerBg.GetComponent<RectTransform>();
            bannerBgRt.anchorMin = new Vector2(0.5f, 1f);
            bannerBgRt.anchorMax = new Vector2(0.5f, 1f);
            bannerBgRt.pivot = new Vector2(0.5f, 1f);
            bannerBgRt.anchoredPosition = new Vector2(0f, -84f);
            bannerBgRt.sizeDelta = new Vector2(400f, 40f);

            statusBannerText = CreateUiText("StatusBannerText", bannerBg.transform, font, "REACH THE OCEAN", 16, TextAnchor.MiddleCenter, Color.white);
            Stretch(statusBannerText.GetComponent<RectTransform>());

            // Top-Right Pause & Mute Buttons (Row 1)
            GameObject pauseBtnGo = CreateUiImage("PauseButton", hudRoot.transform, GetSprite(sprites, "UI_Icon_Pause"), Color.white);
            RectTransform pauseBtnRt = pauseBtnGo.GetComponent<RectTransform>();
            pauseBtnRt.anchorMin = new Vector2(1f, 1f);
            pauseBtnRt.anchorMax = new Vector2(1f, 1f);
            pauseBtnRt.pivot = new Vector2(1f, 1f);
            pauseBtnRt.anchoredPosition = new Vector2(-16f, -12f);
            pauseBtnRt.sizeDelta = new Vector2(44f, 44f);
            pauseButton = pauseBtnGo.AddComponent<Button>();

            GameObject muteBtnGo = CreateUiImage("MuteButton", hudRoot.transform, GetSprite(sprites, "UI_Icon_SoundOn"), Color.white);
            RectTransform muteBtnRt = muteBtnGo.GetComponent<RectTransform>();
            muteBtnRt.anchorMin = new Vector2(1f, 1f);
            muteBtnRt.anchorMax = new Vector2(1f, 1f);
            muteBtnRt.pivot = new Vector2(1f, 1f);
            muteBtnRt.anchoredPosition = new Vector2(-68f, -12f);
            muteBtnRt.sizeDelta = new Vector2(44f, 44f);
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

            // Epilogue Sea Backdrop (responsive portrait/landscape backdrop behind WinPanel)
            Sprite seaLand = GetSprite(sprites, "Epilogue_Sea_Backdrop_0");
            Sprite seaPort = GetSprite(sprites, "Epilogue_Sea_Backdrop_portrait_0");
            Sprite seaSprite = seaPort ?? seaLand;
            GameObject seaBgGo = CreateUiImage("EpilogueSeaBackdrop", canvasGo.transform, seaSprite, Color.white);
            Stretch(seaBgGo.GetComponent<RectTransform>());
            AspectRatioFitter seaFitter = seaBgGo.AddComponent<AspectRatioFitter>();
            seaFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            seaFitter.aspectRatio = seaSprite != null && seaSprite.rect.height > 0f
                ? seaSprite.rect.width / seaSprite.rect.height
                : (9f / 16f);
            ResponsiveBackdrop seaResp = seaBgGo.AddComponent<ResponsiveBackdrop>();
            seaResp.Configure(seaLand, seaPort);
            seaBgGo.SetActive(false);

            winPanel = CreateModalPanel("WinPanel", canvasGo.transform, modalSprite, playBtnSprite, homeSprite, font,
                "BAY OF BENGAL REACHED!", "Reached the Bay of Bengal with Flow remaining!", "Play Again",
                out winDetailsText, out playAgainButton, out winHomeButton);

            // Epilogue water-cycle animation inside WinPanel
            GameObject epilogueGo = new GameObject("EpilogueSequence");
            epilogueGo.transform.SetParent(winPanel.transform, false);
            RectTransform epRt = epilogueGo.AddComponent<RectTransform>();
            Stretch(epRt);
            GameObject cloudGo = CreateUiImage("EpilogueCloud", epilogueGo.transform, GetSprite(sprites, "Prop_StormCloud"), Color.white);
            cloudGo.GetComponent<Image>().preserveAspect = true;
            RectTransform cloudRt = cloudGo.GetComponent<RectTransform>();
            cloudRt.anchorMin = new Vector2(0.5f, 1f);
            cloudRt.anchorMax = new Vector2(0.5f, 1f);
            cloudRt.anchoredPosition = new Vector2(0f, 38f);
            cloudRt.sizeDelta = new Vector2(150f, 80f);

            Sprite[] evapFrames = new[] { GetSprite(sprites, "FX_Evaporation_0"), GetSprite(sprites, "FX_Evaporation_1") };
            GameObject evapGo = CreateUiImage("EpilogueEvaporation", epilogueGo.transform, evapFrames[0], Color.white);
            evapGo.GetComponent<Image>().preserveAspect = true;
            RectTransform evapRt = evapGo.GetComponent<RectTransform>();
            evapRt.anchorMin = new Vector2(0.5f, 0.5f);
            evapRt.anchorMax = new Vector2(0.5f, 0.5f);
            evapRt.anchoredPosition = new Vector2(0f, -25f);
            evapRt.sizeDelta = new Vector2(90f, 70f);

            Text epLabel = CreateUiText("EpilogueLabel", epilogueGo.transform, font, "", 14, TextAnchor.MiddleCenter, new Color(0.75f, 0.95f, 1f, 1f));
            RectTransform epLblRt = epLabel.GetComponent<RectTransform>();
            epLblRt.anchorMin = new Vector2(0.5f, 0.5f);
            epLblRt.anchorMax = new Vector2(0.5f, 0.5f);
            epLblRt.anchoredPosition = new Vector2(0f, -20f);
            epLblRt.sizeDelta = new Vector2(400f, 24f);

            epilogueController = winPanel.AddComponent<EpilogueController>();
            SerializedObject epSo = new SerializedObject(epilogueController);
            epSo.FindProperty("seaBackdrop").objectReferenceValue = seaBgGo;
            epSo.FindProperty("evaporationRect").objectReferenceValue = evapRt;
            epSo.FindProperty("evaporationImage").objectReferenceValue = evapGo.GetComponent<Image>();
            SetSpriteArray(epSo.FindProperty("evaporationFrames"), evapFrames);
            epSo.FindProperty("cloudRect").objectReferenceValue = cloudRt;
            epSo.FindProperty("epilogueLabel").objectReferenceValue = epLabel;
            epSo.ApplyModifiedPropertiesWithoutUndo();
            winPanel.SetActive(false);

            // --- TITLE SCREEN ---
            titlePanel = new GameObject("TitlePanel");
            titlePanel.transform.SetParent(canvasGo.transform, false);
            RectTransform titlePanelRt = titlePanel.AddComponent<RectTransform>();
            Stretch(titlePanelRt);
            titlePanel.AddComponent<RectMask2D>();

            Sprite menuLand = GetSprite(sprites, "UI_Menu_Backdrop_0");
            Sprite menuPort = GetSprite(sprites, "UI_Menu_Backdrop_portrait_0");
            Sprite backdropSprite = menuPort ?? menuLand;
            GameObject backdropGo = CreateUiImage("TitleBackdrop", titlePanel.transform, backdropSprite, Color.white);
            Stretch(backdropGo.GetComponent<RectTransform>());
            AspectRatioFitter bgFitter = backdropGo.AddComponent<AspectRatioFitter>();
            bgFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            bgFitter.aspectRatio = backdropSprite != null && backdropSprite.rect.height > 0f
                ? backdropSprite.rect.width / backdropSprite.rect.height
                : (9f / 16f);
            ResponsiveBackdrop titleResp = backdropGo.AddComponent<ResponsiveBackdrop>();
            titleResp.Configure(menuLand, menuPort);

            GameObject logoGo = CreateUiImage("TitleLogo", titlePanel.transform, GetSprite(sprites, "UI_Title_Logo"), Color.white);
            logoGo.GetComponent<Image>().preserveAspect = true;
            RectTransform logoRt = logoGo.GetComponent<RectTransform>();
            logoRt.anchorMin = new Vector2(0.5f, 0.7f);
            logoRt.anchorMax = new Vector2(0.5f, 0.7f);
            logoRt.sizeDelta = new Vector2(560f, 220f);
            logoRt.localScale = Vector3.one;
            logoRt.localRotation = Quaternion.identity;

            GameObject playBtnGo = CreateUiImage("PlayButton", titlePanel.transform, playBtnSprite, Color.white);
            playBtnGo.GetComponent<Image>().preserveAspect = true;
            RectTransform playBtnRt = playBtnGo.GetComponent<RectTransform>();
            playBtnRt.anchorMin = new Vector2(0.5f, 0.25f);
            playBtnRt.anchorMax = new Vector2(0.5f, 0.25f);
            playBtnRt.sizeDelta = new Vector2(240f, 68f);
            playButton = playBtnGo.AddComponent<Button>();
            Text playTxt = CreateUiText("Label", playBtnGo.transform, font, "PLAY", 28, TextAnchor.MiddleCenter, Color.white);
            Stretch(playTxt.GetComponent<RectTransform>());

            // --- INTRO VIDEO CUTSCENE PANEL ---
            GameObject introPanel = new GameObject("IntroPanel");
            introPanel.transform.SetParent(canvasGo.transform, false);
            Stretch(introPanel.AddComponent<RectTransform>());
            Image blackBg = introPanel.AddComponent<Image>();
            blackBg.color = Color.black;
            introPanel.AddComponent<RectMask2D>();

            GameObject rawGo = new GameObject("VideoSurface");
            rawGo.transform.SetParent(introPanel.transform, false);
            RawImage rawImg = rawGo.AddComponent<RawImage>();
            Stretch(rawGo.GetComponent<RectTransform>());
            AspectRatioFitter vidFitter = rawGo.AddComponent<AspectRatioFitter>();
            vidFitter.aspectMode = AspectRatioFitter.AspectMode.FitInParent;
            vidFitter.aspectRatio = 16f / 9f;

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
            introSo.FindProperty("videoAspectFitter").objectReferenceValue = vidFitter;
            introSo.FindProperty("videoPlayer").objectReferenceValue = vp;
            introSo.FindProperty("skipButton").objectReferenceValue = skipBtn;
            introSo.ApplyModifiedPropertiesWithoutUndo();
            introPanel.SetActive(false);

            // --- IN-ENGINE SOIL CUTAWAY PANEL ---
            soilCutaway = BuildSoilCutawayPanel(canvasGo.transform, sprites, playBtnSprite, font);
        }

        private static SoilCutawayController BuildSoilCutawayPanel(
            Transform parent, Dictionary<string, Sprite> sprites, Sprite btnSprite, Font font)
        {
            GameObject panel = new GameObject("SoilCutawayPanel");
            panel.transform.SetParent(parent, false);
            Stretch(panel.AddComponent<RectTransform>());

            // Soil Cutaway Backdrop (portrait cross-section)
            Sprite cutSprite = GetSprite(sprites, "SoilCutaway_Backdrop_0");
            GameObject skyGo = CreateUiImage("CutawaySky", panel.transform, cutSprite, Color.white);
            Stretch(skyGo.GetComponent<RectTransform>());
            AspectRatioFitter cutFitter = skyGo.AddComponent<AspectRatioFitter>();
            cutFitter.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
            cutFitter.aspectRatio = cutSprite != null && cutSprite.rect.height > 0f
                ? cutSprite.rect.width / cutSprite.rect.height
                : (9f / 16f);
            Image skyImg = skyGo.GetComponent<Image>();

            // Soil cross-section layers (topsoil -> narrow pores -> saturated aquifer)
            GameObject topsoil = CreateUiImage("CutawayTopsoil", panel.transform, GetSprite(sprites, "Tile_Topsoil_Rich"), Color.white);
            RectTransform topRt = topsoil.GetComponent<RectTransform>();
            topRt.anchorMin = new Vector2(0f, 0.55f);
            topRt.anchorMax = new Vector2(1f, 0.72f);
            topRt.offsetMin = Vector2.zero;
            topRt.offsetMax = Vector2.zero;

            GameObject pores = CreateUiImage("CutawayPores", panel.transform, GetSprite(sprites, "Tile_Soil_NarrowPores"), Color.white);
            RectTransform poresRt = pores.GetComponent<RectTransform>();
            poresRt.anchorMin = new Vector2(0f, 0.28f);
            poresRt.anchorMax = new Vector2(1f, 0.55f);
            poresRt.offsetMin = Vector2.zero;
            poresRt.offsetMax = Vector2.zero;

            GameObject aquifer = CreateUiImage("CutawayAquifer", panel.transform, GetSprite(sprites, "Tile_Aquifer_Saturated"), Color.white);
            RectTransform aqRt = aquifer.GetComponent<RectTransform>();
            aqRt.anchorMin = new Vector2(0f, 0f);
            aqRt.anchorMax = new Vector2(1f, 0.28f);
            aqRt.offsetMin = Vector2.zero;
            aqRt.offsetMax = Vector2.zero;

            // Props: Leaf tip, Worm burrow, Aquifer crack, Valley seep
            GameObject leafTip = CreateUiImage("CutawayLeaf", panel.transform, GetSprite(sprites, "Prop_StartingLeaf"), Color.white);
            leafTip.GetComponent<Image>().preserveAspect = true;
            RectTransform leafRt = leafTip.GetComponent<RectTransform>();
            leafRt.anchorMin = new Vector2(0.15f, 0.8f);
            leafRt.anchorMax = new Vector2(0.15f, 0.8f);
            leafRt.sizeDelta = new Vector2(200f, 120f);

            GameObject burrow = CreateUiImage("CutawayWormBurrow", panel.transform, GetSprite(sprites, "Prop_WormBurrow"), Color.white);
            burrow.GetComponent<Image>().preserveAspect = true;
            RectTransform burRt = burrow.GetComponent<RectTransform>();
            burRt.anchorMin = new Vector2(0.45f, 0.42f);
            burRt.anchorMax = new Vector2(0.45f, 0.42f);
            burRt.sizeDelta = new Vector2(220f, 110f);

            GameObject crack = CreateUiImage("CutawayCrack", panel.transform, GetSprite(sprites, "Prop_Aquifer_Crack"), Color.white);
            crack.GetComponent<Image>().preserveAspect = true;
            RectTransform crkRt = crack.GetComponent<RectTransform>();
            crkRt.anchorMin = new Vector2(0.65f, 0.22f);
            crkRt.anchorMax = new Vector2(0.65f, 0.22f);
            crkRt.sizeDelta = new Vector2(200f, 110f);

            GameObject seep = CreateUiImage("CutawaySeep", panel.transform, GetSprite(sprites, "Prop_Valley_Seep"), Color.white);
            seep.GetComponent<Image>().preserveAspect = true;
            RectTransform seepRt = seep.GetComponent<RectTransform>();
            seepRt.anchorMin = new Vector2(0.85f, 0.16f);
            seepRt.anchorMax = new Vector2(0.85f, 0.16f);
            seepRt.sizeDelta = new Vector2(180f, 120f);

            // Animated Drop traveling through waypoints
            GameObject dropGo = CreateUiImage("CutawayDrop", panel.transform, GetSprite(sprites, "Player_UndergroundCluster"), Color.white);
            dropGo.GetComponent<Image>().preserveAspect = true;
            RectTransform dropRt = dropGo.GetComponent<RectTransform>();
            dropRt.anchorMin = new Vector2(0.5f, 0.5f);
            dropRt.anchorMax = new Vector2(0.5f, 0.5f);
            dropRt.sizeDelta = new Vector2(54f, 54f);

            RectTransform wp0 = CreateWaypoint("WP_Leaf", panel.transform, new Vector2(-380f, 200f));
            RectTransform wp1 = CreateWaypoint("WP_Pores", panel.transform, new Vector2(-240f, 70f));
            RectTransform wp2 = CreateWaypoint("WP_Burrow", panel.transform, new Vector2(-60f, -35f));
            RectTransform wp3 = CreateWaypoint("WP_Aquifer", panel.transform, new Vector2(180f, -150f));
            RectTransform wp4 = CreateWaypoint("WP_Seep", panel.transform, new Vector2(410f, -195f));

            // Rain veil (fades to 0 during dry-weather time jump)
            GameObject veilGo = CreateUiImage("CutawayRainVeil", panel.transform, null, new Color(0.15f, 0.28f, 0.42f, 0.45f));
            Stretch(veilGo.GetComponent<RectTransform>());
            Image veilImg = veilGo.GetComponent<Image>();

            // Time-jump badge
            Text timeLabel = CreateUiText("CutawayTimeLabel", panel.transform, font, "MONSOON RAIN SOAKING IN...", 20, TextAnchor.UpperLeft, Color.white);
            RectTransform timeRt = timeLabel.GetComponent<RectTransform>();
            timeRt.anchorMin = new Vector2(0f, 1f);
            timeRt.anchorMax = new Vector2(0f, 1f);
            timeRt.pivot = new Vector2(0f, 1f);
            timeRt.anchoredPosition = new Vector2(28f, -24f);
            timeRt.sizeDelta = new Vector2(500f, 36f);

            // Caption bar at bottom
            GameObject capBg = CreateUiImage("CutawayCaptionBg", panel.transform, null, new Color(0f, 0f, 0f, 0.72f));
            RectTransform capBgRt = capBg.GetComponent<RectTransform>();
            capBgRt.anchorMin = new Vector2(0f, 0f);
            capBgRt.anchorMax = new Vector2(1f, 0f);
            capBgRt.pivot = new Vector2(0.5f, 0f);
            capBgRt.anchoredPosition = new Vector2(0f, 0f);
            capBgRt.sizeDelta = new Vector2(0f, 84f);

            Text capText = CreateUiText("CutawayCaptionText", capBg.transform, font, "", 19, TextAnchor.MiddleCenter, Color.white);
            RectTransform capTxtRt = capText.GetComponent<RectTransform>();
            capTxtRt.anchorMin = Vector2.zero;
            capTxtRt.anchorMax = Vector2.one;
            capTxtRt.offsetMin = new Vector2(36f, 8f);
            capTxtRt.offsetMax = new Vector2(-36f, -8f);

            // Top-right >> Skip button
            GameObject skipGo = CreateUiImage("CutawaySkipButton", panel.transform, btnSprite, Color.white);
            RectTransform skipRt = skipGo.GetComponent<RectTransform>();
            skipRt.anchorMin = new Vector2(1f, 1f);
            skipRt.anchorMax = new Vector2(1f, 1f);
            skipRt.pivot = new Vector2(1f, 1f);
            skipRt.anchoredPosition = new Vector2(-24f, -20f);
            skipRt.sizeDelta = new Vector2(120f, 46f);
            Button skipBtn = skipGo.AddComponent<Button>();
            Text skipLbl = CreateUiText("Label", skipGo.transform, font, ">>", 22, TextAnchor.MiddleCenter, Color.white);
            Stretch(skipLbl.GetComponent<RectTransform>());

            SoilCutawayController ctrl = panel.AddComponent<SoilCutawayController>();
            SerializedObject so = new SerializedObject(ctrl);
            so.FindProperty("cutawayPanel").objectReferenceValue = panel;
            so.FindProperty("skyBackdropImage").objectReferenceValue = skyImg;
            so.FindProperty("rainVeilImage").objectReferenceValue = veilImg;
            so.FindProperty("dropIconRect").objectReferenceValue = dropRt;
            RectTransform[] wps = new[] { wp0, wp1, wp2, wp3, wp4 };
            SerializedProperty wpProp = so.FindProperty("pathWaypoints");
            wpProp.arraySize = wps.Length;
            for (int i = 0; i < wps.Length; i++)
            {
                wpProp.GetArrayElementAtIndex(i).objectReferenceValue = wps[i];
            }
            so.FindProperty("captionText").objectReferenceValue = capText;
            so.FindProperty("timeJumpLabel").objectReferenceValue = timeLabel;
            so.FindProperty("skipButton").objectReferenceValue = skipBtn;
            so.ApplyModifiedPropertiesWithoutUndo();

            panel.SetActive(false);
            return ctrl;
        }

        private static RectTransform CreateWaypoint(string name, Transform parent, Vector2 anchoredPos)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = Vector2.zero;
            return rt;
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

            Text titleTxt = CreateUiText("Title", panel.transform, font, title, 24, TextAnchor.MiddleCenter, Color.white);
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

            SpriteAtlasPackingSettings packing = atlas.GetPackingSettings();
            packing.enableRotation = false;
            packing.enableTightPacking = false;
            atlas.SetPackingSettings(packing);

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
