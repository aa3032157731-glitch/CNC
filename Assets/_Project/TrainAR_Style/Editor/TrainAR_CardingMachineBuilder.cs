using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace CNC.TrainAR.Editor
{
    /// <summary>配置独立教学渲染器并生成梳棉机、材质和展示场景。只更新工厂模型时使用预制体重建入口。</summary>
    public static class TrainAR_CardingMachineBuilder
    {
        public const string RootDir = "Assets/_Project/TrainAR_Style";
        public const string MatDir = RootDir + "/Materials";
        public const string PbrMatDir = RootDir + "/Materials/PBR_Realistic";
        public const string MeshDir = RootDir + "/Models/CardingMachine";
        public const string PrefabDir = RootDir + "/Prefabs";
        public const string SettingsDir = RootDir + "/Settings";
        public const string SceneDir = RootDir + "/Scenes";
        public const string ScenePath = SceneDir + "/TrainAR_HeroShowcase.unity";
        public const string PrefabPath = PrefabDir + "/PF_TrainAR_CardingMachine_Cutaway.prefab";
        public const string RealisticPrefabPath = PrefabDir + "/PF_ST03_CardingMachine_RealisticPBR.prefab";
        public const string RendererAssetPath = SettingsDir + "/URP_TrainAR_Renderer.asset";
        public const string ShowroomRendererAssetPath = SettingsDir + "/URP_RealisticShowroom_Renderer.asset";
        public const string VolumeProfilePath = SettingsDir + "/Profile_RealisticShowroom.asset";

        private static Shader _stylizedLit;
        private static Shader _studioFloor;
        private static Shader _urpLit;

        // 教学风格材质
        private static Material _matHousingIvory;
        private static Material _matHousingLightGray;
        private static Material _matCutawayHatch;
        private static Material _matChamberInterior;
        private static Material _matFrameSlate;
        private static Material _matDrumSteel;
        private static Material _matCardClothing;
        private static Material _matDarkMetal;
        private static Material _matFlatAluminum;
        private static Material _matAccentMustard;
        private static Material _matAccentSageCan;
        private static Material _matAccentOchre;
        private static Material _matCottonIvory;
        private static Material _matCottonWebAnimated;
        private static Material _matHmiScreen;
        private static Material _matBeltCharcoal;
        private static Material _matBeaconGreen;
        private static Material _matBeaconAmber;
        private static Material _matBeaconRed;
        private static Material _matImpurityMote;
        private static Material _matNepDefect;
        private static Material _matStudioFloor;

        // 写实物理材质
        private static Material _pbrHousingWhite;
        private static Material _pbrPanelSilver;
        private static Material _pbrCutawayAlloy;
        private static Material _pbrChamberDarkSteel;
        private static Material _pbrCastIron;
        private static Material _pbrMachinedSteel;
        private static Material _pbrCardClothing;
        private static Material _pbrBlackOxide;
        private static Material _pbrFlatAluminum;
        private static Material _pbrAccentTeal;
        private static Material _pbrSliverCan;
        private static Material _pbrMachinedBrass;
        private static Material _pbrCottonFleece;
        private static Material _pbrCottonWeb;
        private static Material _pbrHmiGlass;
        private static Material _pbrRubber;
        private static Material _pbrLedGreen;
        private static Material _pbrLedAmber;
        private static Material _pbrLedRed;
        private static Material _pbrImpurityMote;
        private static Material _pbrNepDefect;
        private static Material _pbrShowroomFloor;

        [MenuItem("CNC TrainAR/1. Build Realistic PBR & TrainAR ST-03 Prototype")]
        public static void BuildAll()
        {
            Debug.Log("[TrainAR] Starting Realistic PBR + TrainAR ST-03 Carding Machine prototype build...");
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PbrMatDir);
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(PrefabDir);
            Directory.CreateDirectory(SettingsDir);
            Directory.CreateDirectory(SceneDir);

            // 分别生成教学和写实纹理
            TrainAR_TextureGenerator.GenerateAllTextures();
            TrainAR_PbrTextureGenerator.GenerateAllPbrAssets();

            // 创建两套材质
            BuildMaterialLibrary();
            BuildRealisticPbrMaterialLibrary();

            // 注册教学渲染器
            SetupTrainARUrpRenderer();

            // 构造梳棉机各装配体
            GameObject realisticPrefab = BuildCardingMachinePrefabs();

            // 创建默认写实的独立展示场景
            BuildShowcaseScene(realisticPrefab);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[TrainAR] Build completed! Open: " + ScenePath);
        }

        /// <summary>只重建梳棉机网格和预制体，保留当前工厂场景。</summary>
        public static GameObject RebuildCardingPrefabsOnly()
        {
            Directory.CreateDirectory(MatDir);
            Directory.CreateDirectory(PbrMatDir);
            Directory.CreateDirectory(MeshDir);
            Directory.CreateDirectory(PrefabDir);
            BuildMaterialLibrary();
            BuildRealisticPbrMaterialLibrary();
            GameObject realisticPrefab = BuildCardingMachinePrefabs();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            return realisticPrefab;
        }

        // 材质库
        private static void BuildMaterialLibrary()
        {
            _stylizedLit = Shader.Find("TrainAR/URP/StylizedLit");
            _studioFloor = Shader.Find("TrainAR/URP/StudioFloor");
            if (_stylizedLit == null || _studioFloor == null)
                throw new Exception("[TrainAR] Required TrainAR shaders not found! Ensure shaders compiled cleanly.");

            var texBrush = LoadTex("Tex_TrainAR_WatercolorBrush.png");
            var texCeramic = LoadTex("Tex_TrainAR_CeramicPainted.png");
            var texSteel = LoadTex("Tex_TrainAR_BrushedSteel.png");
            var texClothing = LoadTex("Tex_TrainAR_CardClothing.png");
            var texHatch = LoadTex("Tex_TrainAR_CutawayHatch.png");
            var texCotton = LoadTex("Tex_TrainAR_CottonFibers.png");
            var texHmi = LoadTex("Tex_TrainAR_HMI_Screen.png");
            var texCan = LoadTex("Tex_TrainAR_CanBadge.png");

            // 暖白色外壳
            _matHousingIvory = CreateMat("Mat_TrainAR_HousingIvory", _stylizedLit, m =>
            {
                ConfigureStylized(m, texCeramic, texBrush,
                    baseCol: new Color(0.945f, 0.930f, 0.892f, 1f),
                    shadowCol: new Color(0.76f, 0.78f, 0.84f, 1f),
                    creviceCol: new Color(0.64f, 0.59f, 0.54f, 1f),
                    brushScale: 0.9f, brushStr: 0.11f, grime: 0.28f,
                    specSize: 0.07f, specInt: 0.14f, rimInt: 0.22f);
            });

            // 浅冷灰机壳
            _matHousingLightGray = CreateMat("Mat_TrainAR_HousingLightGray", _stylizedLit, m =>
            {
                ConfigureStylized(m, texCeramic, texBrush,
                    baseCol: new Color(0.84f, 0.865f, 0.90f, 1f),
                    shadowCol: new Color(0.66f, 0.70f, 0.77f, 1f),
                    creviceCol: new Color(0.55f, 0.56f, 0.60f, 1f),
                    brushScale: 1.0f, brushStr: 0.12f, grime: 0.30f,
                    specSize: 0.08f, specInt: 0.12f, rimInt: 0.20f);
            });

            // 剖面斜线纹理
            _matCutawayHatch = CreateMat("Mat_TrainAR_CutawaySection", _stylizedLit, m =>
            {
                ConfigureStylized(m, texHatch, texBrush,
                    baseCol: new Color(0.86f, 0.885f, 0.92f, 1f),
                    shadowCol: new Color(0.71f, 0.75f, 0.82f, 1f),
                    creviceCol: new Color(0.58f, 0.60f, 0.66f, 1f),
                    brushScale: 1.2f, brushStr: 0.06f, grime: 0.15f,
                    specSize: 0.05f, specInt: 0.06f, rimInt: 0.10f);
                m.SetFloat("_UseTriplanarBase", 1f);
                m.SetFloat("_TriplanarScale", 1.35f);
                m.SetFloat("_AmbientLift", 0.24f);
            });

            // 暖色内腔
            _matChamberInterior = CreateMat("Mat_TrainAR_ChamberInterior", _stylizedLit, m =>
            {
                ConfigureStylized(m, texBrush, texBrush,
                    baseCol: new Color(0.56f, 0.51f, 0.46f, 1f),
                    shadowCol: new Color(0.40f, 0.37f, 0.34f, 1f),
                    creviceCol: new Color(0.30f, 0.27f, 0.24f, 1f),
                    brushScale: 0.85f, brushStr: 0.18f, grime: 0.45f,
                    specSize: 0.05f, specInt: 0.04f, rimInt: 0.06f);
                m.SetFloat("_AmbientLift", 0.12f);
            });

            // 铸铁底架
            _matFrameSlate = CreateMat("Mat_TrainAR_FrameSlate", _stylizedLit, m =>
            {
                ConfigureStylized(m, texSteel, texBrush,
                    baseCol: new Color(0.44f, 0.48f, 0.55f, 1f),
                    shadowCol: new Color(0.30f, 0.33f, 0.40f, 1f),
                    creviceCol: new Color(0.24f, 0.25f, 0.30f, 1f),
                    brushScale: 1.1f, brushStr: 0.13f, grime: 0.35f,
                    specSize: 0.09f, specInt: 0.18f, rimInt: 0.26f);
            });

            // 缎面钢轴与轮毂
            _matDrumSteel = CreateMat("Mat_TrainAR_DrumSteel", _stylizedLit, m =>
            {
                ConfigureStylized(m, texSteel, texBrush,
                    baseCol: new Color(0.73f, 0.765f, 0.82f, 1f),
                    shadowCol: new Color(0.52f, 0.56f, 0.64f, 1f),
                    creviceCol: new Color(0.42f, 0.44f, 0.50f, 1f),
                    brushScale: 1.3f, brushStr: 0.12f, grime: 0.28f,
                    specSize: 0.11f, specInt: 0.28f, rimInt: 0.30f);
            });

            // 金属针布纹理
            _matCardClothing = CreateMat("Mat_TrainAR_CardClothing", _stylizedLit, m =>
            {
                ConfigureStylized(m, texClothing, texBrush,
                    baseCol: new Color(0.67f, 0.715f, 0.78f, 1f),
                    shadowCol: new Color(0.46f, 0.50f, 0.58f, 1f),
                    creviceCol: new Color(0.36f, 0.38f, 0.44f, 1f),
                    brushScale: 1.2f, brushStr: 0.10f, grime: 0.25f,
                    specSize: 0.12f, specInt: 0.26f, rimInt: 0.28f);
            });

            // 深色轴与齿轮
            _matDarkMetal = CreateMat("Mat_TrainAR_DarkMetal", _stylizedLit, m =>
            {
                ConfigureStylized(m, texSteel, texBrush,
                    baseCol: new Color(0.34f, 0.37f, 0.43f, 1f),
                    shadowCol: new Color(0.22f, 0.24f, 0.30f, 1f),
                    creviceCol: new Color(0.16f, 0.18f, 0.22f, 1f),
                    brushScale: 1.2f, brushStr: 0.12f, grime: 0.32f,
                    specSize: 0.10f, specInt: 0.24f, rimInt: 0.32f);
            });

            // 回转盖板拉丝铝
            _matFlatAluminum = CreateMat("Mat_TrainAR_FlatAluminum", _stylizedLit, m =>
            {
                ConfigureStylized(m, texSteel, texBrush,
                    baseCol: new Color(0.82f, 0.85f, 0.89f, 1f),
                    shadowCol: new Color(0.60f, 0.64f, 0.72f, 1f),
                    creviceCol: new Color(0.48f, 0.50f, 0.56f, 1f),
                    brushScale: 1.4f, brushStr: 0.10f, grime: 0.24f,
                    specSize: 0.10f, specInt: 0.22f, rimInt: 0.25f);
            });

            // 顶部黄饰条
            _matAccentMustard = CreateMat("Mat_TrainAR_AccentMustard", _stylizedLit, m =>
            {
                ConfigureStylized(m, texCeramic, texBrush,
                    baseCol: new Color(0.94f, 0.80f, 0.38f, 1f),
                    shadowCol: new Color(0.78f, 0.63f, 0.28f, 1f),
                    creviceCol: new Color(0.62f, 0.48f, 0.22f, 1f),
                    brushScale: 1.1f, brushStr: 0.10f, grime: 0.24f,
                    specSize: 0.08f, specInt: 0.16f, rimInt: 0.22f);
            });

            // 灰绿色条筒
            _matAccentSageCan = CreateMat("Mat_TrainAR_AccentSageCan", _stylizedLit, m =>
            {
                ConfigureStylized(m, texCan, texBrush,
                    baseCol: Color.white,
                    shadowCol: new Color(0.68f, 0.75f, 0.72f, 1f),
                    creviceCol: new Color(0.48f, 0.52f, 0.48f, 1f),
                    brushScale: 1.0f, brushStr: 0.09f, grime: 0.24f,
                    specSize: 0.09f, specInt: 0.14f, rimInt: 0.22f);
            });

            // 铜色构件
            _matAccentOchre = CreateMat("Mat_TrainAR_AccentOchre", _stylizedLit, m =>
            {
                ConfigureStylized(m, texCeramic, texBrush,
                    baseCol: new Color(0.87f, 0.58f, 0.34f, 1f),
                    shadowCol: new Color(0.69f, 0.43f, 0.24f, 1f),
                    creviceCol: new Color(0.52f, 0.32f, 0.18f, 1f),
                    brushScale: 1.2f, brushStr: 0.12f, grime: 0.26f,
                    specSize: 0.09f, specInt: 0.20f, rimInt: 0.22f);
            });

            // 乳白棉层与棉条
            _matCottonIvory = CreateMat("Mat_TrainAR_CottonIvory", _stylizedLit, m =>
            {
                ConfigureStylized(m, texCotton, texBrush,
                    baseCol: new Color(0.99f, 0.97f, 0.92f, 1f),
                    shadowCol: new Color(0.85f, 0.81f, 0.74f, 1f),
                    creviceCol: new Color(0.74f, 0.69f, 0.62f, 1f),
                    brushScale: 1.6f, brushStr: 0.08f, grime: 0.18f,
                    specSize: 0.04f, specInt: 0.04f, rimInt: 0.18f);
                m.SetFloat("_AmbientLift", 0.22f);
            });

            // 可滚动的梳理棉网
            _matCottonWebAnimated = CreateMat("Mat_TrainAR_CottonWebAnimated", _stylizedLit, m =>
            {
                ConfigureStylized(m, texCotton, texBrush,
                    baseCol: new Color(0.99f, 0.975f, 0.93f, 1f),
                    shadowCol: new Color(0.84f, 0.81f, 0.75f, 1f),
                    creviceCol: new Color(0.75f, 0.71f, 0.64f, 1f),
                    brushScale: 1.4f, brushStr: 0.06f, grime: 0.14f,
                    specSize: 0.04f, specInt: 0.05f, rimInt: 0.22f);
                m.SetVector("_UVScrollSpeed", new Vector4(0f, -0.45f, 0f, 0f));
                m.SetFloat("_AmbientLift", 0.22f);
            });

            // 教学操作屏
            _matHmiScreen = CreateMat("Mat_TrainAR_HmiScreen", _stylizedLit, m =>
            {
                ConfigureStylized(m, texHmi, texBrush,
                    baseCol: Color.white,
                    shadowCol: new Color(0.88f, 0.90f, 0.94f, 1f),
                    creviceCol: new Color(0.80f, 0.82f, 0.86f, 1f),
                    brushScale: 1f, brushStr: 0.02f, grime: 0.04f,
                    specSize: 0.06f, specInt: 0.10f, rimInt: 0.08f);
                m.SetFloat("_AmbientLift", 0.34f);
            });

            // 橡胶传动带与机脚垫
            _matBeltCharcoal = CreateMat("Mat_TrainAR_BeltCharcoal", _stylizedLit, m =>
            {
                ConfigureStylized(m, texBrush, texBrush,
                    baseCol: new Color(0.25f, 0.26f, 0.30f, 1f),
                    shadowCol: new Color(0.16f, 0.17f, 0.21f, 1f),
                    creviceCol: new Color(0.12f, 0.13f, 0.16f, 1f),
                    brushScale: 1.5f, brushStr: 0.08f, grime: 0.22f,
                    specSize: 0.06f, specInt: 0.08f, rimInt: 0.22f);
            });

            // 状态灯透镜
            _matBeaconGreen = CreateMat("Mat_TrainAR_BeaconGreen", _stylizedLit, m =>
                ConfigureStylized(m, texCeramic, texBrush, new Color(0.42f, 0.80f, 0.56f, 1f), new Color(0.28f, 0.62f, 0.42f, 1f), new Color(0.24f, 0.48f, 0.34f, 1f), 1.5f, 0.05f, 0.10f, 0.12f, 0.25f, 0.28f));
            _matBeaconAmber = CreateMat("Mat_TrainAR_BeaconAmber", _stylizedLit, m =>
                ConfigureStylized(m, texCeramic, texBrush, new Color(0.95f, 0.78f, 0.36f, 1f), new Color(0.76f, 0.60f, 0.24f, 1f), new Color(0.60f, 0.46f, 0.20f, 1f), 1.5f, 0.05f, 0.10f, 0.12f, 0.25f, 0.25f));
            _matBeaconRed = CreateMat("Mat_TrainAR_BeaconRed", _stylizedLit, m =>
                ConfigureStylized(m, texCeramic, texBrush, new Color(0.86f, 0.40f, 0.36f, 1f), new Color(0.66f, 0.28f, 0.26f, 1f), new Color(0.50f, 0.22f, 0.20f, 1f), 1.5f, 0.05f, 0.10f, 0.12f, 0.22f, 0.25f));

            // 籽壳与碎叶颗粒
            _matImpurityMote = CreateMat("Mat_TrainAR_ImpurityMote", _stylizedLit, m =>
                ConfigureStylized(m, texBrush, texBrush, new Color(0.36f, 0.26f, 0.18f, 1f), new Color(0.22f, 0.16f, 0.11f, 1f), new Color(0.16f, 0.11f, 0.08f, 1f), 1.6f, 0.10f, 0.20f, 0.05f, 0.04f, 0.12f));
            _matNepDefect = CreateMat("Mat_TrainAR_NepDefect", _stylizedLit, m =>
                ConfigureStylized(m, texCotton, texBrush, new Color(0.86f, 0.68f, 0.44f, 1f), new Color(0.68f, 0.50f, 0.30f, 1f), new Color(0.54f, 0.38f, 0.22f, 1f), 1.6f, 0.08f, 0.16f, 0.05f, 0.04f, 0.16f));

            // 白色展台接影地面
            _matStudioFloor = CreateMat("Mat_TrainAR_StudioFloor", _studioFloor, m =>
            {
                m.SetColor("_FloorColor", new Color(0.994f, 0.995f, 0.998f, 1f));
                m.SetColor("_ShadowColor", new Color(0.73f, 0.76f, 0.81f, 1f));
                m.SetFloat("_ShadowStrength", 0.80f);
                m.SetFloat("_FadeStart", 7.0f);
                m.SetFloat("_FadeEnd", 15.0f);
                m.SetFloat("_GridAlpha", 0.0f);
            });
        }

        private static Texture2D LoadTex(string filename) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{TrainAR_TextureGenerator.TexDir}/{filename}");

        private static Texture2D LoadPbrTex(string filename) =>
            AssetDatabase.LoadAssetAtPath<Texture2D>($"{TrainAR_PbrTextureGenerator.PbrDir}/{filename}");

        private static void BuildRealisticPbrMaterialLibrary()
        {
            _urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (_urpLit == null)
                throw new Exception("[TrainAR] Universal Render Pipeline/Lit shader not found!");

            var texPowderAlb = LoadPbrTex("Tex_PBR_PowderCoat_Albedo.png");
            var texPowderNrm = LoadPbrTex("Tex_PBR_PowderCoat_Normal.png");
            var texIronAlb = LoadPbrTex("Tex_PBR_CastIron_Albedo.png");
            var texIronNrm = LoadPbrTex("Tex_PBR_CastIron_Normal.png");
            var texSteelAlb = LoadPbrTex("Tex_PBR_MachinedSteel_Albedo.png");
            var texSteelNrm = LoadPbrTex("Tex_PBR_MachinedSteel_Normal.png");
            var texClothAlb = LoadPbrTex("Tex_PBR_CardClothing_Albedo.png");
            var texClothNrm = LoadPbrTex("Tex_PBR_CardClothing_Normal.png");
            var texCutAlb = LoadPbrTex("Tex_PBR_CutawayMilled_Albedo.png");
            var texCutNrm = LoadPbrTex("Tex_PBR_CutawayMilled_Normal.png");
            var texCotAlb = LoadPbrTex("Tex_PBR_CottonFleece_Albedo.png");
            var texCotNrm = LoadPbrTex("Tex_PBR_CottonFleece_Normal.png");
            var texRubAlb = LoadPbrTex("Tex_PBR_RubberRibbed_Albedo.png");
            var texRubNrm = LoadPbrTex("Tex_PBR_RubberRibbed_Normal.png");
            var texCanAlb = LoadPbrTex("Tex_PBR_SliverCan_Albedo.png");
            var texHmi = LoadPbrTex("Tex_PBR_HMI_SmartFactory.png");

            // 复用工厂环氧地面
            var texFloorAlb = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/PBR/Tex_EpoxyFloor_Albedo.png");
            var texFloorNrm = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/_Project/Textures/PBR/Tex_EpoxyFloor_Normal.png");

            // 调节工业材质明度
            _pbrHousingWhite = CreatePbrMat("Mat_PBR_HousingWhite",
                new Color(0.86f, 0.89f, 0.92f, 1f), texPowderAlb, texPowderNrm, 0.10f, 0.08f, 0.60f, new Vector2(2.4f, 2.4f));

            _pbrPanelSilver = CreatePbrMat("Mat_PBR_PanelSilver",
                new Color(0.70f, 0.75f, 0.82f, 1f), texSteelAlb, texSteelNrm, 0.13f, 0.52f, 0.64f, new Vector2(2.0f, 2.0f));

            // 铣削剖边
            _pbrCutawayAlloy = CreatePbrMat("Mat_PBR_CutawayAlloy",
                new Color(0.64f, 0.70f, 0.78f, 1f), texCutAlb, texCutNrm, 0.22f, 0.64f, 0.56f, new Vector2(2.0f, 2.0f));

            _pbrChamberDarkSteel = CreatePbrMat("Mat_PBR_ChamberDarkSteel",
                new Color(0.27f, 0.31f, 0.38f, 1f), texIronAlb, texIronNrm, 0.18f, 0.45f, 0.36f, new Vector2(2.2f, 2.2f));

            _pbrCastIron = CreatePbrMat("Mat_PBR_CastIron",
                new Color(0.31f, 0.36f, 0.44f, 1f), texIronAlb, texIronNrm, 0.20f, 0.54f, 0.44f, new Vector2(2.4f, 2.4f));

            _pbrMachinedSteel = CreatePbrMat("Mat_PBR_MachinedSteel",
                new Color(0.78f, 0.82f, 0.88f, 1f), texSteelAlb, texSteelNrm, 0.14f, 0.82f, 0.72f, new Vector2(2.0f, 2.0f));

            // 深钢色针布
            _pbrCardClothing = CreatePbrMat("Mat_PBR_CardClothing",
                new Color(0.55f, 0.60f, 0.68f, 1f), texClothAlb, texClothNrm, 0.66f, 0.74f, 0.56f, new Vector2(2.4f, 2.4f));

            _pbrBlackOxide = CreatePbrMat("Mat_PBR_BlackOxide",
                new Color(0.28f, 0.33f, 0.40f, 1f), texSteelAlb, texSteelNrm, 0.15f, 0.70f, 0.56f, new Vector2(2.0f, 2.0f));

            _pbrFlatAluminum = CreatePbrMat("Mat_PBR_FlatAluminum",
                new Color(0.75f, 0.80f, 0.86f, 1f), texSteelAlb, texSteelNrm, 0.11f, 0.72f, 0.66f, new Vector2(2.0f, 2.0f));

            // 青色搪瓷
            _pbrAccentTeal = CreatePbrMat("Mat_PBR_AccentTeal",
                new Color(0.10f, 0.56f, 0.64f, 1f), texPowderAlb, texPowderNrm, 0.09f, 0.24f, 0.70f, new Vector2(2.2f, 2.2f));

            _pbrSliverCan = CreatePbrMat("Mat_PBR_SliverCan",
                new Color(0.96f, 0.97f, 0.99f, 1f), texCanAlb, texPowderNrm, 0.09f, 0.22f, 0.62f, Vector2.one);

            // 车削黄铜与青铜
            _pbrMachinedBrass = CreatePbrMat("Mat_PBR_MachinedBrass",
                new Color(0.88f, 0.62f, 0.26f, 1f), texSteelAlb, texSteelNrm, 0.13f, 0.84f, 0.72f, new Vector2(2.0f, 2.0f));

            _pbrCottonFleece = CreatePbrMat("Mat_PBR_CottonFleece",
                new Color(0.98f, 0.96f, 0.91f, 1f), texCotAlb, texCotNrm, 0.40f, 0.0f, 0.10f, new Vector2(2.2f, 2.2f));

            _pbrCottonWeb = CreatePbrMat("Mat_PBR_CottonWeb",
                new Color(0.99f, 0.97f, 0.93f, 1f), texCotAlb, texCotNrm, 0.28f, 0.0f, 0.14f, new Vector2(1.8f, 2.6f));

            // 深色玻璃操作屏
            _pbrHmiGlass = CreatePbrMat("Mat_PBR_HmiGlass",
                Color.white, texHmi, null, 0f, 0.08f, 0.92f, Vector2.one,
                emissiveMap: texHmi, emissiveCol: new Color(0.96f, 1.02f, 1.08f, 1f));

            _pbrRubber = CreatePbrMat("Mat_PBR_Rubber",
                new Color(0.18f, 0.20f, 0.24f, 1f), texRubAlb, texRubNrm, 0.40f, 0.06f, 0.28f, new Vector2(2f, 4f));

            // 透明信号灯罩
            _pbrLedGreen = CreatePbrMat("Mat_PBR_LedGreen",
                new Color(0.14f, 0.86f, 0.46f, 1f), null, null, 0f, 0.08f, 0.92f, Vector2.one,
                emissiveMap: null, emissiveCol: new Color(0.18f, 1.75f, 0.78f, 1f));

            _pbrLedAmber = CreatePbrMat("Mat_PBR_LedAmber",
                new Color(0.92f, 0.66f, 0.12f, 1f), null, null, 0f, 0.08f, 0.90f, Vector2.one,
                emissiveMap: null, emissiveCol: new Color(0.28f, 0.18f, 0.02f, 1f));

            _pbrLedRed = CreatePbrMat("Mat_PBR_LedRed",
                new Color(0.84f, 0.18f, 0.16f, 1f), null, null, 0f, 0.10f, 0.90f, Vector2.one,
                emissiveMap: null, emissiveCol: new Color(0.20f, 0.03f, 0.03f, 1f));

            // 棉籽壳与叶屑
            _pbrImpurityMote = CreatePbrMat("Mat_PBR_ImpurityMote",
                new Color(0.28f, 0.20f, 0.13f, 1f), texIronAlb, texCotNrm, 0.45f, 0.0f, 0.14f, Vector2.one);
            _pbrNepDefect = CreatePbrMat("Mat_PBR_NepDefect",
                new Color(0.86f, 0.64f, 0.36f, 1f), texCotAlb, texCotNrm, 0.40f, 0.0f, 0.18f, Vector2.one,
                emissiveMap: null, emissiveCol: new Color(0.24f, 0.14f, 0.03f, 1f));

            // 浅色环氧地坪
            _pbrShowroomFloor = CreatePbrMat("Mat_PBR_ShowroomFloor",
                new Color(0.78f, 0.82f, 0.87f, 1f), texFloorAlb, texFloorNrm, 0.34f, 0.06f, 0.54f, new Vector2(18f, 18f));
        }

        private static Material CreatePbrMat(string name, Color baseColor, Texture2D albedo, Texture2D normal,
            float bumpScale, float metallic, float smoothness, Vector2 tiling,
            Texture2D emissiveMap = null, Color? emissiveCol = null)
        {
            string path = $"{PbrMatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(_urpLit);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != _urpLit)
            {
                mat.shader = _urpLit;
            }

            mat.SetColor("_BaseColor", baseColor);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetTextureScale("_BaseMap", tiling);
            if (normal != null)
            {
                mat.SetTexture("_BumpMap", normal);
                mat.SetTextureScale("_BumpMap", tiling);
                mat.SetFloat("_BumpScale", bumpScale);
                mat.EnableKeyword("_NORMALMAP");
            }
            else
            {
                mat.SetTexture("_BumpMap", null);
                mat.DisableKeyword("_NORMALMAP");
            }

            mat.SetFloat("_Metallic", metallic);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_EnvironmentReflections", 1f);
            mat.SetFloat("_SpecularHighlights", 1f);

            // 启用自发光材质关键字
            mat.EnableKeyword("_EMISSION");
            mat.SetTexture("_EmissionMap", emissiveMap);
            mat.SetColor("_EmissionColor", emissiveCol ?? Color.black);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;

            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static List<MaterialStylePair> BuildMaterialStylePairs()
        {
            return new List<MaterialStylePair>
            {
                new MaterialStylePair { realisticPbr = _pbrHousingWhite,     trainArStylized = _matHousingIvory },
                new MaterialStylePair { realisticPbr = _pbrPanelSilver,      trainArStylized = _matHousingLightGray },
                new MaterialStylePair { realisticPbr = _pbrCutawayAlloy,     trainArStylized = _matCutawayHatch },
                new MaterialStylePair { realisticPbr = _pbrChamberDarkSteel, trainArStylized = _matChamberInterior },
                new MaterialStylePair { realisticPbr = _pbrCastIron,         trainArStylized = _matFrameSlate },
                new MaterialStylePair { realisticPbr = _pbrMachinedSteel,    trainArStylized = _matDrumSteel },
                new MaterialStylePair { realisticPbr = _pbrCardClothing,     trainArStylized = _matCardClothing },
                new MaterialStylePair { realisticPbr = _pbrBlackOxide,       trainArStylized = _matDarkMetal },
                new MaterialStylePair { realisticPbr = _pbrFlatAluminum,     trainArStylized = _matFlatAluminum },
                new MaterialStylePair { realisticPbr = _pbrAccentTeal,       trainArStylized = _matAccentMustard },
                new MaterialStylePair { realisticPbr = _pbrSliverCan,        trainArStylized = _matAccentSageCan },
                new MaterialStylePair { realisticPbr = _pbrMachinedBrass,    trainArStylized = _matAccentOchre },
                new MaterialStylePair { realisticPbr = _pbrCottonFleece,     trainArStylized = _matCottonIvory },
                new MaterialStylePair { realisticPbr = _pbrCottonWeb,        trainArStylized = _matCottonWebAnimated },
                new MaterialStylePair { realisticPbr = _pbrHmiGlass,         trainArStylized = _matHmiScreen },
                new MaterialStylePair { realisticPbr = _pbrRubber,           trainArStylized = _matBeltCharcoal },
                new MaterialStylePair { realisticPbr = _pbrLedGreen,         trainArStylized = _matBeaconGreen },
                new MaterialStylePair { realisticPbr = _pbrLedAmber,         trainArStylized = _matBeaconAmber },
                new MaterialStylePair { realisticPbr = _pbrLedRed,           trainArStylized = _matBeaconRed },
                new MaterialStylePair { realisticPbr = _pbrImpurityMote,     trainArStylized = _matImpurityMote },
                new MaterialStylePair { realisticPbr = _pbrNepDefect,        trainArStylized = _matNepDefect },
            };
        }

        private static Material CreateMat(string name, Shader shader, Action<Material> config)
        {
            string path = $"{MatDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            config(mat);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static void ConfigureStylized(Material m, Texture2D baseTex, Texture2D brushTex,
            Color baseCol, Color shadowCol, Color creviceCol,
            float brushScale, float brushStr, float grime,
            float specSize, float specInt, float rimInt)
        {
            m.SetColor("_BaseColor", baseCol);
            m.SetColor("_ShadowColor", shadowCol);
            m.SetColor("_CreviceTint", creviceCol);
            m.SetTexture("_BaseMap", baseTex);
            m.SetTexture("_BrushMap", brushTex);
            m.SetFloat("_BrushScale", brushScale);
            m.SetFloat("_BrushStrength", brushStr);
            m.SetFloat("_GrimeInCrevice", grime);
            m.SetFloat("_ShadowThreshold", 0.06f);
            m.SetFloat("_HighlightThreshold", 0.64f);
            m.SetFloat("_RampSmoothness", 0.14f);
            m.SetFloat("_ShadowReceiveStrength", 0.52f);
            m.SetFloat("_AmbientLift", 0.15f);
            m.SetColor("_SpecColor", new Color(1f, 0.99f, 0.96f, 1f));
            m.SetFloat("_SpecSize", specSize);
            m.SetFloat("_SpecIntensity", specInt);
            m.SetColor("_RimColor", new Color(0.98f, 0.99f, 1f, 1f));
            m.SetFloat("_RimPower", 3.4f);
            m.SetFloat("_RimIntensity", rimInt);
            m.SetVector("_UVScrollSpeed", Vector4.zero);
            m.SetFloat("_UseTriplanarBase", 0f);
            m.SetFloat("_HighlightAmount", 0f);
        }

        // 独立渲染器配置，保留主场景原管线
        private static void SetupTrainARUrpRenderer()
        {
            const string baseRendererPath = "Assets/_Project/Settings/URP_Desktop_Renderer.asset";
            var trainArRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);

            if (trainArRenderer == null)
            {
                if (File.Exists(baseRendererPath))
                {
                    AssetDatabase.CopyAsset(baseRendererPath, RendererAssetPath);
                    AssetDatabase.Refresh();
                    trainArRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(RendererAssetPath);
                }
                else
                {
                    trainArRenderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(trainArRenderer, RendererAssetPath);
                }
            }

            // 挂接轮廓渲染特性
            TrainAR_EdgeOutlineFeature outlineFeature = null;
            foreach (var f in trainArRenderer.rendererFeatures)
            {
                if (f is TrainAR_EdgeOutlineFeature existing)
                {
                    outlineFeature = existing;
                    break;
                }
            }

            if (outlineFeature == null)
            {
                outlineFeature = ScriptableObject.CreateInstance<TrainAR_EdgeOutlineFeature>();
                outlineFeature.name = "TrainAR_InkOutline";
                AssetDatabase.AddObjectToAsset(outlineFeature, trainArRenderer);

                var so = new SerializedObject(trainArRenderer);
                var featList = so.FindProperty("m_RendererFeatures");
                var mapList = so.FindProperty("m_RendererFeatureMap");
                int idx = featList.arraySize;
                featList.InsertArrayElementAtIndex(idx);
                featList.GetArrayElementAtIndex(idx).objectReferenceValue = outlineFeature;
                if (mapList != null)
                {
                    mapList.InsertArrayElementAtIndex(idx);
                    mapList.GetArrayElementAtIndex(idx).longValue = outlineFeature.GetInstanceID();
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            // 调整描边强度
            outlineFeature.SetActive(true);
            outlineFeature.settings.outlineShader = Shader.Find("Hidden/TrainAR/EdgeOutline");
            outlineFeature.settings.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            outlineFeature.settings.outlineColor = new Color(0.15f, 0.17f, 0.22f, 1.0f);
            outlineFeature.settings.outlineThickness = 1.65f;
            outlineFeature.settings.outlineOpacity = 0.90f;
            outlineFeature.settings.depthThreshold = 0.042f;
            outlineFeature.settings.normalThreshold = 0.44f;
            outlineFeature.settings.depthNormalThreshold = 0.45f;
            outlineFeature.settings.depthNormalScale = 7.0f;
            outlineFeature.settings.edgeSoftness = 0.14f;
            outlineFeature.settings.maxDistance = 24.0f;
            outlineFeature.settings.renderInSceneView = true;

            // 使用交错采样降低颗粒感
            ConfigureCleanShowroomSSAO(trainArRenderer, intensity: 0.24f, radius: 0.18f, directStrength: 0.08f);

            // 始终保留中间纹理供描边读取
            {
                var rso = new SerializedObject(trainArRenderer);
                var inter = rso.FindProperty("m_IntermediateTextureMode");
                if (inter != null) inter.intValue = 1;
                rso.ApplyModifiedPropertiesWithoutUndo();
            }

            EditorUtility.SetDirty(outlineFeature);
            EditorUtility.SetDirty(trainArRenderer);
            trainArRenderer.SetDirty();

            // 单独生成写实展厅渲染器
            var showroomRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ShowroomRendererAssetPath);
            if (showroomRenderer == null)
            {
                if (File.Exists(baseRendererPath))
                {
                    AssetDatabase.CopyAsset(baseRendererPath, ShowroomRendererAssetPath);
                    AssetDatabase.Refresh();
                    showroomRenderer = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(ShowroomRendererAssetPath);
                }
                else
                {
                    showroomRenderer = ScriptableObject.CreateInstance<UniversalRendererData>();
                    AssetDatabase.CreateAsset(showroomRenderer, ShowroomRendererAssetPath);
                }
            }

            // 写实模式只保留轻微结构边线
            TrainAR_EdgeOutlineFeature cadCreaseFeature = null;
            foreach (var f in showroomRenderer.rendererFeatures)
            {
                if (f is TrainAR_EdgeOutlineFeature existing)
                {
                    cadCreaseFeature = existing;
                    break;
                }
            }
            if (cadCreaseFeature == null)
            {
                cadCreaseFeature = ScriptableObject.CreateInstance<TrainAR_EdgeOutlineFeature>();
                cadCreaseFeature.name = "Showroom_CAD_CreaseLines";
                AssetDatabase.AddObjectToAsset(cadCreaseFeature, showroomRenderer);

                var so = new SerializedObject(showroomRenderer);
                var featList = so.FindProperty("m_RendererFeatures");
                var mapList = so.FindProperty("m_RendererFeatureMap");
                int idx = featList.arraySize;
                featList.InsertArrayElementAtIndex(idx);
                featList.GetArrayElementAtIndex(idx).objectReferenceValue = cadCreaseFeature;
                if (mapList != null)
                {
                    mapList.InsertArrayElementAtIndex(idx);
                    mapList.GetArrayElementAtIndex(idx).longValue = cadCreaseFeature.GetInstanceID();
                }
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            cadCreaseFeature.SetActive(true);
            cadCreaseFeature.settings.outlineShader = Shader.Find("Hidden/TrainAR/EdgeOutline");
            cadCreaseFeature.settings.renderPassEvent = RenderPassEvent.BeforeRenderingPostProcessing;
            cadCreaseFeature.settings.outlineColor = new Color(0.10f, 0.13f, 0.18f, 1.0f);
            cadCreaseFeature.settings.outlineThickness = 1.0f;
            cadCreaseFeature.settings.outlineOpacity = 0.32f;
            cadCreaseFeature.settings.depthThreshold = 0.046f;
            cadCreaseFeature.settings.normalThreshold = 0.54f;
            cadCreaseFeature.settings.depthNormalThreshold = 0.45f;
            cadCreaseFeature.settings.depthNormalScale = 7.2f;
            cadCreaseFeature.settings.edgeSoftness = 0.15f;
            cadCreaseFeature.settings.maxDistance = 20.0f;
            cadCreaseFeature.settings.renderInSceneView = true;

            ConfigureCleanShowroomSSAO(showroomRenderer, intensity: 0.32f, radius: 0.19f, directStrength: 0.10f);
            {
                var rso = new SerializedObject(showroomRenderer);
                var inter = rso.FindProperty("m_IntermediateTextureMode");
                if (inter != null) inter.intValue = 1;
                rso.ApplyModifiedPropertiesWithoutUndo();
            }
            EditorUtility.SetDirty(cadCreaseFeature);
            EditorUtility.SetDirty(showroomRenderer);
            showroomRenderer.SetDirty();

            // 按固定顺序注册默认、教学和写实渲染器
            string[] urpAssets =
            {
                "Assets/_Project/Settings/URP_Desktop_Medium.asset",
                "Assets/_Project/Settings/URP_Desktop_High.asset",
                "Assets/_Project/Settings/URP_Desktop_Ultra.asset"
            };
            foreach (var p in urpAssets)
            {
                var pipe = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(p);
                if (pipe == null) continue;
                var pso = new SerializedObject(pipe);
                var listProp = pso.FindProperty("m_RendererDataList");
                if (listProp != null)
                {
                    if (listProp.arraySize < 3)
                        listProp.arraySize = 3;
                    listProp.GetArrayElementAtIndex(1).objectReferenceValue = trainArRenderer;
                    listProp.GetArrayElementAtIndex(2).objectReferenceValue = showroomRenderer;
                    // 保留索引 0 为默认，防止改变工厂主场景
                    pso.FindProperty("m_DefaultRendererIndex").intValue = 0;
                    pso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(pipe);
                }
            }
            AssetDatabase.SaveAssets();
        }

        private static void ConfigureCleanShowroomSSAO(UniversalRendererData renderer, float intensity, float radius, float directStrength)
        {
            if (renderer == null) return;
            foreach (var f in renderer.rendererFeatures)
            {
                if (f != null && f.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"))
                {
                    var sso = new SerializedObject(f);
                    var s = sso.FindProperty("m_Settings");
                    if (s != null)
                    {
                        SetIntProp(s, "AOMethod", 1);        // 枚举 1 为交错渐变采样
                        SetBoolProp(s, "Downsample", false); // 全分辨率
                        SetIntProp(s, "Samples", 0);         // 高质量，每像素十二次采样
                        SetIntProp(s, "BlurQuality", 0);     // 高质量双边滤波保留边缘
                        SetIntProp(s, "NormalSamples", 2);   // 使用高质量法线重建
                        SetFloatProp(s, "Intensity", intensity);
                        SetFloatProp(s, "Radius", radius);
                        SetFloatProp(s, "DirectLightingStrength", directStrength);
                    }
                    sso.ApplyModifiedPropertiesWithoutUndo();
                    EditorUtility.SetDirty(f);
                }
            }
        }

        private static void SetIntProp(SerializedProperty parent, string rel, int val)
        {
            var p = parent.FindPropertyRelative(rel);
            if (p != null) p.intValue = val;
        }
        private static void SetBoolProp(SerializedProperty parent, string rel, bool val)
        {
            var p = parent.FindPropertyRelative(rel);
            if (p != null) p.boolValue = val;
        }
        private static void SetFloatProp(SerializedProperty parent, string rel, float val)
        {
            var p = parent.FindPropertyRelative(rel);
            if (p != null) p.floatValue = val;
        }

        // 梳棉机分件建模
        private static GameObject BuildCardingMachinePrefabs()
        {
            var root = new GameObject("ST03_CardingMachine_RealisticPBR");
            var animator = root.AddComponent<TrainAR_CardingAnimator>();
            var flowAnim = root.AddComponent<TrainAR_MaterialFlowAnimator>();
            flowAnim.cardingAnimator = animator;
            var switcher = root.AddComponent<TrainAR_StyleSwitcher>();
            switcher.materialPairs = BuildMaterialStylePairs();
            animator.parts = new List<TrainARAssemblyPart>();

            // 各运动轴共用的定位基准
            Vector2 mainCenter = new Vector2(-0.04f, 1.04f);
            Vector2 lickerCenter = new Vector2(-0.88f, 0.94f);
            Vector2 dofferCenter = new Vector2(0.94f, 0.88f);
            Vector2 feedRollerCenter = new Vector2(-1.14f, 0.98f);
            Vector2 stripCenter = new Vector2(1.38f, 0.86f);
            Vector2 calenderUpCenter = new Vector2(1.60f, 0.94f);
            Vector2 calenderLowCenter = new Vector2(1.60f, 0.78f);
            Vector2 coilerCenterXZ = new Vector2(1.96f, 0.0f);

            // 铸铁底架
            var p01 = CreateSubRoot(root.transform, "01_BaseFrame");
            AttachMesh(p01, "BaseFrame_Mesh", BuildBaseFrameMesh(lickerCenter, mainCenter, dofferCenter),
                new[] { _matFrameSlate, _matDarkMetal, _matBeltCharcoal, _matDrumSteel, _matAccentOchre });
            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "base_frame",
                displayName = "铸铁机架与轴承座",
                description = "高刚性铸铁底座、防振地脚与滚筒主轴承座，确保高速分梳时的隔距稳定。",
                root = p01.transform,
                explodedOffset = new Vector3(0f, -0.32f, 0f)
            });

            // 剖视机壳
            var p02 = CreateSubRoot(root.transform, "02_CutawayHousing");
            AttachMesh(p02, "CutawayHousing_Mesh", BuildCutawayHousingMesh(mainCenter),
                new[] { _matHousingIvory, _matCutawayHatch, _matChamberInterior, _matAccentMustard, _matHousingLightGray });
            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "housing",
                displayName = "半剖视机身外壳",
                description = "仿工程教学半剖视机壳，以45°剖面线清晰区分外壳壁厚与内部梳理腔体。",
                root = p02.transform,
                explodedOffset = new Vector3(0f, 0.68f, 0.55f)
            });

            // 可拆实体前罩
            var p02b = CreateSubRoot(root.transform, "02b_SolidFrontCover");
            AttachMesh(p02b, "SolidFrontCover_Mesh", BuildSolidFrontCoverMesh(),
                new[] { _matHousingIvory, _matHousingLightGray, _matAccentMustard, _matDarkMetal });
            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "front_cover",
                displayName = "可拆卸前防护罩门",
                description = "完整外形模式下闭合隔尘防飞花，剖视模式自动隐藏以露出内部核心滚筒。",
                root = p02b.transform,
                explodedOffset = new Vector3(0f, 0.15f, -1.35f),
                hideInCutaway = true,
                onlyInSolid = true
            });

            // 喂棉箱与动态棉层
            var p03 = CreateSubRoot(root.transform, "03_FeedChute_Cotton");
            AttachMesh(p03, "FeedChute_Mesh", BuildFeedChuteStaticMesh(),
                new[] { _matHousingLightGray, _matCutawayHatch, _matAccentMustard, _matCottonIvory, _matDarkMetal });
            var feedRollerObj = CreatePivotChild(p03.transform, "FeedRoller_Rot", new Vector3(feedRollerCenter.x, feedRollerCenter.y, 0f));
            AttachMesh(feedRollerObj, "FeedRoller_Mesh", BuildFlutedRollerMesh(0.095f, 0.96f, 14),
                new[] { _matDrumSteel, _matDarkMetal });
            animator.feedRoller = feedRollerObj.transform;

            // 七层下行棉层
            Mesh battLayerMesh = SaveMeshAsset("FeedBattLayer_Mesh", BuildSingleFeedBattLayerMesh());
            var battGroup = CreateSubRoot(p03.transform, "DynamicFeedBatt_Group");
            flowAnim.feedBattLayers = SpawnDynamicInstances(battGroup.transform, "FeedBatt", 7, battLayerMesh, _matCottonIvory);

            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "feed_chute",
                displayName = "喂棉箱与给棉罗拉",
                description = "储存并均匀输送松散棉层，经给棉板与沟槽给棉罗拉握持喂入高速刺辊。",
                root = p03.transform,
                explodedOffset = new Vector3(-0.76f, 0.12f, 0f)
            });

            // 高速刺辊
            var p04 = CreateSubRoot(root.transform, "04_LickerIn");
            AttachMesh(p04, "LickerIn_Static_Mesh", BuildLickerInStaticMesh(lickerCenter),
                new[] { _matDarkMetal, _matFrameSlate, _matAccentOchre });
            var lickerRot = CreatePivotChild(p04.transform, "LickerIn_Drum_Rot", new Vector3(lickerCenter.x, lickerCenter.y, 0f));
            AttachMesh(lickerRot, "LickerIn_Drum_Mesh", BuildLickerInDrumMesh(),
                new[] { _matCardClothing, _matDarkMetal, _matDrumSteel });
            animator.lickerIn = lickerRot.transform;

            // 十八个下落杂质颗粒
            Mesh moteMesh = SaveMeshAsset("ImpurityMote_Mesh", BuildImpurityMoteMesh());
            var moteGroup = CreateSubRoot(p04.transform, "DynamicImpurities_Group");
            flowAnim.impurityMotes = SpawnDynamicInstances(moteGroup.transform, "ImpurityMote", 18, moteMesh, _matImpurityMote);
            flowAnim.lickerCenterXY = lickerCenter;

            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "lickerin",
                displayName = "高速刺辊与除尘刀",
                description = "带锯齿针布的刺辊高速分梳握持棉层，配合下方除尘刀实现大杂质早落少碎。",
                root = p04.transform,
                explodedOffset = new Vector3(-0.36f, -0.06f, -0.54f)
            });

            // 锡林和动态纤维
            var p05 = CreateSubRoot(root.transform, "05_MainCylinder");
            AttachMesh(p05, "MainCylinder_Undercasing", BuildMainCylinderUndercasingMesh(mainCenter),
                new[] { _matFrameSlate, _matDarkMetal });
            var mainRot = CreatePivotChild(p05.transform, "MainCylinder_Drum_Rot", new Vector3(mainCenter.x, mainCenter.y, 0f));
            AttachMesh(mainRot, "MainCylinder_Drum_Mesh", BuildMainCylinderDrumMesh(),
                new[] { _matCardClothing, _matFrameSlate, _matDrumSteel });
            animator.mainCylinder = mainRot.transform;

            // 二十四个参与形态转换的棉束
            Mesh tuftMesh = SaveMeshAsset("CardingTuft_Mesh", BuildCardingTuftMesh());
            var flockGroup = CreateSubRoot(p05.transform, "DynamicCardingFlocks_Group");
            flowAnim.cardingFlocks = SpawnDynamicInstances(flockGroup.transform, "CardingTuft", 24, tuftMesh, _matCottonIvory);
            flowAnim.mainCylinderCenterXY = mainCenter;
            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "main_cylinder",
                displayName = "主锡林大滚筒 (Main Cylinder)",
                description = "梳棉机核心高速滚筒，直径大、针齿密，带走刺辊纤维并与盖板进行精细单纤分梳。",
                root = p05.transform,
                explodedOffset = new Vector3(0f, 0.04f, -0.50f)
            });

            // 二十六块回转盖板
            var p06 = CreateSubRoot(root.transform, "06_RevolvingFlats");
            AttachMesh(p06, "Flats_TrackStructure", BuildFlatTrackStructureMesh(mainCenter),
                new[] { _matFrameSlate, _matDarkMetal, _matAccentOchre });

            var rearSprocket = CreatePivotChild(p06.transform, "FlatSprocket_Rear", new Vector3(-0.62f, 1.54f, 0f));
            AttachMesh(rearSprocket, "FlatSprocket_Mesh", BuildFlatSprocketPairMesh(), new[] { _matDarkMetal, _matDrumSteel });
            animator.flatSprocketRear = rearSprocket.transform;

            var frontSprocket = CreatePivotChild(p06.transform, "FlatSprocket_Front", new Vector3(0.54f, 1.54f, 0f));
            AttachMesh(frontSprocket, "FlatSprocketFront_Mesh", BuildFlatSprocketPairMesh(), new[] { _matDarkMetal, _matDrumSteel });
            animator.flatSprocketFront = frontSprocket.transform;

            // 共用一份盖板网格以减少重复资源
            Mesh flatBarMesh = SaveMeshAsset("FlatTopBar_Mesh", BuildSingleFlatBarMesh());
            var flatBarsRoot = CreateSubRoot(p06.transform, "FlatBars_Loop");
            var bars = new Transform[26];
            for (int i = 0; i < bars.Length; i++)
            {
                var barGo = new GameObject($"FlatBar_{i:D2}");
                barGo.transform.SetParent(flatBarsRoot.transform, false);
                var mf = barGo.AddComponent<MeshFilter>();
                mf.sharedMesh = flatBarMesh;
                var mr = barGo.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { _matFlatAluminum, _matDarkMetal };
                bars[i] = barGo.transform;
            }
            animator.flatTopBars = bars;
            animator.mainCylinderCenterXY = mainCenter;
            animator.flatWorkingRadius = 0.675f;
            animator.flatReturnHeight = 1.94f;
            animator.flatRearX = -0.62f;
            animator.flatFrontX = 0.54f;
            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "revolving_flats",
                displayName = "回转盖板梳理系统",
                description = "26块活动盖板沿曲轨紧贴锡林上方缓慢移动，形成单纤维分梳区并带走短绒棉结。",
                root = p06.transform,
                explodedOffset = new Vector3(0f, 0.56f, -0.18f)
            });

            // 道夫与剥棉罗拉
            var p07 = CreateSubRoot(root.transform, "07_Doffer_Web");
            var dofferRot = CreatePivotChild(p07.transform, "Doffer_Drum_Rot", new Vector3(dofferCenter.x, dofferCenter.y, 0f));
            AttachMesh(dofferRot, "Doffer_Drum_Mesh", BuildDofferDrumMesh(),
                new[] { _matCardClothing, _matFrameSlate, _matDrumSteel });
            animator.doffer = dofferRot.transform;

            var stripRot = CreatePivotChild(p07.transform, "StrippingRoller_Rot", new Vector3(stripCenter.x, stripCenter.y, 0f));
            AttachMesh(stripRot, "StrippingRoller_Mesh", BuildFlutedRollerMesh(0.082f, 0.94f, 12),
                new[] { _matDrumSteel, _matDarkMetal });
            animator.strippingRoller = stripRot.transform;

            var calUpRot = CreatePivotChild(p07.transform, "CalenderUpper_Rot", new Vector3(calenderUpCenter.x, calenderUpCenter.y, 0f));
            AttachMesh(calUpRot, "CalenderRoller_Mesh", BuildSmoothRollerMesh(0.068f, 0.34f), new[] { _matDrumSteel, _matDarkMetal });
            animator.calenderUpper = calUpRot.transform;

            var calLowRot = CreatePivotChild(p07.transform, "CalenderLower_Rot", new Vector3(calenderLowCenter.x, calenderLowCenter.y, 0f));
            AttachMesh(calLowRot, "CalenderRollerLow_Mesh", BuildSmoothRollerMesh(0.068f, 0.34f), new[] { _matDrumSteel, _matDarkMetal });
            animator.calenderLower = calLowRot.transform;

            // 集棉喇叭口
            AttachMesh(p07, "CondenserTrumpet_Mesh", BuildCondenserAndBracketsMesh(stripCenter, calenderUpCenter, calenderLowCenter),
                new[] { _matAccentOchre, _matFrameSlate, _matDarkMetal });

            // 流动棉网与棉条
            var webGo = AttachMesh(p07, "CottonWeb_Mesh", BuildCottonWebAndSliverMesh(dofferCenter, stripCenter, calenderUpCenter, coilerCenterXZ),
                new[] { _matCottonWebAnimated, _matCottonIvory });
            animator.cottonWebRenderer = webGo.GetComponent<MeshRenderer>();
            flowAnim.cottonWebRenderer = animator.cottonWebRenderer;
            flowAnim.dofferCenterXY = dofferCenter;

            // 沿条路移动的纤维标记
            Mesh pulseMesh = SaveMeshAsset("SliverPulseNode_Mesh", BuildSliverPulseNodeMesh());
            var pulseGroup = CreateSubRoot(p07.transform, "DynamicSliverFlow_Group");
            flowAnim.sliverFlowNodes = SpawnDynamicInstances(pulseGroup.transform, "SliverNode", 12, pulseMesh, _matCottonIvory);

            Mesh nepMesh = SaveMeshAsset("NepDefect_Mesh", BuildNepDefectMesh());
            var nepGroup = CreateSubRoot(p07.transform, "DynamicNepDefects_Group");
            flowAnim.nepDefectBeads = SpawnDynamicInstances(nepGroup.transform, "NepDefect", 10, nepMesh, _matNepDefect);

            // 故障 A 的缠结积棉
            var jamPivot = CreatePivotChild(p07.transform, "Fault_JamCottonClump", new Vector3(1.50f, 0.90f, -0.05f));
            AttachMesh(jamPivot, "FaultJamClump_Mesh", BuildJamCottonClumpMesh(), new[] { _matCottonIvory });
            jamPivot.SetActive(false);
            flowAnim.faultJamCottonClump = jamPivot;

            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "doffer",
                displayName = "道夫滚筒与棉网集束机构",
                description = "低速道夫从锡林表面凝聚均匀棉网，经剥棉罗拉、喇叭口与大压辊收束成连续生条。",
                root = p07.transform,
                explodedOffset = new Vector3(0.46f, 0.02f, -0.50f)
            });

            // 圈条头和剖视条筒
            var p08 = CreateSubRoot(root.transform, "08_Coiler_SliverCan");
            AttachMesh(p08, "CoilerFrameAndCan_Mesh", BuildCoilerAndSliverCanMesh(coilerCenterXZ),
                new[] { _matHousingIvory, _matAccentMustard, _matAccentSageCan, _matDrumSteel, _matCutawayHatch, _matFrameSlate });

            var coilerDisc = CreatePivotChild(p08.transform, "CoilerDisc_Rot", new Vector3(coilerCenterXZ.x, 1.24f, coilerCenterXZ.y));
            AttachMesh(coilerDisc, "CoilerDisc_Mesh", BuildCoilerDiscMesh(), new[] { _matDrumSteel, _matAccentOchre });
            animator.coilerDisc = coilerDisc.transform;
            flowAnim.coilerDisc = coilerDisc.transform;
            flowAnim.coilerCenterXZ = coilerCenterXZ;

            // 活动托板与弹簧
            var followerObj = CreatePivotChild(p08.transform, "SliverFollowerPlate", new Vector3(coilerCenterXZ.x, 0.30f, coilerCenterXZ.y));
            AttachMesh(followerObj, "SliverFollowerPlate_Mesh", BuildSliverFollowerPlateMesh(), new[] { _matDrumSteel });
            flowAnim.sliverFollowerPlate = followerObj.transform;

            var springObj = CreatePivotChild(p08.transform, "CanInternalSpring", new Vector3(coilerCenterXZ.x, 0.095f, coilerCenterXZ.y));
            AttachMesh(springObj, "CanInternalSpring_Mesh", BuildCanInternalSpringMesh(), new[] { _matDrumSteel });
            flowAnim.canInternalSpring = springObj.transform;

            // 十一层螺旋棉条
            var coilsGroup = CreateSubRoot(p08.transform, "DynamicSliverCoils_Group");
            flowAnim.sliverCoilLayers = new Transform[11];
            for (int c = 0; c < 11; c++)
            {
                Mesh layerMesh = SaveMeshAsset($"SliverCoilLayer_{c:D2}_Mesh", BuildSingleSliverCoilLayerMesh(c));
                var coilGo = new GameObject($"SliverCoil_{c:D2}");
                coilGo.transform.SetParent(coilsGroup.transform, false);
                coilGo.AddComponent<MeshFilter>().sharedMesh = layerMesh;
                var mr = coilGo.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { _matCottonIvory };
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                flowAnim.sliverCoilLayers[c] = coilGo.transform;
            }

            // 随偏心出口移动的下垂棉条
            var liveStrandObj = CreatePivotChild(p08.transform, "CoilerLiveStrand", new Vector3(coilerCenterXZ.x, 1.05f, coilerCenterXZ.y));
            AttachMesh(liveStrandObj, "CoilerLiveStrand_Mesh", BuildCoilerLiveStrandMesh(), new[] { _matCottonIvory });
            flowAnim.coilerLiveStrand = liveStrandObj.transform;

            // 故障 C 的满筒溢条
            var overflowPivot = CreatePivotChild(p08.transform, "Fault_CanOverflowMass", new Vector3(coilerCenterXZ.x, 1.07f, coilerCenterXZ.y));
            AttachMesh(overflowPivot, "FaultOverflowMass_Mesh", BuildCanOverflowMassMesh(), new[] { _matCottonIvory });
            overflowPivot.SetActive(false);
            flowAnim.faultCanOverflowMass = overflowPivot;

            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "coiler",
                displayName = "圈条器与剖视生条筒",
                description = "仿 TrainAR 绿罐造型打造半剖视条筒，直观展示生条在筒内螺旋盘叠的真实形态。",
                root = p08.transform,
                explodedOffset = new Vector3(0.84f, 0.0f, -0.18f)
            });

            // 控制台与上部管路
            var p09 = CreateSubRoot(root.transform, "09_Console_Ducts");
            AttachMesh(p09, "ConsoleAndDucts_Mesh", BuildConsoleAndDuctsMesh(mainCenter),
                new[] { _matHousingLightGray, _matFrameSlate, _matDarkMetal, _matHmiScreen, _matAccentMustard, _matBeaconGreen, _matBeaconAmber, _matBeaconRed });

            // 动态发光灯罩
            Mesh lensMesh = SaveMeshAsset("BeaconLensOverlay_Mesh", BuildBeaconLensMesh());
            flowAnim.beaconGreenRenderer = SpawnBeaconLens(p09.transform, "Beacon_Green", new Vector3(0.54f, 2.31f, 0.38f), lensMesh, _matBeaconGreen);
            flowAnim.beaconAmberRenderer = SpawnBeaconLens(p09.transform, "Beacon_Amber", new Vector3(0.54f, 2.38f, 0.38f), lensMesh, _matBeaconAmber);
            flowAnim.beaconRedRenderer   = SpawnBeaconLens(p09.transform, "Beacon_Red",   new Vector3(0.54f, 2.45f, 0.38f), lensMesh, _matBeaconRed);

            var haloGo = new GameObject("BeaconHaloLight");
            haloGo.transform.SetParent(p09.transform, false);
            haloGo.transform.localPosition = new Vector3(0.54f, 2.41f, 0.30f);
            var haloLight = haloGo.AddComponent<Light>();
            haloLight.type = LightType.Point;
            haloLight.range = 1.65f;
            haloLight.intensity = 0.85f;
            haloLight.color = new Color(0.20f, 0.92f, 0.54f);
            haloLight.shadows = LightShadows.None;
            flowAnim.beaconGlowLight = haloLight;

            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "console_ducts",
                displayName = "HMI 控制屏与顶部吸尘风管",
                description = "集成工艺监控触摸屏、急停按钮、三色状态灯塔及负压除尘风管系统。",
                root = p09.transform,
                explodedOffset = new Vector3(0.18f, 0.58f, -0.22f)
            });

            // 侧驱电机与带轮
            var p10 = CreateSubRoot(root.transform, "10_DriveTrain");
            AttachMesh(p10, "DriveTrain_Static_Mesh", BuildDriveTrainMesh(lickerCenter, mainCenter, dofferCenter),
                new[] { _matFrameSlate, _matDarkMetal, _matDrumSteel, _matBeltCharcoal, _matAccentOchre });
            var motorPulley = CreatePivotChild(p10.transform, "MotorPulley_Rot", new Vector3(-0.62f, 0.48f, 0.76f));
            AttachMesh(motorPulley, "MotorPulley_Mesh", BuildPulleyMesh(0.11f, 0.08f), new[] { _matDrumSteel, _matDarkMetal });
            animator.driveMotorPulley = motorPulley.transform;
            animator.parts.Add(new TrainARAssemblyPart
            {
                partId = "drivetrain",
                displayName = "后侧驱动电机与皮带齿轮系",
                description = "独立电机与多级带轮/齿轮传动组，驱动主锡林、刺辊与道夫保持精准工艺速比。",
                root = p10.transform,
                explodedOffset = new Vector3(0f, 0.0f, 0.76f)
            });

            // 定位全部盖板和物料部件
            animator.CacheInitialTransforms();
            animator.BuildFlatTrackLut();
            animator.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            flowAnim.ApplyAllImmediate(0.68f, 0.35f);

            // 先保存教学风格预制体
            switcher.activeStyle = VisualRenderStyle.TrainARStylized;
            root.name = "ST03_CardingMachine_TrainAR";
            PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);

            // 再替换为写实材质并独立保存
            switcher.ApplyStyle(VisualRenderStyle.RealisticPBR);
            root.name = "ST03_CardingMachine_RealisticPBR";
            GameObject realisticPrefab = PrefabUtility.SaveAsPrefabAsset(root, RealisticPrefabPath);

            UnityEngine.Object.DestroyImmediate(root);
            return realisticPrefab;
        }

        private static GameObject CreateSubRoot(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            return go;
        }

        private static GameObject CreatePivotChild(Transform parent, string name, Vector3 localPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            return go;
        }

        private static GameObject AttachMesh(GameObject host, string assetName, Mesh mesh, Material[] materials)
        {
            Mesh saved = SaveMeshAsset(assetName, mesh);
            var go = new GameObject(assetName);
            go.transform.SetParent(host.transform, false);
            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = saved;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = materials;
            mr.shadowCastingMode = ShadowCastingMode.On;
            mr.receiveShadows = true;

            // 按网格包围盒拟合拾取碰撞体
            var bc = go.AddComponent<BoxCollider>();
            bc.center = saved.bounds.center;
            bc.size = Vector3.Max(saved.bounds.size, new Vector3(0.05f, 0.05f, 0.05f));
            return go;
        }

        private static Mesh SaveMeshAsset(string assetName, Mesh mesh)
        {
            string path = $"{MeshDir}/{assetName}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if (existing != null)
            {
                existing.Clear();
                existing.indexFormat = mesh.indexFormat;
                existing.vertices = mesh.vertices;
                existing.normals = mesh.normals;
                existing.uv = mesh.uv;
                existing.colors = mesh.colors;
                existing.tangents = mesh.tangents;
                existing.subMeshCount = mesh.subMeshCount;
                for (int s = 0; s < mesh.subMeshCount; s++)
                    existing.SetTriangles(mesh.GetTriangles(s), s);
                existing.RecalculateBounds();
                existing.UploadMeshData(false);
                UnityEngine.Object.DestroyImmediate(mesh);
                EditorUtility.SetDirty(existing);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        // 装配体网格生成

        // 底架与深色金属按子网格区分
        private static Mesh BuildBaseFrameMesh(Vector2 lickerC, Vector2 mainC, Vector2 dofferC)
        {
            var mk = new TrainAR_MeshKit();

            // 六个橡胶调平脚
            float[] footXs = { -1.52f, -0.35f, 0.85f, 1.48f };
            float[] footZs = { -0.58f, 0.58f };
            foreach (float fx in footXs)
            {
                foreach (float fz in footZs)
                {
                    if (fx > 1.3f && Mathf.Abs(fz) > 0.5f) { /* 保留前侧窄底座的支脚 */ }
                    mk.AddBeveledCylinder(new Vector3(fx, 0.035f, fz), 0.085f, 0.07f, 18, 0.012f, null, 2);
                    mk.AddBeveledCylinder(new Vector3(fx, 0.09f, fz), 0.062f, 0.05f, 14, 0.008f, null, 1);
                }
            }

            // 铸铁床身
            mk.AddBeveledBox(new Vector3(-0.08f, 0.23f, 0f), new Vector3(3.32f, 0.24f, 1.30f), 0.025f, null, 0, 0.78f, 0.98f);

            // 前部四处对称凹槽
            float[] bayXs = { -1.30f, -0.64f, 0.56f, 1.22f };
            for (int i = 0; i < bayXs.Length; i++)
            {
                mk.AddBeveledBox(new Vector3(bayXs[i], 0.23f, -0.652f), new Vector3(0.48f, 0.14f, 0.036f), 0.008f, null, 1, 0.72f, 0.92f);
            }

            // 侧面竖向加强轨
            mk.AddBeveledBox(new Vector3(-0.04f, 0.536f, 0.546f), new Vector3(2.92f, 0.368f, 0.096f), 0.014f, null, 0, 0.80f, 0.96f);

            // 剖面下横梁
            mk.AddBeveledBox(new Vector3(0.04f, 0.424f, -0.544f), new Vector3(2.34f, 0.144f, 0.100f), 0.012f, null, 0, 0.82f, 0.98f);

            // 立式轴承座
            AddBearingPedestal(mk, lickerC,  0.546f, 0.11f, 0.718f, 0, 1);
            AddBearingPedestal(mk, lickerC, -0.544f, 0.11f, 0.494f, 0, 1);

            AddBearingPedestal(mk, mainC,  0.546f, 0.16f, 0.718f, 0, 1);
            AddBearingPedestal(mk, mainC, -0.544f, 0.16f, 0.494f, 0, 1);

            AddBearingPedestal(mk, dofferC,  0.546f, 0.13f, 0.718f, 0, 1);
            AddBearingPedestal(mk, dofferC, -0.544f, 0.13f, 0.494f, 0, 1);

            // 前端输出支架
            mk.AddBeveledBox(new Vector3(1.52f, 0.54f, -0.34f), new Vector3(0.32f, 0.376f, 0.10f), 0.014f, null, 0, 0.80f, 0.96f);
            mk.AddBeveledBox(new Vector3(1.52f, 0.54f, 0.34f), new Vector3(0.32f, 0.376f, 0.10f), 0.014f, null, 0, 0.80f, 0.96f);

            // 拉丝钢设备铭牌
            mk.AddBeveledBox(new Vector3(-0.04f, 0.23f, -0.664f), new Vector3(0.32f, 0.10f, 0.024f), 0.004f, null, 3, 0.92f, 1.0f);
            // 铭牌四角铆钉
            float[] rxOffsets = { -0.135f, 0.135f };
            float[] ryOffsets = { -0.032f, 0.032f };
            foreach (float rx in rxOffsets)
                foreach (float ry in ryOffsets)
                    mk.AddBeveledCylinder(new Vector3(-0.04f + rx, 0.23f + ry, -0.678f), 0.007f, 0.010f, 6, 0.002f, Quaternion.Euler(90f, 0f, 0f), 1);

            return mk.BuildMesh("BaseFrame_Mesh", 36f);
        }

        private static void AddBearingPedestal(TrainAR_MeshKit mk, Vector2 centerXY, float zPos, float outerR, float baseY, int colSub, int capSub)
        {
            float legH = Mathf.Max(0.12f, centerXY.y - baseY);
            // 渐缩支撑柱
            mk.AddBeveledBox(new Vector3(centerXY.x, baseY + legH * 0.5f, zPos),
                new Vector3(outerR * 1.45f, legH, 0.092f), 0.010f, null, colSub, 0.80f, 0.96f);
            // 圆形轴承座
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);
            mk.AddBeveledCylinder(new Vector3(centerXY.x, centerXY.y, zPos), outerR, 0.125f, 24, 0.012f, axisZ, capSub);
            mk.AddBeveledBox(new Vector3(centerXY.x, centerXY.y + outerR * 0.72f, zPos),
                new Vector3(outerR * 2.15f, outerR * 0.44f, 0.108f), 0.008f, null, capSub, 0.85f, 1.0f);

            // 六角夹紧螺栓
            float boltOff = outerR * 0.86f;
            float boltY = centerXY.y + outerR * 0.98f;
            mk.AddBeveledCylinder(new Vector3(centerXY.x - boltOff, boltY, zPos), 0.016f, 0.026f, 6, 0.003f, null, 3);
            mk.AddBeveledCylinder(new Vector3(centerXY.x + boltOff, boltY, zPos), 0.016f, 0.026f, 6, 0.003f, null, 3);
            // 顶部黄铜油嘴
            mk.AddBeveledCylinder(new Vector3(centerXY.x, centerXY.y + outerR * 1.06f, zPos), 0.014f, 0.034f, 10, 0.003f, null, 4);
        }

        // 壳体底色与剖面纹理分槽
        private static Mesh BuildCutawayHousingMesh(Vector2 mainC)
        {
            var mk = new TrainAR_MeshKit();

            // 后侧实体外壳
            Vector2[] backSilhouette = new Vector2[]
            {
                new Vector2(-1.62f, 0.354f),
                new Vector2( 1.56f, 0.354f),
                new Vector2( 1.56f, 1.26f),
                new Vector2( 1.18f, 1.38f),
                new Vector2( 0.82f, 1.48f),
                new Vector2( 0.68f, 1.98f),
                new Vector2( 0.42f, 2.12f),
                new Vector2(-0.56f, 2.12f),
                new Vector2(-0.82f, 1.98f),
                new Vector2(-0.96f, 1.42f),
                new Vector2(-1.22f, 1.42f),
                new Vector2(-1.22f, 1.98f),
                new Vector2(-1.62f, 1.98f),
            };
            mk.AddExtrudedPolygonXY(backSilhouette, 0.605f, 0.665f, sideSubmesh: 0, frontCapSubmesh: 0, backCapSubmesh: 2, ao: 0.90f, uvScale: 0.65f);

            // 外侧内凹面板线
            mk.AddBeveledBox(new Vector3(-0.04f, 1.24f, 0.680f), new Vector3(1.38f, 1.32f, 0.026f), 0.010f, null, 4, 0.86f, 0.98f);
            mk.AddBeveledBox(new Vector3(1.06f, 0.88f, 0.680f), new Vector3(0.64f, 0.82f, 0.026f), 0.010f, null, 4, 0.86f, 0.98f);

            // 顶部拱形剖视罩
            Vector2[] topArchProfile = new Vector2[]
            {
                new Vector2(-0.96f, 1.34f),
                new Vector2(-0.88f, 1.34f),
                new Vector2(-0.75f, 1.93f),
                new Vector2(-0.52f, 2.04f),
                new Vector2( 0.38f, 2.04f),
                new Vector2( 0.61f, 1.93f),
                new Vector2( 0.74f, 1.40f),
                new Vector2( 1.42f, 1.22f),
                new Vector2( 1.56f, 1.22f),
                new Vector2( 1.56f, 1.32f),
                new Vector2( 0.82f, 1.52f),
                new Vector2( 0.70f, 2.00f),
                new Vector2( 0.42f, 2.14f),
                new Vector2(-0.56f, 2.14f),
                new Vector2(-0.84f, 2.00f),
            };
            mk.AddExtrudedPolygonXY(topArchProfile, -0.22f, 0.602f, sideSubmesh: 0, frontCapSubmesh: 0, backCapSubmesh: 1, ao: 0.95f, uvScale: 0.9f);

            // 顶部装饰带
            Vector2[] mustardCrown = new Vector2[]
            {
                new Vector2(-0.84f, 2.004f),
                new Vector2(-0.56f, 2.144f),
                new Vector2( 0.42f, 2.144f),
                new Vector2( 0.70f, 2.004f),
                new Vector2( 0.68f, 2.074f),
                new Vector2( 0.44f, 2.204f),
                new Vector2(-0.58f, 2.204f),
                new Vector2(-0.82f, 2.074f),
            };
            mk.AddExtrudedPolygonXY(mustardCrown, -0.23f, 0.672f, sideSubmesh: 3, frontCapSubmesh: 3, backCapSubmesh: 3, ao: 0.98f, uvScale: 1.0f);

            // 正面剖切边框
            Vector2[] leftOuterPost = new Vector2[]
            {
                new Vector2(-1.62f, 0.354f),
                new Vector2(-1.14f, 0.354f),
                new Vector2(-1.14f, 0.74f),
                new Vector2(-1.52f, 0.74f),
                new Vector2(-1.52f, 1.98f),
                new Vector2(-1.62f, 1.98f),
            };
            mk.AddExtrudedPolygonXY(leftOuterPost, -0.620f, -0.510f, sideSubmesh: 1, frontCapSubmesh: 2, backCapSubmesh: 0, ao: 0.94f, uvScale: 0.85f);

            // 右侧输出端外框
            Vector2[] rightCutCheek = new Vector2[]
            {
                new Vector2(1.22f, 0.354f),
                new Vector2(1.56f, 0.354f),
                new Vector2(1.56f, 0.74f),
                new Vector2(1.36f, 0.68f),
                new Vector2(1.22f, 0.56f),
            };
            mk.AddExtrudedPolygonXY(rightCutCheek, -0.620f, -0.510f, sideSubmesh: 1, frontCapSubmesh: 2, backCapSubmesh: 0, ao: 0.92f, uvScale: 0.85f);

            // 前侧下边条
            mk.AddBeveledBox(new Vector3(0.04f, 0.394f, -0.614f), new Vector3(2.350f, 0.080f, 0.024f), 0.006f, null, 1, 0.85f, 0.98f);

            // 左端封板
            mk.AddBeveledBox(new Vector3(-1.588f, 1.164f, 0.048f), new Vector3(0.064f, 1.616f, 1.106f), 0.014f, null, 0, 0.86f, 0.98f);

            // 右前端头外壁
            mk.AddBeveledBox(new Vector3(1.515f, 0.544f, 0.048f), new Vector3(0.090f, 0.376f, 1.106f), 0.014f, null, 0, 0.85f, 0.96f);

            // 后方弧形挡板
            mk.AddCurvedArchShellXY(mainC, 0.67f, 0.71f, 150f, 225f, 16, 0.50f, 0.595f, 2, 1, 2, 0.75f);

            return mk.BuildMesh("CutawayHousing_Mesh", 36f);
        }

        // 按深浅区分外壳材质槽
        private static Mesh BuildSolidFrontCoverMesh()
        {
            var mk = new TrainAR_MeshKit();

            // 完整前门
            Vector2[] frontDoorPoly = new Vector2[]
            {
                new Vector2(-1.625f, 0.355f),
                new Vector2( 1.565f, 0.355f),
                new Vector2( 1.565f, 1.32f),
                new Vector2( 0.82f, 1.52f),
                new Vector2( 0.70f, 2.00f),
                new Vector2( 0.42f, 2.14f),
                new Vector2(-0.56f, 2.14f),
                new Vector2(-0.84f, 2.00f),
                new Vector2(-0.96f, 1.44f),
                new Vector2(-1.20f, 1.44f),
                new Vector2(-1.20f, 1.98f),
                new Vector2(-1.625f, 1.98f),
            };
            mk.AddExtrudedPolygonXY(frontDoorPoly, -0.668f, -0.630f, sideSubmesh: 0, frontCapSubmesh: 1, backCapSubmesh: 0, ao: 0.95f, uvScale: 0.7f);

            // 阶梯式顶盖
            Vector2[] frontRoof = new Vector2[]
            {
                new Vector2(-0.96f, 1.34f),
                new Vector2(-0.88f, 1.34f),
                new Vector2(-0.75f, 1.93f),
                new Vector2(-0.52f, 2.04f),
                new Vector2( 0.38f, 2.04f),
                new Vector2( 0.61f, 1.93f),
                new Vector2( 0.74f, 1.40f),
                new Vector2( 1.42f, 1.22f),
                new Vector2( 1.565f, 1.22f),
                new Vector2( 1.565f, 1.32f),
                new Vector2( 0.82f, 1.52f),
                new Vector2( 0.70f, 2.00f),
                new Vector2( 0.42f, 2.14f),
                new Vector2(-0.56f, 2.14f),
                new Vector2(-0.84f, 2.00f),
            };
            mk.AddExtrudedPolygonXY(frontRoof, -0.668f, -0.222f, sideSubmesh: 0, frontCapSubmesh: 1, backCapSubmesh: 0, ao: 0.96f);

            // 延续顶部黄色饰条
            Vector2[] mustardFront = new Vector2[]
            {
                new Vector2(-0.84f, 2.004f),
                new Vector2(-0.56f, 2.144f),
                new Vector2( 0.42f, 2.144f),
                new Vector2( 0.70f, 2.004f),
                new Vector2( 0.68f, 2.074f),
                new Vector2( 0.44f, 2.204f),
                new Vector2(-0.58f, 2.204f),
                new Vector2(-0.82f, 2.074f),
            };
            mk.AddExtrudedPolygonXY(mustardFront, -0.672f, -0.232f, sideSubmesh: 2, frontCapSubmesh: 2, backCapSubmesh: 2, ao: 0.98f);

            // 检修门及连接件
            mk.AddBeveledBox(new Vector3(-0.04f, 1.18f, -0.685f), new Vector3(1.22f, 1.06f, 0.028f), 0.012f, null, 1, 0.90f, 1.0f);
            mk.AddBeveledBox(new Vector3(0.96f, 0.92f, -0.685f), new Vector3(0.56f, 0.68f, 0.028f), 0.012f, null, 1, 0.90f, 1.0f);
            // 喂棉塔检视板
            mk.AddBeveledBox(new Vector3(-1.41f, 1.38f, -0.685f), new Vector3(0.28f, 0.84f, 0.026f), 0.010f, null, 1, 0.90f, 1.0f);
            // 门把与铰链
            mk.AddBeveledBox(new Vector3(0.46f, 1.18f, -0.714f), new Vector3(0.036f, 0.22f, 0.04f), 0.008f, null, 3);
            mk.AddBeveledBox(new Vector3(1.16f, 0.92f, -0.714f), new Vector3(0.036f, 0.18f, 0.04f), 0.008f, null, 3);
            // 左侧重型竖铰链
            mk.AddBeveledCylinder(new Vector3(-0.65f, 1.52f, -0.700f), 0.016f, 0.09f, 12, 0.003f, null, 3);
            mk.AddBeveledCylinder(new Vector3(-0.65f, 0.84f, -0.700f), 0.016f, 0.09f, 12, 0.003f, null, 3);
            // 主门散热百叶
            for (int lv = 0; lv < 5; lv++)
                mk.AddBeveledBox(new Vector3(-0.34f, 0.80f + lv * 0.045f, -0.702f), new Vector3(0.36f, 0.018f, 0.016f), 0.003f, null, 3);

            return mk.BuildMesh("SolidFrontCover_Mesh", 36f);
        }

        // 浅灰壳体及剖面材质
        private static Mesh BuildFeedChuteStaticMesh()
        {
            var mk = new TrainAR_MeshKit();

            // 喂棉箱后壁与侧面
            mk.AddBeveledBox(new Vector3(-1.39f, 1.48f, 0.48f), new Vector3(0.38f, 1.08f, 0.05f), 0.01f, null, 0, 0.85f, 0.98f);
            mk.AddBeveledBox(new Vector3(-1.528f, 1.48f, 0.00f), new Vector3(0.044f, 1.06f, 0.98f), 0.008f, null, 0, 0.86f, 0.98f);
            // 右侧内收隔板
            mk.AddBeveledBox(new Vector3(-1.19f, 1.54f, 0.24f), new Vector3(0.06f, 0.92f, 0.48f), 0.008f, null, 1, 0.85f, 0.98f);

            // 上部扩口料斗及饰边
            mk.AddBeveledBox(new Vector3(-1.39f, 2.04f, 0.0f), new Vector3(0.56f, 0.12f, 1.18f), 0.02f, null, 0, 0.90f, 1.0f);
            mk.AddBeveledBox(new Vector3(-1.39f, 2.13f, 0.0f), new Vector3(0.58f, 0.06f, 1.20f), 0.014f, null, 2, 0.94f, 1.0f);

            // 弧形给棉板引导棉层
            Vector2[] feedPlate = new Vector2[]
            {
                new Vector2(-1.56f, 0.78f),
                new Vector2(-1.14f, 0.78f),
                new Vector2(-1.05f, 0.86f),
                new Vector2(-1.12f, 0.89f),
                new Vector2(-1.44f, 0.86f),
                new Vector2(-1.56f, 0.96f),
            };
            mk.AddExtrudedPolygonXY(feedPlate, -0.47f, 0.47f, sideSubmesh: 4, frontCapSubmesh: 4, backCapSubmesh: 4, ao: 0.88f);

            // 堆叠棉层独立生成，便于运行时移动
            Vector2[] lapPath = new Vector2[]
            {
                new Vector2(-1.42f, 1.00f),
                new Vector2(-1.28f, 0.92f),
                new Vector2(-1.14f, 0.89f),
                new Vector2(-1.06f, 0.90f),
            };
            float[] lapHalfWidths = { 0.42f, 0.43f, 0.43f, 0.42f };
            mk.AddTaperedRibbonXY(lapPath, lapHalfWidths, 0.075f, 3);

            return mk.BuildMesh("FeedChute_Mesh", 40f);
        }

        // 滚筒钢与暗色金属
        private static Mesh BuildFlutedRollerMesh(float radius, float length, int flutes)
        {
            var mk = new TrainAR_MeshKit();
            mk.AddGearZ(Vector3.zero, radius, length, flutes, radius * 0.16f, radius * 0.55f, 0);
            mk.AddBeveledCylinder(Vector3.zero, radius * 0.36f, length + 0.14f, 16, 0.008f, Quaternion.Euler(90f, 0f, 0f), 1);
            return mk.BuildMesh("FlutedRoller_Mesh", 36f);
        }

        private static Mesh BuildSmoothRollerMesh(float radius, float length)
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);
            mk.AddBeveledCylinder(Vector3.zero, radius, length, 24, 0.01f, axisZ, 0);
            mk.AddBeveledCylinder(Vector3.zero, radius * 0.38f, length + 0.22f, 16, 0.006f, axisZ, 1);
            return mk.BuildMesh("SmoothRoller_Mesh", 36f);
        }

        // 深色金属与机架
        private static Mesh BuildLickerInStaticMesh(Vector2 lickerC)
        {
            var mk = new TrainAR_MeshKit();

            // 刺辊下方两把倾斜除尘刀
            for (int k = 0; k < 2; k++)
            {
                float ang = (-132f + k * 24f) * Mathf.Deg2Rad;
                Vector3 pos = new Vector3(lickerC.x + Mathf.Cos(ang) * 0.27f, lickerC.y + Mathf.Sin(ang) * 0.27f, 0f);
                mk.AddBeveledBox(pos, new Vector3(0.028f, 0.11f, 0.94f), 0.004f,
                    Quaternion.Euler(0f, 0f, -35f + k * 22f), 2, 0.85f, 1.0f);
            }

            // 弧形刺辊漏底
            mk.AddCurvedArchShellXY(lickerC, 0.24f, 0.275f, 232f, 326f, 14, -0.47f, 0.47f, 1, 0, 0, 0.80f);

            // 下方落杂盘
            mk.AddBeveledBox(new Vector3(lickerC.x - 0.06f, 0.405f, 0f), new Vector3(0.40f, 0.13f, 0.90f), 0.012f, null, 1, 0.72f, 0.90f);

            return mk.BuildMesh("LickerIn_Static_Mesh", 36f);
        }

        // 针布与暗色金属
        private static Mesh BuildLickerInDrumMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddIndustrialDrumZ(Vector3.zero, radius: 0.215f, length: 0.94f, radialSegments: 36,
                spokeCount: 5, shaftRadius: 0.048f, shaftOverhang: 0.12f,
                drumSubmesh: 0, webSubmesh: 1, shaftSubmesh: 2, toothedGrooves: true);
            return mk.BuildMesh("LickerIn_Drum_Mesh", 38f);
        }

        // 机架与暗色金属
        private static Mesh BuildMainCylinderUndercasingMesh(Vector2 mainC)
        {
            var mk = new TrainAR_MeshKit();
            // 贴近滚筒底部的弧形网板
            mk.AddCurvedArchShellXY(mainC, 0.642f, 0.678f, 214f, 326f, 24, -0.47f, 0.47f, 0, 1, 1, 0.78f);
            // 底部横筋
            for (int i = 0; i < 5; i++)
            {
                float ang = Mathf.Lerp(226f, 314f, i / 4f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(mainC.x + Mathf.Cos(ang) * 0.695f, mainC.y + Mathf.Sin(ang) * 0.695f, 0f);
                mk.AddBeveledBox(p, new Vector3(0.032f, 0.048f, 0.92f), 0.005f,
                    Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg), 1, 0.75f, 0.92f);
            }
            return mk.BuildMesh("MainCylinder_Undercasing", 36f);
        }

        // 针布与机架分槽
        private static Mesh BuildMainCylinderDrumMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddIndustrialDrumZ(Vector3.zero, radius: 0.62f, length: 0.96f, radialSegments: 56,
                spokeCount: 6, shaftRadius: 0.075f, shaftOverhang: 0.13f,
                drumSubmesh: 0, webSubmesh: 1, shaftSubmesh: 2, toothedGrooves: false);
            return mk.BuildMesh("MainCylinder_Drum_Mesh", 38f);
        }

        // 框架与暗色金属
        private static Mesh BuildFlatTrackStructureMesh(Vector2 mainC)
        {
            var mk = new TrainAR_MeshKit();

            // 两侧盖板曲轨
            mk.AddCurvedArchShellXY(mainC, 0.645f, 0.708f, 36f, 144f, 26, -0.525f, -0.482f, 0, 0, 1, 0.85f);
            mk.AddCurvedArchShellXY(mainC, 0.645f, 0.708f, 36f, 144f, 26,  0.482f,  0.525f, 0, 0, 1, 0.85f);

            // 上行回程导轨
            mk.AddBeveledBox(new Vector3(-0.04f, 1.90f, -0.505f), new Vector3(1.16f, 0.048f, 0.042f), 0.006f, null, 0);
            mk.AddBeveledBox(new Vector3(-0.04f, 1.90f,  0.505f), new Vector3(1.16f, 0.048f, 0.042f), 0.006f, null, 0);

            // 前端隔距调节螺钉
            float[] adjDegs = { 55f, 90f, 125f };
            foreach (float deg in adjDegs)
            {
                float rad = deg * Mathf.Deg2Rad;
                Vector3 pFront = new Vector3(mainC.x + Mathf.Cos(rad) * 0.735f, mainC.y + Mathf.Sin(rad) * 0.735f, -0.505f);
                mk.AddBeveledCylinder(pFront, 0.022f, 0.08f, 10, 0.004f, Quaternion.Euler(0f, 0f, deg - 90f), 2);
            }

            // 上部两个回程导轮
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);
            mk.AddBeveledCylinder(new Vector3(-0.28f, 1.85f, 0f), 0.055f, 1.04f, 20, 0.008f, axisZ, 1);
            mk.AddBeveledCylinder(new Vector3( 0.20f, 1.85f, 0f), 0.055f, 1.04f, 20, 0.008f, axisZ, 1);

            // 前端三角支座
            float[] sx = { -0.62f, 0.54f };
            foreach (float x in sx)
            {
                mk.AddBeveledBox(new Vector3(x, 1.72f, -0.505f), new Vector3(0.085f, 0.40f, 0.055f), 0.008f, null, 0);
                mk.AddBeveledBox(new Vector3(x, 1.72f,  0.505f), new Vector3(0.085f, 0.40f, 0.055f), 0.008f, null, 0);
            }

            return mk.BuildMesh("Flats_TrackStructure", 36f);
        }

        private static Mesh BuildFlatSprocketPairMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddGearZ(new Vector3(0, 0, -0.505f), 0.115f, 0.045f, 12, 0.024f, 0.048f, 0);
            mk.AddGearZ(new Vector3(0, 0,  0.505f), 0.115f, 0.045f, 12, 0.024f, 0.048f, 0);
            mk.AddBeveledCylinder(Vector3.zero, 0.032f, 1.14f, 16, 0.005f, Quaternion.Euler(90f, 0f, 0f), 1);
            return mk.BuildMesh("FlatSprocketPair_Mesh", 36f);
        }

        // 单块回转盖板的刚性截面
        private static Mesh BuildSingleFlatBarMesh()
        {
            var mk = new TrainAR_MeshKit();
            // 朝向锡林的针布底板
            mk.AddBeveledBox(new Vector3(0f, -0.012f, 0f), new Vector3(0.058f, 0.020f, 0.96f), 0.003f, null, 1, 0.80f, 0.94f);
            // 沿正 Y 的铝制加强筋
            mk.AddBeveledBox(new Vector3(0f, 0.018f, 0f), new Vector3(0.024f, 0.044f, 0.98f), 0.004f, null, 0, 0.90f, 1.0f);
            // 两端链节与滑靴
            mk.AddBeveledBox(new Vector3(0f, 0.002f, -0.505f), new Vector3(0.064f, 0.036f, 0.045f), 0.005f, null, 1);
            mk.AddBeveledBox(new Vector3(0f, 0.002f,  0.505f), new Vector3(0.064f, 0.036f, 0.045f), 0.005f, null, 1);
            return mk.BuildMesh("FlatTopBar_Mesh", 36f);
        }

        // 针布与框架
        private static Mesh BuildDofferDrumMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddIndustrialDrumZ(Vector3.zero, radius: 0.35f, length: 0.96f, radialSegments: 44,
                spokeCount: 5, shaftRadius: 0.056f, shaftOverhang: 0.12f,
                drumSubmesh: 0, webSubmesh: 1, shaftSubmesh: 2, toothedGrooves: false);
            return mk.BuildMesh("Doffer_Drum_Mesh", 38f);
        }

        // 喇叭口使用铜色材质
        private static Mesh BuildCondenserAndBracketsMesh(Vector2 stripC, Vector2 calUp, Vector2 calLow)
        {
            var mk = new TrainAR_MeshKit();

            // 扩口集棉喇叭
            Vector2[] trumpetProfile = new Vector2[]
            {
                new Vector2(0.092f, -0.075f),
                new Vector2(0.088f, -0.055f),
                new Vector2(0.052f, -0.015f),
                new Vector2(0.034f,  0.035f),
                new Vector2(0.038f,  0.065f),
                new Vector2(0.022f,  0.065f),
                new Vector2(0.022f, -0.050f),
                new Vector2(0.074f, -0.075f),
            };
            Quaternion alongX = Quaternion.Euler(0f, 0f, -90f);
            mk.AddLathe(trumpetProfile, 24, new Vector3(1.495f, 0.86f, 0f), alongX, 0, 0.88f, 1.0f);

            // 剥棉罗拉侧支板
            mk.AddBeveledBox(new Vector3(stripC.x, stripC.y, -0.50f), new Vector3(0.14f, 0.14f, 0.06f), 0.01f, null, 1);
            mk.AddBeveledBox(new Vector3(stripC.x, stripC.y,  0.50f), new Vector3(0.14f, 0.14f, 0.06f), 0.01f, null, 1);

            // 压辊框架
            mk.AddBeveledBox(new Vector3(calUp.x, 0.86f, -0.22f), new Vector3(0.19f, 0.34f, 0.06f), 0.01f, null, 1);
            mk.AddBeveledBox(new Vector3(calUp.x, 0.86f,  0.22f), new Vector3(0.19f, 0.34f, 0.06f), 0.01f, null, 1);
            // 调压旋钮与弹簧
            float[] calZs = { -0.22f, 0.22f };
            foreach (float cz in calZs)
            {
                mk.AddBeveledCylinder(new Vector3(calUp.x, 1.07f, cz), 0.022f, 0.11f, 14, 0.004f, null, 2);
                for (int r = 0; r < 4; r++)
                    mk.AddBeveledCylinder(new Vector3(calUp.x, 1.038f + r * 0.017f, cz), 0.036f, 0.009f, 14, 0.002f, null, 0);
                mk.AddBeveledCylinder(new Vector3(calUp.x, 1.125f, cz), 0.038f, 0.022f, 6, 0.004f, null, 2);
            }

            return mk.BuildMesh("CondenserTrumpet_Mesh", 36f);
        }

        // 棉网纹理需独立滚动
        private static Mesh BuildCottonWebAndSliverMesh(Vector2 dofferC, Vector2 stripC, Vector2 calUp, Vector2 coilerXZ)
        {
            var mk = new TrainAR_MeshKit();

            // 从道夫表面剥离的连续棉网
            var webPts = new List<Vector2>();
            var webHalfW = new List<float>();

            // 从 105 度至 12 度贴合道夫圆弧
            for (int i = 0; i <= 10; i++)
            {
                float ang = Mathf.Lerp(105f, 12f, i / 10f) * Mathf.Deg2Rad;
                webPts.Add(dofferC + new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * 0.362f);
                webHalfW.Add(0.43f);
            }
            // 跨过剥棉罗拉后向喇叭口收拢
            webPts.Add(new Vector2(stripC.x, stripC.y + 0.085f)); webHalfW.Add(0.39f);
            webPts.Add(new Vector2(1.43f, 0.89f));                webHalfW.Add(0.24f);
            webPts.Add(new Vector2(1.47f, 0.865f));               webHalfW.Add(0.085f);
            webPts.Add(new Vector2(1.52f, 0.86f));                webHalfW.Add(0.028f);

            mk.AddTaperedRibbonXY(webPts.ToArray(), webHalfW.ToArray(), 0.018f, 0);

            // 出口形成连续圆形生条
            Vector3[] sliverPath = new Vector3[]
            {
                new Vector3(1.52f, 0.86f, 0.00f),
                new Vector3(1.57f, 0.89f, 0.07f),
                new Vector3(1.58f, 1.08f, 0.16f),
                new Vector3(1.60f, 1.32f, 0.22f),
                new Vector3(1.68f, 1.54f, 0.16f),
                new Vector3(1.83f, 1.62f, 0.06f),
                new Vector3(coilerXZ.x, 1.60f, 0.00f),
                new Vector3(coilerXZ.x, 1.50f, 0.00f),
            };
            float[] sliverRadii = new float[sliverPath.Length];
            for (int i = 0; i < sliverRadii.Length; i++) sliverRadii[i] = 0.023f;
            mk.AddSweptTube(sliverPath, sliverRadii, 12, 1, false, true, 2.2f, 0.98f);

            return mk.BuildMesh("CottonWeb_Mesh", 42f);
        }

        // 外壳与黄色饰条
        private static Mesh BuildCoilerAndSliverCanMesh(Vector2 coilerXZ)
        {
            var mk = new TrainAR_MeshKit();
            Vector3 cBase = new Vector3(coilerXZ.x, 0f, coilerXZ.y);

            // 圈条支架与底座
            mk.AddBeveledBox(new Vector3(coilerXZ.x - 0.12f, 0.72f, 0.44f), new Vector3(0.24f, 1.38f, 0.16f), 0.018f, null, 5, 0.82f, 0.98f);
            mk.AddBeveledBox(new Vector3(coilerXZ.x - 0.12f, 0.06f, 0.44f), new Vector3(0.36f, 0.12f, 0.28f), 0.014f, null, 5, 0.78f, 0.94f);
            // 伸到条筒上方的悬臂
            mk.AddBeveledBox(new Vector3(coilerXZ.x - 0.06f, 1.36f, 0.18f), new Vector3(0.36f, 0.14f, 0.66f), 0.018f, null, 0, 0.90f, 1.0f);
            // 圆柱圈条头外壳
            mk.AddBeveledCylinder(cBase + new Vector3(0f, 1.37f, 0f), 0.34f, 0.22f, 36, 0.02f, null, 0);
            mk.AddBeveledCylinder(cBase + new Vector3(0f, 1.48f, 0f), 0.355f, 0.048f, 36, 0.01f, null, 1);
            // 顶部导条口
            mk.AddBeveledCylinder(cBase + new Vector3(0f, 1.54f, 0f), 0.085f, 0.09f, 20, 0.012f, null, 3);

            // 中空剖视筒壁
            float canR = 0.33f;
            float canWall = 0.024f;
            float canH = 1.12f;

            Vector2[] canProfile = new Vector2[]
            {
                new Vector2(canR - canWall, 0.08f),
                new Vector2(canR, 0.08f),
                new Vector2(canR, canH - 0.04f),
                new Vector2(canR - canWall, canH - 0.04f),
                new Vector2(canR - canWall, 0.08f),
            };
            mk.AddLathe(canProfile, 36, cBase, Quaternion.identity,
                submesh: 2, aoMin: 0.84f, aoMax: 1.0f, uRepeat: 1.0f, vRepeat: 1.0f,
                startAngleDeg: -18f, endAngleDeg: 238f, capCutEnds: true, cutSubmesh: 4);

            // 不锈钢筒口
            Vector2[] rimProfile = new Vector2[]
            {
                new Vector2(canR - canWall - 0.006f, canH - 0.045f),
                new Vector2(canR + 0.014f, canH - 0.045f),
                new Vector2(canR + 0.014f, canH + 0.008f),
                new Vector2(canR - canWall - 0.006f, canH + 0.008f),
                new Vector2(canR - canWall - 0.006f, canH - 0.045f),
            };
            mk.AddLathe(rimProfile, 36, cBase, Quaternion.identity,
                submesh: 3, aoMin: 0.92f, aoMax: 1.0f, uRepeat: 1f, vRepeat: 1f,
                startAngleDeg: -18f, endAngleDeg: 238f, capCutEnds: true, cutSubmesh: 4);

            // 带脚轮的圆形底板
            mk.AddBeveledCylinder(cBase + new Vector3(0f, 0.045f, 0f), canR + 0.012f, 0.09f, 36, 0.012f, null, 5);

            return mk.BuildMesh("CoilerFrameAndCan_Mesh", 40f);
        }

        // 动态原料与输出物网格
        private static Transform[] SpawnDynamicInstances(Transform parent, string baseName, int count, Mesh mesh, Material mat)
        {
            var list = new Transform[count];
            for (int i = 0; i < count; i++)
            {
                var go = new GameObject($"{baseName}_{i:D2}");
                go.transform.SetParent(parent, false);
                go.AddComponent<MeshFilter>().sharedMesh = mesh;
                var mr = go.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { mat };
                mr.shadowCastingMode = ShadowCastingMode.On;
                mr.receiveShadows = true;
                list[i] = go.transform;
            }
            return list;
        }

        private static Mesh BuildSingleFeedBattLayerMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddOrganicPillow(Vector3.zero, new Vector3(0.125f, 0.088f, 0.39f), 1.7f, 0);
            return mk.BuildMesh("FeedBattLayer_Mesh", 55f);
        }

        private static Mesh BuildImpurityMoteMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddIcosphere(Vector3.zero, new Vector3(0.022f, 0.012f, 0.018f), 0, 0, 0.92f);
            return mk.BuildMesh("ImpurityMote_Mesh", 30f);
        }

        private static Mesh BuildCardingTuftMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddIcosphere(Vector3.zero, new Vector3(0.032f, 0.016f, 0.042f), 1, 0, 0.98f);
            return mk.BuildMesh("CardingTuft_Mesh", 55f);
        }

        private static Mesh BuildSliverPulseNodeMesh()
        {
            var mk = new TrainAR_MeshKit();
            // 沿棉条移动的渐缩纤维
            mk.AddIcosphere(Vector3.zero, new Vector3(0.029f, 0.029f, 0.052f), 1, 0, 0.98f);
            return mk.BuildMesh("SliverPulseNode_Mesh", 55f);
        }

        private static Mesh BuildNepDefectMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddIcosphere(Vector3.zero, new Vector3(0.018f, 0.014f, 0.018f), 1, 0, 0.95f);
            return mk.BuildMesh("NepDefect_Mesh", 50f);
        }

        private static Mesh BuildSliverFollowerPlateMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledCylinder(Vector3.zero, 0.292f, 0.032f, 32, 0.006f, null, 0);
            return mk.BuildMesh("SliverFollowerPlate_Mesh", 36f);
        }

        private static Mesh BuildCanInternalSpringMesh()
        {
            // 单位高度的六圈螺旋弹簧
            var mk = new TrainAR_MeshKit();
            int turns = 6;
            int totalPts = turns * 18;
            var pts = new Vector3[totalPts];
            var radii = new float[totalPts];
            for (int i = 0; i < totalPts; i++)
            {
                float t = i / (float)(totalPts - 1);
                float ang = t * turns * Mathf.PI * 2f;
                float r = 0.145f;
                pts[i] = new Vector3(Mathf.Cos(ang) * r, t, Mathf.Sin(ang) * r);
                radii[i] = 0.014f;
            }
            mk.AddSweptTube(pts, radii, 8, 0, false, true, 4f, 0.90f);
            return mk.BuildMesh("CanInternalSpring_Mesh", 45f);
        }

        private static Mesh BuildSingleSliverCoilLayerMesh(int layerIdx)
        {
            // 完整一周的偏心棉条轨迹
            var mk = new TrainAR_MeshKit();
            int segs = 28;
            float phase = layerIdx * 0.72f;
            float eccX = Mathf.Cos(phase) * 0.048f;
            float eccZ = Mathf.Sin(phase) * 0.048f;
            var pts = new Vector3[segs];
            var radii = new float[segs];
            for (int s = 0; s < segs; s++)
            {
                float ang = (s / (float)segs) * Mathf.PI * 2f;
                float loopR = 0.185f + Mathf.Sin(ang * 2f) * 0.018f;
                pts[s] = new Vector3(eccX + Mathf.Cos(ang) * loopR, (s / (float)segs) * 0.012f, eccZ + Mathf.Sin(ang) * loopR);
                radii[s] = 0.034f;
            }
            mk.AddSweptTube(pts, radii, 10, 0, closedLoop: true, capEnds: false, uvVScale: 2.5f, ao: 0.96f);
            return mk.BuildMesh($"SliverCoilLayer_{layerIdx:D2}_Mesh", 45f);
        }

        private static Mesh BuildCoilerLiveStrandMesh()
        {
            // 沿 Y 轴居中的单位长度棉条
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledCylinder(Vector3.zero, 0.026f, 1.0f, 12, 0.004f, null, 0, 1f, 3f);
            return mk.BuildMesh("CoilerLiveStrand_Mesh", 45f);
        }

        private static Renderer SpawnBeaconLens(Transform parent, string name, Vector3 localPos, Mesh mesh, Material mat)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterials = new[] { mat };
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            return mr;
        }

        private static Mesh BuildBeaconLensMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledCylinder(Vector3.zero, 0.0445f, 0.066f, 20, 0.006f, null, 0);
            return mk.BuildMesh("BeaconLensOverlay_Mesh", 45f);
        }

        private static Mesh BuildJamCottonClumpMesh()
        {
            // 缠结棉团
            var mk = new TrainAR_MeshKit();
            mk.AddOrganicPillow(new Vector3(-0.05f, 0.04f, -0.06f), new Vector3(0.125f, 0.130f, 0.21f), 2.3f, 0);
            mk.AddOrganicPillow(new Vector3(0.08f, 0.07f, -0.10f), new Vector3(0.115f, 0.105f, 0.22f), 5.1f, 0);
            mk.AddOrganicPillow(new Vector3(0.08f, -0.09f, -0.05f), new Vector3(0.105f, 0.092f, 0.20f), 8.4f, 0);
            mk.AddIcosphere(new Vector3(-0.14f, 0.06f, -0.15f), new Vector3(0.075f, 0.068f, 0.085f), 1, 0, 0.96f);
            mk.AddIcosphere(new Vector3(0.10f, 0.02f, -0.22f), new Vector3(0.072f, 0.078f, 0.080f), 1, 0, 0.96f);
            return mk.BuildMesh("FaultJamClump_Mesh", 55f);
        }

        private static Mesh BuildCanOverflowMassMesh()
        {
            // 溢出的棉条
            var mk = new TrainAR_MeshKit();
            mk.AddOrganicPillow(new Vector3(0.00f, 0.03f, -0.06f), new Vector3(0.24f, 0.085f, 0.22f), 3.2f, 0);
            mk.AddOrganicPillow(new Vector3(0.09f, 0.09f, -0.13f), new Vector3(0.16f, 0.080f, 0.16f), 6.7f, 0);
            mk.AddOrganicPillow(new Vector3(-0.08f, 0.07f, -0.15f), new Vector3(0.15f, 0.075f, 0.14f), 9.1f, 0);
            // 挂在筒外的条圈
            Vector3[] spillPath = new Vector3[]
            {
                new Vector3(0.04f, 0.14f, -0.04f),
                new Vector3(0.15f, 0.08f, -0.22f),
                new Vector3(0.08f, -0.04f, -0.34f),
                new Vector3(-0.08f, -0.11f, -0.33f),
                new Vector3(-0.17f, 0.02f, -0.24f),
                new Vector3(-0.06f, 0.11f, -0.08f),
            };
            float[] spillR = { 0.036f, 0.038f, 0.040f, 0.038f, 0.036f, 0.034f };
            mk.AddSweptTube(spillPath, spillR, 10, 0, closedLoop: false, capEnds: true, uvVScale: 2.5f, ao: 0.96f);
            return mk.BuildMesh("FaultOverflowMass_Mesh", 55f);
        }

        // 钢与铜色材质
        private static Mesh BuildCoilerDiscMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledCylinder(Vector3.zero, 0.29f, 0.042f, 32, 0.008f, null, 0);
            // 偏心斜向出条口
            mk.AddBeveledCylinder(new Vector3(0.08f, -0.02f, -0.02f), 0.042f, 0.09f, 16, 0.008f, Quaternion.Euler(0f, 0f, -16f), 1);
            return mk.BuildMesh("CoilerDisc_Mesh", 36f);
        }

        // 浅灰壳体与机架
        private static Mesh BuildConsoleAndDuctsMesh(Vector2 mainC)
        {
            var mk = new TrainAR_MeshKit();

            // 可转向操作屏
            Vector3 armBase = new Vector3(1.28f, 1.24f, -0.66f);
            mk.AddBeveledCylinder(armBase, 0.030f, 0.30f, 14, 0.005f, null, 1);
            Vector3 hmiCenter = new Vector3(1.30f, 1.46f, -0.71f);
            Quaternion hmiRot = Quaternion.Euler(-14f, 160f, 0f); // 朝向前右上方
            mk.AddBeveledBox(hmiCenter, new Vector3(0.40f, 0.29f, 0.062f), 0.014f, hmiRot, 1, 0.88f, 1.0f);

            // 屏幕四边形使用完整纹理坐标
            Vector3 scrO = hmiCenter + hmiRot * new Vector3(0f, 0.015f, 0.034f);
            Vector3 r = hmiRot * Vector3.right * 0.168f;
            Vector3 u = hmiRot * Vector3.up * 0.106f;
            mk.AddQuadUV(scrO - r - u, scrO + r - u, scrO + r + u, scrO - r + u,
                new Vector2(1, 0), new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), 3, 1.0f, true);

            // 绿色启动按钮与急停按钮
            Vector3 eStopPos = hmiCenter + hmiRot * new Vector3(-0.13f, -0.114f, 0.038f);
            mk.AddBeveledCylinder(eStopPos, 0.023f, 0.016f, 14, 0.003f, hmiRot * Quaternion.Euler(90f, 0f, 0f), 4);
            mk.AddBeveledCylinder(eStopPos + hmiRot * new Vector3(0, 0, 0.015f), 0.018f, 0.018f, 14, 0.005f, hmiRot * Quaternion.Euler(90f, 0f, 0f), 7);
            Vector3 startPos = hmiCenter + hmiRot * new Vector3(-0.07f, -0.114f, 0.036f);
            mk.AddBeveledCylinder(startPos, 0.014f, 0.014f, 12, 0.003f, hmiRot * Quaternion.Euler(90f, 0f, 0f), 5);

            // 上方负压管道
            mk.AddBeveledBox(new Vector3(mainC.x, 2.21f, 0.18f), new Vector3(0.50f, 0.09f, 0.44f), 0.016f, null, 0);
            Vector3[] ductPath = new Vector3[]
            {
                new Vector3(mainC.x, 2.23f, 0.18f),
                new Vector3(mainC.x, 2.38f, 0.18f),
                new Vector3(mainC.x - 0.08f, 2.46f, 0.24f),
                new Vector3(mainC.x - 0.26f, 2.49f, 0.34f),
                new Vector3(mainC.x - 0.46f, 2.49f, 0.42f),
            };
            float[] ductR = { 0.115f, 0.112f, 0.112f, 0.112f, 0.112f };
            mk.AddSweptTube(ductPath, ductR, 24, 0, false, true, 1.0f, 0.96f);

            // 带螺栓的环形法兰
            mk.AddBeveledCylinder(new Vector3(mainC.x, 2.32f, 0.18f), 0.148f, 0.034f, 24, 0.006f, null, 1);
            for (int b = 0; b < 8; b++)
            {
                float a = (b / 8f) * Mathf.PI * 2f;
                mk.AddBeveledCylinder(new Vector3(mainC.x + Mathf.Cos(a) * 0.132f, 2.342f, 0.18f + Mathf.Sin(a) * 0.132f), 0.011f, 0.016f, 6, 0.002f, null, 2);
            }
            mk.AddBeveledCylinder(new Vector3(mainC.x - 0.46f, 2.49f, 0.42f), 0.148f, 0.034f, 24, 0.006f, Quaternion.Euler(0f, -22f, 90f), 1);

            // 三色信号塔
            Vector3 towerBase = new Vector3(0.54f, 2.13f, 0.38f);
            mk.AddBeveledCylinder(towerBase + new Vector3(0, 0.07f, 0), 0.018f, 0.16f, 12, 0.003f, null, 2);
            mk.AddBeveledCylinder(towerBase + new Vector3(0, 0.18f, 0), 0.042f, 0.068f, 18, 0.006f, null, 5); // 绿色
            mk.AddBeveledCylinder(towerBase + new Vector3(0, 0.25f, 0), 0.042f, 0.068f, 18, 0.006f, null, 6); // 黄色
            mk.AddBeveledCylinder(towerBase + new Vector3(0, 0.32f, 0), 0.042f, 0.068f, 18, 0.006f, null, 7); // 红色
            mk.AddBeveledCylinder(towerBase + new Vector3(0, 0.365f, 0), 0.044f, 0.022f, 18, 0.005f, null, 2); // 顶盖

            return mk.BuildMesh("ConsoleAndDucts_Mesh", 36f);
        }

        // 机架与深色金属
        private static Mesh BuildDriveTrainMesh(Vector2 lickerC, Vector2 mainC, Vector2 dofferC)
        {
            var mk = new TrainAR_MeshKit();
            float zPlane = 0.75f;
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);

            // 后侧带散热筋的驱动电机
            Vector3 motorPos = new Vector3(-0.62f, 0.48f, 0.52f);
            mk.AddBeveledCylinder(motorPos, 0.18f, 0.42f, 24, 0.02f, axisZ, 0);
            for (int f = 0; f < 10; f++)
            {
                float ang = (f / 10f) * 360f;
                float rad = ang * Mathf.Deg2Rad;
                Vector3 fp = motorPos + new Vector3(Mathf.Cos(rad) * 0.188f, Mathf.Sin(rad) * 0.188f, 0f);
                mk.AddBeveledBox(fp, new Vector3(0.025f, 0.016f, 0.34f), 0.003f, Quaternion.Euler(0, 0, ang), 1);
            }
            mk.AddBeveledBox(motorPos + new Vector3(0f, 0.20f, -0.02f), new Vector3(0.14f, 0.09f, 0.15f), 0.01f, null, 4);

            // 连接后轴承的轴头
            mk.AddBeveledCylinder(new Vector3(mainC.x, mainC.y, 0.65f), 0.072f, 0.28f, 20, 0.008f, axisZ, 2);
            mk.AddBeveledCylinder(new Vector3(lickerC.x, lickerC.y, 0.65f), 0.048f, 0.26f, 18, 0.008f, axisZ, 2);
            mk.AddBeveledCylinder(new Vector3(dofferC.x, dofferC.y, 0.65f), 0.056f, 0.26f, 18, 0.008f, axisZ, 2);

            // 锡林飞轮带轮
            mk.AddBeveledCylinder(new Vector3(mainC.x, mainC.y, zPlane), 0.29f, 0.075f, 32, 0.012f, axisZ, 2);
            mk.AddBeveledCylinder(new Vector3(mainC.x, mainC.y, zPlane + 0.02f), 0.22f, 0.095f, 24, 0.008f, axisZ, 1);

            mk.AddBeveledCylinder(new Vector3(lickerC.x, lickerC.y, zPlane), 0.14f, 0.07f, 24, 0.01f, axisZ, 2);
            mk.AddGearZ(new Vector3(dofferC.x, dofferC.y, zPlane), 0.20f, 0.06f, 20, 0.024f, 0.07f, 1);
            mk.AddGearZ(new Vector3(0.56f, 0.84f, zPlane), 0.14f, 0.055f, 14, 0.022f, 0.05f, 4);

            // 张紧的三角带闭环
            AddBeltLoop(mk, new Vector2(-0.62f, 0.48f), 0.115f, mainC, 0.295f, zPlane, 3);
            AddBeltLoop(mk, lickerC, 0.145f, mainC, 0.24f, zPlane + 0.05f, 3);

            return mk.BuildMesh("DriveTrain_Static_Mesh", 36f);
        }

        private static void AddBeltLoop(TrainAR_MeshKit mk, Vector2 c0, float r0, Vector2 c1, float r1, float z, int submesh)
        {
            Vector2 dir = (c1 - c0).normalized;
            float baseAng = Mathf.Atan2(dir.y, dir.x);
            var pts = new List<Vector3>();

            // 绕第二轮的前半圆
            for (int i = 0; i <= 10; i++)
            {
                float a = baseAng - Mathf.PI * 0.5f + (i / 10f) * Mathf.PI;
                pts.Add(new Vector3(c1.x + Mathf.Cos(a) * r1, c1.y + Mathf.Sin(a) * r1, z));
            }
            // 绕第一轮的后半圆
            for (int i = 0; i <= 10; i++)
            {
                float a = baseAng + Mathf.PI * 0.5f + (i / 10f) * Mathf.PI;
                pts.Add(new Vector3(c0.x + Mathf.Cos(a) * r0, c0.y + Mathf.Sin(a) * r0, z));
            }

            float[] radii = new float[pts.Count];
            for (int i = 0; i < radii.Length; i++) radii[i] = 0.018f;
            mk.AddSweptTube(pts.ToArray(), radii, 8, submesh, closedLoop: true, capEnds: false, 1f, 0.90f);
        }

        private static Mesh BuildPulleyMesh(float radius, float width)
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);
            mk.AddBeveledCylinder(Vector3.zero, radius, width, 24, 0.01f, axisZ, 0);
            mk.AddBeveledCylinder(Vector3.zero, radius * 0.45f, width * 1.3f, 16, 0.006f, axisZ, 1);
            return mk.BuildMesh("MotorPulley_Mesh", 36f);
        }

        // 独立写实展厅
        private static VolumeProfile CreateOrUpdateShowroomVolumeProfile()
        {
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            profile.components.Clear();

            var tonemap = profile.Add<Tonemapping>(true);
            tonemap.mode.overrideState = true;
            tonemap.mode.value = TonemappingMode.ACES;

            var bloom = profile.Add<Bloom>(true);
            bloom.threshold.overrideState = true;
            bloom.threshold.value = 1.52f; // 仅让高亮灯具产生泛光
            bloom.intensity.overrideState = true;
            bloom.intensity.value = 0.22f;
            bloom.scatter.overrideState = true;
            bloom.scatter.value = 0.56f;

            var colorAdj = profile.Add<ColorAdjustments>(true);
            colorAdj.postExposure.overrideState = true;
            colorAdj.postExposure.value = 0.08f; // 设置明亮的展厅背景
            colorAdj.contrast.overrideState = true;
            colorAdj.contrast.value = 5f;
            colorAdj.saturation.overrideState = true;
            colorAdj.saturation.value = 5f;

            EditorUtility.SetDirty(profile);
            return profile;
        }

        private static void BuildShowcaseScene(GameObject realisticCardingPrefab)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            var factoryCube = AssetDatabase.LoadAssetAtPath<Cubemap>(TrainAR_PbrTextureGenerator.CubemapPath);

            // 展厅照明
            RenderSettings.skybox = null;
            RenderSettings.defaultReflectionMode = DefaultReflectionMode.Custom;
            RenderSettings.customReflectionTexture = factoryCube;
            RenderSettings.reflectionIntensity = 0.95f;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.72f, 0.78f, 0.86f, 1f);
            RenderSettings.ambientEquatorColor = new Color(0.56f, 0.62f, 0.70f, 1f);
            RenderSettings.ambientGroundColor = new Color(0.36f, 0.40f, 0.46f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.81f, 0.85f, 0.90f, 1f);
            RenderSettings.fogStartDistance = 11.5f;
            RenderSettings.fogEndDistance = 30.0f;

            // 默认使用环氧地面
            var floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "Showroom_Floor";
            floor.transform.position = Vector3.zero;
            floor.transform.localScale = new Vector3(8f, 1f, 8f);
            var floorMr = floor.GetComponent<MeshRenderer>();
            floorMr.sharedMaterial = _pbrShowroomFloor;
            floorMr.shadowCastingMode = ShadowCastingMode.Off;
            floorMr.receiveShadows = true;

            // 暖白主方向光
            var keyGo = new GameObject("Studio_KeyLight");
            var keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.98f, 0.95f, 1f);
            keyLight.intensity = 1.40f;
            keyLight.shadows = LightShadows.Soft;
            keyLight.shadowStrength = 0.68f;
            keyLight.shadowBias = 0.02f;
            keyLight.shadowNormalBias = 0.20f;
            keyGo.transform.rotation = Quaternion.Euler(35f, -52f, 0f);

            // 冷色轮廓补光
            var fillGo = new GameObject("Studio_RimFillLight");
            var fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.78f, 0.89f, 1.0f, 1f);
            fillLight.intensity = 0.46f;
            fillLight.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(26f, 138f, 0f);

            // 全局色调映射
            var volGo = new GameObject("Showroom_GlobalVolume");
            var volume = volGo.AddComponent<Volume>();
            volume.isGlobal = true;
            volume.priority = 1f;
            volume.sharedProfile = CreateOrUpdateShowroomVolumeProfile();

            // 实例化写实梳棉机
            var machineGo = (GameObject)PrefabUtility.InstantiatePrefab(realisticCardingPrefab);
            machineGo.name = "ST03_CardingMachine_RealisticPBR";
            machineGo.transform.position = Vector3.zero;
            machineGo.transform.rotation = Quaternion.identity;

            // 配置主相机使用专用渲染器
            var camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.81f, 0.85f, 0.90f, 1f);
            cam.fieldOfView = 31f;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 80f;
            cam.allowMSAA = true;
            camGo.AddComponent<AudioListener>();

            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.SetRenderer(2); // 索引 2 对应写实展厅
            urpCam.renderPostProcessing = true;
            urpCam.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            urpCam.antialiasingQuality = AntialiasingQuality.High;

            camGo.transform.position = new Vector3(2.38f, 2.34f, -6.02f);
            camGo.transform.LookAt(new Vector3(0.08f, 0.96f, 0f));

            // 绑定写实与教学风格切换
            var switcher = machineGo.GetComponent<TrainAR_StyleSwitcher>();
            if (switcher != null)
            {
                switcher.activeStyle = VisualRenderStyle.RealisticPBR;
                switcher.targetCamera = cam;
                switcher.floorRenderer = floorMr;
                switcher.floorRealisticPbr = _pbrShowroomFloor;
                switcher.floorTrainArStudio = _matStudioFloor;
                switcher.factoryReflectionCubemap = factoryCube;
                switcher.keyLight = keyLight;
                switcher.fillLight = fillLight;
                switcher.postProcessVolume = volume;
                switcher.materialPairs = BuildMaterialStylePairs();
                switcher.ApplyStyle(VisualRenderStyle.RealisticPBR);
            }

            // 挂接交互教学控制器
            var ctrlGo = new GameObject("TrainAR_ShowcaseController");
            var ctrl = ctrlGo.AddComponent<TrainAR_ShowcaseController>();
            ctrl.targetCamera = cam;
            ctrl.cardingAnimator = machineGo.GetComponent<TrainAR_CardingAnimator>();
            ctrl.materialFlowAnimator = machineGo.GetComponent<TrainAR_MaterialFlowAnimator>();
            ctrl.styleSwitcher = switcher;
            ctrl.uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/Fonts/CNC_Sans_Regular_SDF.asset");
            ctrl.uiFontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/Fonts/CNC_Sans_Bold_SDF.asset");
            ctrl.spCardGlass = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/Sprites/StyleA/va_card_glass.png");
            ctrl.spSubcard = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/Sprites/StyleA/va_subcard.png");
            ctrl.spPillGlass = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/Sprites/StyleA/va_pill_glass.png");
            ctrl.spPillActiveSky = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/Sprites/StyleA/va_pill_active_sky.png");
            ctrl.spPillActiveWhite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/Sprites/StyleA/va_pill_active_white.png");
            ctrl.spPillIdle = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/Sprites/StyleA/va_pill_idle.png");
            ctrl.spPillGreen = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/Sprites/StyleA/va_pill_green.png");
            ctrl.spPillDanger = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Project/UI/Sprites/StyleA/va_pill_danger.png");
            ctrl.defaultPivot = new Vector3(0.08f, 0.96f, 0f);
            ctrl.defaultYaw = 158f;
            ctrl.defaultPitch = 13.0f;
            ctrl.defaultDistance = 6.45f;

            EditorSceneManager.MarkSceneDirty(scene);
            EditorSceneManager.SaveScene(scene, ScenePath);
        }
    }
}
