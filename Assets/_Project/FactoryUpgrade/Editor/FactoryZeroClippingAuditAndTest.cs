using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CNC.DigitalTwin;
using CNC.TrainAR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>重建工厂并核查空间净距。完整入口会更新设备和场景，单独审查时使用空间检测入口。</summary>
    public static class FactoryZeroClippingAuditAndTest
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string OutDir = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\renders_fix_verification";
        private const string AuditPath = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\scratch\zero_clipping_spatial_audit.txt";

        [MenuItem("CNC TrainAR/QA: Full Factory Rebuild + Spatial Clipping Audit + 12-View Regression Suite")]
        public static void RunFullRebuildAuditAndTest()
        {
            // 重建九工位预制体与链路
            Milestone1_PreSpinningMigrator.BuildAndIntegrate();
            Milestone2_MidSpinningMigrator.BuildAndIntegrate();
            Milestone3_PostSpinningMigrator.BuildAndIntegrate();
            Milestone4_FinalIntegratorAndQA.IntegrateMilestone4();

            // 梳棉机交由外部车辆调度落筒
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            var st03Flow = GameObject.Find("ST03_CardingMachine_Hero")?.GetComponent<TrainAR_MaterialFlowAnimator>();
            if (st03Flow != null)
            {
                st03Flow.externalAgvDispatchMode = true;
                EditorUtility.SetDirty(st03Flow);
                EditorSceneManager.SaveOpenScenes();
            }

            // 运行常规检查和空间检测
            Milestone4_FinalIntegratorAndQA.RunAutomatedZeroDefectQA();
            RunSpatialClearanceAudit();

            // 截取十二个视角
            Capture12ViewVerificationSuite();
        }

        public static void RunSpatialClearanceAudit()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(AuditPath));
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var sb = new StringBuilder();
            sb.AppendLine("========================================================================");
            sb.AppendLine("  DEEP SPATIAL OBSTACLE, DOCKING & CLIPPING CLEARANCE AUDIT");
            sb.AppendLine("========================================================================");

            // 收集第一车间护栏与结构物
            var obstacles = new List<(string name, Bounds b)>();
            var building = GameObject.Find("Building");
            if (building != null)
            {
                foreach (var mr in building.GetComponentsInChildren<MeshRenderer>(false))
                {
                    if (!mr.gameObject.activeInHierarchy) continue;
                    string n = mr.gameObject.name;
                    var b = mr.bounds;
                    // 只保留可能阻断路线的竖直障碍物
                    if (b.min.y < 5.5f && b.max.y > 1.8f && (n.Contains("Fence") || n.Contains("Rail") || n.Contains("围栏") || n.Contains("Column") || n.Contains("Pillar") || n.Contains("Mesh")))
                    {
                        // 排除大面积地板、墙体和屋顶
                        if (b.size.x > 80f && b.size.z > 80f) continue;
                        if (b.size.y > 16f && (b.size.x > 100f || b.size.z > 100f)) continue;
                        obstacles.Add((n, b));
                    }
                }
            }
            // 补查根节点下的中英文围栏对象
            foreach (var root in EditorSceneManager.GetActiveScene().GetRootGameObjects())
            {
                if (!root.activeInHierarchy) continue;
                if (root.name.Contains("栅栏") || root.name.Contains("围栏") || root.name.Contains("Fence") || root.name.Contains("栏杆"))
                {
                    foreach (var mr in root.GetComponentsInChildren<MeshRenderer>(false))
                        if (mr.gameObject.name == "LOD0" || !root.name.EndsWith("_Opt"))
                            obstacles.Add(($"{root.name}/{mr.gameObject.name}", mr.bounds));
                }
            }

            sb.AppendLine($"Scanned {obstacles.Count} Hall-1 fence/column obstacle bounds.");

            // 检查第 3、4、5、8 段车辆路线
            int totalHits = 0;
            foreach (var shuttle in UnityEngine.Object.FindObjectsOfType<SliverCanAgvShuttle>(false))
            {
                sb.AppendLine($"\n[LINK AUDIT] {shuttle.gameObject.name}:");
                float dUp = Vector3.Distance(
                    new Vector3(shuttle.upstreamMachinePortPos.x, 0, shuttle.upstreamMachinePortPos.z),
                    new Vector3(shuttle.outboundWaypoints[0].x, 0, shuttle.outboundWaypoints[0].z));
                float dDn = Vector3.Distance(
                    new Vector3(shuttle.downstreamMachinePortPos.x, 0, shuttle.downstreamMachinePortPos.z),
                    new Vector3(shuttle.outboundWaypoints[shuttle.outboundWaypoints.Length - 1].x, 0, shuttle.outboundWaypoints[shuttle.outboundWaypoints.Length - 1].z));
                sb.AppendLine($"  Dock Bridge Spans: UpstreamPort->Pickup={dUp:F2}m, Dropoff->DownstreamPort={dDn:F2}m (bridged by stainless roller shuttle)");
                totalHits += AuditPolylineAgainstObstacles(sb, shuttle.outboundWaypoints, "Outbound", obstacles, 1.35f);
                totalHits += AuditPolylineAgainstObstacles(sb, shuttle.returnWaypoints, "Return", obstacles, 1.35f);
            }

            foreach (var fleet in UnityEngine.Object.FindObjectsOfType<CrossHallAgvFleet>(false))
            {
                sb.AppendLine($"\n[LINK AUDIT] {fleet.gameObject.name}:");
                totalHits += AuditPolylineAgainstObstacles(sb, fleet.outboundWaypoints, "Outbound", obstacles, 1.50f);
                totalHits += AuditPolylineAgainstObstacles(sb, fleet.returnWaypoints, "Return", obstacles, 1.50f);
            }

            // 检查输出筒与喂入筒底面高度
            sb.AppendLine("\n[INTERNAL CLEARANCE & GROUNDING AUDIT]");
            CheckChildBounds(sb, "ST04_DrawFrame_Hero", "DeliverySliverCan");
            CheckChildBounds(sb, "ST04_DrawFrame_Hero", "FeedSliverCan_00");
            CheckChildBounds(sb, "ST05_Comber_Hero", "CombedDeliveryCan");
            CheckChildBounds(sb, "ST06_RovingFrame_Hero", "CreelCan_00");
            CheckChildBounds(sb, "ST07_RingSpinning_Hero", "OverheadCleaner_Mover");
            CheckChildBounds(sb, "ST08_Winding_Hero", "OverheadDoffer_Mover");
            CheckChildBounds(sb, "ST09_VisionWarehouse_Hero", "DockStagingCone_0");

            sb.AppendLine("========================================================================");
            sb.AppendLine($"  SPATIAL OBSTACLE INTERSECTIONS DETECTED: {totalHits}  {(totalHits == 0 ? "PASS" : "CHECK LOG")}");
            sb.AppendLine("========================================================================");

            string text = sb.ToString();
            File.WriteAllText(AuditPath, text, Encoding.UTF8);
            Debug.Log(text);
        }

        private static int AuditPolylineAgainstObstacles(StringBuilder sb, Vector3[] pts, string tag, List<(string name, Bounds b)> obstacles, float halfWidth)
        {
            if (pts == null || pts.Length < 2) return 0;
            int hits = 0;
            var reported = new HashSet<string>();
            for (int i = 1; i < pts.Length; i++)
            {
                Vector3 a = pts[i - 1], b = pts[i];
                int steps = Mathf.Max(2, Mathf.CeilToInt(Vector3.Distance(a, b) / 1.5f));
                for (int s = 0; s <= steps; s++)
                {
                    Vector3 p = Vector3.Lerp(a, b, s / (float)steps);
                    Bounds agvBox = new Bounds(p + new Vector3(0f, 2.3f, 0f), new Vector3(halfWidth * 2f, 3.6f, halfWidth * 2f));
                    foreach (var ob in obstacles)
                    {
                        if (agvBox.Intersects(ob.b))
                        {
                            string key = $"{tag}:{ob.name}";
                            if (reported.Add(key))
                            {
                                sb.AppendLine($"  [HIT] {tag} near ({p.x:F1},{p.y:F1},{p.z:F1}) intersects '{ob.name}' bounds=[({ob.b.min.x:F1},{ob.b.min.y:F1},{ob.b.min.z:F1})..({ob.b.max.x:F1},{ob.b.max.y:F1},{ob.b.max.z:F1})]");
                                hits++;
                            }
                        }
                    }
                }
            }
            if (hits == 0) sb.AppendLine($"  {tag}: 0 obstacle hits -> PASS");
            return hits;
        }

        private static void CheckChildBounds(StringBuilder sb, string rootName, string childName)
        {
            var root = GameObject.Find(rootName);
            if (root == null) return;
            foreach (var tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr.name != childName) continue;
                var mrs = tr.GetComponentsInChildren<Renderer>(true);
                if (mrs.Length == 0) continue;
                Bounds b = mrs[0].bounds;
                for (int i = 1; i < mrs.Length; i++) b.Encapsulate(mrs[i].bounds);
                sb.AppendLine($"  {rootName}/{childName}: min=({b.min.x:F2}, {b.min.y:F2}, {b.min.z:F2}) max=({b.max.x:F2}, {b.max.y:F2}, {b.max.z:F2})");
                break;
            }
        }

        public static void Capture12ViewVerificationSuite()
        {
            Directory.CreateDirectory(OutDir);
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var mainCam = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            var factoryHud = UnityEngine.Object.FindObjectOfType<DigitalTwinHUD>(true);
            var markersRoot = GameObject.Find("WorldMarkers_Root");
            if (factoryHud != null) factoryHud.SetSingleMachineOverlayActive(true); // 隐藏界面，单独观察三维场景
            if (markersRoot != null) markersRoot.SetActive(false);

            var st01 = GameObject.Find("ST01_BaleOpener_Hero")?.GetComponent<ST01_BaleOpenerAnimator>();
            var st02 = GameObject.Find("ST02_Cleaner_Hero")?.GetComponent<ST02_CleanerAnimator>();
            var st03Flow = GameObject.Find("ST03_CardingMachine_Hero")?.GetComponent<TrainAR_MaterialFlowAnimator>();
            var st04 = GameObject.Find("ST04_DrawFrame_Hero")?.GetComponent<ST04_DrawFrameAnimator>();
            var st05 = GameObject.Find("ST05_Comber_Hero")?.GetComponent<ST05_ComberAnimator>();
            var st06 = GameObject.Find("ST06_RovingFrame_Hero")?.GetComponent<ST06_RovingFrameAnimator>();
            var st07 = GameObject.Find("ST07_RingSpinning_Hero")?.GetComponent<ST07_RingSpinningAnimator>();
            var st08 = GameObject.Find("ST08_Winding_Hero")?.GetComponent<ST08_WindingAnimator>();
            var st09 = GameObject.Find("ST09_VisionWarehouse_Hero")?.GetComponent<ST09_VisionWarehouseAnimator>();

            var link3 = GameObject.Find("Link3_ST03_to_ST04_SliverAGV")?.GetComponent<SliverCanAgvShuttle>();
            var link4 = GameObject.Find("Link4_ST04_to_ST05_SliverAGV")?.GetComponent<SliverCanAgvShuttle>();
            var link5 = GameObject.Find("Link5_ST05_to_ST06_SliverAGV")?.GetComponent<SliverCanAgvShuttle>();

            // 梳棉机旁的空车等待
            if (st03Flow != null) st03Flow.ApplyAllImmediate(0.55f, 0.35f);
            if (link3 != null) link3.SetDemoStateImmediate(0, 0f);
            RenderClean(mainCam, new Vector3(130.5f, 6.4f, 51.5f), new Vector3(141.5f, 3.0f, 47.6f), 50f,
                Path.Combine(OutDir, "01_Fix_ST03_Link3_AGV_WaitingEmptyAtFlushRollerDock.png"));

            // 满筒交接
            if (st03Flow != null) st03Flow.ApplyAllImmediate(1.0f, 0.35f);
            if (link3 != null) link3.SetDemoStateImmediate(1, 0.45f);
            RenderClean(mainCam, new Vector3(130.5f, 6.4f, 51.5f), new Vector3(141.5f, 3.0f, 47.6f), 50f,
                Path.Combine(OutDir, "02_Fix_ST03_Link3_AGV_FullCanGlidingOntoAGV.png"));

            // 并条机喂入端辊道
            if (st04 != null) st04.SetMaterialLevelsImmediate(0.24f, 0.32f);
            if (link3 != null) link3.SetDemoStateImmediate(3, 0.48f);
            RenderClean(mainCam, new Vector3(134.8f, 6.0f, 92.8f), new Vector3(122.2f, 2.8f, 94.5f), 50f,
                Path.Combine(OutDir, "03_Fix_ST04_Link3_FlushDock_DepletingCreelCans.png"));

            // 并条机补料后状态
            if (st04 != null) st04.SetMaterialLevelsImmediate(0.96f, 0.85f);
            if (link4 != null) link4.SetDemoStateImmediate(0, 0f);
            RenderClean(mainCam, new Vector3(135.5f, 6.4f, 108.0f), new Vector3(122.5f, 3.6f, 108.0f), 52f,
                Path.Combine(OutDir, "04_Fix_ST04_AfterUnload_ReplenishedCreelAndFillingCoiler.png"));

            // 精梳机圈条器与条台
            if (st05 != null) st05.SetMaterialLevelsImmediate(0.45f, 0.78f);
            if (link5 != null) link5.SetDemoStateImmediate(0, 0f);
            RenderClean(mainCam, new Vector3(44.2f, 5.0f, 206.8f), new Vector3(46.8f, 4.0f, 196.2f), 46f,
                Path.Combine(OutDir, "05_Fix_ST05_CoilerAndSliverTable_ZeroClipping.png"));

            // 抓棉机棉包消耗
            if (st01 != null) st01.SetBaleRemainImmediate(0.36f, 0.14f);
            RenderClean(mainCam, new Vector3(163.5f, 7.6f, 105.0f), new Vector3(177.2f, 3.2f, 110.0f), 52f,
                Path.Combine(OutDir, "06_Fix_ST01_LowConsumedBales_AndClearHMI.png"));

            // 除杂机顶盖
            if (st02 != null) { st02.trashBinFill = 0.88f; st02.ApplyAllImmediate(0.32f); }
            RenderClean(mainCam, new Vector3(144.5f, 6.2f, 36.2f), new Vector3(144.5f, 4.6f, 23.7f), 50f,
                Path.Combine(OutDir, "07_Fix_ST02_FlushCrown_AndRisingTrashMounds.png"));

            // 粗纱机喂入端
            if (st06 != null) st06.SetMaterialLevelsImmediate(0.35f, 0.88f);
            if (link5 != null) link5.SetDemoStateImmediate(3, 0.45f);
            RenderClean(mainCam, new Vector3(62.5f, 6.2f, 124.5f), new Vector3(51.5f, 3.2f, 132.0f), 52f,
                Path.Combine(OutDir, "08_Fix_ST06_Link5FlushDock_DepletingRearCans.png"));

            // 细纱机顶罩
            if (st07 != null) { st07.creelRovingLevel = 0.45f; st07.copFillLevel = 0.90f; st07.ApplyAllImmediate(0.28f); }
            RenderClean(mainCam, new Vector3(-2.5f, 8.8f, 137.0f), new Vector3(-16.2f, 6.2f, 132.0f), 52f,
                Path.Combine(OutDir, "09_Fix_ST07_OverheadCleanerZeroClip_Link6WestDrop.png"));

            // 络筒机落筒臂
            if (st08 != null) { st08.copInputLevel = 0.42f; st08.coneFillLevel = 0.92f; st08.ApplyAllImmediate(0.30f); }
            RenderClean(mainCam, new Vector3(-16.5f, 8.2f, 260.0f), new Vector3(-36.5f, 4.6f, 258.0f), 56f,
                Path.Combine(OutDir, "10_Fix_ST08_DofferClearance_Link7Flush_Link8Chute.png"));

            // 视觉检测与机械臂
            if (st09 != null) st09.ApplyAllImmediate(0.22f);
            RenderClean(mainCam, new Vector3(24.5f, 10.6f, 381.0f), new Vector3(38.5f, 6.8f, 396.0f), 50f,
                Path.Combine(OutDir, "11_Fix_ST09_AccurateRobotPick_PalletBuild_VisionShields.png"));

            // 中纺俯视
            RenderClean(mainCam, new Vector3(95.0f, 23.0f, 130.0f), new Vector3(88.0f, 3.0f, 156.0f), 62f,
                Path.Combine(OutDir, "12_Fix_MidSpinning_AllAGVLinks_ObstacleClearanceOverview.png"));

            // 重开已保存的场景
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            Debug.Log("[FIX QA] Captured all 12 close-up & multi-phase regression verification renders -> " + OutDir);
        }

        private static void RenderClean(Camera cam, Vector3 camPos, Vector3 lookAt, float fov, string outPath)
        {
            const int width = 1920, height = 1080;
            cam.transform.position = camPos;
            cam.transform.LookAt(lookAt, Vector3.up);
            cam.fieldOfView = fov;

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
        }
    }
}
