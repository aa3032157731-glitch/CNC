using CNC.TrainAR;
using CNC.TrainAR.Editor;
using UnityEditor;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>生成除杂机的剖视机架、打手、筛分和检测部件。</summary>
    public static class ST02_CleanerBuilder
    {
        public const string PrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST02_Cleaner_PBR.prefab";
        private const string MeshSub = "ST02_Cleaner";

        public static GameObject BuildPrefab()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();

            var root = new GameObject("ST02_Cleaner_PBR");
            var anim = root.AddComponent<ST02_CleanerAnimator>();

            Mesh tuftMesh = FactoryUpgradeSharedKit.BuildFluffyCottonTuftMesh(MeshSub, "ST02_CottonTuft_Mesh", 0.068f);
            Mesh moteMesh = BuildTrashPieceMesh("ST02_ImpurityMote_Mesh", 0.024f);
            Mesh heavyMesh = BuildTrashPieceMesh("ST02_HeavyTrashChunk_Mesh", 0.048f);

            // 底座和常显后壳
            var baseGo = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00_BaseFrame_Housing");
            var baseMk = new TrainAR_MeshKit();
            // 六个调平脚贴地
            float[] fxs = { -1.52f, 0f, 1.52f };
            float[] fzs = { -0.58f, 0.58f };
            foreach (float fx in fxs)
                foreach (float fz in fzs)
                {
                    baseMk.AddBeveledCylinder(new Vector3(fx, 0.035f, fz), 0.082f, 0.07f, 16, 0.01f, null, 2);
                    baseMk.AddBeveledCylinder(new Vector3(fx, 0.09f, fz), 0.058f, 0.05f, 14, 0.008f, null, 1);
                }
            // 铸铁底台及收集框
            baseMk.AddBeveledBox(new Vector3(0f, 0.22f, 0f), new Vector3(3.38f, 0.22f, 1.34f), 0.024f, null, 0, 0.78f, 0.96f);
            // 后壳与深色内腔
            baseMk.AddBeveledBox(new Vector3(0f, 1.18f, 0.58f), new Vector3(3.26f, 1.78f, 0.14f), 0.022f, null, 3, 0.84f, 1.0f);
            baseMk.AddBeveledBox(new Vector3(0f, 1.15f, 0.48f), new Vector3(2.96f, 1.62f, 0.06f), 0.010f, null, 4);
            // 顶部罩壳
            baseMk.AddBeveledBox(new Vector3(0.02f, 2.08f, 0.04f), new Vector3(1.92f, 0.18f, 1.24f), 0.022f, null, 5);
            // 两端侧板
            baseMk.AddBeveledBox(new Vector3(-1.62f, 1.16f, 0f), new Vector3(0.14f, 1.72f, 1.28f), 0.020f, null, 3);
            baseMk.AddBeveledBox(new Vector3(+1.62f, 1.16f, 0f), new Vector3(0.14f, 1.72f, 1.28f), 0.020f, null, 3);
            baseMk.AddBeveledBox(new Vector3(0f, 0.39f, -0.58f), new Vector3(3.16f, 0.16f, 0.12f), 0.012f, null, 6); // 剖面下缘
            FactoryUpgradeSharedKit.AttachMesh(baseGo, MeshSub, "ST02_BaseHousing_Mesh", baseMk.BuildMesh("BaseHousing", 36f),
                new[] { mats.castIron, mats.blackOxide, mats.rubber, mats.housingWhite, mats.chamberDark, mats.accentTeal, mats.cutawayAlloy });

            // 仅实体模式显示的前门
            var solidDoor = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00B_FrontSolidDoors");
            var sdMk = new TrainAR_MeshKit();
            sdMk.AddBeveledBox(new Vector3(0f, 1.20f, -0.60f), new Vector3(3.14f, 1.56f, 0.09f), 0.020f, null, 0);
            sdMk.AddBeveledBox(new Vector3(-0.78f, 1.22f, -0.65f), new Vector3(0.76f, 1.12f, 0.025f), 0.008f, null, 1);
            sdMk.AddBeveledBox(new Vector3(+0.48f, 1.22f, -0.65f), new Vector3(1.12f, 1.12f, 0.025f), 0.008f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(solidDoor, MeshSub, "ST02_SolidFrontDoor_Mesh", sdMk.BuildMesh("SolidFrontDoor", 36f),
                new[] { mats.housingWhite, mats.panelSilver }, false);
            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "solid_doors",
                displayName = "前检修防护门",
                root = solidDoor.transform,
                hideInCutaway = true,
                onlyInSolid = true
            });

            // 入口凝棉器和法兰
            var p01 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "01_InletCondenser");
            var inMk = new TrainAR_MeshKit();
            // 凝棉室与进料接管
            inMk.AddBeveledBox(new Vector3(-1.30f, 2.18f, 0f), new Vector3(0.68f, 0.62f, 0.96f), 0.020f, null, 0);
            inMk.AddBeveledCylinder(new Vector3(-1.30f, 2.56f, 0f), 0.24f, 0.18f, 22, 0.010f, null, 1);
            inMk.AddBeveledCylinder(new Vector3(-1.30f, 2.66f, 0f), 0.30f, 0.04f, 22, 0.008f, null, 2); // 黄铜入口法兰
            FactoryUpgradeSharedKit.AttachMesh(p01, MeshSub, "ST02_InletCondenser_Mesh", inMk.BuildMesh("InletCondenser", 36f),
                new[] { mats.housingWhite, mats.machinedSteel, mats.machinedBrass });

            // 旋转穿孔尘笼
            var condRot = FactoryUpgradeSharedKit.CreateSubRoot(p01.transform, "CondenserDrum_Rot", new Vector3(-1.30f, 2.04f, 0f));
            var cdMk = new TrainAR_MeshKit();
            cdMk.AddBeveledCylinder(Vector3.zero, 0.20f, 0.82f, 24, 0.010f, Quaternion.Euler(90f, 0f, 0f), 0);
            cdMk.AddBeveledCylinder(Vector3.zero, 0.055f, 1.02f, 16, 0.006f, Quaternion.Euler(90f, 0f, 0f), 1);
            FactoryUpgradeSharedKit.AttachMesh(condRot, MeshSub, "ST02_CondenserDrum_Mesh", cdMk.BuildMesh("CondenserDrum", 38f),
                new[] { mats.machinedSteel, mats.blackOxide }, false);
            anim.condenserDrum = condRot.transform;

            var inletGroup = FactoryUpgradeSharedKit.CreateSubRoot(p01.transform, "DynamicInletFlocks");
            anim.inletCottonFlocks = FactoryUpgradeSharedKit.SpawnDynamicInstances(inletGroup.transform, "InletFlock", 8, tuftMesh, mats.cottonFleece);

            // 故障 C 的入口积棉
            var cPlug = FactoryUpgradeSharedKit.CreateSubRoot(p01.transform, "Fault_CondenserPlug", new Vector3(-1.30f, 1.92f, -0.18f));
            var cpMk = new TrainAR_MeshKit();
            cpMk.AddBeveledBox(Vector3.zero, new Vector3(0.46f, 0.44f, 0.48f), 0.14f, Quaternion.Euler(8f, 16f, -6f), 0);
            FactoryUpgradeSharedKit.AttachMesh(cPlug, MeshSub, "ST02_FaultCondenserPlug_Mesh", cpMk.BuildMesh("FaultCondenserPlug", 50f),
                new[] { mats.cottonFleece }, false);
            cPlug.SetActive(false);
            anim.faultCondenserPlug = cPlug;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "inlet_condenser",
                displayName = "顶部凝棉器与进料箱",
                root = p01.transform,
                explodedOffset = new Vector3(-0.55f, 0.65f, 0f)
            });

            // 透明重杂分离室
            var p02 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "02_HeavyTrashTrap");
            var htMk = new TrainAR_MeshKit();
            // 惯性挡板和重杂通道
            htMk.AddBeveledBox(new Vector3(-1.02f, 1.36f, 0f), new Vector3(0.46f, 0.055f, 0.88f), 0.008f, Quaternion.Euler(0f, 0f, -34f), 0);
            htMk.AddBeveledBox(new Vector3(-1.16f, 0.56f, 0f), new Vector3(0.56f, 0.34f, 0.86f), 0.016f, null, 1); // 重杂箱
            htMk.AddBeveledBox(new Vector3(-1.16f, 0.58f, -0.45f), new Vector3(0.24f, 0.05f, 0.05f), 0.008f, null, 2); // 抽屉把手
            // 观察窗框
            htMk.AddBeveledBox(new Vector3(-1.46f, 1.18f, -0.48f), new Vector3(0.055f, 1.12f, 0.055f), 0.006f, null, 3);
            htMk.AddBeveledBox(new Vector3(-0.86f, 1.18f, -0.48f), new Vector3(0.055f, 1.12f, 0.055f), 0.006f, null, 3);
            FactoryUpgradeSharedKit.AttachMesh(p02, MeshSub, "ST02_HeavyTrashFrame_Mesh", htMk.BuildMesh("HeavyTrashFrame", 36f),
                new[] { mats.machinedSteel, mats.castIron, mats.machinedBrass, mats.accentTeal });

            // 透明观察窗
            var htGlassMk = new TrainAR_MeshKit();
            htGlassMk.AddBeveledBox(new Vector3(-1.16f, 1.18f, -0.48f), new Vector3(0.56f, 1.06f, 0.025f), 0.004f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(p02, MeshSub, "ST02_HeavyTrashAcrylic_Mesh", htGlassMk.BuildMesh("HeavyTrashAcrylic", 36f),
                new[] { mats.acrylicGlass }, false, false);

            var heavyGroup = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "DynamicHeavyTrash");
            anim.heavyTrashChunks = FactoryUpgradeSharedKit.SpawnDynamicInstances(heavyGroup.transform, "HeavyTrash", 10, heavyMesh, mats.impurityMote);

            // 随落杂量上升的杂质堆
            var htMoundGo = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "DynamicHeavyTrashMound", new Vector3(-1.16f, 0.72f, 0f));
            var htmMk = new TrainAR_MeshKit();
            htmMk.AddBeveledBox(new Vector3(0f, 0.12f, 0f), new Vector3(0.46f, 0.24f, 0.68f), 0.08f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(htMoundGo, MeshSub, "ST02_HeavyTrashMound_Mesh", htmMk.BuildMesh("HeavyTrashMound", 45f),
                new[] { mats.impurityMote }, false);
            anim.heavyTrashMound = htMoundGo.transform;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "heavy_trash",
                displayName = "透明重杂惯性分离器",
                root = p02.transform,
                explodedOffset = new Vector3(-0.62f, -0.05f, -0.56f)
            });

            // 初级针齿开松打手
            var p03 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "03_PrimaryBeater");
            var pbRot = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "PrimaryBeater_Rot", new Vector3(-0.32f, 1.14f, 0f));
            Mesh spikedMesh = FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST02_PrimarySpikedBeater_Mesh",
                FactoryUpgradeSharedKit.BuildSpikedBeaterMesh(0.28f, 0.96f, 9, 10, 0.075f));
            pbRot.AddComponent<MeshFilter>().sharedMesh = spikedMesh;
            pbRot.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide, mats.flatAluminum };
            var pbCol = pbRot.AddComponent<BoxCollider>();
            pbCol.size = new Vector3(0.72f, 0.72f, 1.05f);
            anim.primarySpikedBeater = pbRot.transform;

            // 前轴承座
            var ped1Mk = new TrainAR_MeshKit();
            ped1Mk.AddBeveledBox(new Vector3(-0.32f, 0.74f, -0.54f), new Vector3(0.18f, 0.76f, 0.11f), 0.012f, null, 0);
            ped1Mk.AddBeveledCylinder(new Vector3(-0.32f, 1.14f, -0.54f), 0.115f, 0.14f, 20, 0.010f, Quaternion.Euler(90f, 0f, 0f), 1);
            FactoryUpgradeSharedKit.AttachMesh(p03, MeshSub, "ST02_PrimaryPedestal_Mesh", ped1Mk.BuildMesh("PrimaryPedestal", 36f),
                new[] { mats.castIron, mats.blackOxide });

            var swirlGroup = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "DynamicBeaterSwirl");
            anim.beaterSwirlTufts = FactoryUpgradeSharedKit.SpawnDynamicInstances(swirlGroup.transform, "SwirlTuft", 14, tuftMesh, mats.cottonFleece);

            // 故障 A 的碰撞火花
            var sparkGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "Fault_MetalSparkBurst", new Vector3(-0.56f, 1.08f, -0.18f));
            Mesh sparkMesh = FactoryUpgradeSharedKit.BuildSparkBurstMesh(MeshSub, "ST02_SparkBurst_Mesh", 0.22f);
            sparkGo.AddComponent<MeshFilter>().sharedMesh = sparkMesh;
            sparkGo.AddComponent<MeshRenderer>().sharedMaterial = mats.sparkGlow;
            sparkGo.SetActive(false);
            anim.faultMetalSparkBurst = sparkGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "primary_beater",
                displayName = "一级高速角钉开松打手",
                root = p03.transform,
                explodedOffset = new Vector3(-0.18f, 0.12f, -0.62f)
            });

            // 豪猪打手与十六根尘棒
            var p04 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "04_GridBars");
            var porcRot = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "PorcupineBeater_Rot", new Vector3(0.54f, 1.18f, 0f));
            Mesh porcMesh = FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST02_PorcupineBeater_Mesh",
                FactoryUpgradeSharedKit.BuildSpikedBeaterMesh(0.31f, 0.96f, 11, 14, 0.068f));
            porcRot.AddComponent<MeshFilter>().sharedMesh = porcMesh;
            porcRot.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.cardClothing, mats.blackOxide, mats.machinedSteel };
            var porcCol = porcRot.AddComponent<BoxCollider>();
            porcCol.size = new Vector3(0.78f, 0.78f, 1.05f);
            anim.porcupineBeater = porcRot.transform;

            // 沿弧线排列可调尘棒
            var gridMk = new TrainAR_MeshKit();
            for (int b = 0; b < 8; b++)
            {
                float ang = Mathf.Lerp(-145f, -35f, b / 7f) * Mathf.Deg2Rad;
                Vector3 gp = new Vector3(-0.32f + Mathf.Cos(ang) * 0.42f, 1.14f + Mathf.Sin(ang) * 0.42f, 0f);
                gridMk.AddBeveledBox(gp, new Vector3(0.032f, 0.048f, 0.96f), 0.005f, Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 35f), 0);
            }
            for (int b = 0; b < 8; b++)
            {
                float ang = Mathf.Lerp(-148f, -32f, b / 7f) * Mathf.Deg2Rad;
                Vector3 gp = new Vector3(0.54f + Mathf.Cos(ang) * 0.44f, 1.18f + Mathf.Sin(ang) * 0.44f, 0f);
                gridMk.AddBeveledBox(gp, new Vector3(0.032f, 0.048f, 0.96f), 0.005f, Quaternion.Euler(0f, 0f, ang * Mathf.Rad2Deg + 35f), 0);
            }
            // 打手支座与下方集尘区
            gridMk.AddBeveledBox(new Vector3(0.54f, 0.76f, -0.54f), new Vector3(0.18f, 0.80f, 0.11f), 0.012f, null, 1);
            gridMk.AddBeveledCylinder(new Vector3(0.54f, 1.18f, -0.54f), 0.12f, 0.14f, 20, 0.010f, Quaternion.Euler(90f, 0f, 0f), 2);
            gridMk.AddBeveledBox(new Vector3(0.12f, 0.42f, 0f), new Vector3(1.62f, 0.24f, 0.98f), 0.016f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(p04, MeshSub, "ST02_GridBarsTray_Mesh", gridMk.BuildMesh("GridBarsTray", 36f),
                new[] { mats.machinedBrass, mats.castIron, mats.blackOxide });

            var moteGroup = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "DynamicGridMotes");
            anim.gridImpurityMotes = FactoryUpgradeSharedKit.SpawnDynamicInstances(moteGroup.transform, "GridMote", 18, moteMesh, mats.impurityMote);

            // 籽壳与粉尘堆积
            var gtMoundGo = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "DynamicGridTrashMound", new Vector3(0.12f, 0.54f, 0f));
            var gtmMk = new TrainAR_MeshKit();
            gtmMk.AddBeveledBox(new Vector3(0f, 0.09f, 0f), new Vector3(1.42f, 0.18f, 0.78f), 0.06f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(gtMoundGo, MeshSub, "ST02_GridTrashMound_Mesh", gtmMk.BuildMesh("GridTrashMound", 45f),
                new[] { mats.impurityMote }, false);
            anim.gridTrashMound = gtMoundGo.transform;

            // 故障 B 的白花损失
            var whiteHeap = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "Fault_WhiteLintOverflow", new Vector3(0.18f, 0.61f, -0.14f));
            var wlMk = new TrainAR_MeshKit();
            wlMk.AddBeveledBox(new Vector3(0f, 0f, 0f), new Vector3(1.28f, 0.34f, 0.78f), 0.11f, null, 0);
            wlMk.AddBeveledBox(new Vector3(0.28f, 0.15f, -0.12f), new Vector3(0.58f, 0.28f, 0.50f), 0.10f, Quaternion.Euler(8f, 14f, -6f), 0);
            wlMk.AddBeveledBox(new Vector3(-0.30f, 0.13f, -0.06f), new Vector3(0.56f, 0.26f, 0.48f), 0.09f, Quaternion.Euler(-6f, -18f, 8f), 0);
            FactoryUpgradeSharedKit.AttachMesh(whiteHeap, MeshSub, "ST02_FaultWhiteLint_Mesh", wlMk.BuildMesh("FaultWhiteLint", 50f),
                new[] { mats.cottonFleece }, false);
            whiteHeap.SetActive(false);
            anim.faultWhiteLintOverflow = whiteHeap;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "grid_bars",
                displayName = "豪猪打手与 16 根黄铜尘棒",
                root = p04.transform,
                explodedOffset = new Vector3(0.32f, -0.10f, -0.58f)
            });

            // 光学异纤分选和净棉出口
            var p05 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "05_OpticalSorter");
            var optMk = new TrainAR_MeshKit();
            // 透明腔体的角部结构
            float[] ox = { -0.22f, 0.22f };
            float[] oz = { -0.22f, 0.22f };
            foreach (float x in ox)
                foreach (float z in oz)
                    optMk.AddBeveledBox(new Vector3(1.30f + x, 1.72f, z), new Vector3(0.05f, 1.38f, 0.05f), 0.006f, null, 0);
            // 线阵光学扫描器
            optMk.AddBeveledBox(new Vector3(1.30f, 1.62f, -0.28f), new Vector3(0.46f, 0.14f, 0.08f), 0.010f, null, 1);
            optMk.AddBeveledBox(new Vector3(1.30f, 1.62f, -0.326f), new Vector3(0.38f, 0.052f, 0.018f), 0.004f, null, 2); // 前侧灯条
            optMk.AddBeveledBox(new Vector3(1.30f, 1.62f, -0.210f), new Vector3(0.40f, 0.018f, 0.018f), 0.003f, null, 2); // 内部扫描光束
            // 四个气流喷嘴
            for (int n = 0; n < 4; n++)
            {
                float nx = 1.16f + n * 0.093f;
                optMk.AddBeveledCylinder(new Vector3(nx, 1.88f, -0.26f), 0.020f, 0.12f, 12, 0.004f, Quaternion.Euler(90f, 0f, 0f), 3);
            }
            // 顶部净棉法兰
            optMk.AddBeveledBox(new Vector3(1.30f, 2.42f, 0f), new Vector3(0.56f, 0.18f, 0.56f), 0.014f, null, 4);
            optMk.AddBeveledCylinder(new Vector3(1.30f, 2.54f, 0f), 0.22f, 0.12f, 22, 0.008f, null, 0);
            optMk.AddBeveledCylinder(new Vector3(1.30f, 2.60f, 0f), 0.28f, 0.04f, 22, 0.006f, null, 3);
            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST02_OpticalSorter_Mesh", optMk.BuildMesh("OpticalSorter", 36f),
                new[] { mats.machinedSteel, mats.blackOxide, mats.laserCyan, mats.machinedBrass, mats.accentTeal });

            // 透明检视管
            var optGlassMk = new TrainAR_MeshKit();
            optGlassMk.AddBeveledCylinder(new Vector3(1.30f, 1.72f, 0f), 0.21f, 1.28f, 24, 0.004f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST02_OpticalAcrylic_Mesh", optGlassMk.BuildMesh("OpticalAcrylic", 40f),
                new[] { mats.acrylicGlass }, false, false);

            var outGroup = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "DynamicOutletFlocks");
            anim.outletCleanFlocks = FactoryUpgradeSharedKit.SpawnDynamicInstances(outGroup.transform, "OutletFlock", 10, tuftMesh, mats.cottonFleece);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "optical_sorter",
                displayName = "异纤光电剔除与出棉立管",
                root = p05.transform,
                explodedOffset = new Vector3(0.68f, 0.42f, 0f)
            });

            // 吸尘风机、操作屏与信号灯
            var p06 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "06_ConsoleBeacon");
            var fanMk = new TrainAR_MeshKit();
            // 后方离心风机蜗壳
            fanMk.AddBeveledCylinder(new Vector3(0.08f, 1.05f, 0.92f), 0.44f, 0.36f, 24, 0.018f, Quaternion.Euler(90f, 0f, 0f), 0);
            fanMk.AddBeveledBox(new Vector3(0.08f, 1.62f, 0.92f), new Vector3(0.32f, 0.62f, 0.30f), 0.014f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST02_DustFanHousing_Mesh", fanMk.BuildMesh("DustFanHousing", 36f),
                new[] { mats.castIron, mats.machinedSteel });

            var fanRot = FactoryUpgradeSharedKit.CreateSubRoot(p06.transform, "DustFanRotor_Rot", new Vector3(0.08f, 1.05f, 0.92f));
            var frMk = new TrainAR_MeshKit();
            frMk.AddBeveledCylinder(Vector3.zero, 0.14f, 0.24f, 16, 0.008f, Quaternion.Euler(90f, 0f, 0f), 0);
            for (int b = 0; b < 6; b++)
            {
                float a = b * 60f * Mathf.Deg2Rad;
                frMk.AddBeveledBox(new Vector3(Mathf.Cos(a) * 0.24f, Mathf.Sin(a) * 0.24f, 0f),
                    new Vector3(0.24f, 0.035f, 0.20f), 0.004f, Quaternion.Euler(0f, 0f, b * 60f), 1);
            }
            FactoryUpgradeSharedKit.AttachMesh(fanRot, MeshSub, "ST02_DustFanRotor_Mesh", frMk.BuildMesh("DustFanRotor", 36f),
                new[] { mats.blackOxide, mats.flatAluminum }, false);
            anim.dustFanRotor = fanRot.transform;

            // 右前方倾斜操作台
            Mesh hmiMesh = FactoryUpgradeSharedKit.BuildHmiConsoleMesh(new Vector3(1.12f, 0f, -0.84f), -12f);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST02_HmiConsole_Mesh", hmiMesh,
                new[] { mats.blackOxide, mats.machinedSteel, mats.hmiGlass, mats.ledRed, mats.ledGreen });

            // 三色信号灯
            FactoryUpgradeSharedKit.AttachBeaconTower(p06.transform, MeshSub, "ST02", new Vector3(0.32f, 2.17f, -0.18f),
                mats, out anim.beaconGreenRenderer, out anim.beaconAmberRenderer, out anim.beaconRedRenderer, out anim.beaconGlowLight);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "console_beacon",
                displayName = "负压风机、HMI 与三色灯塔",
                root = p06.transform,
                explodedOffset = new Vector3(0.28f, 0.54f, 0.56f)
            });

            anim.CacheInitialTransforms();
            anim.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            anim.ApplyAllImmediate(0.32f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[M1 BUILDER] Built ST-02 Multi-Stage Cleaner CAD-PBR Prefab -> " + PrefabPath);
            return prefab;
        }

        private static Mesh BuildTrashPieceMesh(string name, float r)
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(Vector3.zero, new Vector3(r * 2.1f, r * 1.1f, r * 1.6f), r * 0.25f, Quaternion.Euler(18f, 32f, 12f), 0);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, name, mk.BuildMesh(name, 30f));
        }
    }
}
