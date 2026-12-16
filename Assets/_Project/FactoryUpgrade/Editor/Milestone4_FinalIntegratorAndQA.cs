using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CNC.DigitalTwin;
using CNC.TrainAR;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;
using UIImage = UnityEngine.UI.Image;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>集成主机、物流和批次追踪，检查场景资源并截取验证视图。</summary>
    public static class Milestone4_FinalIntegratorAndQA
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string CaptureOutDir = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\renders_milestone4";
        private const string QaReportPath  = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\scratch\m4_qa_report.txt";

        private static readonly string[] HeroNames =
        {
            "ST01_BaleOpener_Hero",
            "ST02_Cleaner_Hero",
            "ST03_CardingMachine_Hero",
            "ST04_DrawFrame_Hero",
            "ST05_Comber_Hero",
            "ST06_RovingFrame_Hero",
            "ST07_RingSpinning_Hero",
            "ST08_Winding_Hero",
            "ST09_VisionWarehouse_Hero"
        };

        private static readonly string[] UpgradedRoots =
        {
            "__PreSpinning_Upgraded",
            "__Logistics_PreSpinningDucts",
            "__MidSpinning_Upgraded",
            "__Logistics_MidSpinning",
            "__PostSpinning_Upgraded",
            "__Logistics_PostSpinning",
            "ST03_CardingMachine_Hero"
        };

        [MenuItem("CNC TrainAR/Milestone 4: Final Full-Line Integration + QA Audit + 6-View Finale Suite")]
        public static void RunMilestone4Complete()
        {
            IntegrateMilestone4();
            RunAutomatedZeroDefectQA();
            CaptureMilestone4VerificationSuite();
        }

        public static void IntegrateMilestone4()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var sysRoot = GameObject.Find("__DigitalTwinSystem");
            if (sysRoot == null)
            {
                Debug.LogError("[M4 INTEGRATE] Missing __DigitalTwinSystem root!");
                return;
            }

            var mainCam = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            var camRig = sysRoot.GetComponent<CameraRigManager>() ?? UnityEngine.Object.FindObjectOfType<CameraRigManager>(true);
            var factoryHud = UnityEngine.Object.FindObjectOfType<DigitalTwinHUD>(true);
            var singleHud = sysRoot.GetComponent<UnifiedSingleMachineHUD>() ?? UnityEngine.Object.FindObjectOfType<UnifiedSingleMachineHUD>(true);
            var raycaster = sysRoot.GetComponent<MachineRaycaster>() ?? UnityEngine.Object.FindObjectOfType<MachineRaycaster>(true);

            // 收集九个主机接口
            var orderedHeroUnits = new MonoBehaviour[9];
            foreach (var mb in UnityEngine.Object.FindObjectsOfType<MonoBehaviour>(true))
            {
                if (mb is IFactoryMachineUnit u && u.StationIndex >= 0 && u.StationIndex < 9)
                {
                    if (orderedHeroUnits[u.StationIndex] == null || mb.gameObject.name.Contains("_Hero"))
                        orderedHeroUnits[u.StationIndex] = mb;
                }
            }

            // 同步实训入口的设备引用
            if (singleHud != null)
            {
                singleHud.upgradedMachineUnits.Clear();
                for (int i = 0; i < 9; i++)
                {
                    if (orderedHeroUnits[i] != null)
                        singleHud.upgradedMachineUnits.Add(orderedHeroUnits[i]);
                }
                EditorUtility.SetDirty(singleHud);
            }

            // 绑定全线物流管理器
            var flowMgr = sysRoot.GetComponent<FullLineMaterialFlowManager>() ?? sysRoot.AddComponent<FullLineMaterialFlowManager>();
            flowMgr.heroMachineUnits = orderedHeroUnits;
            flowMgr.link1Duct = GameObject.Find("Link1A_ST01Hero_to_ST02Hero")?.GetComponent<PneumaticCottonDuctFlow>();
            flowMgr.link2Duct = GameObject.Find("Link2A_ST02Hero_to_ST03Hero")?.GetComponent<PneumaticCottonDuctFlow>();
            flowMgr.link3Agv  = GameObject.Find("Link3_ST03_to_ST04_SliverAGV")?.GetComponent<SliverCanAgvShuttle>();
            flowMgr.link4Agv  = GameObject.Find("Link4_ST04_to_ST05_SliverAGV")?.GetComponent<SliverCanAgvShuttle>();
            flowMgr.link5Agv  = GameObject.Find("Link5_ST05_to_ST06_SliverAGV")?.GetComponent<SliverCanAgvShuttle>();
            flowMgr.link6Rail = GameObject.Find("Link6_ST06_to_ST07_OverheadBobbinRail")?.GetComponent<OverheadBobbinRailFlow>();
            flowMgr.link7Conveyor = GameObject.Find("Link7_ST07_to_ST08_CopConveyor")?.GetComponent<CopTrayConveyor>();
            flowMgr.link8CrossHallAgv = GameObject.Find("Link8_ST08_to_ST09_CrossHallAGV")?.GetComponent<CrossHallAgvFleet>();
            flowMgr.RestoreAllNominal();
            EditorUtility.SetDirty(flowMgr);

            // 绑定批次追踪器
            var journey = sysRoot.GetComponent<BatchJourneyController>() ?? sysRoot.AddComponent<BatchJourneyController>();
            journey.targetCamera = mainCam;
            journey.cameraRig = camRig;
            journey.factoryHud = factoryHud;
            journey.machineRaycaster = raycaster;
            journey.flowManager = flowMgr;

            if (singleHud != null)
            {
                journey.uiFont = singleHud.uiFont;
                journey.uiFontBold = singleHud.uiFontBold;
                journey.spCardGlass = singleHud.spCardGlass;
                journey.spPillGlass = singleHud.spPillGlass;
                journey.spPillActiveSky = singleHud.spPillActiveSky;
                journey.spPillActiveWhite = singleHud.spPillActiveWhite;
                journey.spPillIdle = singleHud.spPillIdle;
                journey.spBarPill = singleHud.spBarPill;
            }
            journey.matLaserCyan = mats.laserCyan;
            journey.matCottonFleece = mats.cottonFleece;
            journey.matRovingCream = mats.rovingCream;
            journey.matBaleWrap = mats.baleWrapWarm;
            journey.matSliverCan = mats.sliverCan;
            journey.matAccentTeal = mats.accentTeal;
            journey.matSafetyYellow = mats.safetyYellow;
            EditorUtility.SetDirty(journey);

            // 绑定设备距离分级
            var lod = sysRoot.GetComponent<MachineProximityLOD>() ?? sysRoot.AddComponent<MachineProximityLOD>();
            lod.targetCamera = mainCam;
            EditorUtility.SetDirty(lod);

            // 添加棉旅追踪入口
            if (factoryHud != null && factoryHud.bottomDockRoot != null)
            {
                var dockRt = factoryHud.bottomDockRoot.GetComponent<RectTransform>();
                if (dockRt != null)
                {
                    dockRt.offsetMin = new Vector2(-620f, 18f);
                    dockRt.offsetMax = new Vector2(620f, 74f);
                }

                // 先移除旧按钮，避免重复生成
                var oldBtn = factoryHud.bottomDockRoot.transform.Find("BtnBatchJourney");
                if (oldBtn != null) UnityEngine.Object.DestroyImmediate(oldBtn.gameObject);

                GameObject templateGo = factoryHud.btnCollapseSidePanels != null
                    ? factoryHud.btnCollapseSidePanels.gameObject
                    : null;

                GameObject btnGo;
                if (templateGo != null)
                {
                    btnGo = UnityEngine.Object.Instantiate(templateGo, factoryHud.bottomDockRoot.transform);
                    btnGo.name = "BtnBatchJourney";
                }
                else
                {
                    btnGo = new GameObject("BtnBatchJourney");
                    btnGo.transform.SetParent(factoryHud.bottomDockRoot.transform, false);
                    btnGo.AddComponent<RectTransform>();
                    btnGo.AddComponent<UIImage>();
                    btnGo.AddComponent<Button>();
                }

                var btnRt = btnGo.GetComponent<RectTransform>();
                btnRt.anchorMin = new Vector2(0f, 0.5f);
                btnRt.anchorMax = new Vector2(0f, 0.5f);
                btnRt.offsetMin = new Vector2(1110f, -20f);
                btnRt.offsetMax = new Vector2(1228f, 20f);

                var btnImg = btnGo.GetComponent<UIImage>();
                if (btnImg != null)
                {
                    btnImg.sprite = factoryHud.spPillActiveSky;
                    btnImg.type = UIImage.Type.Sliced;
                    btnImg.color = Color.white;
                }

                var btnTmp = btnGo.GetComponentInChildren<TextMeshProUGUI>(true);
                if (btnTmp != null)
                {
                    btnTmp.text = "▶ 棉旅追踪";
                    btnTmp.fontSize = 15f;
                    btnTmp.fontStyle = FontStyles.Normal;
                    btnTmp.color = Color.white;
                    btnTmp.alignment = TextAlignmentOptions.Center;
                    btnTmp.enableWordWrapping = false;
                }

                factoryHud.btnBatchJourney = btnGo.GetComponent<Button>();
                EditorUtility.SetDirty(factoryHud);
                EditorUtility.SetDirty(factoryHud.bottomDockRoot);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            if (factoryHud) CNC.EditorTools.IndustrialConsoleBuilder.Factory(factoryHud);
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[M4 INTEGRATE] Successfully integrated Milestone 4 (FullLineMaterialFlowManager + BatchJourneyController + DigitalTwinHUD Launch Button + Hall/Journey LOD) and saved SampleScene.unity!");
        }

        // 自动化场景审查
        public static void RunAutomatedZeroDefectQA()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(QaReportPath));
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var sb = new StringBuilder();
            sb.AppendLine("========================================================================");
            sb.AppendLine("  MILESTONE 4 AUTOMATED ZERO-DEFECT SCENE & ASSET QA AUDIT REPORT");
            sb.AppendLine("========================================================================");

            // 检查含隐藏对象在内的缺失脚本
            int missingScripts = 0;
            var missingGoNames = new List<string>();
            foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
            {
                if (!tr.gameObject.scene.IsValid()) continue;
                int c = GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);
                if (c > 0)
                {
                    missingScripts += c;
                    missingGoNames.Add($"{tr.gameObject.name} ({c})");
                }
            }
            sb.AppendLine($"[CHECK 1] Missing Scripts (Entire Scene): {missingScripts}  {(missingScripts == 0 ? "PASS" : "FAIL")}");
            foreach (var n in missingGoNames) sb.AppendLine("   - " + n);

            // 检查损坏、丢失与旧版材质
            int brokenMats = 0;
            int instancedMatRefs = 0;
            int upgradedRendererCount = 0;
            var brokenList = new List<string>();
            foreach (var rootName in UpgradedRoots)
            {
                var rootGo = GameObject.Find(rootName);
                if (rootGo == null) { brokenList.Add("Missing container: " + rootName); brokenMats++; continue; }
                foreach (var r in rootGo.GetComponentsInChildren<Renderer>(true))
                {
                    if (!r.gameObject.activeInHierarchy) continue;
                    upgradedRendererCount++;
                    var mats = r.sharedMaterials;
                    if (mats == null || mats.Length == 0)
                    {
                        brokenMats++;
                        brokenList.Add($"{r.gameObject.name}: empty material array");
                        continue;
                    }
                    foreach (var m in mats)
                    {
                        if (m == null || m.shader == null || m.shader.name == "Hidden/InternalErrorShader" || m.shader.name == "Standard")
                        {
                            brokenMats++;
                            brokenList.Add($"{r.gameObject.name}: invalid shader ({(m == null ? "null" : m.shader?.name)})");
                        }
                        else if (m.enableInstancing)
                        {
                            instancedMatRefs++;
                        }
                    }
                }
            }
            sb.AppendLine($"[CHECK 2] Upgraded Material & URP Shader Audit: {brokenMats} issues across {upgradedRendererCount} active renderers ({instancedMatRefs} GPU-instanced refs)  {(brokenMats == 0 ? "PASS" : "FAIL")}");
            foreach (var b in brokenList) sb.AppendLine("   - " + b);

            // 筛查负缩放碰撞体
            int negColliders = 0;
            foreach (var rootName in UpgradedRoots)
            {
                var rootGo = GameObject.Find(rootName);
                if (rootGo == null) continue;
                foreach (var col in rootGo.GetComponentsInChildren<Collider>(true))
                {
                    if (!col.gameObject.activeInHierarchy) continue;
                    var s = col.transform.lossyScale;
                    if (s.x < 0f || s.y < 0f || s.z < 0f) negColliders++;
                    if (col is BoxCollider bc && (bc.size.x <= 0f || bc.size.y <= 0f || bc.size.z <= 0f)) negColliders++;
                }
            }
            sb.AppendLine($"[CHECK 3] Negative/Degenerate Colliders (Upgraded Assets): {negColliders}  {(negColliders == 0 ? "PASS" : "FAIL")}");

            // 核对九工位的结构、故障和题目数量
            var singleHud = UnityEngine.Object.FindObjectOfType<UnifiedSingleMachineHUD>(true);
            var flowMgr = UnityEngine.Object.FindObjectOfType<FullLineMaterialFlowManager>(true);
            var journey = UnityEngine.Object.FindObjectOfType<BatchJourneyController>(true);
            var factoryHud = UnityEngine.Object.FindObjectOfType<DigitalTwinHUD>(true);

            int registeredUnits = singleHud != null ? singleHud.upgradedMachineUnits.Count : 0;
            int totalParts = 0, totalFaults = 0, totalQuizzes = 0;
            int groundingFails = 0;

            sb.AppendLine($"[CHECK 4] 9/9 Hero Stations Registration & 方案 B (6/3/5) Depth Audit (HUD Registered={registeredUnits}/9):");
            for (int i = 0; i < 9; i++)
            {
                var go = GameObject.Find(HeroNames[i]);
                var unit = go != null ? go.GetComponent<IFactoryMachineUnit>() : null;
                int parts = unit?.Profile?.structureStages?.Length ?? 0;
                int faults = unit?.Profile?.faultScenarios?.Length ?? 0;
                int quizzes = unit?.Profile?.quizQuestions?.Length ?? 0;
                totalParts += parts; totalFaults += faults; totalQuizzes += quizzes;

                float expectedFloor = (i == 8) ? 3.80f : 1.10f;
                float rootY = go != null ? go.transform.position.y : -999f;
                bool grounded = Mathf.Abs(rootY - expectedFloor) <= 0.25f;
                if (!grounded) groundingFails++;

                sb.AppendLine($"   - ST-0{i + 1} ({HeroNames[i]}): Parts={parts}/6, Faults={faults}/3, Quiz={quizzes}/5, RootY={rootY:F2} (Floor {expectedFloor:F2}) -> {(parts == 6 && faults == 3 && quizzes == 5 && grounded ? "PASS" : "WARN")}");
            }
            sb.AppendLine($"   => GRAND TOTAL CURRICULUM: {totalParts} Interactive 3D Parts | {totalFaults} Live 3D Fault Scenarios | {totalQuizzes} Safety/Process Quizzes");

            // 核对八段链路及管理器绑定
            int validLinks = 0;
            if (flowMgr != null)
            {
                if (flowMgr.link1Duct != null) validLinks++;
                if (flowMgr.link2Duct != null) validLinks++;
                if (flowMgr.link3Agv != null) validLinks++;
                if (flowMgr.link4Agv != null) validLinks++;
                if (flowMgr.link5Agv != null) validLinks++;
                if (flowMgr.link6Rail != null) validLinks++;
                if (flowMgr.link7Conveyor != null) validLinks++;
                if (flowMgr.link8CrossHallAgv != null) validLinks++;
            }
            bool m4SystemsOk = (flowMgr != null && journey != null && factoryHud != null && factoryHud.btnBatchJourney != null && validLinks == 8);
            sb.AppendLine($"[CHECK 5] 8/8 Logistics Links & M4 Controllers: Links={validLinks}/8, FlowMgr={(flowMgr != null)}, JourneyCtrl={(journey != null)}, LaunchBtn={(factoryHud?.btnBatchJourney != null)} -> {(m4SystemsOk ? "PASS" : "FAIL")}");

            // 汇总几何与光照开销
            long totalTris = 0, totalVerts = 0;
            int activeMeshRenderers = 0, activeLights = 0;
            foreach (var mf in UnityEngine.Object.FindObjectsOfType<MeshFilter>(false))
            {
                if (!mf.gameObject.activeInHierarchy || mf.sharedMesh == null) continue;
                var mr = mf.GetComponent<MeshRenderer>();
                if (mr == null || !mr.enabled) continue;
                activeMeshRenderers++;
                totalVerts += mf.sharedMesh.vertexCount;
                for (int s = 0; s < mf.sharedMesh.subMeshCount; s++)
                    totalTris += mf.sharedMesh.GetIndexCount(s) / 3;
            }
            foreach (var l in UnityEngine.Object.FindObjectsOfType<Light>(false))
                if (l.gameObject.activeInHierarchy && l.enabled) activeLights++;

            sb.AppendLine($"[CHECK 6] Scene Performance Telemetry: Active MeshRenderers={activeMeshRenderers}, Total Triangles={totalTris:N0}, Total Vertices={totalVerts:N0}, Active Lights={activeLights}");
            sb.AppendLine("========================================================================");
            string overall = (missingScripts == 0 && brokenMats == 0 && negColliders == 0 && groundingFails == 0 && registeredUnits == 9 && m4SystemsOk && totalParts == 54 && totalFaults == 27 && totalQuizzes == 45)
                ? "ALL CHECKS PASSED — ZERO DEFECTS!"
                : "REVIEW WARNINGS ABOVE";
            sb.AppendLine("  OVERALL QA VERDICT: " + overall);
            sb.AppendLine("========================================================================");

            string report = sb.ToString();
            File.WriteAllText(QaReportPath, report, Encoding.UTF8);
            Debug.Log(report);
        }

        // 六视角全高清截图
        [MenuItem("CNC TrainAR/Milestone 4: Capture 6-View 1080p Finale Suite")]
        public static void CaptureMilestone4VerificationSuite()
        {
            Directory.CreateDirectory(CaptureOutDir);
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var mainCam = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            var camRig = UnityEngine.Object.FindObjectOfType<CameraRigManager>(true);
            var factoryHud = UnityEngine.Object.FindObjectOfType<DigitalTwinHUD>(true);
            var flowMgr = UnityEngine.Object.FindObjectOfType<FullLineMaterialFlowManager>(true);
            var journey = UnityEngine.Object.FindObjectOfType<BatchJourneyController>(true);
            var markersRoot = GameObject.Find("WorldMarkers_Root");

            if (mainCam == null || flowMgr == null || journey == null)
            {
                Debug.LogError("[M4 CAPTURE] Missing core scene components!");
                return;
            }

            // 准备总览字体材质
            ApplyEditModeCrispFonts(factoryHud);

            // 屋顶剖切全景
            SetRoofsVisible(camRig, false);
            if (factoryHud != null) factoryHud.SetSingleMachineOverlayActive(true);
            if (markersRoot != null) markersRoot.SetActive(true);
            Vector3 shot1Pos = new Vector3(268.0f, 204.0f, -52.0f);
            Vector3 shot1Look = new Vector3(68.0f, 4.0f, 196.0f);
            OrientMarkersToward(markersRoot, shot1Pos);
            RenderWithCanvas(mainCam, null, shot1Pos, shot1Look, 54f,
                Path.Combine(CaptureOutDir, "01_M4_FullFactory_RoofCutaway_MasterOverview.png"));
            SetRoofsVisible(camRig, true);

            // 气流输棉追踪
            if (markersRoot != null) markersRoot.SetActive(false);
            journey.targetCamera = mainCam;
            journey.EvaluateAtNormalizedForCapture(0.088f);
            mainCam.fieldOfView = 55f;
            RenderCurrentCameraWithCanvas(mainCam, journey.HudCanvas,
                Path.Combine(CaptureOutDir, "02_M4_BatchJourney_Stage1_PreSpinningDuct.png"));

            // 吊轨追踪
            journey.EvaluateAtNormalizedForCapture(0.660f);
            mainCam.fieldOfView = 55f;
            RenderCurrentCameraWithCanvas(mainCam, journey.HudCanvas,
                Path.Combine(CaptureOutDir, "03_M4_BatchJourney_Stage2_OverheadRovingRail.png"));

            // 仓储追踪
            journey.EvaluateAtNormalizedForCapture(0.954f);
            mainCam.fieldOfView = 55f;
            RenderCurrentCameraWithCanvas(mainCam, journey.HudCanvas,
                Path.Combine(CaptureOutDir, "04_M4_BatchJourney_Stage3_Workshop2_VisionAndASRS.png"));

            // 先退出追踪，防止抢占后续镜头
            journey.StopJourney(false);

            // 上游停机与下游待料联动
            flowMgr.ApplyCouplingDemoState(stoppedIdx: 2, drainedBuffer: 0.06f);
            if (factoryHud != null)
            {
                PrepareDashboardChromeForCapture(factoryHud,
                    statusSummary: "8/9 在线 · 耦合预警",
                    logLine1: "<color=#FBBF24>●</color> [产线耦合] ST-03 梳棉停料，Link3 缓冲仅余 6% -> ST-04 并条黄灯待料降速",
                    logLine2: "<color=#38BDF8>●</color> 全厂数字孪生实时监测：点击 ST-03 可进入故障排险，恢复后下游自动提速");
            }
            Vector3 shot5Pos = new Vector3(92.0f, 19.6f, 126.0f);
            Vector3 shot5Look = new Vector3(136.0f, 5.5f, 74.0f);
            if (markersRoot != null)
            {
                markersRoot.SetActive(true);
                OrientMarkersToward(markersRoot, shot5Pos);
            }
            RenderWithCanvas(mainCam, factoryHud != null ? factoryHud.GetComponent<Canvas>() : null,
                shot5Pos, shot5Look, 58f,
                Path.Combine(CaptureOutDir, "05_M4_UpstreamStop_DownstreamStarvation_Coupling.png"));

            // 主界面全景
            flowMgr.RestoreAllNominal();
            if (factoryHud != null)
            {
                PrepareDashboardChromeForCapture(factoryHud,
                    statusSummary: "9/9 工段全线在线",
                    logLine1: "<color=#34D399>●</color> 全厂 9 大工序高精度剖视产线与 8 段智能物流联运就绪 (1840 kg/h)",
                    logLine2: "<color=#38BDF8>●</color> 点击底部【▶ 棉旅追踪】或按 J 键，跟随一朵棉花从 ST-01 直抵立体库");
            }
            Vector3 shot6Pos = new Vector3(14.0f, 17.2f, 194.0f);
            Vector3 shot6Look = new Vector3(15.0f, 6.6f, 130.0f);
            if (markersRoot != null)
            {
                markersRoot.SetActive(true);
                OrientMarkersToward(markersRoot, shot6Pos);
            }
            RenderWithCanvas(mainCam, factoryHud != null ? factoryHud.GetComponent<Canvas>() : null,
                shot6Pos, shot6Look, 56f,
                Path.Combine(CaptureOutDir, "06_M4_MainDashboard_WithJourneyButton_Clean.png"));

            // 重开场景以清除临时取景状态
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            Debug.Log("[M4 CAPTURE] Captured all 6 Milestone 4 1920x1080 finale renders to " + CaptureOutDir);
        }

        private static void SetRoofsVisible(CameraRigManager camRig, bool visible)
        {
            if (camRig == null) return;
            foreach (var go in camRig.workshop1RoofObjects) if (go != null) go.SetActive(visible);
            foreach (var go in camRig.workshop2RoofObjects) if (go != null) go.SetActive(visible);
        }

        private static void OrientMarkersToward(GameObject markersRoot, Vector3 camPos)
        {
            if (markersRoot == null) return;
            foreach (var wm in markersRoot.GetComponentsInChildren<WorldStationMarker>(true))
            {
                Vector3 dir = wm.transform.position - camPos;
                if (dir.sqrMagnitude > 0.01f)
                    wm.transform.rotation = Quaternion.LookRotation(dir.normalized, Vector3.up);
            }
        }

        private static void PrepareDashboardChromeForCapture(DigitalTwinHUD hud, string statusSummary, string logLine1, string logLine2)
        {
            hud.useMinimalistSingleMachineHUD = true;
            hud.SetSingleMachineOverlayActive(false);
            if (hud.hudMainContainer != null) hud.hudMainContainer.SetActive(true);
            if (hud.leftPanelRoot != null) hud.leftPanelRoot.SetActive(true);
            if (hud.bottomDockRoot != null) hud.bottomDockRoot.SetActive(true);
            if (hud.dashboardLeftContent != null) hud.dashboardLeftContent.SetActive(true);
            if (hud.rightPanelRoot != null) hud.rightPanelRoot.SetActive(false);
            if (hud.fpsHintBanner != null) hud.fpsHintBanner.SetActive(false);
            if (hud.hoverTooltipRoot != null) hud.hoverTooltipRoot.SetActive(false);
            if (hud.crosshairObject != null) hud.crosshairObject.SetActive(false);

            if (hud.clockText != null) hud.clockText.text = "14:28:00";
            if (hud.statusSummaryText != null) hud.statusSummaryText.text = statusSummary;
            if (hud.kpiOutputText != null) hud.kpiOutputText.text = "1840 <size=13>kg/h</size>";
            if (hud.kpiPassRateText != null) hud.kpiPassRateText.text = "99.4%";
            if (hud.kpiOeeText != null) hud.kpiOeeText.text = "94.8%";
            if (hud.kpiWarehouseShortText != null) hud.kpiWarehouseShortText.text = "12/16";
            if (hud.warehouseOccupancyText != null) hud.warehouseOccupancyText.text = "12 / 16 库位在库 (75%)";
            if (hud.eventLogText != null) hud.eventLogText.text = logLine1 + "\n" + logLine2;
            for (int i = 0; i < hud.warehouseSlotCells.Length; i++)
            {
                if (hud.warehouseSlotCells[i] != null)
                    hud.warehouseSlotCells[i].color = i < 12 ? hud.colorSlotOn : hud.colorSlotOff;
            }
            Canvas.ForceUpdateCanvases();
        }

        private static void ApplyEditModeCrispFonts(DigitalTwinHUD hud)
        {
            if (hud == null) return;
            var canvas = hud.GetComponent<Canvas>();
            if (canvas != null) canvas.pixelPerfect = true;

            Material regMat = null, boldMat = null;
            foreach (var tmp in hud.GetComponentsInChildren<TextMeshProUGUI>(true))
            {
                if (tmp == null || tmp.font == null || tmp.font.material == null) continue;
                bool isBold = tmp.font.name.IndexOf("Bold", StringComparison.OrdinalIgnoreCase) >= 0;
                if (isBold)
                {
                    if (boldMat == null)
                    {
                        boldMat = new Material(tmp.font.material);
                        if (boldMat.HasProperty("_FaceDilate")) boldMat.SetFloat("_FaceDilate", -0.03f);
                        if (boldMat.HasProperty("_Sharpness")) boldMat.SetFloat("_Sharpness", 0.45f);
                        if (boldMat.HasProperty("_OutlineWidth")) boldMat.SetFloat("_OutlineWidth", 0f);
                    }
                    tmp.fontMaterial = boldMat;
                }
                else
                {
                    if (regMat == null)
                    {
                        regMat = new Material(tmp.font.material);
                        if (regMat.HasProperty("_FaceDilate")) regMat.SetFloat("_FaceDilate", -0.02f);
                        if (regMat.HasProperty("_Sharpness")) regMat.SetFloat("_Sharpness", 0.42f);
                        if (regMat.HasProperty("_OutlineWidth")) regMat.SetFloat("_OutlineWidth", 0f);
                    }
                    tmp.fontMaterial = regMat;
                }
                tmp.fontStyle = FontStyles.Normal;
            }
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
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);

            if (canvas != null)
            {
                canvas.renderMode = origMode;
                canvas.worldCamera = origWorldCam;
                canvas.planeDistance = origPlane;
            }
        }
    }
}
