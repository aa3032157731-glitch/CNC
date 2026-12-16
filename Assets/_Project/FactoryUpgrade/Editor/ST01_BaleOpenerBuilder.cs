using CNC.TrainAR;
using CNC.TrainAR.Editor;
using UnityEditor;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>生成往复抓棉机及可交互的抓棉臂、轨道和输棉结构。</summary>
    public static class ST01_BaleOpenerBuilder
    {
        public const string PrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST01_BaleOpener_PBR.prefab";
        private const string MeshSub = "ST01_BaleOpener";

        public static GameObject BuildPrefab()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();

            var root = new GameObject("ST01_BaleOpener_PBR");
            var anim = root.AddComponent<ST01_BaleOpenerAnimator>();

            // 棉包阵列与钢托台
            var p01 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "01_BaleArray");
            var deckMk = new TrainAR_MeshKit();
            // 开槽承载平台
            deckMk.AddBeveledBox(new Vector3(0f, 0.045f, -0.62f), new Vector3(8.55f, 0.09f, 1.38f), 0.014f, null, 0, 0.78f, 0.96f);
            // 黄色边缘线
            deckMk.AddBeveledBox(new Vector3(0f, 0.025f, -1.32f), new Vector3(8.62f, 0.05f, 0.06f), 0.008f, null, 1, 0.85f, 1.0f);
            deckMk.AddBeveledBox(new Vector3(0f, 0.025f, +0.08f), new Vector3(8.62f, 0.05f, 0.06f), 0.008f, null, 1, 0.85f, 1.0f);
            FactoryUpgradeSharedKit.AttachMesh(p01, MeshSub, "ST01_BaleDeck_Mesh", deckMk.BuildMesh("BaleDeck", 36f),
                new[] { mats.castIron, mats.safetyYellow });

            // 十四个交错排列的棉包
            Mesh baleMesh = BuildSingleCottonBaleMesh();
            anim.baleTopLayers = new Transform[14];
            for (int i = 0; i < 14; i++)
            {
                float bx = Mathf.Lerp(-3.75f, 3.75f, i / 13f);
                var bGo = new GameObject($"CottonBale_{i:D2}");
                bGo.transform.SetParent(p01.transform, false);
                bGo.transform.localPosition = new Vector3(bx, 0.09f, -0.62f);
                var mf = bGo.AddComponent<MeshFilter>();
                mf.sharedMesh = baleMesh;
                var mr = bGo.AddComponent<MeshRenderer>();
                bool warmBatch = (i % 3 == 1);
                mr.sharedMaterials = new[] { warmBatch ? mats.baleWrapWarm : mats.cottonFleece, mats.blackOxide };
                var bc = bGo.AddComponent<BoxCollider>();
                bc.center = baleMesh.bounds.center;
                bc.size = baleMesh.bounds.size;
                anim.baleTopLayers[i] = bGo.transform;
            }

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "bale_array",
                displayName = "多批交叉排包原棉阵",
                root = p01.transform,
                explodedOffset = new Vector3(0f, -0.18f, -0.72f)
            });

            // 轨道与往复机架
            var p02 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "02_RailGantry");
            var railMk = new TrainAR_MeshKit();
            // 两条工字钢轨
            railMk.AddBeveledBox(new Vector3(0.05f, 0.06f, 0.58f), new Vector3(9.10f, 0.12f, 0.92f), 0.015f, null, 0, 0.78f, 0.96f);
            railMk.AddBeveledBox(new Vector3(0.05f, 0.15f, 0.22f), new Vector3(9.05f, 0.065f, 0.075f), 0.008f, null, 1);
            railMk.AddBeveledBox(new Vector3(0.05f, 0.15f, 0.94f), new Vector3(9.05f, 0.065f, 0.075f), 0.008f, null, 1);
            // 中心齿条与吸棉槽
            railMk.AddBeveledBox(new Vector3(0.05f, 0.14f, 0.58f), new Vector3(8.95f, 0.05f, 0.42f), 0.008f, null, 2);
            // 每隔 0.9 米铺一根横枕
            for (int s = 0; s < 10; s++)
            {
                float sx = Mathf.Lerp(-4.2f, 4.3f, s / 9f);
                railMk.AddBeveledBox(new Vector3(sx, 0.03f, 0.58f), new Vector3(0.14f, 0.06f, 1.08f), 0.008f, null, 2);
            }
            FactoryUpgradeSharedKit.AttachMesh(p02, MeshSub, "ST01_RailBed_Mesh", railMk.BuildMesh("RailBed", 36f),
                new[] { mats.castIron, mats.machinedSteel, mats.blackOxide });

            // 运行时移动的小车
            var carriageGo = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "GantryCarriage_Mover", new Vector3(0.35f, 0.18f, 0.58f));
            anim.gantryCarriage = carriageGo.transform;

            var bogieMk = new TrainAR_MeshKit();
            // 铸铁底架与升降柱
            bogieMk.AddBeveledBox(new Vector3(0f, 0.22f, 0f), new Vector3(1.18f, 0.34f, 0.88f), 0.022f, null, 0, 0.80f, 0.98f);
            bogieMk.AddBeveledBox(new Vector3(0f, 1.18f, 0.08f), new Vector3(0.92f, 1.88f, 0.72f), 0.028f, null, 1, 0.84f, 1.0f);
            // 顶盖与前面板
            bogieMk.AddBeveledBox(new Vector3(0f, 2.18f, 0.08f), new Vector3(0.98f, 0.16f, 0.78f), 0.020f, null, 2);
            bogieMk.AddBeveledBox(new Vector3(-0.34f, 1.18f, -0.29f), new Vector3(0.065f, 1.72f, 0.055f), 0.008f, null, 3);
            bogieMk.AddBeveledBox(new Vector3(+0.34f, 1.18f, -0.29f), new Vector3(0.065f, 1.72f, 0.055f), 0.008f, null, 3);
            // 侧驱电机外壳
            bogieMk.AddBeveledCylinder(new Vector3(0.62f, 0.34f, 0.12f), 0.14f, 0.32f, 18, 0.012f, Quaternion.Euler(0f, 0f, 90f), 4);
            FactoryUpgradeSharedKit.AttachMesh(carriageGo, MeshSub, "ST01_CarriageTower_Mesh", bogieMk.BuildMesh("CarriageTower", 36f),
                new[] { mats.castIron, mats.housingWhite, mats.accentTeal, mats.machinedSteel, mats.blackOxide });

            // 四个带轮缘的行走轮
            Mesh wheelMesh = BuildFlangedWheelMesh();
            anim.carriageWheels = new Transform[4];
            Vector3[] wPos =
            {
                new Vector3(-0.42f, 0.06f, -0.36f), new Vector3(0.42f, 0.06f, -0.36f),
                new Vector3(-0.42f, 0.06f,  0.36f), new Vector3(0.42f, 0.06f,  0.36f)
            };
            for (int w = 0; w < 4; w++)
            {
                var wg = new GameObject($"CarriageWheel_{w}");
                wg.transform.SetParent(carriageGo.transform, false);
                wg.transform.localPosition = wPos[w];
                wg.AddComponent<MeshFilter>().sharedMesh = wheelMesh;
                wg.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide };
                anim.carriageWheels[w] = wg.transform;
            }

            // 故障 C 的大块撕裂棉团
            var railHeap = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "Fault_RailCottonHeap", new Vector3(0.85f, 0.24f, 0.20f));
            var heapMk = new TrainAR_MeshKit();
            heapMk.AddBeveledBox(new Vector3(0f, 0.08f, 0f), new Vector3(0.58f, 0.26f, 0.38f), 0.09f, Quaternion.Euler(6f, 18f, -8f), 0);
            heapMk.AddBeveledBox(new Vector3(0.35f, 0.06f, -0.14f), new Vector3(0.42f, 0.22f, 0.32f), 0.08f, Quaternion.Euler(-8f, -15f, 10f), 0);
            heapMk.AddBeveledBox(new Vector3(-0.32f, 0.07f, 0.12f), new Vector3(0.45f, 0.24f, 0.34f), 0.08f, Quaternion.Euler(10f, 32f, 5f), 0);
            FactoryUpgradeSharedKit.AttachMesh(railHeap, MeshSub, "ST01_FaultRailHeap_Mesh", heapMk.BuildMesh("FaultRailHeap", 50f),
                new[] { mats.cottonFleece }, false);
            railHeap.SetActive(false);
            anim.faultRailCottonHeap = railHeap;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "rail_gantry",
                displayName = "往复行走轨道与龙门机车",
                root = p02.transform,
                explodedOffset = new Vector3(0f, 0.22f, 0.65f)
            });

            // 剖视抓棉臂与双打手
            var p03 = FactoryUpgradeSharedKit.CreateSubRoot(carriageGo.transform, "03_PluckingArm", new Vector3(0f, 1.06f, 0f));
            anim.pluckingArmElevator = p03.transform;

            // 悬臂抓棉头
            var armMk = new TrainAR_MeshKit();
            // 后支座和上梁
            armMk.AddBeveledBox(new Vector3(0f, 0.24f, -0.45f), new Vector3(0.76f, 0.38f, 0.56f), 0.022f, null, 0);
            armMk.AddBeveledBox(new Vector3(0f, 0.32f, -1.16f), new Vector3(0.84f, 0.20f, 1.48f), 0.020f, null, 1); // 顶罩
            // 剖面两侧的框架
            armMk.AddBeveledBox(new Vector3(-0.38f, 0.06f, -1.20f), new Vector3(0.06f, 0.34f, 1.38f), 0.010f, null, 3); // 负 X 侧切边
            armMk.AddBeveledBox(new Vector3(+0.38f, 0.06f, -1.20f), new Vector3(0.06f, 0.34f, 1.38f), 0.010f, null, 3); // 正 X 侧切边
            armMk.AddBeveledBox(new Vector3(0f, 0.21f, -1.86f), new Vector3(0.82f, 0.055f, 0.065f), 0.008f, null, 3); // 顶部薄边
            // 前轴承横梁
            armMk.AddBeveledBox(new Vector3(0f, 0.04f, -1.86f), new Vector3(0.56f, 0.048f, 0.048f), 0.006f, null, 2);
            // 打手下方六根压棉格栅
            for (int r = 0; r < 6; r++)
            {
                float rz = Mathf.Lerp(-0.68f, -1.72f, r / 5f);
                armMk.AddBeveledBox(new Vector3(0f, -0.14f, rz), new Vector3(0.72f, 0.028f, 0.045f), 0.005f, null, 4);
            }
            FactoryUpgradeSharedKit.AttachMesh(p03, MeshSub, "ST01_PluckingArm_Mesh", armMk.BuildMesh("PluckingArm", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.castIron, mats.cutawayAlloy, mats.machinedBrass });

            // 实体模式的前罩和侧罩
            var shroudGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "03B_PluckingFrontShroud");
            var shMk = new TrainAR_MeshKit();
            shMk.AddBeveledBox(new Vector3(0f, 0.06f, -1.87f), new Vector3(0.84f, 0.36f, 0.07f), 0.012f, null, 0);
            shMk.AddBeveledBox(new Vector3(+0.40f, 0.06f, -1.20f), new Vector3(0.055f, 0.36f, 1.42f), 0.010f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(shroudGo, MeshSub, "ST01_PluckingShroud_Mesh", shMk.BuildMesh("PluckingShroud", 36f),
                new[] { mats.panelSilver }, false);
            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "plucking_shroud",
                displayName = "抓棉臂防护罩板",
                root = shroudGo.transform,
                hideInCutaway = true,
                onlyInSolid = true
            });

            // 反向旋转的锯齿打手
            Mesh beaterMesh = FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST01_SerratedBeater_Mesh",
                FactoryUpgradeSharedKit.BuildSpikedBeaterMesh(0.125f, 1.24f, 12, 8, 0.052f));

            var bA = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "BeaterRoller_A", new Vector3(-0.155f, 0.04f, -1.20f));
            bA.AddComponent<MeshFilter>().sharedMesh = beaterMesh;
            bA.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide, mats.machinedBrass };
            anim.beaterRollerA = bA.transform;

            var bB = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "BeaterRoller_B", new Vector3(+0.155f, 0.04f, -1.20f));
            bB.AddComponent<MeshFilter>().sharedMesh = beaterMesh;
            bB.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide, mats.machinedBrass };
            anim.beaterRollerB = bB.transform;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "plucking_arm",
                displayName = "半剖抓棉臂与双锯齿打手",
                root = p03.transform,
                explodedOffset = new Vector3(0f, 0.56f, -0.58f)
            });

            // 根节点局部坐标下的动态棉束
            Mesh tuftMesh = FactoryUpgradeSharedKit.BuildFluffyCottonTuftMesh(MeshSub, "ST01_PluckedTuft_Mesh", 0.075f);
            var tuftGroup = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "DynamicPluckedTufts");
            anim.pluckedTufts = FactoryUpgradeSharedKit.SpawnDynamicInstances(tuftGroup.transform, "PluckTuft", 14, tuftMesh, mats.cottonFleece);

            // 故障 A 的金属火花
            var sparkGo = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "Fault_WireSparkBurst", new Vector3(0.35f, 1.02f, -0.62f));
            Mesh sparkMesh = FactoryUpgradeSharedKit.BuildSparkBurstMesh(MeshSub, "ST01_SparkBurst_Mesh", 0.24f);
            sparkGo.AddComponent<MeshFilter>().sharedMesh = sparkMesh;
            sparkGo.AddComponent<MeshRenderer>().sharedMaterial = mats.sparkGlow;
            sparkGo.SetActive(false);
            anim.faultWireSparkBurst = sparkGo;

            // 吸棉立管与密封风道
            var p04 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "04_SuctionDuct");
            var ductMk = new TrainAR_MeshKit();
            // 顶部柔性密封带
            ductMk.AddBeveledBox(new Vector3(-0.05f, 0.165f, 0.58f), new Vector3(9.10f, 0.032f, 0.36f), 0.006f, null, 0);
            // 固定立管底座和顶端
            ductMk.AddBeveledBox(new Vector3(-4.65f, 0.36f, 0.58f), new Vector3(0.68f, 0.72f, 0.72f), 0.022f, null, 1);
            // 四角加强筋
            float[] rxOff = { -0.24f, 0.24f };
            float[] rzOff = { -0.24f, 0.24f };
            foreach (float rx in rxOff)
                foreach (float rz in rzOff)
                    ductMk.AddBeveledBox(new Vector3(-4.65f + rx, 1.48f, 0.58f + rz), new Vector3(0.055f, 1.54f, 0.055f), 0.008f, null, 2);
            // 顶部过渡接箍
            ductMk.AddBeveledBox(new Vector3(-4.65f, 2.32f, 0.58f), new Vector3(0.62f, 0.22f, 0.62f), 0.016f, null, 3);
            ductMk.AddBeveledCylinder(new Vector3(-4.65f, 2.49f, 0.58f), 0.24f, 0.14f, 22, 0.010f, null, 2);
            ductMk.AddBeveledCylinder(new Vector3(-4.65f, 2.55f, 0.58f), 0.30f, 0.04f, 22, 0.008f, null, 4);
            FactoryUpgradeSharedKit.AttachMesh(p04, MeshSub, "ST01_SuctionRiserFrame_Mesh", ductMk.BuildMesh("SuctionRiserFrame", 36f),
                new[] { mats.rubber, mats.castIron, mats.machinedSteel, mats.accentTeal, mats.machinedBrass });

            // 立管透明观察套
            var glassMk = new TrainAR_MeshKit();
            glassMk.AddBeveledCylinder(new Vector3(-4.65f, 1.48f, 0.58f), 0.23f, 1.44f, 24, 0.005f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(p04, MeshSub, "ST01_RiserAcrylicGlass_Mesh", glassMk.BuildMesh("RiserAcrylicGlass", 40f),
                new[] { mats.acrylicGlass }, false, false);

            // 十二个上升棉团
            var riserGroup = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "DynamicRiserFlocks");
            anim.riserCottonFlocks = FactoryUpgradeSharedKit.SpawnDynamicInstances(riserGroup.transform, "RiserFlock", 12, tuftMesh, mats.cottonFleece);

            // 故障 B 的堵塞棉团
            var plugGo = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "Fault_DuctCottonPlug", new Vector3(-4.65f, 1.42f, 0.58f));
            var plugMk = new TrainAR_MeshKit();
            plugMk.AddBeveledBox(new Vector3(0f, 0f, 0f), new Vector3(0.42f, 0.54f, 0.42f), 0.14f, Quaternion.Euler(10f, 20f, 8f), 0);
            plugMk.AddBeveledBox(new Vector3(0.05f, 0.24f, -0.04f), new Vector3(0.36f, 0.34f, 0.36f), 0.12f, Quaternion.Euler(-12f, -25f, 6f), 0);
            FactoryUpgradeSharedKit.AttachMesh(plugGo, MeshSub, "ST01_FaultDuctPlug_Mesh", plugMk.BuildMesh("FaultDuctPlug", 50f),
                new[] { mats.cottonFleece }, false);
            plugGo.SetActive(false);
            anim.faultDuctCottonPlug = plugGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "suction_duct",
                displayName = "负压密封吸棉道与透明立管",
                root = p04.transform,
                explodedOffset = new Vector3(-0.75f, 0.35f, 0.25f)
            });

            // 红外光幕和端部缓冲
            var p05 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "05_SafetyCurtain");
            var safeMk = new TrainAR_MeshKit();
            // 四根光幕立柱
            Vector3[] postCoords =
            {
                new Vector3(-4.35f, 0f, -1.42f), new Vector3(+4.35f, 0f, -1.42f),
                new Vector3(-4.35f, 0f, +1.14f), new Vector3(+4.35f, 0f, +1.14f)
            };
            foreach (var pc in postCoords)
            {
                safeMk.AddBeveledBox(pc + new Vector3(0f, 0.03f, 0f), new Vector3(0.20f, 0.06f, 0.20f), 0.008f, null, 0);
                safeMk.AddBeveledBox(pc + new Vector3(0f, 0.72f, 0f), new Vector3(0.09f, 1.38f, 0.09f), 0.012f, null, 1);
                safeMk.AddBeveledBox(pc + new Vector3(0f, 0.76f, 0f), new Vector3(0.03f, 1.12f, 0.105f), 0.004f, null, 2); // 光学透镜条
            }
            // 轨道末端缓冲块
            safeMk.AddBeveledBox(new Vector3(-4.42f, 0.28f, 0.58f), new Vector3(0.18f, 0.34f, 0.96f), 0.015f, null, 1);
            safeMk.AddBeveledBox(new Vector3(+4.52f, 0.28f, 0.58f), new Vector3(0.18f, 0.34f, 0.96f), 0.015f, null, 1);
            safeMk.AddBeveledCylinder(new Vector3(+4.38f, 0.30f, 0.35f), 0.065f, 0.14f, 16, 0.008f, Quaternion.Euler(0f, 0f, 90f), 3);
            safeMk.AddBeveledCylinder(new Vector3(+4.38f, 0.30f, 0.81f), 0.065f, 0.14f, 16, 0.008f, Quaternion.Euler(0f, 0f, 90f), 3);
            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST01_SafetyCurtain_Mesh", safeMk.BuildMesh("SafetyCurtain", 36f),
                new[] { mats.blackOxide, mats.safetyYellow, mats.laserCyan, mats.rubber });

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "safety_curtain",
                displayName = "红外安全光栅与防撞缓冲器",
                root = p05.transform,
                explodedOffset = new Vector3(0.45f, 0.25f, -0.45f)
            });

            // 控制柜、操作屏和三色灯
            var p06 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "06_ControlTower");
            var cabMk = new TrainAR_MeshKit();
            // 固定端电控柜
            cabMk.AddBeveledBox(new Vector3(-4.65f, 0.88f, -0.62f), new Vector3(0.74f, 1.76f, 0.66f), 0.024f, null, 0, 0.82f, 1.0f);
            cabMk.AddBeveledBox(new Vector3(-4.65f, 1.80f, -0.62f), new Vector3(0.78f, 0.12f, 0.70f), 0.016f, null, 1);
            cabMk.AddBeveledBox(new Vector3(-4.65f, 0.92f, -0.96f), new Vector3(0.62f, 1.46f, 0.03f), 0.008f, null, 2); // 内嵌前门
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST01_ControlCabinet_Mesh", cabMk.BuildMesh("ControlCabinet", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.panelSilver });

            // 倾斜触控台
            Mesh hmiMesh = FactoryUpgradeSharedKit.BuildHmiConsoleMesh(new Vector3(-4.65f, 0f, -1.56f), 14f);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST01_HmiConsole_Mesh", hmiMesh,
                new[] { mats.blackOxide, mats.machinedSteel, mats.hmiGlass, mats.ledRed, mats.ledGreen });

            // 可切换信号灯
            FactoryUpgradeSharedKit.AttachBeaconTower(p06.transform, MeshSub, "ST01", new Vector3(-4.65f, 1.86f, -0.62f),
                mats, out anim.beaconGreenRenderer, out anim.beaconAmberRenderer, out anim.beaconRedRenderer, out anim.beaconGlowLight);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "control_tower",
                displayName = "智能电控柜、HMI 与三色灯塔",
                root = p06.transform,
                explodedOffset = new Vector3(-0.62f, 0.42f, -0.52f)
            });

            // 预制体默认保存剖视状态
            anim.CacheInitialTransforms();
            anim.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            anim.ApplyAllImmediate(0.03f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[M1 BUILDER] Built ST-01 Bale Opener CAD-PBR Prefab -> " + PrefabPath);
            return prefab;
        }

        private static Mesh BuildSingleCottonBaleMesh()
        {
            var mk = new TrainAR_MeshKit();
            // 生成紧压矩形棉包
            mk.AddBeveledBox(new Vector3(0f, 0.42f, 0f), new Vector3(0.49f, 0.84f, 1.08f), 0.065f, null, 0, 0.84f, 1.0f);
            for (int s = 0; s < 3; s++)
            {
                float sz = Mathf.Lerp(-0.34f, 0.34f, s / 2f);
                mk.AddBeveledBox(new Vector3(0f, 0.42f, sz), new Vector3(0.505f, 0.852f, 0.022f), 0.004f, null, 1);
            }
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST01_CottonBale_Mesh", mk.BuildMesh("CottonBale", 45f));
        }

        private static Mesh BuildFlangedWheelMesh()
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);
            mk.AddBeveledCylinder(Vector3.zero, 0.095f, 0.065f, 20, 0.008f, axisZ, 0);
            mk.AddBeveledCylinder(new Vector3(0f, 0f, -0.028f), 0.118f, 0.018f, 20, 0.004f, axisZ, 1);
            mk.AddBeveledCylinder(Vector3.zero, 0.038f, 0.092f, 14, 0.005f, axisZ, 1);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST01_FlangedWheel_Mesh", mk.BuildMesh("FlangedWheel", 38f));
        }
    }
}
