using CNC.TrainAR;
using CNC.TrainAR.Editor;
using UnityEditor;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>生成高速精梳机，四组梳理头共用传动和输出机构。</summary>
    public static class ST05_ComberBuilder
    {
        public const string PrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST05_Comber_PBR.prefab";
        private const string MeshSub = "ST05_Comber";

        public static GameObject BuildPrefab()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();

            var root = new GameObject("ST05_Comber_PBR");
            var anim = root.AddComponent<ST05_ComberAnimator>();

            Mesh beadMesh = FactoryUpgradeSharedKit.BuildFluffyCottonTuftMesh(MeshSub, "ST05_SliverBead_Mesh", 0.044f);
            Mesh noilMesh = FactoryUpgradeSharedKit.BuildFluffyCottonTuftMesh(MeshSub, "ST05_NoilFluff_Mesh", 0.028f);

            // 沿机身分配四个梳理头位置
            float[] headXs = { -2.10f, -1.10f, -0.10f, +0.90f };

            // 床身、车头与剖视外壳
            var baseGo = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00_MainChassis");
            var baseMk = new TrainAR_MeshKit();
            // 八个调平脚贴地
            float[] fxs = { -2.95f, -1.25f, +0.40f, +1.86f };
            float[] fzs = { -0.68f, +0.68f };
            foreach (float fx in fxs)
                foreach (float fz in fzs)
                    baseMk.AddBeveledCylinder(new Vector3(fx, 0.03f, fz), 0.075f, 0.06f, 14, 0.008f, null, 1);
            // 长条铸铁床身
            baseMk.AddBeveledBox(new Vector3(-0.55f, 0.16f, 0f), new Vector3(5.15f, 0.24f, 1.56f), 0.022f, null, 0, 0.78f, 0.96f);
            // 左侧传动柜
            baseMk.AddBeveledBox(new Vector3(-2.82f, 1.08f, 0f), new Vector3(0.58f, 1.64f, 1.48f), 0.024f, null, 2, 0.84f, 1.0f);
            baseMk.AddBeveledBox(new Vector3(-2.82f, 1.96f, 0f), new Vector3(0.64f, 0.16f, 1.54f), 0.018f, null, 4);
            // 后罩及内腔
            baseMk.AddBeveledBox(new Vector3(-0.60f, 1.02f, 0.68f), new Vector3(4.02f, 1.52f, 0.16f), 0.020f, null, 2);
            baseMk.AddBeveledBox(new Vector3(-0.60f, 1.02f, 0.56f), new Vector3(3.86f, 1.38f, 0.06f), 0.010f, null, 3);
            // 后上梁及前下梁
            baseMk.AddBeveledBox(new Vector3(-0.60f, 2.02f, 0.36f), new Vector3(4.10f, 0.14f, 0.78f), 0.018f, null, 4);
            baseMk.AddBeveledBox(new Vector3(-0.60f, 0.34f, -0.70f), new Vector3(3.96f, 0.14f, 0.14f), 0.010f, null, 5);
            // 五根机头间立筋
            for (int r = 0; r < 5; r++)
            {
                float rx = -2.60f + r * 1.00f;
                baseMk.AddBeveledBox(new Vector3(rx, 0.98f, 0.04f), new Vector3(0.08f, 1.48f, 1.24f), 0.010f, null, 0);
            }
            FactoryUpgradeSharedKit.AttachMesh(baseGo, MeshSub, "ST05_MainChassis_Mesh", baseMk.BuildMesh("MainChassis", 36f),
                new[] { mats.castIron, mats.rubber, mats.housingWhite, mats.chamberDark, mats.accentTeal, mats.cutawayAlloy });

            // 实体模式前防护罩
            var solidDoor = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00B_SolidFrontGuards");
            var sdMk = new TrainAR_MeshKit();
            sdMk.AddBeveledBox(new Vector3(-0.60f, 1.18f, -0.72f), new Vector3(3.96f, 1.36f, 0.08f), 0.016f, null, 0);
            sdMk.AddBeveledBox(new Vector3(-0.60f, 1.30f, -0.765f), new Vector3(3.40f, 0.56f, 0.02f), 0.005f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(solidDoor, MeshSub, "ST05_SolidGuards_Mesh", sdMk.BuildMesh("SolidGuards", 36f),
                new[] { mats.housingWhite, mats.acrylicGlass }, false);
            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "solid_guards",
                displayName = "精梳前防护罩门",
                root = solidDoor.transform,
                hideInCutaway = true,
                onlyInSolid = true
            });

            // 四头棉卷架和退卷罗拉
            var p01 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "01_LapCreel");
            var lapFrMk = new TrainAR_MeshKit();
            // 两根通长沟槽罗拉
            lapFrMk.AddBeveledCylinder(new Vector3(-0.60f, 1.54f, 0.36f), 0.055f, 3.94f, 18, 0.006f, Quaternion.Euler(0f, 0f, 90f), 0);
            lapFrMk.AddBeveledCylinder(new Vector3(-0.60f, 1.54f, 0.08f), 0.055f, 3.94f, 18, 0.006f, Quaternion.Euler(0f, 0f, 90f), 0);
            foreach (float hx in headXs)
            {
                // 侧挡板与棉层
                lapFrMk.AddBeveledBox(new Vector3(hx - 0.34f, 1.72f, 0.22f), new Vector3(0.035f, 0.42f, 0.54f), 0.005f, null, 1);
                lapFrMk.AddBeveledBox(new Vector3(hx + 0.34f, 1.72f, 0.22f), new Vector3(0.035f, 0.42f, 0.54f), 0.005f, null, 1);
                lapFrMk.AddBeveledBox(new Vector3(hx, 1.48f, -0.02f), new Vector3(0.58f, 0.032f, 0.34f), 0.008f, Quaternion.Euler(28f, 0f, 0f), 2);
            }
            FactoryUpgradeSharedKit.AttachMesh(p01, MeshSub, "ST05_LapCreelFrame_Mesh", lapFrMk.BuildMesh("LapCreelFrame", 36f),
                new[] { mats.machinedSteel, mats.panelSilver, mats.cottonFleece });

            // 四个旋转棉卷
            Mesh lapMesh = BuildCottonLapRollMesh();
            anim.cottonLapRolls = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var lGo = FactoryUpgradeSharedKit.CreateSubRoot(p01.transform, $"CottonLapRoll_{i}", new Vector3(headXs[i], 1.82f, 0.22f));
                lGo.AddComponent<MeshFilter>().sharedMesh = lapMesh;
                lGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.cottonFleece, mats.machinedSteel, mats.accentTeal };
                var bc = lGo.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.64f, 0.52f, 0.52f);
                anim.cottonLapRolls[i] = lGo.transform;
            }

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "lap_creel",
                displayName = "精梳棉卷退绕与喂给罗拉",
                root = p01.transform,
                explodedOffset = new Vector3(0f, 0.65f, 0.45f)
            });

            // 摆动钳板
            var p02 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "02_NipperAssembly");
            Mesh nipperMesh = BuildNipperJawMesh();
            anim.nipperJaws = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var nGo = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, $"NipperJaw_{i}", new Vector3(headXs[i], 1.30f, -0.08f));
                nGo.AddComponent<MeshFilter>().sharedMesh = nipperMesh;
                nGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.flatAluminum, mats.machinedBrass, mats.blackOxide };
                var bc = nGo.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.68f, 0.28f, 0.42f);
                anim.nipperJaws[i] = nGo.transform;
            }
            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "nipper_assembly",
                displayName = "高速往复摆动钳板机构",
                root = p02.transform,
                explodedOffset = new Vector3(0f, 0.36f, -0.45f)
            });

            // 半圆针齿锡林
            var p03 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "03_CombingCylinder");
            Mesh cylMesh = BuildCombingCylinderMesh();
            anim.combingCylinders = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var cGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, $"CombingCylinder_{i}", new Vector3(headXs[i], 0.96f, -0.14f));
                cGo.AddComponent<MeshFilter>().sharedMesh = cylMesh;
                cGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.machinedBrass, mats.blackOxide, mats.cardClothing };
                var bc = cGo.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.68f, 0.42f, 0.42f);
                anim.combingCylinders[i] = cGo.transform;
            }
            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "combing_cylinder",
                displayName = "半圆精梳锡林与弓板针排",
                root = p03.transform,
                explodedOffset = new Vector3(0f, -0.10f, -0.58f)
            });

            // 顶梳与分离罗拉
            var p04 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "04_TopCombDetaching");
            Mesh topCombMesh = BuildTopCombMesh();
            Mesh detRollerMesh = BuildDetachingRollerMesh();
            anim.topCombs = new Transform[4];
            anim.detachingRollers = new Transform[4];

            var webMk = new TrainAR_MeshKit();
            // 汇条台
            webMk.AddBeveledBox(new Vector3(-0.52f, 1.12f, -0.58f), new Vector3(3.96f, 0.06f, 0.28f), 0.008f, null, 0);
            webMk.AddBeveledCylinder(new Vector3(-0.52f, 1.18f, -0.58f), 0.030f, 3.86f, 12, 0.008f, Quaternion.Euler(0f, 0f, 90f), 1);
            // 进料喇叭口
            webMk.AddBeveledCylinder(new Vector3(1.44f, 1.18f, -0.58f), 0.065f, 0.08f, 16, 0.008f, Quaternion.Euler(0f, 0f, 90f), 0);
            foreach (float hx in headXs)
            {
                // 分离罗拉输出的扇形棉网
                webMk.AddBeveledBox(new Vector3(hx, 1.17f, -0.46f), new Vector3(0.54f, 0.022f, 0.24f), 0.006f, Quaternion.Euler(-12f, 0f, 0f), 1);
            }
            FactoryUpgradeSharedKit.AttachMesh(p04, MeshSub, "ST05_SliverTableWeb_Mesh", webMk.BuildMesh("SliverTableWeb", 36f),
                new[] { mats.machinedSteel, mats.cottonFleece });

            for (int i = 0; i < 4; i++)
            {
                var tcGo = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, $"TopComb_{i}", new Vector3(headXs[i], 1.38f, -0.32f));
                tcGo.AddComponent<MeshFilter>().sharedMesh = topCombMesh;
                tcGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedBrass, mats.flatAluminum };
                anim.topCombs[i] = tcGo.transform;

                var drGo = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, $"DetachingRoller_{i}", new Vector3(headXs[i], 1.22f, -0.44f));
                drGo.AddComponent<MeshFilter>().sharedMesh = detRollerMesh;
                drGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.rubberApron, mats.machinedSteel };
                var bc = drGo.AddComponent<BoxCollider>();
                bc.size = new Vector3(0.68f, 0.20f, 0.20f);
                anim.detachingRollers[i] = drGo.transform;
            }

            var sliverGroup = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "DynamicCombedSliver");
            anim.combedSliverBeads = FactoryUpgradeSharedKit.SpawnDynamicInstances(sliverGroup.transform, "CombedBead", 16, beadMesh, mats.cottonFleece);

            // 故障 A 的顶梳积花
            var clogGo = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "Fault_TopCombClog", new Vector3(-0.10f, 1.32f, -0.34f));
            var clMk = new TrainAR_MeshKit();
            clMk.AddBeveledBox(new Vector3(0f, 0f, 0f), new Vector3(0.62f, 0.14f, 0.14f), 0.045f, null, 0);
            clMk.AddBeveledBox(new Vector3(-1.00f, 0f, 0f), new Vector3(0.56f, 0.13f, 0.13f), 0.045f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(clogGo, MeshSub, "ST05_FaultTopCombClog_Mesh", clMk.BuildMesh("FaultTopCombClog", 50f),
                new[] { mats.cottonFleece }, false);
            clogGo.SetActive(false);
            anim.faultTopCombClog = clogGo;

            // 故障 C 的分离罗拉绕花
            var wrapGo = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "Fault_DetachingWrap", new Vector3(-0.10f, 1.22f, -0.44f));
            var wpMk = new TrainAR_MeshKit();
            wpMk.AddBeveledCylinder(Vector3.zero, 0.13f, 0.62f, 18, 0.04f, Quaternion.Euler(0f, 0f, 90f), 0);
            FactoryUpgradeSharedKit.AttachMesh(wrapGo, MeshSub, "ST05_FaultDetachingWrap_Mesh", wpMk.BuildMesh("FaultDetachingWrap", 50f),
                new[] { mats.cottonFleece }, false);
            wrapGo.SetActive(false);
            anim.faultDetachingWrap = wrapGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "topcomb_detaching",
                displayName = "往复顶梳与周期分离罗拉",
                root = p04.transform,
                explodedOffset = new Vector3(0f, 0.25f, -0.68f)
            });

            // 清洁刷与透明落棉箱
            var p05 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "05_NoilBrushBox");
            Mesh brushMesh = FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST05_StrippingBrush_Mesh",
                FactoryUpgradeSharedKit.BuildSpikedBeaterMesh(0.11f, 0.62f, 8, 12, 0.042f));
            anim.strippingBrushes = new Transform[4];
            for (int i = 0; i < 4; i++)
            {
                var brGo = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, $"StrippingBrush_{i}", new Vector3(headXs[i], 0.66f, 0.05f));
                brGo.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                brGo.AddComponent<MeshFilter>().sharedMesh = brushMesh;
                brGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.blackOxide, mats.machinedSteel, mats.machinedBrass };
                anim.strippingBrushes[i] = brGo.transform;
            }

            // 前方落棉观察窗
            var noilFrMk = new TrainAR_MeshKit();
            noilFrMk.AddBeveledBox(new Vector3(-0.60f, 0.34f, -0.10f), new Vector3(3.84f, 0.16f, 0.78f), 0.012f, null, 0);
            noilFrMk.AddBeveledBox(new Vector3(-2.52f, 0.56f, -0.58f), new Vector3(0.05f, 0.54f, 0.05f), 0.005f, null, 1);
            noilFrMk.AddBeveledBox(new Vector3(+1.32f, 0.56f, -0.58f), new Vector3(0.05f, 0.54f, 0.05f), 0.005f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST05_NoilTrough_Mesh", noilFrMk.BuildMesh("NoilTrough", 36f),
                new[] { mats.castIron, mats.accentTeal });

            var noilGlassMk = new TrainAR_MeshKit();
            noilGlassMk.AddBeveledBox(new Vector3(-0.60f, 0.56f, -0.58f), new Vector3(3.78f, 0.46f, 0.022f), 0.004f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST05_NoilAcrylic_Mesh", noilGlassMk.BuildMesh("NoilAcrylic", 36f),
                new[] { mats.acrylicGlass }, false, false);

            var noilGroup = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "DynamicNoilParticles");
            anim.noilParticles = FactoryUpgradeSharedKit.SpawnDynamicInstances(noilGroup.transform, "Noil", 20, noilMesh, mats.cottonFleece);

            // 随时间增加的落棉层
            var noilMoundGo = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "DynamicNoilBinMound", new Vector3(-0.60f, 0.42f, -0.14f));
            var nmMk = new TrainAR_MeshKit();
            nmMk.AddBeveledBox(new Vector3(0f, 0.08f, 0f), new Vector3(3.56f, 0.16f, 0.56f), 0.06f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(noilMoundGo, MeshSub, "ST05_NoilMound_Mesh", nmMk.BuildMesh("NoilMound", 50f),
                new[] { mats.cottonFleece }, false);
            anim.noilBinMound = noilMoundGo.transform;

            // 故障 B 的有效纤维流失
            var exNoilGo = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "Fault_ExcessNoil", new Vector3(-0.60f, 0.48f, -0.22f));
            var enMk = new TrainAR_MeshKit();
            foreach (float hx in headXs)
                enMk.AddBeveledBox(new Vector3(hx + 0.60f, 0.04f, 0f), new Vector3(0.76f, 0.28f, 0.48f), 0.10f, Quaternion.Euler(6f, 12f, -5f), 0);
            FactoryUpgradeSharedKit.AttachMesh(exNoilGo, MeshSub, "ST05_FaultExcessNoil_Mesh", enMk.BuildMesh("FaultExcessNoil", 50f),
                new[] { mats.cottonFleece }, false);
            exNoilGo.SetActive(false);
            anim.faultExcessNoil = exNoilGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "noil_brush",
                displayName = "高速回转毛刷与透明落棉箱",
                root = p05.transform,
                explodedOffset = new Vector3(0f, -0.32f, -0.52f)
            });

            // 圈条输出、操作台与信号灯
            var p06 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "06_CoilerConsole");
            var delMk = new TrainAR_MeshKit();
            // 右端牵伸箱
            delMk.AddBeveledBox(new Vector3(1.74f, 1.02f, 0f), new Vector3(0.56f, 1.54f, 1.36f), 0.022f, null, 0);
            delMk.AddBeveledBox(new Vector3(1.74f, 1.84f, 0f), new Vector3(0.60f, 0.14f, 1.42f), 0.016f, null, 1);
            delMk.AddBeveledBox(new Vector3(2.07f, 1.54f, 0f), new Vector3(0.14f, 0.22f, 0.56f), 0.012f, null, 0); // 悬臂支撑
            delMk.AddBeveledBox(new Vector3(2.48f, 1.54f, 0f), new Vector3(0.72f, 0.22f, 0.72f), 0.018f, null, 0);
            delMk.AddBeveledCylinder(new Vector3(2.48f, 1.68f, 0f), 0.35f, 0.10f, 22, 0.010f, null, 1);
            // 贴地圈条器底板
            delMk.AddBeveledBox(new Vector3(2.48f, 0.03f, 0f), new Vector3(0.84f, 0.06f, 0.88f), 0.008f, null, 2);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST05_CoilerBox_Mesh", delMk.BuildMesh("CoilerBox", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.castIron });

            var discGo = FactoryUpgradeSharedKit.CreateSubRoot(p06.transform, "CoilerDisc_Rot", new Vector3(2.48f, 1.38f, 0f));
            var dMk = new TrainAR_MeshKit();
            dMk.AddBeveledCylinder(Vector3.zero, 0.26f, 0.06f, 22, 0.008f, null, 0);
            dMk.AddBeveledCylinder(new Vector3(0.10f, -0.05f, 0f), 0.045f, 0.12f, 14, 0.006f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(discGo, MeshSub, "ST05_CoilerDisc_Mesh", dMk.BuildMesh("CoilerDisc", 36f),
                new[] { mats.machinedSteel, mats.machinedBrass }, false);
            anim.coilerDisc = discGo.transform;

            // 精梳条输出筒
            anim.deliveryCanRig = FactoryUpgradeSharedKit.SpawnDynamicCutawaySliverCan(
                p06.transform, "CombedDeliveryCan", new Vector3(2.48f, 0.06f, 0f),
                MeshSub, "ST05_DeliveryCan", 0.28f, 1.12f, mats, mats.rovingCream, 0.54f, true);
            anim.deliverySliverStack = anim.deliveryCanRig.coilStack;

            // 避开运动区的倾斜操作台
            Mesh hmiMesh = FactoryUpgradeSharedKit.BuildHmiConsoleMesh(new Vector3(1.74f, 0f, -1.04f), -12f);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST05_HmiConsole_Mesh", hmiMesh,
                new[] { mats.blackOxide, mats.machinedSteel, mats.hmiGlass, mats.ledRed, mats.ledGreen });

            FactoryUpgradeSharedKit.AttachBeaconTower(p06.transform, MeshSub, "ST05", new Vector3(1.74f, 1.91f, -0.15f),
                mats, out anim.beaconGreenRenderer, out anim.beaconAmberRenderer, out anim.beaconRedRenderer, out anim.beaconGlowLight);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "coiler_console",
                displayName = "并合出条、圈条筒与 HMI 灯塔",
                root = p06.transform,
                explodedOffset = new Vector3(0.75f, 0.25f, -0.25f)
            });

            anim.CacheInitialTransforms();
            anim.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            anim.ApplyAllImmediate(0.28f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[M2 BUILDER] Built ST-05 High-Speed Comber CAD-PBR Prefab -> " + PrefabPath);
            return prefab;
        }

        private static Mesh BuildCottonLapRollMesh()
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisX = Quaternion.Euler(0f, 0f, 90f);
            mk.AddBeveledCylinder(Vector3.zero, 0.24f, 0.56f, 24, 0.032f, axisX, 0, 0.88f, 1.0f);
            mk.AddBeveledCylinder(Vector3.zero, 0.055f, 0.72f, 16, 0.006f, axisX, 1);
            mk.AddBeveledCylinder(new Vector3(-0.29f, 0f, 0f), 0.11f, 0.025f, 18, 0.005f, axisX, 2);
            mk.AddBeveledCylinder(new Vector3(+0.29f, 0f, 0f), 0.11f, 0.025f, 18, 0.005f, axisX, 2);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST05_CottonLapRoll_Mesh", mk.BuildMesh("CottonLapRoll", 44f));
        }

        private static Mesh BuildNipperJawMesh()
        {
            var mk = new TrainAR_MeshKit();
            // 上下弧形钳口
            mk.AddBeveledBox(new Vector3(0f, 0.06f, 0f), new Vector3(0.64f, 0.08f, 0.34f), 0.010f, Quaternion.Euler(14f, 0f, 0f), 0);
            mk.AddBeveledBox(new Vector3(0f, -0.05f, -0.02f), new Vector3(0.64f, 0.06f, 0.32f), 0.008f, Quaternion.Euler(-8f, 0f, 0f), 0);
            mk.AddBeveledBox(new Vector3(0f, 0.01f, -0.17f), new Vector3(0.66f, 0.055f, 0.06f), 0.005f, null, 1); // 黄铜钳唇
            mk.AddBeveledCylinder(new Vector3(0f, 0f, 0.14f), 0.038f, 0.72f, 14, 0.005f, Quaternion.Euler(0f, 0f, 90f), 2);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST05_NipperJaw_Mesh", mk.BuildMesh("NipperJaw", 36f));
        }

        private static Mesh BuildCombingCylinderMesh()
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisX = Quaternion.Euler(0f, 0f, 90f);
            // 半圆锡林和转轴
            mk.AddBeveledCylinder(Vector3.zero, 0.155f, 0.62f, 24, 0.010f, axisX, 0);
            mk.AddBeveledCylinder(Vector3.zero, 0.042f, 0.80f, 14, 0.005f, axisX, 2);
            for (int r = 0; r < 7; r++)
            {
                float ang = Mathf.Lerp(-65f, 65f, r / 6f) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(0f, Mathf.Sin(ang) * 0.172f, -Mathf.Cos(ang) * 0.172f);
                Quaternion rot = Quaternion.Euler(ang * Mathf.Rad2Deg, 0f, 0f);
                mk.AddBeveledBox(p, new Vector3(0.58f, 0.022f, 0.038f), 0.003f, rot, (r % 2 == 0) ? 1 : 3);
            }
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST05_CombingCylinder_Mesh", mk.BuildMesh("CombingCylinder", 36f));
        }

        private static Mesh BuildTopCombMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(new Vector3(0f, 0.05f, 0f), new Vector3(0.66f, 0.045f, 0.045f), 0.006f, null, 1);
            mk.AddBeveledBox(new Vector3(0f, -0.02f, 0f), new Vector3(0.60f, 0.095f, 0.016f), 0.003f, null, 0); // 精细针排
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST05_TopComb_Mesh", mk.BuildMesh("TopComb", 34f));
        }

        private static Mesh BuildDetachingRollerMesh()
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisX = Quaternion.Euler(0f, 0f, 90f);
            mk.AddBeveledCylinder(new Vector3(0f, 0.042f, 0f), 0.040f, 0.62f, 18, 0.005f, axisX, 0);
            mk.AddBeveledCylinder(new Vector3(0f, -0.042f, 0f), 0.038f, 0.66f, 18, 0.005f, axisX, 1);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST05_DetachingRoller_Mesh", mk.BuildMesh("DetachingRoller", 36f));
        }
    }
}
