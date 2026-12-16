using CNC.TrainAR;
using CNC.TrainAR.Editor;
using UnityEditor;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>生成末道并条机并绑定喂入、牵伸、圈条及换筒部件。</summary>
    public static class ST04_DrawFrameBuilder
    {
        public const string PrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST04_DrawFrame_PBR.prefab";
        private const string MeshSub = "ST04_DrawFrame";

        public static GameObject BuildPrefab()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();

            var root = new GameObject("ST04_DrawFrame_PBR");
            var anim = root.AddComponent<ST04_DrawFrameAnimator>();

            Mesh solidCanMesh = FactoryUpgradeSharedKit.BuildSliverCanMesh(MeshSub, "ST04_FeedCanSolid_Mesh", 0.25f, 0.96f, false, true);
            Mesh cutCanMesh = FactoryUpgradeSharedKit.BuildSliverCanMesh(MeshSub, "ST04_FeedCanCutaway_Mesh", 0.25f, 0.96f, true, true);
            Mesh emptyCanMesh = FactoryUpgradeSharedKit.BuildSliverCanMesh(MeshSub, "ST04_EmptyCan_Mesh", 0.25f, 0.96f, false, false);
            Mesh beadMesh = FactoryUpgradeSharedKit.BuildFluffyCottonTuftMesh(MeshSub, "ST04_SliverBead_Mesh", 0.042f);

            // 底座与后壳
            var baseGo = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00_MainChassis");
            var baseMk = new TrainAR_MeshKit();
            // 铸铁牵伸床身
            baseMk.AddBeveledBox(new Vector3(0.21f, 0.16f, 0f), new Vector3(2.58f, 0.24f, 1.38f), 0.022f, null, 0, 0.78f, 0.96f);
            // 调平脚贴地
            float[] fxs = { -0.92f, 0.22f, 1.36f };
            float[] fzs = { -0.56f, 0.56f };
            foreach (float fx in fxs)
                foreach (float fz in fzs)
                    baseMk.AddBeveledCylinder(new Vector3(fx, 0.03f, fz), 0.075f, 0.06f, 14, 0.008f, null, 1);
            // 后壁与剖视腔
            baseMk.AddBeveledBox(new Vector3(0.22f, 0.96f, 0.56f), new Vector3(2.45f, 1.48f, 0.18f), 0.022f, null, 2, 0.84f, 1.0f);
            baseMk.AddBeveledBox(new Vector3(0.22f, 1.12f, 0.44f), new Vector3(2.22f, 1.08f, 0.06f), 0.010f, null, 3);
            // 顶罩与剖面
            baseMk.AddBeveledBox(new Vector3(0.22f, 1.78f, 0.06f), new Vector3(2.48f, 0.16f, 1.16f), 0.020f, null, 4);
            baseMk.AddBeveledBox(new Vector3(0.22f, 0.68f, -0.54f), new Vector3(2.42f, 0.56f, 0.14f), 0.016f, null, 2);
            baseMk.AddBeveledBox(new Vector3(0.22f, 0.98f, -0.55f), new Vector3(2.44f, 0.06f, 0.16f), 0.008f, null, 5); // 金属切边
            FactoryUpgradeSharedKit.AttachMesh(baseGo, MeshSub, "ST04_MainChassis_Mesh", baseMk.BuildMesh("MainChassis", 36f),
                new[] { mats.castIron, mats.rubber, mats.housingWhite, mats.chamberDark, mats.accentTeal, mats.cutawayAlloy });

            // 实体模式的牵伸盖板
            var frontHood = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00B_SolidFrontHood");
            var fhMk = new TrainAR_MeshKit();
            fhMk.AddBeveledBox(new Vector3(0.22f, 1.38f, -0.54f), new Vector3(2.38f, 0.72f, 0.08f), 0.016f, null, 0);
            fhMk.AddBeveledBox(new Vector3(0.22f, 1.38f, -0.585f), new Vector3(1.62f, 0.34f, 0.02f), 0.005f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(frontHood, MeshSub, "ST04_SolidHood_Mesh", fhMk.BuildMesh("SolidHood", 36f),
                new[] { mats.housingWhite, mats.acrylicGlass }, false);
            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "solid_hood",
                displayName = "牵伸区防尘罩门",
                root = frontHood.transform,
                hideInCutaway = true,
                onlyInSolid = true
            });

            // 六筒喂入架和光电喂入台
            var p01 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "01_CreelCans");
            var creelMk = new TrainAR_MeshKit();
            // 高架门梁
            float[] legX = { -3.05f, -1.95f, -1.12f };
            float[] legZ = { -0.92f, +0.92f };
            foreach (float lx in legX)
                foreach (float lz in legZ)
                    creelMk.AddBeveledBox(new Vector3(lx, 0.86f, lz), new Vector3(0.08f, 1.72f, 0.08f), 0.010f, null, 0);
            // 纵梁和六个导向件
            creelMk.AddBeveledBox(new Vector3(-2.08f, 1.68f, -0.92f), new Vector3(2.08f, 0.10f, 0.09f), 0.012f, null, 1);
            creelMk.AddBeveledBox(new Vector3(-2.08f, 1.68f, +0.92f), new Vector3(2.08f, 0.10f, 0.09f), 0.012f, null, 1);
            for (int r = 0; r < 3; r++)
            {
                float rx = Mathf.Lerp(-2.85f, -1.35f, r / 2f);
                creelMk.AddBeveledCylinder(new Vector3(rx, 1.64f, 0f), 0.036f, 1.84f, 16, 0.004f, Quaternion.Euler(90f, 0f, 0f), 2);
            }
            // 喂入台与光电探头
            creelMk.AddBeveledBox(new Vector3(-1.45f, 1.48f, 0f), new Vector3(0.95f, 0.045f, 1.56f), 0.008f, null, 2);
            creelMk.AddBeveledBox(new Vector3(-1.12f, 1.56f, 0f), new Vector3(0.08f, 0.07f, 1.52f), 0.006f, null, 3);
            creelMk.AddBeveledBox(new Vector3(-1.12f, 1.56f, -0.77f), new Vector3(0.05f, 0.04f, 0.02f), 0.003f, null, 4); // 光电检测点
            // 六条连续喂入棉条
            for (int c = 0; c < 6; c++)
            {
                float cx = (c < 3) ? -2.65f : -1.85f;
                float cz = Mathf.Lerp(-0.62f, 0.62f, (c % 3) / 2f);
                creelMk.AddBeveledCylinder(new Vector3(cx, 1.32f, cz), 0.028f, 0.66f, 10, 0.006f, null, 5);
                float endZ = Mathf.Lerp(-0.22f, 0.22f, c / 5f);
                Vector3 a = new Vector3(cx, 1.64f, cz);
                Vector3 b = new Vector3(-0.72f, 1.38f, endZ);
                Vector3 mid = (a + b) * 0.5f;
                Vector3 dir = b - a;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir.normalized);
                creelMk.AddBeveledCylinder(mid, 0.026f, dir.magnitude, 10, 0.005f, rot, 5);
            }
            FactoryUpgradeSharedKit.AttachMesh(p01, MeshSub, "ST04_CreelGantry_Mesh", creelMk.BuildMesh("CreelGantry", 36f),
                new[] { mats.castIron, mats.accentTeal, mats.machinedSteel, mats.blackOxide, mats.laserCyan, mats.cottonFleece });

            // 六个动态剖视喂入筒
            anim.feedCanRigs = new DynamicCutawayCanRig[6];
            for (int c = 0; c < 6; c++)
            {
                float cx = (c < 3) ? -2.65f : -1.85f;
                float cz = Mathf.Lerp(-0.62f, 0.62f, (c % 3) / 2f);
                anim.feedCanRigs[c] = FactoryUpgradeSharedKit.SpawnDynamicCutawaySliverCan(
                    p01.transform, $"FeedSliverCan_{c:D2}", new Vector3(cx, 0f, cz),
                    MeshSub, "ST04_FeedCan", 0.25f, 0.96f, mats, mats.cottonFleece, 0.78f, true);
            }

            var feedBeadGroup = FactoryUpgradeSharedKit.CreateSubRoot(p01.transform, "DynamicFeedBeads");
            anim.feedSliverBeads = FactoryUpgradeSharedKit.SpawnDynamicInstances(feedBeadGroup.transform, "FeedBead", 18, beadMesh, mats.cottonFleece);

            // 故障 A 的断条标记
            var breakGo = FactoryUpgradeSharedKit.CreateSubRoot(p01.transform, "Fault_BrokenSliverGap", new Vector3(-1.35f, 1.56f, -0.18f));
            var bkMk = new TrainAR_MeshKit();
            bkMk.AddBeveledBox(new Vector3(0f, 0.04f, 0f), new Vector3(0.42f, 0.14f, 0.16f), 0.02f, Quaternion.Euler(0f, 0f, -18f), 0);
            bkMk.AddBeveledBox(new Vector3(-0.32f, -0.18f, 0f), new Vector3(0.08f, 0.36f, 0.08f), 0.02f, Quaternion.Euler(0f, 0f, 22f), 1);
            FactoryUpgradeSharedKit.AttachMesh(breakGo, MeshSub, "ST04_FaultBreak_Mesh", bkMk.BuildMesh("FaultBreak", 40f),
                new[] { mats.ledRed, mats.cottonFleece }, false);
            breakGo.SetActive(false);
            anim.faultBrokenSliverGap = breakGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "creel_cans",
                displayName = "六筒喂入导条架与光电自停",
                root = p01.transform,
                explodedOffset = new Vector3(-0.75f, 0.18f, 0f)
            });

            // 凹凸罗拉自调匀整机构
            var p02 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "02_Autoleveler");
            var alMk = new TrainAR_MeshKit();
            // 传感器支架与激光头
            alMk.AddBeveledBox(new Vector3(-0.68f, 1.36f, 0f), new Vector3(0.28f, 0.42f, 0.78f), 0.014f, null, 0);
            alMk.AddBeveledBox(new Vector3(-0.68f, 1.56f, -0.40f), new Vector3(0.22f, 0.075f, 0.03f), 0.005f, null, 1); // 激光传感器
            alMk.AddBeveledCylinder(new Vector3(-0.68f, 1.24f, 0f), 0.075f, 0.68f, 20, 0.006f, Quaternion.Euler(90f, 0f, 0f), 2);
            FactoryUpgradeSharedKit.AttachMesh(p02, MeshSub, "ST04_Autoleveler_Mesh", alMk.BuildMesh("Autoleveler", 36f),
                new[] { mats.castIron, mats.laserCyan, mats.machinedBrass });

            var alRot = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "AutolevelerRoller_Rot", new Vector3(-0.68f, 1.38f, 0f));
            var alrMk = new TrainAR_MeshKit();
            alrMk.AddBeveledCylinder(Vector3.zero, 0.068f, 0.64f, 20, 0.006f, Quaternion.Euler(90f, 0f, 0f), 0);
            alrMk.AddBeveledCylinder(Vector3.zero, 0.088f, 0.18f, 20, 0.006f, Quaternion.Euler(90f, 0f, 0f), 1);
            FactoryUpgradeSharedKit.AttachMesh(alRot, MeshSub, "ST04_AlRoller_Mesh", alrMk.BuildMesh("AlRoller", 38f),
                new[] { mats.machinedSteel, mats.machinedBrass }, false);
            anim.autolevelerRoller = alRot.transform;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "autoleveler",
                displayName = "凹凸检测罗拉与自调匀整",
                root = p02.transform,
                explodedOffset = new Vector3(-0.22f, 0.56f, -0.35f)
            });

            // 四上三下牵伸区
            var p03 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "03_DraftingZone");
            var drMk = new TrainAR_MeshKit();
            // 气动加压臂与压杆
            drMk.AddBeveledBox(new Vector3(0.08f, 1.56f, 0.12f), new Vector3(0.96f, 0.14f, 0.66f), 0.016f, null, 0);
            drMk.AddBeveledBox(new Vector3(0.08f, 1.12f, 0f), new Vector3(1.06f, 0.12f, 0.72f), 0.012f, null, 1);
            drMk.AddBeveledBox(new Vector3(0.18f, 1.29f, 0f), new Vector3(0.05f, 0.04f, 0.64f), 0.004f, null, 2); // 加压杆
            // 连续牵伸棉网
            drMk.AddBeveledBox(new Vector3(0.05f, 1.285f, 0f), new Vector3(1.02f, 0.032f, 0.44f), 0.008f, null, 3);
            FactoryUpgradeSharedKit.AttachMesh(p03, MeshSub, "ST04_DraftingFrame_Mesh", drMk.BuildMesh("DraftingFrame", 36f),
                new[] { mats.accentTeal, mats.castIron, mats.machinedBrass, mats.cottonFleece });

            // 三根沟槽下罗拉与四根上胶辊
            Mesh botRollerMesh = BuildRollerMesh("ST04_BottomRoller_Mesh", 0.058f, 0.68f);
            Mesh topRollerMesh = BuildRollerMesh("ST04_TopCotRoller_Mesh", 0.064f, 0.64f);
            anim.bottomDraftingRollers = new Transform[3];
            float[] botX = { -0.28f, 0.06f, 0.42f };
            for (int i = 0; i < 3; i++)
            {
                var rGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, $"BotDraftRoller_{i}", new Vector3(botX[i], 1.22f, 0f));
                rGo.AddComponent<MeshFilter>().sharedMesh = botRollerMesh;
                rGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide };
                anim.bottomDraftingRollers[i] = rGo.transform;
            }
            anim.topRubberRollers = new Transform[4];
            float[] topX = { -0.28f, 0.02f, 0.24f, 0.44f };
            for (int i = 0; i < 4; i++)
            {
                var rGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, $"TopCotRoller_{i}", new Vector3(topX[i], 1.36f, 0f));
                rGo.AddComponent<MeshFilter>().sharedMesh = topRollerMesh;
                rGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.rubberApron, mats.machinedSteel };
                anim.topRubberRollers[i] = rGo.transform;
            }

            // 故障 B 的绕花
            var lapGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "Fault_RollerLap", new Vector3(0.44f, 1.36f, -0.05f));
            var lpMk = new TrainAR_MeshKit();
            lpMk.AddBeveledCylinder(Vector3.zero, 0.145f, 0.56f, 18, 0.045f, Quaternion.Euler(90f, 0f, 0f), 0);
            lpMk.AddBeveledBox(new Vector3(0.06f, 0.05f, -0.12f), new Vector3(0.24f, 0.24f, 0.34f), 0.07f, Quaternion.Euler(12f, 18f, -10f), 0);
            FactoryUpgradeSharedKit.AttachMesh(lapGo, MeshSub, "ST04_FaultRollerLap_Mesh", lpMk.BuildMesh("FaultRollerLap", 50f),
                new[] { mats.cottonFleece }, false);
            lapGo.SetActive(false);
            anim.faultRollerLap = lapGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "drafting_rollers",
                displayName = "半剖四上三下高速牵伸区",
                root = p03.transform,
                explodedOffset = new Vector3(0f, 0.55f, -0.58f)
            });

            // 集束喇叭口和压辊
            var p04 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "04_TrumpetCalender");
            var trMk = new TrainAR_MeshKit();
            // 渐缩喇叭口
            trMk.AddBeveledCylinder(new Vector3(0.76f, 1.29f, 0f), 0.105f, 0.24f, 20, 0.014f, Quaternion.Euler(0f, 0f, 90f), 0);
            trMk.AddBeveledCylinder(new Vector3(0.92f, 1.29f, 0f), 0.052f, 0.16f, 18, 0.008f, Quaternion.Euler(0f, 0f, 90f), 0);
            // 压辊侧板与导条桥
            trMk.AddBeveledBox(new Vector3(1.14f, 1.28f, -0.26f), new Vector3(0.32f, 0.44f, 0.06f), 0.010f, null, 1);
            trMk.AddBeveledBox(new Vector3(1.14f, 1.28f, +0.26f), new Vector3(0.32f, 0.44f, 0.06f), 0.010f, null, 1);
            trMk.AddBeveledCylinder(new Vector3(1.48f, 1.44f, 0f), 0.036f, 0.72f, 12, 0.010f, Quaternion.Euler(0f, 0f, 76f), 2);
            FactoryUpgradeSharedKit.AttachMesh(p04, MeshSub, "ST04_TrumpetCalender_Mesh", trMk.BuildMesh("TrumpetCalender", 36f),
                new[] { mats.machinedBrass, mats.castIron, mats.cottonFleece });

            Mesh calMesh = BuildRollerMesh("ST04_CalenderRoller_Mesh", 0.078f, 0.44f);
            var calA = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "CalenderRoller_A", new Vector3(1.14f, 1.20f, 0f));
            calA.AddComponent<MeshFilter>().sharedMesh = calMesh;
            calA.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide };
            anim.calenderRollerA = calA.transform;

            var calB = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "CalenderRoller_B", new Vector3(1.14f, 1.37f, 0f));
            calB.AddComponent<MeshFilter>().sharedMesh = calMesh;
            calB.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide };
            anim.calenderRollerB = calB.transform;

            var outBeadGroup = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "DynamicOutputBeads");
            anim.outputSliverBeads = FactoryUpgradeSharedKit.SpawnDynamicInstances(outBeadGroup.transform, "OutBead", 10, beadMesh, mats.cottonFleece);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "trumpet_calender",
                displayName = "集束喇叭口与高速大压辊",
                root = p04.transform,
                explodedOffset = new Vector3(0.28f, 0.36f, -0.52f)
            });

            // 偏心圈条和自动换筒
            var p05 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "05_CoilerChanger");
            var coilMk = new TrainAR_MeshKit();
            // 连接牵伸区的悬臂
            coilMk.AddBeveledBox(new Vector3(1.52f, 1.52f, 0f), new Vector3(0.24f, 0.24f, 0.56f), 0.014f, null, 0);
            coilMk.AddBeveledBox(new Vector3(1.96f, 1.52f, 0f), new Vector3(0.76f, 0.24f, 0.76f), 0.020f, null, 0);
            coilMk.AddBeveledCylinder(new Vector3(1.96f, 1.66f, 0f), 0.38f, 0.10f, 24, 0.012f, null, 1);
            // 圈条器与备用筒底座
            coilMk.AddBeveledBox(new Vector3(1.96f, 0.03f, 0.48f), new Vector3(0.84f, 0.06f, 1.84f), 0.008f, null, 2);
            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST04_CoilerHead_Mesh", coilMk.BuildMesh("CoilerHead", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.castIron });

            // 旋转偏心圈条盘
            var discGo = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "CoilerDisc_Rot", new Vector3(1.96f, 1.36f, 0f));
            var dMk = new TrainAR_MeshKit();
            dMk.AddBeveledCylinder(Vector3.zero, 0.28f, 0.06f, 24, 0.008f, null, 0);
            dMk.AddBeveledCylinder(new Vector3(0.11f, -0.05f, 0f), 0.048f, 0.12f, 14, 0.006f, Quaternion.Euler(0f, 0f, -18f), 1);
            FactoryUpgradeSharedKit.AttachMesh(discGo, MeshSub, "ST04_CoilerDisc_Mesh", dMk.BuildMesh("CoilerDisc", 36f),
                new[] { mats.machinedSteel, mats.machinedBrass }, false);
            anim.coilerDisc = discGo.transform;

            // 输出端剖视条筒
            anim.deliveryCanRig = FactoryUpgradeSharedKit.SpawnDynamicCutawaySliverCan(
                p05.transform, "DeliverySliverCan", new Vector3(1.96f, 0.06f, 0f),
                MeshSub, "ST04_DeliveryCan", 0.28f, 1.12f, mats, mats.cottonFleece, 0.48f, true);
            anim.deliverySliverStack = anim.deliveryCanRig.coilStack;

            // 备用空筒
            var standbyGo = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "StandbyEmptyCan", new Vector3(1.96f, 0.06f, 0.96f));
            standbyGo.AddComponent<MeshFilter>().sharedMesh = emptyCanMesh;
            standbyGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.sliverCan, mats.machinedSteel, mats.cottonFleece, mats.blackOxide };

            var pusherGo = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "CanChangerPusher", new Vector3(1.96f, 0.34f, 0.68f));
            var puMk = new TrainAR_MeshKit();
            puMk.AddBeveledBox(Vector3.zero, new Vector3(0.46f, 0.10f, 0.10f), 0.012f, null, 0);
            puMk.AddBeveledCylinder(new Vector3(0f, 0f, 0.24f), 0.032f, 0.44f, 14, 0.005f, Quaternion.Euler(90f, 0f, 0f), 1);
            FactoryUpgradeSharedKit.AttachMesh(pusherGo, MeshSub, "ST04_CanPusher_Mesh", puMk.BuildMesh("CanPusher", 36f),
                new[] { mats.safetyYellow, mats.machinedSteel }, false);
            anim.canChangerPusher = pusherGo.transform;

            // 故障 C 的溢出棉条
            var overGo = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "Fault_CanOverflow", new Vector3(1.96f, 1.24f, -0.06f));
            var ovMk = new TrainAR_MeshKit();
            ovMk.AddBeveledBox(new Vector3(0f, 0f, 0f), new Vector3(0.56f, 0.24f, 0.56f), 0.08f, Quaternion.Euler(6f, 14f, -8f), 0);
            ovMk.AddBeveledBox(new Vector3(-0.14f, -0.10f, -0.18f), new Vector3(0.32f, 0.22f, 0.28f), 0.07f, Quaternion.Euler(-10f, -20f, 6f), 0);
            FactoryUpgradeSharedKit.AttachMesh(overGo, MeshSub, "ST04_FaultOverflow_Mesh", ovMk.BuildMesh("FaultOverflow", 50f),
                new[] { mats.cottonFleece }, false);
            overGo.SetActive(false);
            anim.faultCanOverflow = overGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "coiler_changer",
                displayName = "偏心高速圈条盘与自动换筒",
                root = p05.transform,
                explodedOffset = new Vector3(0.72f, 0.24f, -0.15f)
            });

            // 操作台与三色灯
            var p06 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "06_ConsoleBeacon");
            Mesh hmiMesh = FactoryUpgradeSharedKit.BuildHmiConsoleMesh(new Vector3(1.22f, 0f, -0.88f), -10f);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST04_HmiConsole_Mesh", hmiMesh,
                new[] { mats.blackOxide, mats.machinedSteel, mats.hmiGlass, mats.ledRed, mats.ledGreen });

            FactoryUpgradeSharedKit.AttachBeaconTower(p06.transform, MeshSub, "ST04", new Vector3(0.85f, 1.86f, -0.16f),
                mats, out anim.beaconGreenRenderer, out anim.beaconAmberRenderer, out anim.beaconRedRenderer, out anim.beaconGlowLight);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "console_beacon",
                displayName = "智能 HMI 面板与三色灯塔",
                root = p06.transform,
                explodedOffset = new Vector3(0.35f, 0.45f, -0.55f)
            });

            anim.CacheInitialTransforms();
            anim.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            anim.ApplyAllImmediate(0.30f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[M2 BUILDER] Built ST-04 Finisher Draw Frame CAD-PBR Prefab -> " + PrefabPath);
            return prefab;
        }

        private static Mesh BuildRollerMesh(string name, float radius, float lengthZ)
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);
            mk.AddBeveledCylinder(Vector3.zero, radius, lengthZ, 22, 0.008f, axisZ, 0);
            mk.AddBeveledCylinder(Vector3.zero, radius * 0.36f, lengthZ + 0.16f, 14, 0.005f, axisZ, 1);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, name, mk.BuildMesh(name, 38f));
        }
    }
}
