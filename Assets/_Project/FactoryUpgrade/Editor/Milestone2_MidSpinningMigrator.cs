using System.IO;
using CNC.DigitalTwin;
using CNC.TrainAR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>在前纺基础上接入并条、精梳和粗纱主机及条筒转运路线。</summary>
    public static class Milestone2_MidSpinningMigrator
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string CatalogPath = "Assets/_Project/Configs/WorkshopCatalog.asset";
        private const string CaptureOutDir = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\renders_milestone2";

        // 第一车间中纺设备定位基准
        private static readonly Vector3 ST04HeroPos  = new Vector3(122.5f, 1.10f, 108.0f);
        private static readonly Vector3 ST04Unit2Pos = new Vector3(122.5f, 1.10f, 144.0f);
        private static readonly Vector3 ST04Euler    = new Vector3(0f, 270f, 0f); // 剖面朝正 X 通道

        private static readonly Vector3 ST05HeroPos  = new Vector3(54.0f, 1.10f, 196.0f);
        private static readonly Vector3 ST05Unit2Pos = new Vector3(96.0f, 1.10f, 196.0f);
        private static readonly Vector3 ST05Euler    = new Vector3(0f, 180f, 0f); // 剖面朝正 Z 北侧通道

        private static readonly Vector3 ST06HeroPos  = new Vector3(45.9f, 1.10f, 132.0f);
        private static readonly Vector3 ST06Euler    = new Vector3(0f, 90f, 0f);  // 剖面朝负 X 中央广场

        private static readonly Vector3 FactoryScale = new Vector3(3.80f, 3.80f, 3.80f);

        [MenuItem("CNC TrainAR/Milestone 2: Build & Integrate Mid-Spinning Loop (ST-04 + ST-05 + ST-06 + AGVs + Overhead Rail)")]
        public static void RunMilestone2AndCapture()
        {
            BuildAndIntegrate();
            CaptureMilestone2Verification();
        }

        public static void BuildAndIntegrate()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();
            var st04Prefab = ST04_DrawFrameBuilder.BuildPrefab();
            var st05Prefab = ST05_ComberBuilder.BuildPrefab();
            var st06HeroPrefab = ST06_RovingFrameBuilder.BuildHeroPrefab();
            var st06ExtPrefab = ST06_RovingFrameBuilder.BuildExtensionBayPrefab();

            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            // 隐藏旧并条、精梳和粗纱设备
            foreach (var oldName in new[]
            {
                "卷筒储存(1)", "分卷机-02", "棉线", "Beacon_ST-04_末道并条",
                "BigJuan", "梳卷一体（1） (2)", "Cube (2)", "卷筒储存(1) (1)", "棉线2", "分卷机(1)", "Beacon_ST-05_精梳工序",
                "产线01", "产线01 (1)", "飞架01", "弯道飞架", "挂载", "Beacon_ST-06_粗纱工序"
            })
            {
                var go = GameObject.Find(oldName);
                if (go != null) { go.SetActive(false); EditorUtility.SetDirty(go); }
            }
            // 只隐藏指定位置的两台旧设备
            foreach (var rootGo in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (rootGo.name == "Cube")
                {
                    Vector3 p = rootGo.transform.position;
                    if (Vector3.Distance(p, new Vector3(123.32f, 1.48f, 73.90f)) < 3.0f ||
                        Vector3.Distance(p, new Vector3(-17.20f, 24.70f, 11.10f)) < 3.0f)
                    {
                        rootGo.SetActive(false);
                        EditorUtility.SetDirty(rootGo);
                    }
                }
            }

            // 重建中纺分组
            DestroyIfExists("__MidSpinning_Upgraded");
            DestroyIfExists("__Logistics_MidSpinning");
            DestroyIfExists("__M2_BayLights");

            var midRoot = new GameObject("__MidSpinning_Upgraded");

            // 并条主机
            var st04HeroGo = (GameObject)PrefabUtility.InstantiatePrefab(st04Prefab, midRoot.transform);
            st04HeroGo.name = "ST04_DrawFrame_Hero";
            st04HeroGo.transform.position = ST04HeroPos;
            st04HeroGo.transform.eulerAngles = ST04Euler;
            st04HeroGo.transform.localScale = FactoryScale;
            var st04Hero = st04HeroGo.GetComponent<ST04_DrawFrameAnimator>();
            st04Hero.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            st04Hero.ApplyAllImmediate(0.30f);
            if (st04Hero.beaconGlowLight != null) st04Hero.beaconGlowLight.range = 9.0f;

            var st04Unit2Go = (GameObject)PrefabUtility.InstantiatePrefab(st04Prefab, midRoot.transform);
            st04Unit2Go.name = "ST04_DrawFrame_Unit2";
            st04Unit2Go.transform.position = ST04Unit2Pos;
            st04Unit2Go.transform.eulerAngles = ST04Euler;
            st04Unit2Go.transform.localScale = FactoryScale;
            var st04Unit2 = st04Unit2Go.GetComponent<ST04_DrawFrameAnimator>();
            st04Unit2.ApplyViewModeImmediate(TrainARViewMode.Solid);
            st04Unit2.ApplyAllImmediate(0.65f);
            if (st04Unit2.beaconGlowLight != null) st04Unit2.beaconGlowLight.range = 7.0f;

            // 精梳主机
            var st05HeroGo = (GameObject)PrefabUtility.InstantiatePrefab(st05Prefab, midRoot.transform);
            st05HeroGo.name = "ST05_Comber_Hero";
            st05HeroGo.transform.position = ST05HeroPos;
            st05HeroGo.transform.eulerAngles = ST05Euler;
            st05HeroGo.transform.localScale = FactoryScale;
            var st05Hero = st05HeroGo.GetComponent<ST05_ComberAnimator>();
            st05Hero.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            st05Hero.ApplyAllImmediate(0.28f);
            if (st05Hero.beaconGlowLight != null) st05Hero.beaconGlowLight.range = 9.0f;

            var st05Unit2Go = (GameObject)PrefabUtility.InstantiatePrefab(st05Prefab, midRoot.transform);
            st05Unit2Go.name = "ST05_Comber_Unit2";
            st05Unit2Go.transform.position = ST05Unit2Pos;
            st05Unit2Go.transform.eulerAngles = ST05Euler;
            st05Unit2Go.transform.localScale = FactoryScale;
            var st05Unit2 = st05Unit2Go.GetComponent<ST05_ComberAnimator>();
            st05Unit2.ApplyViewModeImmediate(TrainARViewMode.Solid);
            st05Unit2.ApplyAllImmediate(0.72f);
            if (st05Unit2.beaconGlowLight != null) st05Unit2.beaconGlowLight.range = 7.0f;

            // 十二锭粗纱主机
            var st06HeroGo = (GameObject)PrefabUtility.InstantiatePrefab(st06HeroPrefab, midRoot.transform);
            st06HeroGo.name = "ST06_RovingFrame_Hero";
            st06HeroGo.transform.position = ST06HeroPos;
            st06HeroGo.transform.eulerAngles = ST06Euler;
            st06HeroGo.transform.localScale = FactoryScale;
            var st06Hero = st06HeroGo.GetComponent<ST06_RovingFrameAnimator>();
            st06Hero.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            st06Hero.ApplyAllImmediate(0.30f);
            if (st06Hero.beaconGlowLight != null) st06Hero.beaconGlowLight.range = 9.5f;

            ST06_RovingFrameBuilder.PlaceFollowers(st06Hero, st06ExtPrefab);

            // 查找链路 3 的梳棉供料端
            var st03HeroGo = GameObject.Find("ST03_CardingMachine_Hero");
            var st03HeroAdapter = st03HeroGo != null ? st03HeroGo.GetComponent<ST03_CardingUnitAdapter>() : null;

            // 构建中纺物流链路
            var logRoot = new GameObject("__Logistics_MidSpinning");

            // 链路 3 从梳棉圈条器出发
            Vector3[] link3Out =
            {
                new Vector3(140.55f, 1.10f, 50.60f), // 为取货辊道留出间距
                new Vector3(122.50f, 1.10f, 50.60f),
                new Vector3(122.50f, 1.10f, 90.40f)  // 为卸货辊道留出间距
            };
            Vector3[] link3Ret =
            {
                new Vector3(122.50f, 1.10f, 90.40f),
                new Vector3(113.50f, 1.10f, 90.40f),
                new Vector3(113.50f, 1.10f, 55.60f),
                new Vector3(140.55f, 1.10f, 55.60f),
                new Vector3(140.55f, 1.10f, 50.60f)
            };
            MidSpinningLogisticsBuilder.BuildSliverAgvLink(
                logRoot.transform, "Link3_ST03_to_ST04_SliverAGV",
                link3Out, link3Ret,
                upstreamMachinePort: new Vector3(140.55f, 1.10f, 44.50f),
                downstreamMachinePort: new Vector3(122.50f, 1.10f, 96.40f),
                vehicleCount: 2, upstreamUnit: st03HeroAdapter, downstreamUnit: st04Hero, mats: mats);

            // 链路 4 保持在 X 为 62.5 的东侧
            Vector3[] link4Out =
            {
                new Vector3(113.50f, 1.10f, 115.45f), // 并条圈条器旁的取货位
                new Vector3(113.50f, 1.10f, 185.50f),
                new Vector3(62.50f,  1.10f, 185.50f),
                new Vector3(62.50f,  1.10f, 187.20f)  // 精梳机后方卸货位
            };
            Vector3[] link4Ret =
            {
                new Vector3(62.50f,  1.10f, 187.20f),
                new Vector3(69.00f,  1.10f, 187.20f),
                new Vector3(69.00f,  1.10f, 181.80f),
                new Vector3(109.20f, 1.10f, 181.80f),
                new Vector3(109.20f, 1.10f, 115.45f),
                new Vector3(113.50f, 1.10f, 115.45f)
            };
            MidSpinningLogisticsBuilder.BuildSliverAgvLink(
                logRoot.transform, "Link4_ST04_to_ST05_SliverAGV",
                link4Out, link4Ret,
                upstreamMachinePort: new Vector3(118.60f, 1.10f, 115.45f),
                downstreamMachinePort: new Vector3(62.50f, 1.10f, 192.80f),
                vehicleCount: 2, upstreamUnit: st04Hero, downstreamUnit: st05Hero, mats: mats);

            // 链路 5 位于链路 4 西侧，X 不超过 61.5
            Vector3[] link5Out =
            {
                new Vector3(38.60f, 1.10f, 196.00f), // 取货口辊道净距
                new Vector3(38.60f, 1.10f, 176.50f),
                new Vector3(56.80f, 1.10f, 176.50f),
                new Vector3(56.80f, 1.10f, 132.00f)  // 卸货口辊道净距
            };
            Vector3[] link5Ret =
            {
                new Vector3(56.80f, 1.10f, 132.00f),
                new Vector3(61.50f, 1.10f, 132.00f),
                new Vector3(61.50f, 1.10f, 171.50f),
                new Vector3(43.80f, 1.10f, 171.50f),
                new Vector3(43.80f, 1.10f, 189.00f),
                new Vector3(38.60f, 1.10f, 189.00f),
                new Vector3(38.60f, 1.10f, 196.00f)
            };
            MidSpinningLogisticsBuilder.BuildSliverAgvLink(
                logRoot.transform, "Link5_ST05_to_ST06_SliverAGV",
                link5Out, link5Ret,
                upstreamMachinePort: new Vector3(44.58f, 1.10f, 196.00f),
                downstreamMachinePort: new Vector3(51.40f, 1.10f, 132.00f),
                vehicleCount: 2, upstreamUnit: st05Hero, downstreamUnit: st06Hero, mats: mats);

            // 链路 6 的粗细联吊轨
            MidSpinningLogisticsBuilder.BuildOverheadRovingRail(
                logRoot.transform, "Link6_ST06_to_ST07_OverheadBobbinRail",
                xEast: 44.5f, xWest: -7.5f, zNorth: 144.0f, zSouth: 120.0f, railY: 14.8f,
                carrierCount: 24, upstreamUnit: st06Hero, downstreamUnit: null, mats: mats);

            // 高位补光
            var lightsRoot = new GameObject("__M2_BayLights");
            CreatePointLight(lightsRoot.transform, "ST04_HeroKeyLight", new Vector3(135.5f, 13.5f, 108.0f), 54f, 6.2f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST04_HeroCavityFill", new Vector3(131.0f, 5.8f, 108.0f), 28f, 3.8f, new Color(1.0f, 0.99f, 0.96f));
            CreatePointLight(lightsRoot.transform, "ST05_HeroKeyLight", new Vector3(54.0f, 13.8f, 209.5f), 56f, 6.4f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST05_HeroCavityFill", new Vector3(54.0f, 5.6f, 204.5f), 30f, 4.0f, new Color(1.0f, 0.99f, 0.96f));
            CreatePointLight(lightsRoot.transform, "ST06_HeroKeyLight", new Vector3(30.5f, 14.5f, 132.0f), 64f, 6.6f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST06_HeroCavityFill", new Vector3(36.0f, 6.2f, 132.0f), 34f, 4.2f, new Color(1.0f, 0.99f, 0.96f));
            CreatePointLight(lightsRoot.transform, "Link6_RailShowcaseLight", new Vector3(18.0f, 18.5f, 132.0f), 58f, 4.5f, new Color(0.99f, 0.99f, 1.0f));

            // 同步工艺目录与交互区域
            var catalog = AssetDatabase.LoadAssetAtPath<WorkshopCatalog>(CatalogPath);
            if (catalog != null && catalog.stations != null && catalog.stations.Count >= 6)
            {
                var st04 = catalog.stations[3];
                st04.worldPosition = new Vector3(122.5f, 5.8f, 108.0f);
                st04.focusCameraPos = new Vector3(145.0f, 11.2f, 112.0f);
                st04.focusLookAtPos = new Vector3(122.5f, 5.2f, 108.0f);
                st04.sceneTargetNames = new[] { "ST04_DrawFrame_Hero", "ST04_DrawFrame_Unit2" };

                var st05 = catalog.stations[4];
                st05.worldPosition = new Vector3(54.0f, 6.0f, 196.0f);
                st05.focusCameraPos = new Vector3(50.0f, 11.5f, 222.0f);
                st05.focusLookAtPos = new Vector3(54.0f, 5.5f, 196.0f);
                st05.sceneTargetNames = new[] { "ST05_Comber_Hero", "ST05_Comber_Unit2" };

                var st06 = catalog.stations[5];
                st06.worldPosition = new Vector3(45.9f, 6.8f, 132.0f);
                st06.focusCameraPos = new Vector3(18.0f, 12.2f, 138.0f);
                st06.focusLookAtPos = new Vector3(45.9f, 6.0f, 132.0f);
                st06.sceneTargetNames = new[] { "ST06_RovingFrame_Hero", "ST06_ExtBay_North", "ST06_ExtBay_South" };

                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }

            UpdateInteractVolume("Interact_ST-04_末道并条", new Vector3(122.5f, 5.6f, 108.0f), new Vector3(11.0f, 11.0f, 24.0f), "末道并条机（并合匀整）");
            UpdateInteractVolume("Interact_ST-05_精梳工序", new Vector3(54.0f, 5.8f, 196.0f), new Vector3(25.0f, 11.0f, 11.0f), "高速精梳机（精梳提质）");
            UpdateInteractVolume("Interact_ST-06_粗纱工序", new Vector3(45.9f, 6.6f, 132.0f), new Vector3(14.0f, 12.5f, 34.0f), "悬锭粗纱机（牵伸加捻卷绕）");

            UpdateWorldMarker("Marker_ST-04_末道并条", new Vector3(122.5f, 12.8f, 108.0f), "末道并条机");
            UpdateWorldMarker("Marker_ST-05_精梳工序", new Vector3(54.0f, 13.0f, 196.0f), "高速精梳机");
            UpdateWorldMarker("Marker_ST-06_粗纱工序", new Vector3(45.9f, 14.2f, 132.0f), "悬锭粗纱机");

            // 注册中纺三台主机
            var sysRoot = GameObject.Find("__DigitalTwinSystem");
            if (sysRoot != null)
            {
                var singleHud = sysRoot.GetComponent<UnifiedSingleMachineHUD>();
                if (singleHud != null)
                {
                    singleHud.upgradedMachineUnits.RemoveAll(u => u == null || u is ST04_DrawFrameAnimator || u is ST05_ComberAnimator || u is ST06_RovingFrameAnimator);
                    singleHud.upgradedMachineUnits.Add(st04Hero);
                    singleHud.upgradedMachineUnits.Add(st05Hero);
                    singleHud.upgradedMachineUnits.Add(st06Hero);
                    EditorUtility.SetDirty(singleHud);
                }

                var lod = sysRoot.GetComponent<MachineProximityLOD>() ?? sysRoot.AddComponent<MachineProximityLOD>();
                lod.targetCamera = Camera.main ?? Object.FindObjectOfType<Camera>();
                EditorUtility.SetDirty(lod);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[M2 MIGRATE] Successfully built & integrated Milestone 2 Mid-Spinning Loop (ST-04 + ST-05 + ST-06 + Link 3/4/5 AGVs + Link 6 Overhead Rail)!");
        }

        [MenuItem("CNC TrainAR/Milestone 2: Capture 8-View 1080p Verification Suite")]
        public static void CaptureMilestone2Verification()
        {
            Directory.CreateDirectory(CaptureOutDir);
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var mainCam = Camera.main ?? Object.FindObjectOfType<Camera>();
            var factoryHud = Object.FindObjectOfType<DigitalTwinHUD>(true);
            var singleHud = Object.FindObjectOfType<UnifiedSingleMachineHUD>(true);
            var markersRoot = GameObject.Find("WorldMarkers_Root");

            if (mainCam == null || singleHud == null)
            {
                Debug.LogError("[M2 VERIFY] Missing mainCam or singleHud!");
                return;
            }

            singleHud.targetCamera = mainCam;
            singleHud.RebuildUnitRegistry();

            // 中纺全景
            if (factoryHud != null)
            {
                factoryHud.useMinimalistSingleMachineHUD = true;
                factoryHud.SetSingleMachineOverlayActive(false);
                if (factoryHud.rightPanelRoot != null) factoryHud.rightPanelRoot.SetActive(false);
                if (factoryHud.fpsHintBanner != null) factoryHud.fpsHintBanner.SetActive(false);
                if (markersRoot != null) markersRoot.SetActive(true);
                RenderWithCanvas(mainCam, factoryHud.GetComponent<Canvas>(),
                    new Vector3(134.0f, 22.8f, 244.0f), new Vector3(68.0f, 6.2f, 146.0f), 58f,
                    Path.Combine(CaptureOutDir, "01_M2_MidSpinning_FullLoop_Overview.png"));
            }

            // 切换单机界面
            if (factoryHud != null) factoryHud.SetSingleMachineOverlayActive(true);
            if (markersRoot != null) markersRoot.SetActive(false);
            var cinemaCanvas = singleHud.BuildHudNow(true);

            // 并条结构页
            singleHud.EnterStation(3, true);
            singleHud.SetUnitOverviewImmediate();
            if (singleHud.ActiveUnit != null) singleHud.ActiveUnit.SetFocusedParts(null);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "02_M2_ST04_DrawFrame_Stage1_Clean.png"));

            // 并条绕花故障
            singleHud.SwitchUnitModule(TrainingModule.FaultOps, true);
            singleHud.StartUnitFault(1, true, true);
            singleHud.OnFaultPrimaryAction(); // 检查违规提示
            singleHud.SetDetailsOpen(true);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "03_M2_ST04_Stage2_FaultB_RollerLapViolation.png"));

            // 精梳结构页
            singleHud.EnterStation(4, true);
            singleHud.SetUnitOverviewImmediate();
            if (singleHud.ActiveUnit != null) singleHud.ActiveUnit.SetFocusedParts(null);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "04_M2_ST05_Comber_Stage1_Clean.png"));

            // 精梳落棉故障
            singleHud.SwitchUnitModule(TrainingModule.FaultOps, true);
            singleHud.StartUnitFault(1, true, true);
            singleHud.SetDetailsOpen(true);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "05_M2_ST05_Stage2_FaultB_ExcessNoil.png"));

            // 悬锭粗纱机
            singleHud.EnterStation(5, true);
            singleHud.SetUnitOverviewImmediate();
            if (singleHud.ActiveUnit != null) singleHud.ActiveUnit.SetFocusedParts(null);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "06_M2_ST06_RovingFrame_Stage1_Clean.png"));

            // 粗纱断头故障
            singleHud.SwitchUnitModule(TrainingModule.FaultOps, true);
            singleHud.StartUnitFault(0, true, true);
            singleHud.OnFaultPrimaryAction(); // 检查锭翼转动时的违规提示
            singleHud.SetDetailsOpen(true);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "07_M2_ST06_Stage2_FaultA_FlyerBreakViolation.png"));

            // 粗纱主机特写
            if (cinemaCanvas != null) cinemaCanvas.gameObject.SetActive(false);
            RenderWithCanvas(mainCam, null,
                new Vector3(14.0f, 16.5f, 168.0f), new Vector3(26.0f, 10.5f, 130.0f), 54f,
                Path.Combine(CaptureOutDir, "08_M2_Link6_OverheadBobbinRail_Closeup.png"));

            // 重开已保存场景
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            Debug.Log("[M2 VERIFY] Captured all 8 Milestone 2 1920x1080 renders to " + CaptureOutDir);
        }

        private static void UpdateInteractVolume(string name, Vector3 pos, Vector3 size, string displayName)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            go.transform.position = pos;
            var bc = go.GetComponent<BoxCollider>();
            if (bc != null) bc.size = size;
            var inter = go.GetComponent<MachineInteractable>();
            if (inter != null)
            {
                inter.displayName = displayName;
                inter.disableMeshOverlay = true;
                inter.highlightRoot = null;
            }
            EditorUtility.SetDirty(go);
        }

        private static void UpdateWorldMarker(string name, Vector3 pos, string displayTitle)
        {
            var go = GameObject.Find(name);
            if (go == null) return;
            go.transform.position = pos;
            var wm = go.GetComponent<WorldStationMarker>();
            if (wm != null && wm.nameText != null) wm.nameText.text = displayTitle;
            EditorUtility.SetDirty(go);
        }

        private static void CreatePointLight(Transform parent, string name, Vector3 pos, float range, float intensity, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point; l.range = range; l.intensity = intensity; l.color = color;
            l.shadows = LightShadows.None;
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }

        private static void RenderWithCanvas(Camera cam, Canvas canvas, Vector3 camPos, Vector3 lookAt, float fov, string outPath)
        {
            cam.transform.position = camPos;
            cam.transform.LookAt(lookAt, Vector3.up);
            cam.fieldOfView = fov;
            RenderCurrentCameraWithCanvas(cam, canvas, outPath);
        }

        private static void RenderCurrentCameraWithCanvas(Camera cam, Canvas canvas, string outPath)
        {
            const int width = 1920, height = 1080;
            RenderMode origMode = canvas != null ? canvas.renderMode : RenderMode.ScreenSpaceOverlay;
            Camera origWorldCam = canvas != null ? canvas.worldCamera : null;
            float origPlane = canvas != null ? canvas.planeDistance : 100f;

            if (canvas != null)
            {
                canvas.renderMode = RenderMode.ScreenSpaceCamera;
                canvas.worldCamera = cam;
                canvas.planeDistance = 0.5f;
                Canvas.ForceUpdateCanvases();
            }

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            var prevTarget = cam.targetTexture;
            var prevActive = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());

            cam.targetTexture = prevTarget;
            RenderTexture.active = prevActive;
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);

            if (canvas != null)
            {
                canvas.renderMode = origMode;
                canvas.worldCamera = origWorldCam;
                canvas.planeDistance = origPlane;
            }
        }
    }
}
