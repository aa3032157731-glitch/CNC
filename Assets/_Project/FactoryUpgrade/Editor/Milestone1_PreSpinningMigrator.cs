using System.IO;
using CNC.DigitalTwin;
using CNC.TrainAR;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>迁移前纺三工位并连接两段气流输棉管路，供中纺装配时查找上游设备。</summary>
    public static class Milestone1_PreSpinningMigrator
    {
        private const string SampleScenePath = "Assets/Scenes/SampleScene.unity";
        private const string CatalogPath = "Assets/_Project/Configs/WorkshopCatalog.asset";
        private const string CaptureOutDir = @"C:\Users\qqcom\.gemini\antigravity\brain\74f93622-fb00-4d38-9dcd-d3628cc49125\renders_milestone1";

        // 第一车间前纺设备的落地坐标
        private static readonly Vector3 ST01HeroPos = new Vector3(176.8f, 1.10f, 116.0f);
        private static readonly Vector3 ST01Unit2Pos = new Vector3(176.8f, 1.10f, 45.0f);
        private static readonly Vector3 ST01Euler = new Vector3(0f, 270f, 0f); // 剖面朝正 X 入口通道

        private static readonly Vector3 ST02HeroPos = new Vector3(144.5f, 1.12f, 23.7f);
        private static readonly Vector3 ST02Unit2Pos = new Vector3(107.5f, 1.12f, 23.7f);
        private static readonly Vector3 ST02Euler = new Vector3(0f, 180f, 0f); // 剖面朝正 Z 广场

        private static readonly Vector3 FactoryScale = new Vector3(3.80f, 3.80f, 3.80f);

        [MenuItem("CNC TrainAR/Milestone 1: Build & Integrate Pre-Spinning Loop (ST-01 + ST-02 + Ducts -> ST-03)")]
        public static void RunMilestone1AndCapture()
        {
            BuildAndIntegrate();
            CaptureMilestone1Verification();
        }

        public static void BuildAndIntegrate()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();
            var st01Prefab = ST01_BaleOpenerBuilder.BuildPrefab();
            var st02Prefab = ST02_CleanerBuilder.BuildPrefab();

            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            // 隐藏原抓棉、除杂等旧设备
            foreach (var oldName in new[]
            {
                "抓棉机 2", "抓棉机", "除杂机 (1)", "除杂机 (2)",
                "管道001", "转弯导管", "Beacon_ST-01_抓棉开松", "Beacon_ST-02_清花除杂"
            })
            {
                var go = GameObject.Find(oldName);
                if (go != null) { go.SetActive(false); EditorUtility.SetDirty(go); }
            }

            // 重建前纺分组
            DestroyIfExists("__PreSpinning_Upgraded");
            DestroyIfExists("__Logistics_PreSpinningDucts");
            DestroyIfExists("__M1_BayLights");

            var preRoot = new GameObject("__PreSpinning_Upgraded");

            // 抓棉主机与副机
            var st01HeroGo = (GameObject)PrefabUtility.InstantiatePrefab(st01Prefab, preRoot.transform);
            st01HeroGo.name = "ST01_BaleOpener_Hero";
            st01HeroGo.transform.position = ST01HeroPos;
            st01HeroGo.transform.eulerAngles = ST01Euler;
            st01HeroGo.transform.localScale = FactoryScale;
            var st01Hero = st01HeroGo.GetComponent<ST01_BaleOpenerAnimator>();
            st01Hero.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            st01Hero.ApplyAllImmediate(0.03f);
            if (st01Hero.beaconGlowLight != null) st01Hero.beaconGlowLight.range = 9.0f;

            var st01Unit2Go = (GameObject)PrefabUtility.InstantiatePrefab(st01Prefab, preRoot.transform);
            st01Unit2Go.name = "ST01_BaleOpener_Unit2";
            st01Unit2Go.transform.position = ST01Unit2Pos;
            st01Unit2Go.transform.eulerAngles = ST01Euler;
            st01Unit2Go.transform.localScale = FactoryScale;
            var st01Unit2 = st01Unit2Go.GetComponent<ST01_BaleOpenerAnimator>();
            st01Unit2.ApplyViewModeImmediate(TrainARViewMode.Solid);
            st01Unit2.ApplyAllImmediate(0.62f);
            if (st01Unit2.beaconGlowLight != null) st01Unit2.beaconGlowLight.range = 7.0f;

            // 除杂主机与副机
            var st02HeroGo = (GameObject)PrefabUtility.InstantiatePrefab(st02Prefab, preRoot.transform);
            st02HeroGo.name = "ST02_Cleaner_Hero";
            st02HeroGo.transform.position = ST02HeroPos;
            st02HeroGo.transform.eulerAngles = ST02Euler;
            st02HeroGo.transform.localScale = FactoryScale;
            var st02Hero = st02HeroGo.GetComponent<ST02_CleanerAnimator>();
            st02Hero.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            st02Hero.ApplyAllImmediate(0.32f);
            if (st02Hero.beaconGlowLight != null) st02Hero.beaconGlowLight.range = 9.0f;

            var st02Unit2Go = (GameObject)PrefabUtility.InstantiatePrefab(st02Prefab, preRoot.transform);
            st02Unit2Go.name = "ST02_Cleaner_Unit2";
            st02Unit2Go.transform.position = ST02Unit2Pos;
            st02Unit2Go.transform.eulerAngles = ST02Euler;
            st02Unit2Go.transform.localScale = FactoryScale;
            var st02Unit2 = st02Unit2Go.GetComponent<ST02_CleanerAnimator>();
            st02Unit2.ApplyViewModeImmediate(TrainARViewMode.Solid);
            st02Unit2.ApplyAllImmediate(0.70f);
            if (st02Unit2.beaconGlowLight != null) st02Unit2.beaconGlowLight.range = 7.0f;

            // 为既有梳棉机添加统一适配器
            var st03HeroGo = GameObject.Find("ST03_CardingMachine_Hero");
            ST03_CardingUnitAdapter st03HeroAdapter = null;
            if (st03HeroGo != null)
            {
                st03HeroAdapter = st03HeroGo.GetComponent<ST03_CardingUnitAdapter>() ?? st03HeroGo.AddComponent<ST03_CardingUnitAdapter>();
                st03HeroAdapter.cardingAnimator = st03HeroGo.GetComponent<TrainAR_CardingAnimator>();
                st03HeroAdapter.materialFlowAnimator = st03HeroGo.GetComponent<TrainAR_MaterialFlowAnimator>();
                st03HeroAdapter.styleSwitcher = st03HeroGo.GetComponent<TrainAR_StyleSwitcher>();
                EditorUtility.SetDirty(st03HeroGo);
            }
            var st03Unit2Go = GameObject.Find("ST03_CardingMachine_Unit2");
            ST03_CardingUnitAdapter st03Unit2Adapter = null;
            if (st03Unit2Go != null)
            {
                st03Unit2Adapter = st03Unit2Go.GetComponent<ST03_CardingUnitAdapter>() ?? st03Unit2Go.AddComponent<ST03_CardingUnitAdapter>();
                st03Unit2Adapter.cardingAnimator = st03Unit2Go.GetComponent<TrainAR_CardingAnimator>();
                st03Unit2Adapter.materialFlowAnimator = st03Unit2Go.GetComponent<TrainAR_MaterialFlowAnimator>();
                st03Unit2Adapter.styleSwitcher = st03Unit2Go.GetComponent<TrainAR_StyleSwitcher>();
                EditorUtility.SetDirty(st03Unit2Go);
            }

            // 构造透明输棉风管
            var ductsRoot = new GameObject("__Logistics_PreSpinningDucts");

            Vector3 p01Out = st01Hero.GetSuctionOutletWorldPos();
            Vector3 p02In = st02Hero.GetInletFlangeWorldPos();
            Vector3 p02Out = st02Hero.GetOutletFlangeWorldPos();
            Vector3 p03Feed = st03HeroGo != null
                ? st03HeroGo.transform.TransformPoint(new Vector3(-1.39f, 2.22f, 0f))
                : new Vector3(153.28f, 9.65f, 44.50f);

            // 抓棉主机出口至除杂主机
            Vector3[] link1AWaypoints =
            {
                p01Out,
                new Vector3(p01Out.x, 16.4f, p01Out.z),
                new Vector3(p01Out.x, 16.4f, p02In.z),
                new Vector3(p02In.x,  16.4f, p02In.z),
                p02In
            };
            PreSpinningDuctBuilder.BuildTransparentDuctLink(
                ductsRoot.transform, "Link1A_ST01Hero_to_ST02Hero", link1AWaypoints, 0.84f, 34,
                st01Hero, st02Hero, mats);

            // 除杂主机出口至梳棉主机
            Vector3[] link2AWaypoints =
            {
                p02Out,
                new Vector3(p02Out.x,  14.2f, p02Out.z),
                new Vector3(p02Out.x,  14.2f, p03Feed.z),
                new Vector3(p03Feed.x, 14.2f, p03Feed.z),
                p03Feed
            };
            PreSpinningDuctBuilder.BuildTransparentDuctLink(
                ductsRoot.transform, "Link2A_ST02Hero_to_ST03Hero", link2AWaypoints, 0.78f, 24,
                st02Hero, st03HeroAdapter, mats);

            // 副线的两段风管
            Vector3 u1Out = st01Unit2.GetSuctionOutletWorldPos();
            Vector3 u2In = st02Unit2.GetInletFlangeWorldPos();
            Vector3 u2Out = st02Unit2.GetOutletFlangeWorldPos();
            Vector3 u3Feed = st03Unit2Go != null
                ? st03Unit2Go.transform.TransformPoint(new Vector3(-1.39f, 2.22f, 0f))
                : new Vector3(116.28f, 9.65f, 44.50f);

            PreSpinningDuctBuilder.BuildTransparentDuctLink(
                ductsRoot.transform, "Link1B_ST01Unit2_to_ST02Unit2",
                new[] { u1Out, new Vector3(u1Out.x, 18.6f, u1Out.z), new Vector3(u1Out.x, 18.6f, u2In.z), new Vector3(u2In.x, 18.6f, u2In.z), u2In },
                0.78f, 26, st01Unit2, st02Unit2, mats);

            PreSpinningDuctBuilder.BuildTransparentDuctLink(
                ductsRoot.transform, "Link2B_ST02Unit2_to_ST03Unit2",
                new[] { u2Out, new Vector3(u2Out.x, 14.2f, u2Out.z), new Vector3(u2Out.x, 14.2f, u3Feed.z), new Vector3(u3Feed.x, 14.2f, u3Feed.z), u3Feed },
                0.74f, 20, st02Unit2, st03Unit2Adapter, mats);

            // 高位补光
            var lightsRoot = new GameObject("__M1_BayLights");
            CreatePointLight(lightsRoot.transform, "ST01_HeroKeyLight", new Vector3(191.0f, 14.5f, 118.0f), 64f, 6.2f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST01_HeroFillLight", new Vector3(188.0f, 6.5f, 102.0f), 42f, 3.6f, new Color(1.0f, 0.99f, 0.96f));
            CreatePointLight(lightsRoot.transform, "ST02_HeroKeyLight", new Vector3(145.5f, 13.8f, 35.5f), 48f, 6.4f, new Color(0.99f, 0.99f, 1.0f));
            CreatePointLight(lightsRoot.transform, "ST02_HeroCavityFill", new Vector3(144.5f, 5.4f, 31.8f), 26f, 4.2f, new Color(1.0f, 0.99f, 0.97f));
            CreatePointLight(lightsRoot.transform, "ST02_Unit2KeyLight", new Vector3(107.5f, 13.5f, 35.5f), 40f, 3.4f, new Color(0.98f, 0.99f, 1.0f));

            // 同步工艺目录和交互区域
            var catalog = AssetDatabase.LoadAssetAtPath<WorkshopCatalog>(CatalogPath);
            if (catalog != null && catalog.stations != null && catalog.stations.Count >= 3)
            {
                var st01 = catalog.stations[0];
                st01.worldPosition = new Vector3(176.8f, 5.5f, 116.0f);
                st01.focusCameraPos = new Vector3(203.0f, 12.0f, 122.0f);
                st01.focusLookAtPos = new Vector3(176.8f, 5.4f, 114.5f);
                st01.sceneTargetNames = new[] { "ST01_BaleOpener_Hero", "ST01_BaleOpener_Unit2" };

                var st02 = catalog.stations[1];
                st02.worldPosition = new Vector3(144.5f, 6.2f, 23.7f);
                st02.focusCameraPos = new Vector3(138.8f, 8.6f, 38.4f);
                st02.focusLookAtPos = new Vector3(144.5f, 5.6f, 23.7f);
                st02.sceneTargetNames = new[] { "ST02_Cleaner_Hero", "ST02_Cleaner_Unit2" };

                EditorUtility.SetDirty(catalog);
                AssetDatabase.SaveAssets();
            }

            UpdateInteractVolume("Interact_ST-01_抓棉开松", new Vector3(176.8f, 5.4f, 116.0f), new Vector3(12.5f, 11.0f, 37.0f), "往复抓棉机（开松混棉）");
            UpdateInteractVolume("Interact_ST-02_清花除杂", new Vector3(144.5f, 6.0f, 23.7f), new Vector3(16.0f, 11.5f, 9.5f), "重杂分离与除杂机");

            UpdateWorldMarker("Marker_ST-01_抓棉开松", new Vector3(176.8f, 12.6f, 116.0f), "往复抓棉机");
            UpdateWorldMarker("Marker_ST-02_清花除杂", new Vector3(144.5f, 13.0f, 23.7f), "重杂除杂机");

            // 绑定实训界面与距离分级
            var sysRoot = GameObject.Find("__DigitalTwinSystem");
            if (sysRoot != null)
            {
                var singleHud = sysRoot.GetComponent<UnifiedSingleMachineHUD>();
                if (singleHud != null)
                {
                    singleHud.upgradedMachineUnits.Clear();
                    singleHud.upgradedMachineUnits.Add(st01Hero);
                    singleHud.upgradedMachineUnits.Add(st02Hero);
                    if (st03HeroAdapter != null) singleHud.upgradedMachineUnits.Add(st03HeroAdapter);
                    EditorUtility.SetDirty(singleHud);
                }

                var lod = sysRoot.GetComponent<MachineProximityLOD>() ?? sysRoot.AddComponent<MachineProximityLOD>();
                lod.targetCamera = Camera.main ?? Object.FindObjectOfType<Camera>();
                EditorUtility.SetDirty(lod);
            }

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            EditorSceneManager.SaveOpenScenes();
            Debug.Log("[M1 MIGRATE] Successfully built & integrated Milestone 1 Pre-Spinning Loop (ST-01 + ST-02 + Transparent Ducts -> ST-03)!");
        }

        [MenuItem("CNC TrainAR/Milestone 1: Capture 7-View 1080p Verification Suite")]
        public static void CaptureMilestone1Verification()
        {
            Directory.CreateDirectory(CaptureOutDir);
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);

            var mainCam = Camera.main ?? Object.FindObjectOfType<Camera>();
            var factoryHud = Object.FindObjectOfType<DigitalTwinHUD>(true);
            var singleHud = Object.FindObjectOfType<UnifiedSingleMachineHUD>(true);
            var markersRoot = GameObject.Find("WorldMarkers_Root");

            if (mainCam == null || singleHud == null)
            {
                Debug.LogError("[M1 VERIFY] Missing mainCam or singleHud!");
                return;
            }

            singleHud.targetCamera = mainCam;
            singleHud.RebuildUnitRegistry();

            // 前纺全景
            if (factoryHud != null)
            {
                factoryHud.useMinimalistSingleMachineHUD = true;
                factoryHud.SetSingleMachineOverlayActive(false);
                if (factoryHud.rightPanelRoot != null) factoryHud.rightPanelRoot.SetActive(false);
                if (factoryHud.fpsHintBanner != null) factoryHud.fpsHintBanner.SetActive(false);
                if (markersRoot != null) markersRoot.SetActive(true);
                RenderWithCanvas(mainCam, factoryHud.GetComponent<Canvas>(),
                    new Vector3(204.0f, 24.5f, 118.0f), new Vector3(154.0f, 7.2f, 52.0f), 54f,
                    Path.Combine(CaptureOutDir, "01_M1_PreSpinning_FullLoop_Overview.png"));
            }

            // 进入单机观察
            if (factoryHud != null) factoryHud.SetSingleMachineOverlayActive(true);
            if (markersRoot != null) markersRoot.SetActive(false);
            var cinemaCanvas = singleHud.BuildHudNow(true);

            // 抓棉结构页
            singleHud.EnterStation(0, true);
            singleHud.SetUnitOverviewImmediate();
            if (singleHud.ActiveUnit != null) singleHud.ActiveUnit.SetFocusedParts(null);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "02_M1_ST01_BaleOpener_Stage1_Clean.png"));

            // 抓棉火花故障
            singleHud.SwitchUnitModule(TrainingModule.FaultOps, true);
            singleHud.StartUnitFault(0, true, true);
            singleHud.OnFaultPrimaryAction(); // 模拟违规以检查提示
            singleHud.SetDetailsOpen(true);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "03_M1_ST01_Stage2_FaultA_SparkViolation.png"));

            // 除杂结构页
            singleHud.EnterStation(1, true);
            singleHud.SetUnitOverviewImmediate();
            if (singleHud.ActiveUnit != null) singleHud.ActiveUnit.SetFocusedParts(null);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "04_M1_ST02_Cleaner_Stage1_Clean.png"));

            // 除杂落白花故障
            singleHud.SwitchUnitModule(TrainingModule.FaultOps, true);
            singleHud.StartUnitFault(1, true, true);
            singleHud.SetDetailsOpen(true);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "05_M1_ST02_Stage2_FaultB_WhiteLint.png"));

            // 除杂考核页
            singleHud.SetDetailsOpen(false);
            singleHud.SwitchUnitModule(TrainingModule.Assessment, true);
            singleHud.SelectUnitQuiz(0, true);
            singleHud.SubmitUnitQuizChoice(0);
            RenderCurrentCameraWithCanvas(mainCam, cinemaCanvas,
                Path.Combine(CaptureOutDir, "06_M1_ST02_Stage3_Quiz.png"));

            // 第二段透明风管近景
            if (cinemaCanvas != null) cinemaCanvas.gameObject.SetActive(false);
            RenderWithCanvas(mainCam, null,
                new Vector3(164.0f, 14.2f, 56.5f), new Vector3(145.5f, 9.6f, 34.5f), 50f,
                Path.Combine(CaptureOutDir, "07_M1_ST02_to_ST03_DuctConnection_Closeup.png"));

            // 重开已保存场景
            EditorSceneManager.OpenScene(SampleScenePath, OpenSceneMode.Single);
            Debug.Log("[M1 VERIFY] Captured all 7 Milestone 1 1920x1080 renders to " + CaptureOutDir);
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
