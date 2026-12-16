using System.IO;
using CNC.DigitalTwin;
using CNC.TrainAR;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CNC.EditorTools
{
    /// <summary>将梳棉机和单机教学入口迁入主场景，更新工位引用并生成验证截图。</summary>
    public static class SampleScene_ST03_CinemaMigrator
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string CatalogPath = "Assets/_Project/Configs/WorkshopCatalog.asset";
        private const string CardingPrefabPath = "Assets/_Project/TrainAR_Style/Prefabs/PF_ST03_CardingMachine_RealisticPBR.prefab";
        private const string StyleADir = "Assets/_Project/UI/Sprites/StyleA";
        private const string FontsDir = "Assets/_Project/UI/Fonts";
        private const string CaptureOutDir = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\renders_factory_migration";

        // 第一车间内标定的世界变换
        private static readonly Vector3 HeroPos = new Vector3(148.0f, 1.10f, 44.5f);
        private static readonly Vector3 Unit2Pos = new Vector3(111.0f, 1.10f, 44.5f);
        private static readonly Vector3 MachineEuler = new Vector3(0f, 180f, 0f); // 让局部负 Z 的剖面朝向正 Z 通道
        private static readonly Vector3 MachineScale = new Vector3(3.80f, 3.80f, 3.80f);

        [MenuItem("CNC TrainAR/Migrate ST-03 Model & Minimalist Cinema Frontend to SampleScene")]
        public static void MigrateAndVerify()
        {
            MigrateSampleScene();
            CaptureVerificationSuite();
        }

        public static void MigrateSampleScene()
        {
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(CardingPrefabPath);
            if (prefab == null)
            {
                Debug.LogError("[ST03 MIGRATE] Prefab not found: " + CardingPrefabPath);
                return;
            }

            // 隐藏旧梳棉机
            foreach (var legacyName in new[] { "梳卷一体（1）", "梳卷一体（1） (1)", "Beacon_ST-03_梳棉成条" })
            {
                var go = GameObject.Find(legacyName);
                if (go != null)
                {
                    go.SetActive(false);
                    EditorUtility.SetDirty(go);
                }
            }

            // 重新建立梳棉机分组
            DestroyIfExists("__ST03_CardingMachines");
            DestroyIfExists("__ST03_BayLights");

            var machinesRoot = new GameObject("__ST03_CardingMachines");

            // 右侧教学主机
            var heroGo = (GameObject)PrefabUtility.InstantiatePrefab(prefab, machinesRoot.transform);
            heroGo.name = "ST03_CardingMachine_Hero";
            heroGo.transform.position = HeroPos;
            heroGo.transform.eulerAngles = MachineEuler;
            heroGo.transform.localScale = MachineScale;

            var heroAnim = heroGo.GetComponent<TrainAR_CardingAnimator>();
            var heroFlow = heroGo.GetComponent<TrainAR_MaterialFlowAnimator>();
            var heroSwitcher = heroGo.GetComponent<TrainAR_StyleSwitcher>();

            if (heroSwitcher != null)
            {
                heroSwitcher.preserveSceneEnvironment = true;
                heroSwitcher.ApplyStyle(VisualRenderStyle.RealisticPBR);
            }
            if (heroAnim != null)
            {
                heroAnim.CacheInitialTransforms();
                heroAnim.BuildFlatTrackLut();
                heroAnim.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
                heroAnim.isRunning = true;
                heroAnim.speedScale = 1.0f;
            }
            if (heroFlow != null)
            {
                heroFlow.ApplyAllImmediate(0.66f, 0.35f);
                if (heroFlow.beaconGlowLight != null)
                    heroFlow.beaconGlowLight.range = 9.0f;
            }

            // 左侧副机
            var unit2Go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, machinesRoot.transform);
            unit2Go.name = "ST03_CardingMachine_Unit2";
            unit2Go.transform.position = Unit2Pos;
            unit2Go.transform.eulerAngles = MachineEuler;
            unit2Go.transform.localScale = MachineScale;

            var u2Anim = unit2Go.GetComponent<TrainAR_CardingAnimator>();
            var u2Flow = unit2Go.GetComponent<TrainAR_MaterialFlowAnimator>();
            var u2Switcher = unit2Go.GetComponent<TrainAR_StyleSwitcher>();
            if (u2Switcher != null)
            {
                u2Switcher.preserveSceneEnvironment = true;
                u2Switcher.ApplyStyle(VisualRenderStyle.RealisticPBR);
            }
            if (u2Anim != null)
            {
                u2Anim.CacheInitialTransforms();
                u2Anim.BuildFlatTrackLut();
                u2Anim.ApplyViewModeImmediate(TrainARViewMode.Solid);
                u2Anim.isRunning = true;
                u2Anim.speedScale = 0.94f;
            }
            if (u2Flow != null)
            {
                u2Flow.ApplyAllImmediate(0.42f, 0.72f);
                if (u2Flow.beaconGlowLight != null)
                    u2Flow.beaconGlowLight.range = 7.0f;
            }

            // 高位补光
            var lightsRoot = new GameObject("__ST03_BayLights");
            CreatePointLight(lightsRoot.transform, "ST03_HeroKeyLight", new Vector3(150.5f, 13.5f, 57.5f), 54f, 6.8f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST03_HeroCavityFill", new Vector3(147.8f, 5.4f, 53.2f), 26f, 4.2f, new Color(1.0f, 0.99f, 0.97f));
            CreatePointLight(lightsRoot.transform, "ST03_HeroSideFill", new Vector3(137.5f, 7.8f, 54.0f), 38f, 3.2f, new Color(0.94f, 0.97f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST03_HeroRimLight", new Vector3(148.0f, 11.2f, 36.5f), 28f, 1.8f, new Color(0.92f, 0.96f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST03_Unit2KeyLight", new Vector3(111.0f, 13.8f, 57.5f), 44f, 3.8f, new Color(0.98f, 0.99f, 1.0f));

            // 更新工艺目录及观察位置
            var catalog = AssetDatabase.LoadAssetAtPath<WorkshopCatalog>(CatalogPath);
            if (catalog != null && catalog.stations != null && catalog.stations.Count > 2)
            {
                var st03 = catalog.stations[2];
                st03.name = "高产梳棉机（清梳联核心单机）";
                st03.shortName = "高产梳棉机";
                st03.englishName = "HIGH-PRODUCTION CARDING MACHINE";
                st03.worldPosition = new Vector3(148.0f, 6.2f, 44.5f);
                st03.focusCameraPos = new Vector3(141.8f, 8.5f, 59.2f);
                st03.focusLookAtPos = new Vector3(147.7f, 4.85f, 44.5f);
                st03.sceneTargetNames = new[] { "ST03_CardingMachine_Hero", "ST03_CardingMachine_Unit2" };
                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }

            // 同步点选范围与铭牌
            var st03Click = GameObject.Find("Interact_ST-03_梳棉成条");
            if (st03Click != null)
            {
                st03Click.transform.position = new Vector3(148.0f, 5.8f, 44.5f);
                var bc = st03Click.GetComponent<BoxCollider>();
                if (bc != null) bc.size = new Vector3(18.5f, 11.5f, 10.5f);
                var inter = st03Click.GetComponent<MachineInteractable>();
                if (inter != null)
                {
                    inter.displayName = "高产梳棉机（清梳联核心单机）";
                    inter.disableMeshOverlay = true;
                    inter.highlightRoot = null;
                }
                EditorUtility.SetDirty(st03Click);
            }

            var st03Marker = GameObject.Find("Marker_ST-03_梳棉成条");
            if (st03Marker != null)
            {
                st03Marker.transform.position = new Vector3(148.0f, 12.5f, 44.5f);
                var wm = st03Marker.GetComponent<WorldStationMarker>();
                if (wm != null && wm.nameText != null) wm.nameText.text = "高产梳棉机";
                EditorUtility.SetDirty(st03Marker);
            }

            // 启用统一单机界面
            var factoryHud = Object.FindObjectOfType<DigitalTwinHUD>(true);
            if (factoryHud != null)
            {
                factoryHud.useMinimalistSingleMachineHUD = true;
                if (factoryHud.rightPanelRoot != null) factoryHud.rightPanelRoot.SetActive(false);
                if (factoryHud.teachingFlowRibbonRoot != null) factoryHud.teachingFlowRibbonRoot.SetActive(false);
                if (factoryHud.teachingStudioCardRoot != null) factoryHud.teachingStudioCardRoot.SetActive(false);
                if (factoryHud.teachingHintPill != null) factoryHud.teachingHintPill.SetActive(false);
                if (factoryHud.hoverTooltipRoot != null) factoryHud.hoverTooltipRoot.SetActive(false);
                EditorUtility.SetDirty(factoryHud);
            }

            // 将实训入口挂到系统节点
            var sysRoot = GameObject.Find("__DigitalTwinSystem");
            if (sysRoot == null) sysRoot = new GameObject("__DigitalTwinSystem");

            var singleHud = sysRoot.GetComponent<UnifiedSingleMachineHUD>() ?? sysRoot.AddComponent<UnifiedSingleMachineHUD>();
            singleHud.targetCamera = Camera.main ?? Object.FindObjectOfType<Camera>();
            singleHud.cameraRig = sysRoot.GetComponent<CameraRigManager>() ?? Object.FindObjectOfType<CameraRigManager>();
            singleHud.factoryHud = factoryHud;
            singleHud.machineRaycaster = sysRoot.GetComponent<MachineRaycaster>() ?? Object.FindObjectOfType<MachineRaycaster>();

            singleHud.heroCardingRoot = heroGo.transform;
            singleHud.cardingAnimator = heroAnim;
            singleHud.materialFlowAnimator = heroFlow;
            singleHud.styleSwitcher = heroSwitcher;

            singleHud.uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FontsDir}/CNC_Sans_Regular_SDF.asset");
            singleHud.uiFontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>($"{FontsDir}/CNC_Sans_Bold_SDF.asset");

            singleHud.spCardGlass = AssetDatabase.LoadAssetAtPath<Sprite>($"{StyleADir}/va_card_glass.png");
            singleHud.spSubcard = AssetDatabase.LoadAssetAtPath<Sprite>($"{StyleADir}/va_subcard.png");
            singleHud.spPillGlass = AssetDatabase.LoadAssetAtPath<Sprite>($"{StyleADir}/va_pill_glass.png");
            singleHud.spPillActiveSky = AssetDatabase.LoadAssetAtPath<Sprite>($"{StyleADir}/va_pill_active_sky.png");
            singleHud.spPillActiveWhite = AssetDatabase.LoadAssetAtPath<Sprite>($"{StyleADir}/va_pill_active_white.png");
            singleHud.spPillIdle = AssetDatabase.LoadAssetAtPath<Sprite>($"{StyleADir}/va_pill_idle.png");
            singleHud.spPillGreen = AssetDatabase.LoadAssetAtPath<Sprite>($"{StyleADir}/va_pill_green.png");
            singleHud.spPillDanger = AssetDatabase.LoadAssetAtPath<Sprite>($"{StyleADir}/va_pill_danger.png");
            singleHud.spBarPill = AssetDatabase.LoadAssetAtPath<Sprite>($"{StyleADir}/va_bar_pill.png");

            EditorUtility.SetDirty(singleHud);

            // 保存迁移后的主场景，避免把临时观察状态写入资源
            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            CNC.EditorTools.IndustrialConsoleBuilder.Rebind(singleHud);
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[ST03 MIGRATE] Successfully migrated ST-03 dynamic carding machines & Unified Minimalist Cinema Frontend into SampleScene.unity!");
        }

        [MenuItem("CNC TrainAR/Capture SampleScene Migration Verification (8 Views)")]
        public static void CaptureVerificationSuite()
        {
            Directory.CreateDirectory(CaptureOutDir);
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var mainCam = Camera.main ?? Object.FindObjectOfType<Camera>();
            var factoryHud = Object.FindObjectOfType<DigitalTwinHUD>(true);
            var singleHud = Object.FindObjectOfType<UnifiedSingleMachineHUD>(true);
            var catalog = AssetDatabase.LoadAssetAtPath<WorkshopCatalog>(CatalogPath);

            if (mainCam == null || singleHud == null || catalog == null)
            {
                Debug.LogError("[ST03 VERIFY] Missing mainCam, singleHud, or catalog!");
                return;
            }

            // 重置所有工位标记
            var markersRoot = GameObject.Find("WorldMarkers_Root");

            // 截取第一车间梳棉机全景
            if (factoryHud != null)
            {
                factoryHud.useMinimalistSingleMachineHUD = true;
                factoryHud.SetSingleMachineOverlayActive(false);
                if (factoryHud.rightPanelRoot != null) factoryHud.rightPanelRoot.SetActive(false);
                if (factoryHud.fpsHintBanner != null) factoryHud.fpsHintBanner.SetActive(false);
                var factoryCanvas = factoryHud.GetComponent<Canvas>();
                if (markersRoot != null) markersRoot.SetActive(true);
                RenderWithCanvas(mainCam, factoryCanvas,
                    new Vector3(166.5f, 14.5f, 79.5f), new Vector3(135.5f, 5.2f, 44.5f), 55f,
                    Path.Combine(CaptureOutDir, "01_Factory_Overview_NewST03_Hall1.png"));
            }

            // 单机截图前隐藏总览与标记
            if (factoryHud != null) factoryHud.SetSingleMachineOverlayActive(true);
            if (markersRoot != null) markersRoot.SetActive(false);

            // 绑定主相机构建实训界面
            singleHud.targetCamera = mainCam;
            var cinemaCanvas = singleHud.BuildHudNow(true);

            // 抓棉机结构页
            var st01 = catalog.stations[0];
            singleHud.EnterStation(0, true);
            RenderWithCanvas(mainCam, cinemaCanvas,
                st01.focusCameraPos, st01.focusLookAtPos, 54f,
                Path.Combine(CaptureOutDir, "02_Single_ST01_Stage1_MinimalCinema.png"));

            // 展开设备百科
            singleHud.SetDeviceInfoOpen(true);
            RenderWithCanvas(mainCam, cinemaCanvas,
                st01.focusCameraPos, st01.focusLookAtPos, 54f,
                Path.Combine(CaptureOutDir, "03_Single_ST01_EncyclopediaPopover.png"));
            singleHud.SetDeviceInfoOpen(false);

            // 梳棉机剖视特写
            singleHud.EnterStation(2, true);
            singleHud.SetST03OverviewImmediate();
            if (singleHud.cardingAnimator != null) singleHud.cardingAnimator.SetFocusedPart("");
            if (singleHud.materialFlowAnimator != null) singleHud.materialFlowAnimator.ApplyAllImmediate(0.66f, 0.35f);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "04_Single_ST03_InFactory_Stage1_Clean.png"));

            // 展开观察工具
            singleHud.SetToolsOpen(true);
            singleHud.SetDetailsOpen(true);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "09_Single_ST03_ToolsAndDetails_Open.png"));
            singleHud.SetToolsOpen(false);
            singleHud.SetDetailsOpen(false);

            // 梳棉故障处置
            singleHud.SwitchST03Module(TrainingModule.FaultOps, true);
            singleHud.StartST03Fault(FaultScenarioType.CalenderJam, true, true);
            singleHud.OnFaultPrimaryAction(); // 模拟错误操作以验证违规提示
            singleHud.SetDetailsOpen(true);
            singleHud.SetST03OverviewImmediate();
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "05_Single_ST03_InFactory_Stage2_FaultA_Violation.png"));

            // 梳棉机考核
            singleHud.SetDetailsOpen(false);
            singleHud.SwitchST03Module(TrainingModule.Assessment, true);
            singleHud.SelectST03Quiz(0, true);
            singleHud.SubmitST03QuizChoice(1); // 显示正确答案和说明
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "06_Single_ST03_InFactory_Stage3_Quiz.png"));

            // 并条机参数页
            var st04 = catalog.stations[3];
            singleHud.EnterStation(3, true);
            singleHud.SwitchGenericStage(1);
            singleHud.SetDetailsOpen(true);
            RenderWithCanvas(mainCam, cinemaCanvas,
                st04.focusCameraPos, st04.focusLookAtPos, 54f,
                Path.Combine(CaptureOutDir, "07_Single_ST04_Stage2_LiveTelemetry.png"));

            // 第二车间仓储教学
            var st09 = catalog.stations[8];
            singleHud.EnterStation(8, true);
            singleHud.SwitchGenericStage(2);
            singleHud.SubmitGenericQuizChoice(0);
            RenderWithCanvas(mainCam, cinemaCanvas,
                st09.focusCameraPos, st09.focusLookAtPos, 54f,
                Path.Combine(CaptureOutDir, "08_Single_ST09_Stage3_Quiz.png"));

            // 重开已保存场景，丢弃临时截图状态
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            Debug.Log("[ST03 VERIFY] Captured all 8 1920x1080 SampleScene migration renders to " + CaptureOutDir);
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
            const int width = 1920;
            const int height = 1080;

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

            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32);
            rt.antiAliasing = 4;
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

        private static void CreatePointLight(Transform parent, string name, Vector3 pos, float range, float intensity, Color color)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var l = go.AddComponent<Light>();
            l.type = LightType.Point;
            l.range = range;
            l.intensity = intensity;
            l.color = color;
            l.shadows = LightShadows.None;
        }

        private static void DestroyIfExists(string name)
        {
            var go = GameObject.Find(name);
            if (go != null) Object.DestroyImmediate(go);
        }
    }
}
