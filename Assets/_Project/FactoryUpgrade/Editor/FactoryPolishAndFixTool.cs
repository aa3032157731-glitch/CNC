using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using CNC.DigitalTwin;
using CNC.TrainAR;
using CNC.TrainAR.Editor;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>按生成依赖修正工厂几何与渲染，保存后从同一场景重新取景验证。</summary>
    public static class FactoryPolishAndFixTool
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string VerifyDir = @"C:\Users\qqcom\.gemini\antigravity\brain\e804cfd7-5049-4054-bad7-46033dd3b928\scratch\verify";

        [MenuItem("CNC TrainAR/Apply All 5-Point User Polish Fixes & Verify")]
        public static void ApplyAllFixesAndVerify()
        {
            Directory.CreateDirectory(VerifyDir);
            var log = new StringBuilder();
            log.AppendLine("=== APPLY ALL POLISH FIXES & VERIFY ===");

            // 重建梳棉机，消除共面闪烁
            TrainAR_CardingMachineBuilder.RebuildCardingPrefabsOnly();
            log.AppendLine("[STEP 1] Rebuilt ST-03 zero-Z-fighting BaseFrame_Mesh, CutawayHousing_Mesh, SolidFrontCover_Mesh & FeedChute_Mesh.");

            // 重建后纺设备与仓储区
            Milestone3_PostSpinningMigrator.BuildAndIntegrate();
            log.AppendLine("[STEP 2] Rebuilt Milestone 3 (Sorting Zone Entrance Portal + Glass Bridge + Upgraded ST-09 Smart Warehouse + Logistics Dressing).");

            // 重新连接全线调度
            Milestone4_FinalIntegratorAndQA.IntegrateMilestone4();
            log.AppendLine("[STEP 3] Re-integrated Milestone 4 FullLineMaterialFlowManager & BatchJourneyController.");

            // 打开主场景清理旧标记
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            // 清理七个旧地面光环
            string[] bluePadRoots = { "抓棉机UI", "除杂、梳棉、卷棉UI", "末并", "精梳", "粗纱", "细纱", "络筒" };
            int deletedPads = 0;
            foreach (var pname in bluePadRoots)
            {
                var go = GameObject.Find(pname);
                if (go == null) continue;
                foreach (var z in go.GetComponentsInChildren<Zhuamian_UI>(true))
                {
                    if (z != null && z.obj != null)
                    {
                        z.obj.SetActive(false);
                        EditorUtility.SetDirty(z.obj);
                    }
                }
                UnityEngine.Object.DestroyImmediate(go);
                deletedPads++;
            }
            // 按材质再次检查残留
            int extraHoloRemoved = 0;
            foreach (var mr in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
            {
                if (mr == null) continue;
                bool isHoloPad = false;
                if (mr.sharedMaterials != null)
                {
                    foreach (var m in mr.sharedMaterials)
                    {
                        if (m != null && m.name.Contains("Mat_HoloFloorPad")) { isHoloPad = true; break; }
                    }
                }
                if (isHoloPad)
                {
                    UnityEngine.Object.DestroyImmediate(mr.gameObject);
                    extraHoloRemoved++;
                }
            }
            log.AppendLine($"[STEP 4A] Deleted {deletedPads} legacy blue floor circle pads (extra holo pads removed: {extraHoloRemoved}).");

            // 让梳棉机主机与副机落地
            foreach (var st03Name in new[] { "ST03_CardingMachine_Hero", "ST03_CardingMachine_Unit2" })
            {
                var go = GameObject.Find(st03Name);
                if (go == null) continue;
                var p = go.transform.position;
                go.transform.position = new Vector3(p.x, 1.10f, p.z);
                var sw = go.GetComponent<TrainAR_StyleSwitcher>();
                if (sw != null)
                {
                    sw.preserveSceneEnvironment = true;
                    sw.ApplyStyle(VisualRenderStyle.RealisticPBR);
                }
                var anim = go.GetComponent<TrainAR_CardingAnimator>();
                if (anim != null)
                {
                    anim.CacheInitialTransforms();
                    anim.BuildFlatTrackLut();
                    anim.ApplyViewModeImmediate(st03Name.Contains("Hero") ? TrainARViewMode.Cutaway : TrainARViewMode.Solid);
                }
                var flow = go.GetComponent<TrainAR_MaterialFlowAnimator>();
                if (flow != null)
                {
                    if (st03Name.Contains("Hero")) flow.externalAgvDispatchMode = true;
                    flow.ApplyAllImmediate(st03Name.Contains("Hero") ? 0.66f : 0.42f, 0.35f);
                }
                EditorUtility.SetDirty(go);
            }
            log.AppendLine("[STEP 4B] Grounded ST03 Hero & Unit2 flush on Y=1.10 and re-applied RealisticPBR + zero-Z-fighting meshes.");

            // 提高相机深度精度
            var mainCam = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            if (mainCam != null)
            {
                mainCam.nearClipPlane = 0.35f;
                mainCam.farClipPlane = 1000f;
                EditorUtility.SetDirty(mainCam);
            }

            // 检查 007 号入口碰撞面
            var bCol = GameObject.Find("Building_Collider");
            if (bCol != null)
            {
                var cols = bCol.GetComponentsInChildren<Collider>(true);
                log.AppendLine($"[INFO] Building_Collider has {cols.Length} colliders.");
                foreach (var c in cols)
                {
                    log.AppendLine($"   Col '{c.gameObject.name}' type={c.GetType().Name} enabled={c.enabled} bounds={c.bounds.min}..{c.bounds.max}");
                }
            }

            // 验证已无旧光环材质引用
            int remainHolo = 0;
            foreach (var mr in UnityEngine.Object.FindObjectsOfType<MeshRenderer>(true))
                if (mr.sharedMaterials != null)
                    foreach (var m in mr.sharedMaterials)
                        if (m != null && m.name.Contains("Mat_HoloFloorPad")) remainHolo++;

            int missingScripts = 0;
            foreach (var tr in Resources.FindObjectsOfTypeAll<Transform>())
                if (tr.gameObject.scene.IsValid())
                    missingScripts += GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(tr.gameObject);

            log.AppendLine($"[QA] Remaining Mat_HoloFloorPad renderers: {remainHolo} | Missing Scripts: {missingScripts}");

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            AssetDatabase.SaveAssets();

            // 执行全线和空间检查
            Milestone4_FinalIntegratorAndQA.RunAutomatedZeroDefectQA();
            FactoryZeroClippingAuditAndTest.RunSpatialClearanceAudit();

            // 从已保存状态开始截图
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            mainCam = Camera.main ?? UnityEngine.Object.FindObjectOfType<Camera>();
            if (mainCam != null)
            {
                var hud = UnityEngine.Object.FindObjectOfType<DigitalTwinHUD>(true);
                if (hud != null) hud.SetSingleMachineOverlayActive(true);
                var markers = GameObject.Find("WorldMarkers_Root");
                if (markers != null) markers.SetActive(false);

                // 抓棉通道
                RenderShot(mainCam, new Vector3(195.5f, 5.8f, 152.0f), new Vector3(178.0f, 3.2f, 114.0f), 55f,
                    Path.Combine(VerifyDir, "after_01_st01_no_blue_circle.png"));

                // 梳棉底座
                RenderShot(mainCam, new Vector3(148.0f, 4.1f, 56.5f), new Vector3(148.0f, 3.1f, 44.5f), 46f,
                    Path.Combine(VerifyDir, "after_02_st03_base_front.png"));

                // 底座斜视
                RenderShot(mainCam, new Vector3(158.5f, 4.5f, 61.0f), new Vector3(147.0f, 3.0f, 44.5f), 48f,
                    Path.Combine(VerifyDir, "after_03_st03_base_oblique.png"));

                // 第一车间入口
                RenderShot(mainCam, new Vector3(54.0f, 6.2f, 272.0f), new Vector3(58.5f, 7.6f, 318.0f), 56f,
                    Path.Combine(VerifyDir, "after_04_entrance_hall1.png"));

                // 007 号通道近景
                RenderShot(mainCam, new Vector3(58.5f, 5.6f, 304.0f), new Vector3(56.5f, 6.4f, 348.0f), 58f,
                    Path.Combine(VerifyDir, "after_05_bridge_interior.png"));

                // 第二车间全景
                RenderShot(mainCam, new Vector3(26.5f, 13.8f, 364.0f), new Vector3(37.5f, 8.2f, 412.0f), 62f,
                    Path.Combine(VerifyDir, "after_06_warehouse_overview.png"));

                // 第二车间向南观察
                RenderShot(mainCam, new Vector3(56.0f, 12.2f, 442.0f), new Vector3(36.0f, 7.2f, 372.0f), 62f,
                    Path.Combine(VerifyDir, "after_07_warehouse_looking_south.png"));

                // 视觉检测及机械臂
                RenderShot(mainCam, new Vector3(39.5f, 8.6f, 391.0f), new Vector3(39.5f, 9.2f, 438.0f), 60f,
                    Path.Combine(VerifyDir, "after_08_warehouse_aisle_closeup.png"));

                // 西侧发货区
                RenderShot(mainCam, new Vector3(24.5f, 10.5f, 366.0f), new Vector3(9.5f, 6.0f, 402.0f), 58f,
                    Path.Combine(VerifyDir, "after_09_warehouse_west_dispatch.png"));
            }

            // 重开场景，丢弃取景时临时修改
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            File.WriteAllText(Path.Combine(VerifyDir, "apply_report.txt"), log.ToString(), Encoding.UTF8);
            Debug.Log(log.ToString());
        }

        private static void RenderShot(Camera cam, Vector3 pos, Vector3 lookAt, float fov, string outPath)
        {
            const int w = 1600, h = 900;
            cam.transform.position = pos;
            cam.transform.LookAt(lookAt, Vector3.up);
            cam.fieldOfView = fov;

            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32) { antiAliasing = 4 };
            rt.Create();
            var prevT = cam.targetTexture;
            var prevA = RenderTexture.active;
            cam.targetTexture = rt;
            cam.Render();

            RenderTexture.active = rt;
            var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
            tex.Apply();
            File.WriteAllBytes(outPath, tex.EncodeToPNG());

            cam.targetTexture = prevT;
            RenderTexture.active = prevA;
            UnityEngine.Object.DestroyImmediate(tex);
            rt.Release();
            UnityEngine.Object.DestroyImmediate(rt);
        }
    }
}
