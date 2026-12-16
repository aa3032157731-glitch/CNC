using CNC.TrainAR;
using CNC.TrainAR.Editor;
using UnityEditor;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>生成十二锭粗纱主机和扩展机段，主机负责实训和动态交接。</summary>
    public static class ST06_RovingFrameBuilder
    {
        public const string PrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST06_RovingFrame_PBR.prefab";
        public const string ExtBayPrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST06_RovingExtensionBay_PBR.prefab";
        private const string MeshSub = "ST06_RovingFrame";

        public static GameObject BuildHeroPrefab()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();

            var root = new GameObject("ST06_RovingFrame_PBR");
            var anim = root.AddComponent<ST06_RovingFrameAnimator>();

            Mesh flyerMesh = BuildSuspendedFlyerMesh();
            Mesh bobbinMesh = FactoryUpgradeSharedKit.BuildRovingBobbinMesh(MeshSub, "ST06_RovingBobbin_Mesh", 0.036f, 0.088f, 0.42f);
            Mesh feedCanMesh = FactoryUpgradeSharedKit.BuildSliverCanMesh(MeshSub, "ST06_RearFeedCan_Mesh", 0.24f, 0.92f, false, true);

            const int spindleCount = 12;
            float[] spindleXs = new float[spindleCount];
            for (int i = 0; i < spindleCount; i++)
                spindleXs[i] = Mathf.Lerp(-2.35f, +3.15f, i / (float)(spindleCount - 1));

            // 底架与剖视罩壳
            var baseGo = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00_MainChassis");
            var baseMk = new TrainAR_MeshKit();
            // 调平脚贴地
            float[] fxs = { -3.75f, -1.60f, +0.90f, +3.45f };
            float[] fzs = { -0.62f, +0.58f };
            foreach (float fx in fxs)
                foreach (float fz in fzs)
                    baseMk.AddBeveledCylinder(new Vector3(fx, 0.03f, fz), 0.078f, 0.06f, 14, 0.008f, null, 1);

            // 铸铁底架
            baseMk.AddBeveledBox(new Vector3(-0.12f, 0.16f, -0.02f), new Vector3(7.55f, 0.24f, 1.34f), 0.022f, null, 0, 0.78f, 0.96f);
            // 后壁与支撑结构
            baseMk.AddBeveledBox(new Vector3(0.40f, 1.15f, 0.36f), new Vector3(6.25f, 1.84f, 0.22f), 0.020f, null, 2, 0.84f, 1.0f);
            baseMk.AddBeveledBox(new Vector3(0.40f, 1.18f, 0.22f), new Vector3(5.96f, 1.66f, 0.06f), 0.010f, null, 3);
            // 右端尾柜
            baseMk.AddBeveledBox(new Vector3(3.52f, 1.12f, -0.02f), new Vector3(0.32f, 1.88f, 1.24f), 0.020f, null, 2);
            // 上部罩梁
            baseMk.AddBeveledBox(new Vector3(0.40f, 2.12f, -0.02f), new Vector3(6.32f, 0.16f, 1.22f), 0.018f, null, 4);
            baseMk.AddBeveledBox(new Vector3(0.40f, 0.32f, -0.60f), new Vector3(5.98f, 0.14f, 0.14f), 0.010f, null, 5);
            // 中间立柱
            baseMk.AddBeveledBox(new Vector3(-0.55f, 1.16f, 0.18f), new Vector3(0.10f, 1.72f, 0.32f), 0.010f, null, 0);
            baseMk.AddBeveledBox(new Vector3(+1.35f, 1.16f, 0.18f), new Vector3(0.10f, 1.72f, 0.32f), 0.010f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(baseGo, MeshSub, "ST06_MainChassis_Mesh", baseMk.BuildMesh("MainChassis", 36f),
                new[] { mats.castIron, mats.rubber, mats.housingWhite, mats.chamberDark, mats.accentTeal, mats.cutawayAlloy });

            // 实体模式滑动防护门
            var solidDoors = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00B_SolidFrontDoors");
            var sdMk = new TrainAR_MeshKit();
            sdMk.AddBeveledBox(new Vector3(0.40f, 1.22f, -0.66f), new Vector3(6.02f, 1.56f, 0.05f), 0.012f, null, 0);
            sdMk.AddBeveledBox(new Vector3(0.40f, 1.22f, -0.695f), new Vector3(5.52f, 1.06f, 0.02f), 0.004f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(solidDoors, MeshSub, "ST06_SolidDoors_Mesh", sdMk.BuildMesh("SolidDoors", 36f),
                new[] { mats.housingWhite, mats.acrylicGlass }, false);
            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "solid_doors",
                displayName = "粗纱前透明防护拉门",
                root = solidDoors.transform,
                hideInCutaway = true,
                onlyInSolid = true
            });

            // 高位导条架和六个后筒
            var p01 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "01_SliverCreel");
            var crMk = new TrainAR_MeshKit();
            // 后方门架立柱
            for (int p = 0; p < 4; p++)
            {
                float px = Mathf.Lerp(-2.55f, 3.25f, p / 3f);
                crMk.AddBeveledBox(new Vector3(px, 1.22f, 1.48f), new Vector3(0.08f, 2.44f, 0.08f), 0.010f, null, 0);
                crMk.AddBeveledBox(new Vector3(px, 2.38f, 0.88f), new Vector3(0.08f, 0.08f, 1.28f), 0.010f, null, 1);
            }
            crMk.AddBeveledCylinder(new Vector3(0.35f, 2.40f, 1.18f), 0.036f, 5.95f, 16, 0.005f, Quaternion.Euler(0f, 0f, 90f), 2);
            crMk.AddBeveledCylinder(new Vector3(0.35f, 2.34f, 0.56f), 0.036f, 5.95f, 16, 0.005f, Quaternion.Euler(0f, 0f, 90f), 2);
            // 十二根上行精梳条
            for (int i = 0; i < spindleCount; i++)
            {
                float sx = spindleXs[i];
                float canZ = (i % 2 == 0) ? 1.18f : 0.78f;
                crMk.AddBeveledCylinder(new Vector3(sx, 1.65f, canZ), 0.022f, 1.44f, 8, 0.004f, null, 3);
                Vector3 topPt = new Vector3(sx, 2.36f, canZ);
                Vector3 draftPt = new Vector3(sx, 1.88f, 0.02f);
                Vector3 dir = draftPt - topPt;
                crMk.AddBeveledCylinder((topPt + draftPt) * 0.5f, 0.020f, dir.magnitude, 8, 0.004f, Quaternion.FromToRotation(Vector3.up, dir.normalized), 3);
            }
            FactoryUpgradeSharedKit.AttachMesh(p01, MeshSub, "ST06_SliverCreel_Mesh", crMk.BuildMesh("SliverCreel", 36f),
                new[] { mats.castIron, mats.accentTeal, mats.machinedBrass, mats.cottonFleece });

            // 六个动态剖视条筒
            anim.creelCanRigs = new DynamicCutawayCanRig[6];
            for (int c = 0; c < 6; c++)
            {
                float cx = Mathf.Lerp(-2.15f, 2.95f, c / 5f);
                var rig = FactoryUpgradeSharedKit.SpawnDynamicCutawaySliverCan(
                    p01.transform, $"CreelCan_{c:D2}", new Vector3(cx, 0f, 1.12f),
                    MeshSub, "ST06_CreelCan", 0.24f, 0.92f, mats, mats.rovingCream, 0.80f, true);
                rig.root.localRotation = Quaternion.Euler(0f, 180f, 0f);
                anim.creelCanRigs[c] = rig;
            }

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "sliver_creel",
                displayName = "后部精梳条筒与高架导条架",
                root = p01.transform,
                explodedOffset = new Vector3(0f, 0.35f, 0.85f)
            });

            // 四罗拉双皮圈牵伸
            var p02 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "02_DraftingAprons");
            var drMk = new TrainAR_MeshKit();
            // 倾斜牵伸座和六组加压装置
            drMk.AddBeveledBox(new Vector3(0.40f, 1.70f, -0.10f), new Vector3(5.92f, 0.09f, 0.54f), 0.010f, Quaternion.Euler(22f, 0f, 0f), 0);
            for (int a = 0; a < 6; a++)
            {
                float ax = Mathf.Lerp(-2.10f, 2.90f, a / 5f);
                drMk.AddBeveledBox(new Vector3(ax, 1.92f, -0.06f), new Vector3(0.32f, 0.12f, 0.44f), 0.014f, Quaternion.Euler(22f, 0f, 0f), 1);
                drMk.AddBeveledBox(new Vector3(ax, 1.82f, -0.12f), new Vector3(0.42f, 0.07f, 0.24f), 0.008f, Quaternion.Euler(22f, 0f, 0f), 2); // 双皮圈
            }
            // 十二根牵伸后的粗纱
            for (int i = 0; i < spindleCount; i++)
                drMk.AddBeveledCylinder(new Vector3(spindleXs[i], 1.56f, -0.34f), 0.011f, 0.34f, 8, 0.002f, null, 3);
            FactoryUpgradeSharedKit.AttachMesh(p02, MeshSub, "ST06_DraftingAprons_Mesh", drMk.BuildMesh("DraftingAprons", 36f),
                new[] { mats.castIron, mats.accentTeal, mats.rubberApron, mats.rovingCream });

            // 两根通长沟槽下罗拉
            Mesh longRoller = BuildLongDraftingRollerMesh(5.90f);
            anim.draftingRollers = new Transform[2];
            Vector3[] drPos = { new Vector3(0.40f, 1.76f, -0.26f), new Vector3(0.40f, 1.84f, -0.04f) };
            for (int r = 0; r < 2; r++)
            {
                var rg = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, $"DraftRoller_{r}", drPos[r]);
                rg.AddComponent<MeshFilter>().sharedMesh = longRoller;
                rg.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide };
                anim.draftingRollers[r] = rg.transform;
            }

            // 故障 B 的粗节
            var slubGo = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "Fault_ApronSlub", new Vector3(0.15f, 1.76f, -0.32f));
            var slMk = new TrainAR_MeshKit();
            slMk.AddBeveledBox(new Vector3(0f, 0f, 0f), new Vector3(0.54f, 0.20f, 0.22f), 0.07f, Quaternion.Euler(12f, 14f, -8f), 0);
            slMk.AddBeveledBox(new Vector3(0.22f, -0.14f, -0.04f), new Vector3(0.16f, 0.28f, 0.16f), 0.05f, Quaternion.Euler(-8f, 20f, 10f), 0);
            FactoryUpgradeSharedKit.AttachMesh(slubGo, MeshSub, "ST06_FaultApronSlub_Mesh", slMk.BuildMesh("FaultApronSlub", 50f),
                new[] { mats.rovingCream }, false);
            slubGo.SetActive(false);
            anim.faultApronSlub = slubGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "drafting_aprons",
                displayName = "四罗拉双短皮圈精密牵伸区",
                root = p02.transform,
                explodedOffset = new Vector3(0f, 0.56f, -0.42f)
            });

            // 十二个悬锭锭翼
            var p03 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "03_SuspendedFlyers");
            var flBeamMk = new TrainAR_MeshKit();
            // 上置锭翼传动轨
            flBeamMk.AddBeveledBox(new Vector3(0.40f, 1.48f, -0.34f), new Vector3(6.04f, 0.12f, 0.28f), 0.012f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(p03, MeshSub, "ST06_FlyerBeam_Mesh", flBeamMk.BuildMesh("FlyerBeam", 36f),
                new[] { mats.machinedSteel });

            anim.suspendedFlyers = new Transform[spindleCount];
            for (int i = 0; i < spindleCount; i++)
            {
                var fg = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, $"SuspendedFlyer_{i:D2}", new Vector3(spindleXs[i], 1.42f, -0.34f));
                fg.transform.localRotation = Quaternion.Euler(0f, i * 32f, 0f);
                fg.AddComponent<MeshFilter>().sharedMesh = flyerMesh;
                fg.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.flatAluminum, mats.machinedSteel, mats.machinedBrass };
                var bc = fg.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, -0.34f, 0f); bc.size = new Vector3(0.28f, 0.64f, 0.28f);
                anim.suspendedFlyers[i] = fg.transform;
            }

            // 故障 A 的断头飞花
            var fluffGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "Fault_BrokenRovingFluff", new Vector3(spindleXs[5], 1.30f, -0.34f));
            var flfMk = new TrainAR_MeshKit();
            flfMk.AddBeveledBox(new Vector3(0f, 0.04f, 0f), new Vector3(0.32f, 0.26f, 0.32f), 0.10f, Quaternion.Euler(14f, 22f, -10f), 0);
            flfMk.AddBeveledBox(new Vector3(0.14f, -0.18f, -0.12f), new Vector3(0.22f, 0.28f, 0.18f), 0.07f, Quaternion.Euler(-12f, 35f, 18f), 0);
            FactoryUpgradeSharedKit.AttachMesh(fluffGo, MeshSub, "ST06_FaultRovingFluff_Mesh", flfMk.BuildMesh("FaultRovingFluff", 50f),
                new[] { mats.rovingCream }, false);
            fluffGo.SetActive(false);
            anim.faultBrokenRovingFluff = fluffGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "suspended_flyers",
                displayName = "半剖 12 锭高速闭口悬锭翼",
                root = p03.transform,
                explodedOffset = new Vector3(0f, 0.20f, -0.68f)
            });

            // 升降龙筋和十二个卷装
            var p04 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "04_BobbinRail");
            var railMover = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "BobbinRail_Mover", new Vector3(0f, 0.78f, -0.34f));
            anim.bobbinRailMover = railMover.transform;

            var brMk = new TrainAR_MeshKit();
            brMk.AddBeveledBox(new Vector3(0.40f, 0f, 0f), new Vector3(6.00f, 0.12f, 0.26f), 0.012f, null, 0);
            brMk.AddBeveledBox(new Vector3(0.40f, 0.065f, 0f), new Vector3(5.96f, 0.025f, 0.24f), 0.004f, null, 1);
            // 垂直导柱
            brMk.AddBeveledCylinder(new Vector3(-2.35f, -0.25f, 0f), 0.036f, 0.52f, 14, 0.004f, null, 1);
            brMk.AddBeveledCylinder(new Vector3(+0.40f, -0.25f, 0f), 0.036f, 0.52f, 14, 0.004f, null, 1);
            brMk.AddBeveledCylinder(new Vector3(+3.15f, -0.25f, 0f), 0.036f, 0.52f, 14, 0.004f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(railMover, MeshSub, "ST06_BobbinRail_Mesh", brMk.BuildMesh("BobbinRail", 36f),
                new[] { mats.accentTeal, mats.machinedSteel });

            anim.rovingPackages = new Transform[spindleCount];
            for (int i = 0; i < spindleCount; i++)
            {
                var bg = FactoryUpgradeSharedKit.CreateSubRoot(railMover.transform, $"RovingBobbin_{i:D2}", new Vector3(spindleXs[i], 0.08f, 0f));
                bg.AddComponent<MeshFilter>().sharedMesh = bobbinMesh;
                bg.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.accentTeal, mats.rovingCream, mats.machinedSteel };
                var bc = bg.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.21f, 0f); bc.size = new Vector3(0.20f, 0.44f, 0.20f);
                anim.rovingPackages[i] = bg.transform;
            }

            // 故障 C 的红色警示
            var overGo = FactoryUpgradeSharedKit.CreateSubRoot(railMover.transform, "Fault_BobbinOverbuild", new Vector3(0.40f, 0.24f, -0.16f));
            var ovMk = new TrainAR_MeshKit();
            ovMk.AddBeveledBox(Vector3.zero, new Vector3(5.60f, 0.055f, 0.055f), 0.008f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(overGo, MeshSub, "ST06_FaultOverbuild_Mesh", ovMk.BuildMesh("FaultOverbuild", 36f),
                new[] { mats.ledRed }, false);
            overGo.SetActive(false);
            anim.faultBobbinOverbuild = overGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "bobbin_rail",
                displayName = "伺服升降龙筋与双锥粗纱卷装",
                root = p04.transform,
                explodedOffset = new Vector3(0f, -0.25f, -0.78f)
            });

            // 集体落纱与高架交接
            var p05 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "05_DofferOverhead");
            var doffArm = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "DofferArm_Mover", new Vector3(0.40f, 0.44f, -0.56f));
            var dfMk = new TrainAR_MeshKit();
            dfMk.AddBeveledBox(Vector3.zero, new Vector3(5.96f, 0.07f, 0.09f), 0.008f, null, 0);
            for (int i = 0; i < spindleCount; i++)
                dfMk.AddBeveledBox(new Vector3(spindleXs[i] - 0.40f, 0.06f, 0.05f), new Vector3(0.08f, 0.14f, 0.06f), 0.006f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(doffArm, MeshSub, "ST06_DofferRail_Mesh", dfMk.BuildMesh("DofferRail", 36f),
                new[] { mats.safetyYellow, mats.machinedSteel });
            anim.dofferArmMover = doffArm.transform;

            // 上方转运门架
            var archMk = new TrainAR_MeshKit();
            archMk.AddBeveledBox(new Vector3(-1.45f, 2.62f, -0.35f), new Vector3(0.12f, 0.92f, 0.12f), 0.010f, null, 0);
            archMk.AddBeveledBox(new Vector3(+2.25f, 2.62f, -0.35f), new Vector3(0.12f, 0.92f, 0.12f), 0.010f, null, 0);
            archMk.AddBeveledBox(new Vector3(0.40f, 3.05f, -0.35f), new Vector3(4.10f, 0.12f, 0.24f), 0.012f, null, 1);
            // 四个待转运满管
            for (int b = 0; b < 4; b++)
            {
                float bx = Mathf.Lerp(-0.95f, 1.75f, b / 3f);
                archMk.AddBeveledCylinder(new Vector3(bx, 2.86f, -0.35f), 0.018f, 0.24f, 10, 0.003f, null, 2);
                archMk.AddBeveledCylinder(new Vector3(bx, 2.62f, -0.35f), 0.082f, 0.30f, 18, 0.022f, null, 3);
            }
            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST06_TransferArch_Mesh", archMk.BuildMesh("TransferArch", 38f),
                new[] { mats.castIron, mats.accentTeal, mats.machinedSteel, mats.rovingCream });

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "doffer_overhead",
                displayName = "自动集体落纱臂与粗细联吊轨接驳",
                root = p05.transform,
                explodedOffset = new Vector3(0f, 0.72f, -0.45f)
            });

            // 剖视齿轮箱、操作台与信号灯
            var p06 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "06_DriveConsole");
            var hsMk = new TrainAR_MeshKit();
            // 左端车头外壳
            hsMk.AddBeveledBox(new Vector3(-3.30f, 1.12f, 0.34f), new Vector3(1.16f, 1.88f, 0.56f), 0.024f, null, 0, 0.84f, 1.0f);
            hsMk.AddBeveledBox(new Vector3(-3.84f, 1.12f, -0.02f), new Vector3(0.14f, 1.88f, 1.24f), 0.018f, null, 0);
            hsMk.AddBeveledBox(new Vector3(-3.30f, 2.12f, -0.02f), new Vector3(1.22f, 0.16f, 1.28f), 0.018f, null, 1);
            hsMk.AddBeveledBox(new Vector3(-3.30f, 1.12f, 0.04f), new Vector3(0.98f, 1.56f, 0.06f), 0.010f, null, 2);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST06_Headstock_Mesh", hsMk.BuildMesh("Headstock", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.chamberDark });

            // 三枚啮合齿轮
            Mesh gearA = BuildGearMesh("ST06_GearLarge_Mesh", 0.28f, 0.10f, 18);
            Mesh gearB = BuildGearMesh("ST06_GearSmall_Mesh", 0.18f, 0.10f, 12);
            anim.headstockGears = new Transform[3];
            Vector3[] gPos = { new Vector3(-3.36f, 1.42f, -0.18f), new Vector3(-3.04f, 1.08f, -0.18f), new Vector3(-3.46f, 0.78f, -0.18f) };
            for (int g = 0; g < 3; g++)
            {
                var gg = FactoryUpgradeSharedKit.CreateSubRoot(p06.transform, $"HeadstockGear_{g}", gPos[g]);
                gg.AddComponent<MeshFilter>().sharedMesh = (g == 1) ? gearB : gearA;
                gg.AddComponent<MeshRenderer>().sharedMaterials = new[] { (g == 1) ? mats.machinedBrass : mats.machinedSteel, mats.blackOxide };
                anim.headstockGears[g] = gg.transform;
            }

            // 面向通道的操作台
            Mesh hmiMesh = FactoryUpgradeSharedKit.BuildHmiConsoleMesh(new Vector3(-3.12f, 0f, -0.96f), 14f);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST06_HmiConsole_Mesh", hmiMesh,
                new[] { mats.blackOxide, mats.machinedSteel, mats.hmiGlass, mats.ledRed, mats.ledGreen });

            FactoryUpgradeSharedKit.AttachBeaconTower(p06.transform, MeshSub, "ST06", new Vector3(-3.30f, 2.20f, -0.18f),
                mats, out anim.beaconGreenRenderer, out anim.beaconAmberRenderer, out anim.beaconRedRenderer, out anim.beaconGlowLight);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "drive_console",
                displayName = "半剖机头传动箱、HMI 与三色灯塔",
                root = p06.transform,
                explodedOffset = new Vector3(-0.78f, 0.25f, -0.45f)
            });

            anim.CacheInitialTransforms();
            anim.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            anim.ApplyAllImmediate(0.30f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[M2 BUILDER] Built ST-06 12-Spindle Roving Frame Hero CAD-PBR Prefab -> " + PrefabPath);
            return prefab;
        }

        /// <summary>从主机生成两侧通用的显示预制件，直接复用主机的所有零件网格与锭位。</summary>
        public static GameObject BuildExtensionBayPrefab()
        {
            var master = AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath);
            if (!master) master = BuildHeroPrefab();
            var root = Object.Instantiate(master);
            try
            {
                root.name = "PF_ST06_RovingExtensionBay_PBR";
                var unit = root.GetComponent<ST06_RovingFrameAnimator>();
                unit.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
                unit.ApplyAllImmediate();
                var bay = root.AddComponent<ST06ExtensionBayAnimator>();
                bay.suspendedFlyers = unit.suspendedFlyers;
                bay.rovingPackages = unit.rovingPackages;
                bay.draftingRollers = unit.draftingRollers;
                bay.headstockGears = unit.headstockGears;
                bay.bobbinRailMover = unit.bobbinRailMover;
                bay.dofferArmMover = unit.dofferArmMover;
                bay.creelCanRigs = unit.creelCanRigs;
                bay.solidDoors = root.transform.Find("00B_SolidFrontDoors").gameObject;
                bay.green = unit.beaconGreenRenderer;
                bay.amber = unit.beaconAmberRenderer;
                bay.red = unit.beaconRedRenderer;

                // 只保留机架和后筒等实际占地碰撞。锭位点选、故障演练和物流均由主机处理。
                foreach (var t in bay.suspendedFlyers) Object.DestroyImmediate(t.GetComponent<BoxCollider>());
                foreach (var t in bay.rovingPackages) Object.DestroyImmediate(t.GetComponent<BoxCollider>());
                Object.DestroyImmediate(unit.faultApronSlub);
                Object.DestroyImmediate(unit.faultBobbinOverbuild);
                Object.DestroyImmediate(unit.faultBrokenRovingFluff);
                Object.DestroyImmediate(unit.beaconGlowLight);
                Object.DestroyImmediate(unit);
                return PrefabUtility.SaveAsPrefabAsset(root, ExtBayPrefabPath);
            }
            finally { Object.DestroyImmediate(root); }
        }

        /// <summary>仅更新当前场景的粗纱长车。保留主机本体、实训引用与吊轨交接位置。</summary>
        public static void RefreshThreeBays()
        {
            var hero = Object.FindObjectOfType<ST06_RovingFrameAnimator>();
            if (!hero) throw new System.InvalidOperationException("当前场景缺少 ST06 粗纱主机。");
            var prefab = BuildExtensionBayPrefab();
            PlaceFollowers(hero, prefab);
        }

        internal static void PlaceFollowers(ST06_RovingFrameAnimator hero, GameObject prefab)
        {
            var parent = hero.transform.parent;
            // 同时纠正已有场景保留的旧龙筋高度覆盖值，编辑器静态预览也与从动机段一致。
            hero.bobbinRailMover.localPosition = prefab.GetComponent<ST06ExtensionBayAnimator>().bobbinRailMover.localPosition;
            PrefabUtility.RecordPrefabInstancePropertyModifications(hero.bobbinRailMover);
            for (int i = 0; i < 3; i++)
            {
                var extra = parent.Find("ST06_SouthLine_Bay" + i);
                if (extra) Object.DestroyImmediate(extra.gameObject);
            }

            // 主机局部 X 范围 [-3.91, 3.68]。两端之间留 0.01 的检修接缝。
            const float pitch = 7.60f;
            for (int side = -1; side <= 1; side += 2)
            {
                string name = side < 0 ? "ST06_ExtBay_North" : "ST06_ExtBay_South";
                var existing = parent.Find(name);
                var bay = existing ? existing.GetComponent<ST06ExtensionBayAnimator>() : null;
                if (!bay)
                {
                    if (existing) Object.DestroyImmediate(existing.gameObject);
                    var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                    go.name = name;
                    bay = go.GetComponent<ST06ExtensionBayAnimator>();
                }
                bay.source = hero;
                bay.transform.SetPositionAndRotation(hero.transform.TransformPoint(Vector3.right * (side * pitch)), hero.transform.rotation);
                bay.transform.localScale = hero.transform.localScale;
                PrefabUtility.RecordPrefabInstancePropertyModifications(bay.transform);
                PrefabUtility.RecordPrefabInstancePropertyModifications(bay);
            }
        }

        private static Mesh BuildSuspendedFlyerMesh()
        {
            var mk = new TrainAR_MeshKit();
            // 中空锭颈与倒置支臂
            mk.AddBeveledCylinder(new Vector3(0f, -0.04f, 0f), 0.042f, 0.12f, 16, 0.006f, null, 1);
            mk.AddBeveledBox(new Vector3(0f, -0.10f, 0f), new Vector3(0.25f, 0.036f, 0.048f), 0.008f, null, 0);
            mk.AddBeveledBox(new Vector3(-0.115f, -0.34f, 0f), new Vector3(0.026f, 0.48f, 0.032f), 0.006f, null, 0);
            mk.AddBeveledBox(new Vector3(+0.115f, -0.34f, 0f), new Vector3(0.026f, 0.48f, 0.032f), 0.006f, null, 0);
            // 向内抵住卷装的压掌
            mk.AddBeveledBox(new Vector3(+0.088f, -0.46f, 0.02f), new Vector3(0.062f, 0.026f, 0.026f), 0.004f, Quaternion.Euler(0f, 18f, 0f), 2);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST06_SuspendedFlyer_Mesh", mk.BuildMesh("SuspendedFlyer", 36f));
        }

        private static Mesh BuildLongDraftingRollerMesh(float lenX)
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisX = Quaternion.Euler(0f, 0f, 90f);
            mk.AddBeveledCylinder(Vector3.zero, 0.036f, lenX, 16, 0.005f, axisX, 0);
            for (int k = 0; k < 7; k++)
                mk.AddBeveledCylinder(new Vector3(Mathf.Lerp(-lenX * 0.46f, lenX * 0.46f, k / 6f), 0f, 0f), 0.046f, 0.04f, 14, 0.004f, axisX, 1);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST06_LongDraftRoller_Mesh", mk.BuildMesh("LongDraftRoller", 36f));
        }

        private static Mesh BuildGearMesh(string name, float r, float thickness, int teeth)
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);
            mk.AddBeveledCylinder(Vector3.zero, r, thickness, 24, 0.008f, axisZ, 0);
            mk.AddBeveledCylinder(Vector3.zero, r * 0.34f, thickness + 0.06f, 14, 0.005f, axisZ, 1);
            for (int t = 0; t < teeth; t++)
            {
                float a = (t * 360f / teeth) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * (r + 0.018f), Mathf.Sin(a) * (r + 0.018f), 0f);
                mk.AddBeveledBox(p, new Vector3(0.032f, 0.038f, thickness * 0.92f), 0.004f, Quaternion.Euler(0f, 0f, t * 360f / teeth), 0);
            }
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, name, mk.BuildMesh(name, 36f));
        }
    }
}
