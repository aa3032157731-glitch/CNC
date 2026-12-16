using System.IO;
using CNC.DigitalTwin;
using CNC.TrainAR;
using CNC.TrainAR.Editor;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>在中纺之后接入细纱、络筒及第二车间仓储，建立跨车间物流。</summary>
    public static class Milestone3_PostSpinningMigrator
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string CatalogPath = "Assets/_Project/Configs/WorkshopCatalog.asset";
        private const string CaptureOutDir = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\renders_milestone3";

        // 第一车间与第二车间分别使用独立地面标高
        private static readonly Vector3 ST07HeroPos = new Vector3(-16.2f, 1.10f, 132.0f);
        private static readonly Vector3 ST07Euler   = new Vector3(0f, 270f, 0f); // 剖面朝正 X 中央广场

        private static readonly Vector3 ST08HeroPos = new Vector3(-36.5f, 1.10f, 244.0f);
        private static readonly Vector3 ST08Euler   = new Vector3(0f, 270f, 0f); // 剖面朝正 X 络筒区

        private static readonly Vector3 ST09HeroPos = new Vector3(39.5f, 3.80f, 398.0f);
        private static readonly Vector3 ST09Euler   = Vector3.zero;              // 检测与机械臂位于仓库南侧

        private static readonly Vector3 FactoryScale = new Vector3(3.80f, 3.80f, 3.80f);

        [MenuItem("CNC TrainAR/Milestone 3: Build & Integrate Post-Spinning & Smart Warehouse (ST-07 + ST-08 + ST-09 + Link 7/8)")]
        public static void RunMilestone3AndCapture()
        {
            BuildAndIntegrate();
            CaptureMilestone3Verification();
        }

        public static void BuildAndIntegrate()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();
            var st07HeroPrefab = ST07_RingSpinningBuilder.BuildHeroPrefab();
            var st07ExtPrefab  = ST07_RingSpinningBuilder.BuildExtensionBayPrefab();
            var st08HeroPrefab = ST08_WindingBuilder.BuildHeroPrefab();
            var st08ExtPrefab  = ST08_WindingBuilder.BuildExtensionBayPrefab();
            var st09Prefab     = ST09_VisionWarehouseBuilder.BuildPrefab();

            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            // 隐藏旧后纺及仓储设备
            foreach (var oldName in new[]
            {
                "洗砂机01", "洗砂机01 (2)", "Beacon_ST-07_细纱成纱",
                "牢筒机", "牢筒机 (1)", "Beacon_ST-08_络筒成形",
                "agv", "agv (1)", "agv (2)", "agv (3)", "agv (4)", "agv (5)",
                "检测产线", "立体仓库", "__InspectionArms", "Beacon_ST-09_检测与立体库"
            })
            {
                var go = GameObject.Find(oldName);
                if (go != null) { go.SetActive(false); EditorUtility.SetDirty(go); }
            }
            foreach (var rootGo in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (rootGo.name == "挂载")
                {
                    rootGo.SetActive(false);
                    EditorUtility.SetDirty(rootGo);
                }
                else if (rootGo.name == "Plane (2)" && Vector3.Distance(rootGo.transform.position, new Vector3(20.05f, 16.00f, 372.94f)) < 3.0f)
                {
                    // 隐藏重叠的侧面海报
                    rootGo.SetActive(false);
                    EditorUtility.SetDirty(rootGo);
                }
                else if (rootGo.name == "Plane" && Vector3.Distance(rootGo.transform.position, new Vector3(57.07f, 16.01f, 372.94f)) < 3.0f)
                {
                    // 隐藏错向的旧标牌
                    rootGo.SetActive(false);
                    EditorUtility.SetDirty(rootGo);
                }
                else if (rootGo.name == "Plane (3)" && Vector3.Distance(rootGo.transform.position, new Vector3(38.74f, 15.84f, 401.70f)) < 3.5f)
                {
                    // 隐藏穿透墙面的单面标牌
                    rootGo.SetActive(false);
                    EditorUtility.SetDirty(rootGo);
                }
            }

            // 处理第一车间 007 号口
            var hall1Bldg = GameObject.Find("Building");
            if (hall1Bldg != null)
            {
                // 隐藏悬空旧平面
                var oldEntrySign = hall1Bldg.transform.Find("Plane");
                if (oldEntrySign != null) { oldEntrySign.gameObject.SetActive(false); EditorUtility.SetDirty(oldEntrySign.gameObject); }

                // 处理卷帘门组件
                foreach (var h1Part in new[] { "Shutter_007", "Shutter_Rail_007" })
                {
                    var tr = hall1Bldg.transform.Find(h1Part);
                    if (tr != null)
                    {
                        tr.gameObject.SetActive(false);
                        EditorUtility.SetDirty(tr.gameObject);
                    }
                }
            }

            var hall2Bldg = GameObject.Find("Building (1)");
            if (hall2Bldg != null)
            {
                // 第二车间的 007 号门保持关闭
                var d7Sus = hall2Bldg.transform.Find("Shutter_007/Shutter_Sus_007");
                if (d7Sus != null) { d7Sus.gameObject.SetActive(true); EditorUtility.SetDirty(d7Sus.gameObject); }

                // 开启 008 号入口和 009 号出口
                string[] openW2Parts =
                {
                    "Shutter_008", "Shutter_Sus_008", "Shutter_Glass_008", "Shutter_Rubber_009",
                    "Shutter_009", "Shutter_Sus_009", "Shutter_Glass_009", "Shutter_Rubber_010"
                };
                foreach (var pn in openW2Parts)
                {
                    var tr = hall2Bldg.transform.Find(pn);
                    if (tr != null)
                    {
                        tr.gameObject.SetActive(false);
                        EditorUtility.SetDirty(tr.gameObject);
                    }
                }
            }

            // 重建后纺分组
            DestroyIfExists("__PostSpinning_Upgraded");
            DestroyIfExists("__Logistics_PostSpinning");
            DestroyIfExists("__M3_BayLights");

            var postRoot = new GameObject("__PostSpinning_Upgraded");

            // 十六锭环锭细纱主机
            var st07HeroGo = (GameObject)PrefabUtility.InstantiatePrefab(st07HeroPrefab, postRoot.transform);
            st07HeroGo.name = "ST07_RingSpinning_Hero";
            st07HeroGo.transform.position = ST07HeroPos;
            st07HeroGo.transform.eulerAngles = ST07Euler;
            st07HeroGo.transform.localScale = FactoryScale;
            var st07Hero = st07HeroGo.GetComponent<ST07_RingSpinningAnimator>();
            st07Hero.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            st07Hero.ApplyAllImmediate(0.28f);
            if (st07Hero.beaconGlowLight != null) st07Hero.beaconGlowLight.range = 9.5f;

            RingBayBuilder.Place(st07Hero,st07ExtPrefab);

            // 八锭络筒主机
            var st08HeroGo = (GameObject)PrefabUtility.InstantiatePrefab(st08HeroPrefab, postRoot.transform);
            st08HeroGo.name = "ST08_Winding_Hero";
            st08HeroGo.transform.position = ST08HeroPos;
            st08HeroGo.transform.eulerAngles = ST08Euler;
            st08HeroGo.transform.localScale = FactoryScale;
            var st08Hero = st08HeroGo.GetComponent<ST08_WindingAnimator>();
            st08Hero.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            st08Hero.ApplyAllImmediate(0.30f);
            if (st08Hero.beaconGlowLight != null) st08Hero.beaconGlowLight.range = 9.5f;

            // 以 Z 为 244 的位置为中心换算占地
            var st08North = (GameObject)PrefabUtility.InstantiatePrefab(st08ExtPrefab, postRoot.transform);
            st08North.name = "ST08_ExtBay_North";
            st08North.transform.position = new Vector3(ST08HeroPos.x, 1.10f, 271.17f);
            st08North.transform.eulerAngles = ST08Euler;
            st08North.transform.localScale = FactoryScale;

            // 东侧副线朝西
            float[] st08EastZs = { 232.0f, 258.6f };
            for (int b = 0; b < st08EastZs.Length; b++)
            {
                var eBay = (GameObject)PrefabUtility.InstantiatePrefab(st08ExtPrefab, postRoot.transform);
                eBay.name = $"ST08_EastLine_Bay{b}";
                eBay.transform.position = new Vector3(-5.5f, 1.10f, st08EastZs[b]);
                eBay.transform.eulerAngles = new Vector3(0f, 90f, 0f);
                eBay.transform.localScale = FactoryScale;
            }

            // 视觉检测、分拣和立体库
            var st09HeroGo = (GameObject)PrefabUtility.InstantiatePrefab(st09Prefab, postRoot.transform);
            st09HeroGo.name = "ST09_VisionWarehouse_Hero";
            st09HeroGo.transform.position = ST09HeroPos;
            st09HeroGo.transform.eulerAngles = ST09Euler;
            st09HeroGo.transform.localScale = FactoryScale;
            var st09Hero = st09HeroGo.GetComponent<ST09_VisionWarehouseAnimator>();
            st09Hero.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            st09Hero.ApplyAllImmediate(0.28f);
            if (st09Hero.beaconGlowLight != null) st09Hero.beaconGlowLight.range = 10.5f;

            // 划定仓储作业区和步行区
            BuildWorkshop2WarehouseLogisticsDressing(postRoot.transform, mats);

            // 将链路 6 吊轨接入细纱机
            var midLogRoot = GameObject.Find("__Logistics_MidSpinning");
            var st06Hero = GameObject.Find("ST06_RovingFrame_Hero")?.GetComponent<ST06_RovingFrameAnimator>();
            if (midLogRoot != null)
            {
                var oldLink6 = midLogRoot.transform.Find("Link6_ST06_to_ST07_OverheadBobbinRail");
                if (oldLink6 != null) Object.DestroyImmediate(oldLink6.gameObject);
                MidSpinningLogisticsBuilder.BuildOverheadRovingRail(
                    midLogRoot.transform, "Link6_ST06_to_ST07_OverheadBobbinRail",
                    xEast: 44.5f, xWest: -16.2f, zNorth: 144.0f, zSouth: 120.0f, railY: 14.8f,
                    carrierCount: 26, upstreamUnit: st06Hero, downstreamUnit: st07Hero, mats: mats);
            }

            // 构建链路 7 钉盘输送带
            var logPostRoot = new GameObject("__Logistics_PostSpinning");

            // 统一交接高度为 2.72 米
            Vector3[] link7Waypoints =
            {
                new Vector3(-14.00f, 2.72f, 172.40f), // 细纱机北端钉盘出口
                new Vector3(-14.00f, 2.72f, 206.00f),
                new Vector3(-34.75f, 2.72f, 206.00f),
                new Vector3(-34.75f, 2.72f, 229.60f)  // 直达络筒机南端管纱库
            };
            PostSpinningLogisticsBuilder.BuildCopTrayConveyor(
                logPostRoot.transform, "Link7_ST07_to_ST08_CopConveyor", link7Waypoints, 24,
                st07Hero, st08Hero, mats);

            // 链路 8 使用独立往返车道
            Vector3[] link8Out =
            {
                new Vector3(-36.5f, 1.10f, 288.6f), // 络筒机下方接货
                new Vector3( 54.8f, 1.10f, 288.6f), // 对齐 007 号口左车道
                new Vector3( 54.8f, 1.10f, 315.8f), // 穿过第一车间门洞
                new Vector3( 50.6f, 3.80f, 346.2f), // 上坡至第二车间 008 号门中心
                new Vector3( 50.6f, 3.80f, 353.0f), // 驶离入口缓冲区
                new Vector3( 39.5f, 3.80f, 353.0f), // 对齐检测工位进料轴线
                new Vector3( 39.5f, 3.80f, 358.1f)  // 贴近视觉检测入口卸货
            };
            Vector3[] link8Ret =
            {
                new Vector3( 39.5f, 3.80f, 358.1f), // 离开卸货位
                new Vector3( 46.0f, 3.80f, 358.1f), // 向东避让进料线
                new Vector3( 60.3f, 3.80f, 358.2f), // 对准 009 号返回车道
                new Vector3( 60.3f, 3.80f, 346.2f), // 经 009 号门中心上坡道
                new Vector3( 62.4f, 1.10f, 315.8f), // 下坡穿过 007 号口右侧
                new Vector3( 62.4f, 1.10f, 297.5f), // 向西转入回程通道
                new Vector3(-36.5f, 1.10f, 297.5f),
                new Vector3(-36.5f, 1.10f, 288.6f)
            };
            PostSpinningLogisticsBuilder.BuildCrossHallAgvSystem(
                logPostRoot.transform, "Link8_ST08_to_ST09_CrossHallAGV", link8Out, link8Ret, 4,
                st08Hero, st09Hero, mats);

            // 后纺工位补光
            var lightsRoot = new GameObject("__M3_BayLights");
            CreatePointLight(lightsRoot.transform, "ST07_HeroKeyLight", new Vector3(0.0f, 14.5f, 132.0f), 64f, 6.6f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST07_HeroCavityFill", new Vector3(-6.5f, 6.2f, 132.0f), 34f, 4.2f, new Color(1.0f, 0.99f, 0.96f));
            CreatePointLight(lightsRoot.transform, "ST08_HeroKeyLight", new Vector3(-20.0f, 14.2f, 244.0f), 64f, 6.6f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST08_HeroCavityFill", new Vector3(-26.5f, 6.2f, 244.0f), 34f, 4.2f, new Color(1.0f, 0.99f, 0.96f));
            // 分拣入口与玻璃连廊
            CreatePointLight(lightsRoot.transform, "SortingPortal_EntryKey", new Vector3(59.7f, 12.2f, 304.0f), 55f, 4.8f, new Color(0.96f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "TransferBridge_MidLight", new Vector3(58.0f, 10.2f, 331.0f), 46f, 4.5f, new Color(0.98f, 0.99f, 1.0f));
            // 仓库内部高位照明
            CreatePointLight(lightsRoot.transform, "ST09_VisionTunnelKey", new Vector3(39.5f, 15.2f, 376.0f), 72f, 6.8f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST09_RobotCellFill", new Vector3(31.0f, 11.5f, 392.0f), 48f, 4.8f, new Color(1.0f, 0.99f, 0.96f));
            CreatePointLight(lightsRoot.transform, "ST09_ASRSAisleKey", new Vector3(39.5f, 15.8f, 420.0f), 88f, 7.6f, new Color(0.98f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST09_RacksBackFill", new Vector3(39.5f, 14.5f, 442.0f), 78f, 5.8f, new Color(0.98f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "W2_WestDispatchKey", new Vector3(11.0f, 14.2f, 398.0f), 64f, 5.2f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "W2_EastWalkwayFill", new Vector3(66.0f, 14.2f, 412.0f), 64f, 4.8f, new Color(0.97f, 0.99f, 1.0f));

            // 更新工艺目录及交互区域
            var catalog = AssetDatabase.LoadAssetAtPath<WorkshopCatalog>(CatalogPath);
            if (catalog != null && catalog.stations != null && catalog.stations.Count >= 9)
            {
                var st07 = catalog.stations[6];
                st07.worldPosition = new Vector3(-16.2f, 6.8f, 132.0f);
                st07.focusCameraPos = new Vector3(11.0f, 12.2f, 138.0f);
                st07.focusLookAtPos = new Vector3(-16.2f, 6.0f, 132.0f);
                st07.sceneTargetNames = new[] { "ST07_RingSpinning_Hero", "ST07_ExtBay_North", "ST07_ExtBay_South" };

                var st08 = catalog.stations[7];
                st08.worldPosition = new Vector3(-36.5f, 6.8f, 244.0f);
                st08.focusCameraPos = new Vector3(-10.0f, 12.0f, 250.0f);
                st08.focusLookAtPos = new Vector3(-36.5f, 6.0f, 244.0f);
                st08.sceneTargetNames = new[] { "ST08_Winding_Hero", "ST08_ExtBay_North", "ST08_EastLine_Bay0" };

                var st09 = catalog.stations[8];
                st09.worldPosition = new Vector3(39.5f, 9.5f, 398.0f);
                st09.focusCameraPos = new Vector3(32.0f, 14.2f, 366.0f);
                st09.focusLookAtPos = new Vector3(39.5f, 8.8f, 404.0f);
                st09.sceneTargetNames = new[] { "ST09_VisionWarehouse_Hero" };

                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }

            UpdateInteractVolume("Interact_ST-07_细纱成纱", new Vector3(-16.2f, 6.6f, 132.0f), new Vector3(14.0f, 12.5f, 34.0f), "环锭细纱长车（成纱核心）");
            UpdateInteractVolume("Interact_ST-08_络筒成形", new Vector3(-36.5f, 6.6f, 244.0f), new Vector3(14.0f, 12.5f, 34.0f), "全自动络筒机（清纱成形）");
            UpdateInteractVolume("Interact_ST-09_检测与立体库", new Vector3(39.5f, 9.5f, 398.0f), new Vector3(38.0f, 14.0f, 52.0f), "智能视觉检测与立体仓储");

            UpdateWorldMarker("Marker_ST-07_细纱成纱", new Vector3(-16.2f, 14.2f, 132.0f), "环锭细纱长车");
            UpdateWorldMarker("Marker_ST-08_络筒成形", new Vector3(-36.5f, 14.2f, 244.0f), "全自动络筒机");
            UpdateWorldMarker("Marker_ST-09_检测与立体库", new Vector3(39.5f, 16.5f, 398.0f), "视觉检测与立体库");

            // 注册后纺及仓储主机
            var sysRoot = GameObject.Find("__DigitalTwinSystem");
            if (sysRoot != null)
            {
                var singleHud = sysRoot.GetComponent<UnifiedSingleMachineHUD>();
                if (singleHud != null)
                {
                    singleHud.upgradedMachineUnits.RemoveAll(u => u == null || u is ST07_RingSpinningAnimator || u is ST08_WindingAnimator || u is ST09_VisionWarehouseAnimator);
                    singleHud.upgradedMachineUnits.Add(st07Hero);
                    singleHud.upgradedMachineUnits.Add(st08Hero);
                    singleHud.upgradedMachineUnits.Add(st09Hero);
                    EditorUtility.SetDirty(singleHud);
                }

                var lod = sysRoot.GetComponent<MachineProximityLOD>() ?? sysRoot.AddComponent<MachineProximityLOD>();
                lod.targetCamera = Camera.main ?? Object.FindObjectOfType<Camera>();
                EditorUtility.SetDirty(lod);
            }

            IndustrialDetails.Apply();
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[M3 MIGRATE] Successfully built & integrated Milestone 3 (ST-07 + ST-08 + ST-09 + Link 6 dock + Link 7 Cop Conveyor + Link 8 Cross-Hall AGVs)! ALL 9/9 STATIONS COMPLETE!");
        }

        [MenuItem("CNC TrainAR/Milestone 3: Capture 9-View 1080p Verification Suite")]
        public static void CaptureMilestone3Verification()
        {
            Directory.CreateDirectory(CaptureOutDir);
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var mainCam = Camera.main ?? Object.FindObjectOfType<Camera>();
            var factoryHud = Object.FindObjectOfType<DigitalTwinHUD>(true);
            var singleHud = Object.FindObjectOfType<UnifiedSingleMachineHUD>(true);
            var markersRoot = GameObject.Find("WorldMarkers_Root");

            if (mainCam == null || singleHud == null)
            {
                Debug.LogError("[M3 VERIFY] Missing mainCam or singleHud!");
                return;
            }

            singleHud.targetCamera = mainCam;
            singleHud.RebuildUnitRegistry();

            // 后纺全景
            if (factoryHud != null)
            {
                factoryHud.useMinimalistSingleMachineHUD = true;
                factoryHud.SetSingleMachineOverlayActive(false);
                if (factoryHud.rightPanelRoot != null) factoryHud.rightPanelRoot.SetActive(false);
                if (factoryHud.fpsHintBanner != null) factoryHud.fpsHintBanner.SetActive(false);
                if (markersRoot != null) markersRoot.SetActive(true);
                RenderWithCanvas(mainCam, factoryHud.GetComponent<Canvas>(),
                    new Vector3(26.0f, 22.8f, 232.0f), new Vector3(-16.0f, 6.2f, 152.0f), 58f,
                    Path.Combine(CaptureOutDir, "01_M3_PostSpinning_Hall1_Overview.png"));
            }

            // 进入单机实训
            if (factoryHud != null) factoryHud.SetSingleMachineOverlayActive(true);
            if (markersRoot != null) markersRoot.SetActive(false);
            var cinemaCanvas = singleHud.BuildHudNow(true);

            // 细纱结构页
            singleHud.EnterStation(6, true);
            singleHud.SetUnitOverviewImmediate();
            if (singleHud.ActiveUnit != null) singleHud.ActiveUnit.SetFocusedParts(null);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "02_M3_ST07_RingSpinning_Stage1_Clean.png"));

            // 细纱断头故障
            singleHud.SwitchUnitModule(TrainingModule.FaultOps, true);
            singleHud.StartUnitFault(0, true, true);
            singleHud.OnFaultPrimaryAction();
            singleHud.SetDetailsOpen(true);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "03_M3_ST07_Stage2_FaultA_BrokenEndViolation.png"));

            // 络筒结构页
            singleHud.EnterStation(7, true);
            singleHud.SetUnitOverviewImmediate();
            if (singleHud.ActiveUnit != null) singleHud.ActiveUnit.SetFocusedParts(null);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "04_M3_ST08_Winding_Stage1_Clean.png"));

            // 电子清纱器故障
            singleHud.SwitchUnitModule(TrainingModule.FaultOps, true);
            singleHud.StartUnitFault(0, true, true);
            singleHud.OnFaultPrimaryAction();
            singleHud.SetDetailsOpen(true);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "05_M3_ST08_Stage2_FaultA_ClearerRedViolation.png"));

            // 仓储车间全景
            if (cinemaCanvas != null) cinemaCanvas.gameObject.SetActive(false);
            if (factoryHud != null) factoryHud.SetSingleMachineOverlayActive(false);
            if (markersRoot != null) markersRoot.SetActive(true);
            RenderWithCanvas(mainCam, factoryHud != null ? factoryHud.GetComponent<Canvas>() : null,
                new Vector3(14.5f, 15.2f, 354.5f), new Vector3(41.5f, 8.2f, 412.0f), 58f,
                Path.Combine(CaptureOutDir, "06_M3_Workshop2_ST09_FullHall_Overview.png"));

            // 检测仓储结构页
            if (factoryHud != null) factoryHud.SetSingleMachineOverlayActive(true);
            if (markersRoot != null) markersRoot.SetActive(false);
            if (cinemaCanvas != null) cinemaCanvas.gameObject.SetActive(true);
            singleHud.EnterStation(8, true);
            singleHud.SetUnitOverviewImmediate();
            if (singleHud.ActiveUnit != null) singleHud.ActiveUnit.SetFocusedParts(null);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "07_M3_ST09_Stage1_Clean.png"));

            // 机械臂故障
            singleHud.SwitchUnitModule(TrainingModule.FaultOps, true);
            singleHud.StartUnitFault(1, true, true);
            singleHud.OnFaultPrimaryAction();
            singleHud.SetDetailsOpen(true);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "08_M3_ST09_Stage2_FaultB_RobotJamViolation.png"));

            // 钉盘输送特写
            if (cinemaCanvas != null) cinemaCanvas.gameObject.SetActive(false);
            RenderWithCanvas(mainCam, null,
                new Vector3(-2.5f, 11.2f, 198.0f), new Vector3(-26.0f, 4.2f, 218.0f), 54f,
                Path.Combine(CaptureOutDir, "09_M3_Link7_CopConveyor_and_ST08_Closeup.png"));

            // 跨车间运输特写
            RenderWithCanvas(mainCam, null,
                new Vector3(4.0f, 11.8f, 266.0f), new Vector3(24.0f, 4.2f, 293.0f), 54f,
                Path.Combine(CaptureOutDir, "10_M3_Link8_CrossHall_TransferBridge_AGVs.png"));

            // 重开已保存场景
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            Debug.Log("[M3 VERIFY] Captured all 10 Milestone 3 1920x1080 renders to " + CaptureOutDir);
        }

        private static void BuildWorkshop2WarehouseLogisticsDressing(Transform parent, FactoryUpgradeSharedKit.MaterialSet mats)
        {
            const string meshSub = "ST09_WarehouseDressing";
            var root = new GameObject("Workshop2_WarehouseLogisticsUpgrade");
            root.transform.SetParent(parent, false);

            // 地面分区和通道标线
            var floorMk = new TrainAR_MeshKit();
            float fy = 3.825f;
            float stripeH = 0.032f;
            float stripeW = 0.24f;

            // 视觉检测及机器人防护区
            AddFloorRectOutline(floorMk, 27.5f, 53.5f, 359.5f, 403.5f, fy, stripeW, stripeH, 0);
            // 四排自动立体货架
            AddFloorRectOutline(floorMk, 14.2f, 64.8f, 403.8f, 446.5f, fy, stripeW, stripeH, 0);
            // 东侧人员巡检通道
            AddFloorRectOutline(floorMk, 67.2f, 72.4f, 358.0f, 444.0f, fy, 0.22f, stripeH, 1);
            for (int zb = 0; zb < 16; zb++)
            {
                float zz = Mathf.Lerp(362f, 440f, zb / 15f);
                floorMk.AddBeveledBox(new Vector3(69.8f, fy - 0.004f, zz), new Vector3(4.2f, 0.022f, 0.42f), 0.004f, null, 2);
            }
            // 西侧三个装车待发位
            float[] bayZs = { 386.0f, 398.0f, 410.0f };
            for (int b = 0; b < bayZs.Length; b++)
            {
                AddFloorRectOutline(floorMk, 5.4f, 12.6f, bayZs[b] - 4.6f, bayZs[b] + 4.6f, fy, 0.20f, stripeH, 0);
            }
            // 缠膜机及叉车区域
            AddFloorRectOutline(floorMk, 6.2f, 13.4f, 370.5f, 379.0f, fy, 0.20f, stripeH, 1);
            AddFloorRectOutline(floorMk, 5.8f, 13.0f, 419.5f, 430.5f, fy, 0.20f, stripeH, 1);

            FactoryUpgradeSharedKit.AttachMesh(root, meshSub, "W2_FloorZoneMarkings_Mesh",
                floorMk.BuildMesh("W2_FloorZoneMarkings", 36f),
                new[] { mats.safetyYellow, mats.accentTeal, mats.housingWhite }, false, false);

            // 自动托盘缠膜机
            var wrapGo = new GameObject("AutoStretchWrapper");
            wrapGo.transform.SetParent(root.transform, false);
            wrapGo.transform.position = new Vector3(10.0f, 3.80f, 374.8f);
            var wMk = new TrainAR_MeshKit();
            // 低位转盘和防护结构
            wMk.AddBeveledCylinder(new Vector3(0f, 0.14f, 0f), 2.55f, 0.28f, 28, 0.03f, null, 0);
            wMk.AddBeveledCylinder(new Vector3(0f, 0.30f, 0f), 2.32f, 0.06f, 28, 0.01f, null, 1);
            wMk.AddBeveledBox(new Vector3(-2.75f, 0.16f, 0f), new Vector3(1.10f, 0.32f, 1.40f), 0.03f, null, 2);
            wMk.AddBeveledBox(new Vector3(-2.75f, 3.20f, 0f), new Vector3(0.58f, 6.10f, 0.72f), 0.04f, null, 3);
            wMk.AddBeveledBox(new Vector3(-2.75f, 6.32f, 0f), new Vector3(0.72f, 0.24f, 0.86f), 0.03f, null, 4);
            // 薄膜卷与升降架
            wMk.AddBeveledBox(new Vector3(-2.15f, 2.35f, 0f), new Vector3(0.68f, 1.35f, 0.85f), 0.03f, null, 4);
            wMk.AddBeveledCylinder(new Vector3(-1.72f, 2.35f, 0.28f), 0.22f, 1.12f, 16, 0.02f, null, 5);
            wMk.AddBeveledBox(new Vector3(-2.75f, 2.20f, -0.58f), new Vector3(0.42f, 0.72f, 0.26f), 0.02f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(wrapGo, meshSub, "W2_StretchWrapper_Mesh",
                wMk.BuildMesh("W2_StretchWrapper", 36f),
                new[] { mats.castIron, mats.machinedSteel, mats.safetyYellow, mats.housingWhite, mats.accentTeal, mats.rovingCream }, true);

            // 自动平衡重电动叉车
            var forkGo = new GameObject("AutonomousForkliftAGV");
            forkGo.transform.SetParent(root.transform, false);
            forkGo.transform.position = new Vector3(19.6f, 3.80f, 392.5f);
            forkGo.transform.eulerAngles = new Vector3(0f, -112f, 0f);
            var fMk = new TrainAR_MeshKit();
            // 配重与侧罩
            fMk.AddBeveledBox(new Vector3(0f, 0.88f, -0.45f), new Vector3(2.45f, 1.15f, 3.35f), 0.14f, null, 0);
            fMk.AddBeveledBox(new Vector3(0f, 1.55f, -1.25f), new Vector3(2.38f, 0.72f, 1.65f), 0.12f, null, 2);
            fMk.AddBeveledBox(new Vector3(0f, 1.02f, 0.12f), new Vector3(2.52f, 0.56f, 2.10f), 0.06f, null, 3);
            // 四个实心轮胎
            foreach (float wx in new[] { -1.26f, +1.26f })
                foreach (float wz in new[] { -1.35f, +0.95f })
                    fMk.AddBeveledCylinder(new Vector3(wx, 0.48f, wz), 0.48f, 0.34f, 16, 0.05f, Quaternion.Euler(0f, 0f, 90f), 0);
            // 顶架与导航装置
            foreach (float px in new[] { -0.96f, +0.96f })
            {
                fMk.AddBeveledBox(new Vector3(px, 2.65f, -1.55f), new Vector3(0.14f, 2.25f, 0.14f), 0.02f, null, 0);
                fMk.AddBeveledBox(new Vector3(px, 2.65f, +0.45f), new Vector3(0.14f, 2.25f, 0.14f), 0.02f, null, 0);
            }
            fMk.AddBeveledBox(new Vector3(0f, 3.78f, -0.55f), new Vector3(2.08f, 0.14f, 2.22f), 0.02f, null, 3);
            fMk.AddBeveledCylinder(new Vector3(0f, 4.02f, -0.55f), 0.24f, 0.34f, 16, 0.04f, null, 4); // 激光雷达外罩
            // 双门架和货叉
            fMk.AddBeveledBox(new Vector3(-0.68f, 2.60f, +1.55f), new Vector3(0.22f, 4.60f, 0.28f), 0.02f, null, 1);
            fMk.AddBeveledBox(new Vector3(+0.68f, 2.60f, +1.55f), new Vector3(0.22f, 4.60f, 0.28f), 0.02f, null, 1);
            fMk.AddBeveledBox(new Vector3(0f, 1.35f, +1.72f), new Vector3(1.68f, 0.72f, 0.16f), 0.02f, null, 0);
            fMk.AddBeveledBox(new Vector3(-0.56f, 0.42f, +2.78f), new Vector3(0.24f, 0.10f, 2.15f), 0.01f, null, 1);
            fMk.AddBeveledBox(new Vector3(+0.56f, 0.42f, +2.78f), new Vector3(0.24f, 0.10f, 2.15f), 0.01f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(forkGo, meshSub, "W2_AutonomousForklift_Mesh",
                fMk.BuildMesh("W2_AutonomousForklift", 38f),
                new[] { mats.castIron, mats.machinedSteel, mats.safetyYellow, mats.accentTeal, mats.laserCyan }, true);

            // 布置转盘与叉车所载货物
            Mesh yarnPalMesh = ST09_VisionWarehouseBuilder.BuildLoadedYarnPalletMesh();
            Mesh cartonPalMesh = ST09_VisionWarehouseBuilder.BuildExportCartonPalletMesh();
            var palScale = new Vector3(3.15f, 3.15f, 3.15f);

            // 转盘托盘
            SpawnDispatchPallet(root.transform, "Wrapper_YarnPallet", yarnPalMesh,
                new[] { mats.accentTeal, mats.rovingCream, mats.castIron }, new Vector3(10.0f, 4.13f, 374.8f), palScale, 12f);

            // 货叉托盘
            var forkPal = new GameObject("Forklift_CarriedCartonPallet");
            forkPal.transform.SetParent(forkGo.transform, false);
            forkPal.transform.localPosition = new Vector3(0f, 0.48f, 2.90f);
            forkPal.transform.localScale = new Vector3(2.85f, 2.85f, 2.85f);
            forkPal.AddComponent<MeshFilter>().sharedMesh = cartonPalMesh;
            forkPal.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.accentTeal, mats.baleWrapWarm, mats.castIron, mats.panelSilver };

            // 为西侧待发位放置货物
            for (int b = 0; b < bayZs.Length; b++)
            {
                float bz = bayZs[b];
                SpawnDispatchPallet(root.transform, $"DispatchBay{b}_CartonA", cartonPalMesh,
                    new[] { mats.accentTeal, mats.baleWrapWarm, mats.castIron, mats.panelSilver },
                    new Vector3(7.4f, 3.80f, bz - 2.1f), palScale, 0f);
                SpawnDispatchPallet(root.transform, $"DispatchBay{b}_CartonB", cartonPalMesh,
                    new[] { mats.accentTeal, mats.baleWrapWarm, mats.castIron, mats.panelSilver },
                    new Vector3(7.4f, 3.80f, bz + 2.1f), palScale, 0f);
                if (b != 1)
                {
                    SpawnDispatchPallet(root.transform, $"DispatchBay{b}_YarnA", yarnPalMesh,
                        new[] { mats.accentTeal, mats.rovingCream, mats.castIron },
                        new Vector3(10.9f, 3.80f, bz - 2.1f), palScale, 0f);
                }
                SpawnDispatchPallet(root.transform, $"DispatchBay{b}_YarnB", yarnPalMesh,
                    new[] { mats.accentTeal, mats.rovingCream, mats.castIron },
                    new Vector3(10.9f, 3.80f, bz + 2.1f), palScale, 0f);
            }
        }

        private static void SpawnDispatchPallet(Transform parent, string name, Mesh mesh, Material[] mats, Vector3 pos, Vector3 scale, float yaw)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.eulerAngles = new Vector3(0f, yaw, 0f);
            go.transform.localScale = scale;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterials = mats;
        }

        private static void AddFloorRectOutline(TrainAR_MeshKit mk, float minX, float maxX, float minZ, float maxZ, float y, float w, float h, int sub)
        {
            float cx = (minX + maxX) * 0.5f;
            float cz = (minZ + maxZ) * 0.5f;
            float sx = maxX - minX;
            float sz = maxZ - minZ;
            mk.AddBeveledBox(new Vector3(cx, y, minZ), new Vector3(sx + w, h, w), 0.005f, null, sub);
            mk.AddBeveledBox(new Vector3(cx, y, maxZ), new Vector3(sx + w, h, w), 0.005f, null, sub);
            mk.AddBeveledBox(new Vector3(minX, y, cz), new Vector3(w, h, Mathf.Max(0.1f, sz - w)), 0.005f, null, sub);
            mk.AddBeveledBox(new Vector3(maxX, y, cz), new Vector3(w, h, Mathf.Max(0.1f, sz - w)), 0.005f, null, sub);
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
