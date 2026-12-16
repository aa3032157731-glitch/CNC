using CNC.TrainAR;
using CNC.TrainAR.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>构建检测与立体仓储工位。进料、分拣、堆垛与货位按统一局部坐标对齐。</summary>
    public static class ST09_VisionWarehouseBuilder
    {
        public const string PrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST09_VisionWarehouse_PBR.prefab";
        private const string MeshSub = "ST09_VisionWarehouse";

        public static GameObject BuildPrefab()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();

            var root = new GameObject("ST09_VisionWarehouse_PBR");
            var anim = root.AddComponent<ST09_VisionWarehouseAnimator>();

            Mesh coneMesh = FactoryUpgradeSharedKit.BuildYarnConeMesh(MeshSub, "ST09_YarnCone_Mesh", 0.15f, 0.105f, 0.36f);
            Mesh palletMesh = BuildLoadedYarnPalletMesh();
            Mesh cartonPalletMesh = BuildExportCartonPalletMesh();

            // 车辆进料与定位线
            var p01 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "01_InfeedConveyor");
            var cvMk = new TrainAR_MeshKit();
            // 辊道床身
            cvMk.AddBeveledBox(new Vector3(0f, 0.62f, -4.90f), new Vector3(0.92f, 0.14f, 9.40f), 0.014f, null, 0);
            cvMk.AddBeveledBox(new Vector3(-0.44f, 0.72f, -4.90f), new Vector3(0.06f, 0.10f, 9.40f), 0.008f, null, 1);
            cvMk.AddBeveledBox(new Vector3(+0.44f, 0.72f, -4.90f), new Vector3(0.06f, 0.10f, 9.40f), 0.008f, null, 1);
            cvMk.AddBeveledBox(new Vector3(0f, 0.70f, -4.90f), new Vector3(0.76f, 0.03f, 9.30f), 0.004f, null, 2); // 输送带
            // 首尾不锈钢辊
            Quaternion axisX = Quaternion.Euler(0f, 0f, 90f);
            for (int rl = 0; rl < 16; rl++)
            {
                float rz = Mathf.Lerp(-9.3f, -0.4f, rl / 15f);
                cvMk.AddBeveledCylinder(new Vector3(0f, 0.695f, rz), 0.022f, 0.74f, 10, 0.003f, axisX, 5);
            }
            // 成对光电定位柱
            foreach (float sx in new[] { -0.52f, +0.52f })
            {
                cvMk.AddBeveledBox(new Vector3(sx, 0.56f, -5.05f), new Vector3(0.06f, 1.12f, 0.06f), 0.006f, null, 3);
                cvMk.AddBeveledBox(new Vector3(sx, 0.94f, -5.05f), new Vector3(0.09f, 0.12f, 0.10f), 0.008f, null, 0);
            }
            // 支腿贴地
            for (int l = 0; l < 6; l++)
            {
                float lz = Mathf.Lerp(-9.2f, -0.5f, l / 5f);
                cvMk.AddBeveledBox(new Vector3(-0.38f, 0.30f, lz), new Vector3(0.09f, 0.60f, 0.09f), 0.010f, null, 0);
                cvMk.AddBeveledBox(new Vector3(+0.38f, 0.30f, lz), new Vector3(0.09f, 0.60f, 0.09f), 0.010f, null, 0);
                cvMk.AddBeveledBox(new Vector3(0f, 0.18f, lz), new Vector3(0.72f, 0.06f, 0.06f), 0.006f, null, 0); // 下部横撑
            }
            // 车辆停靠区
            cvMk.AddBeveledBox(new Vector3(0f, 0.025f, -9.85f), new Vector3(1.92f, 0.05f, 1.58f), 0.008f, null, 3);
            cvMk.AddBeveledBox(new Vector3(-0.92f, 0.09f, -9.85f), new Vector3(0.08f, 0.12f, 1.48f), 0.008f, null, 0);
            cvMk.AddBeveledBox(new Vector3(+0.92f, 0.09f, -9.85f), new Vector3(0.08f, 0.12f, 1.48f), 0.008f, null, 0);

            // 剔除滑道和废品箱
            cvMk.AddBeveledBox(new Vector3(1.48f, 0.50f, -0.35f), new Vector3(1.22f, 0.08f, 0.78f), 0.010f, Quaternion.Euler(0f, 0f, -14f), 4);
            cvMk.AddBeveledBox(new Vector3(1.48f, 0.56f, -0.72f), new Vector3(1.22f, 0.12f, 0.05f), 0.006f, Quaternion.Euler(0f, 0f, -14f), 0);
            cvMk.AddBeveledBox(new Vector3(1.48f, 0.56f, +0.02f), new Vector3(1.22f, 0.12f, 0.05f), 0.006f, Quaternion.Euler(0f, 0f, -14f), 0);
            // 敞口箱框
            cvMk.AddBeveledBox(new Vector3(2.28f, 0.04f, -0.35f), new Vector3(0.84f, 0.08f, 0.92f), 0.008f, null, 0);
            cvMk.AddBeveledBox(new Vector3(2.28f, 0.28f, -0.78f), new Vector3(0.84f, 0.44f, 0.06f), 0.006f, null, 0);
            cvMk.AddBeveledBox(new Vector3(2.28f, 0.28f, +0.08f), new Vector3(0.84f, 0.44f, 0.06f), 0.006f, null, 0);
            cvMk.AddBeveledBox(new Vector3(2.67f, 0.28f, -0.35f), new Vector3(0.06f, 0.44f, 0.86f), 0.006f, null, 0);
            cvMk.AddBeveledBox(new Vector3(1.89f, 0.24f, -0.35f), new Vector3(0.06f, 0.36f, 0.86f), 0.006f, null, 0);
            cvMk.AddBeveledBox(new Vector3(2.28f, 0.50f, -0.78f), new Vector3(0.86f, 0.05f, 0.08f), 0.005f, null, 4); // 红色边缘
            cvMk.AddBeveledBox(new Vector3(2.28f, 0.50f, +0.08f), new Vector3(0.86f, 0.05f, 0.08f), 0.005f, null, 4);
            // 箱内两个倾倒的次品筒纱
            cvMk.AddBeveledCylinder(new Vector3(2.22f, 0.19f, -0.48f), 0.11f, 0.30f, 12, 0.025f, Quaternion.Euler(74f, 20f, 12f), 3);
            cvMk.AddBeveledCylinder(new Vector3(2.38f, 0.19f, -0.18f), 0.11f, 0.30f, 12, 0.025f, Quaternion.Euler(80f, -35f, -15f), 3);

            FactoryUpgradeSharedKit.AttachMesh(p01, MeshSub, "ST09_InfeedConveyor_Mesh", cvMk.BuildMesh("InfeedConveyor", 36f),
                new[] { mats.castIron, mats.accentTeal, mats.rubber, mats.safetyYellow, mats.ledRed, mats.machinedSteel });

            // 六个向北移动的筒纱
            anim.conveyorCones = new Transform[6];
            for (int c = 0; c < 6; c++)
            {
                var cg = FactoryUpgradeSharedKit.CreateSubRoot(p01.transform, $"ConveyorCone_{c:D2}", ST09_VisionWarehouseAnimator.InitialBeltPosition(c));
                cg.AddComponent<MeshFilter>().sharedMesh = coneMesh;
                cg.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.accentTeal, mats.rovingCream };
                anim.conveyorCones[c] = cg.transform;
            }

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "infeed_conveyor",
                displayName = "跨车间 AGV 卸料与定位输送线",
                root = p01.transform,
                explodedOffset = new Vector3(0f, 0f, -1.25f)
            });

            // 透明视觉检测通道
            var p02 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "02_AIVisionTunnel");
            var vtMk = new TrainAR_MeshKit();
            // 东侧墙与剖面门框
            vtMk.AddBeveledBox(new Vector3(+0.72f, 1.12f, -3.20f), new Vector3(0.14f, 2.24f, 2.65f), 0.018f, null, 0);
            vtMk.AddBeveledBox(new Vector3(-0.72f, 1.12f, -4.44f), new Vector3(0.14f, 2.24f, 0.16f), 0.014f, null, 0);
            vtMk.AddBeveledBox(new Vector3(-0.72f, 1.12f, -1.96f), new Vector3(0.14f, 2.24f, 0.16f), 0.014f, null, 0);
            vtMk.AddBeveledBox(new Vector3(-0.72f, 0.34f, -3.20f), new Vector3(0.14f, 0.68f, 2.65f), 0.014f, null, 0);
            vtMk.AddBeveledBox(new Vector3(0f, 2.18f, -3.20f), new Vector3(1.68f, 0.24f, 2.76f), 0.022f, null, 1);
            // 顶置散热与计算单元
            vtMk.AddBeveledBox(new Vector3(0f, 2.40f, -3.20f), new Vector3(1.18f, 0.22f, 1.78f), 0.016f, null, 2);
            for (int fin = 0; fin < 5; fin++)
                vtMk.AddBeveledBox(new Vector3(0f, 2.52f, Mathf.Lerp(-3.90f, -2.50f, fin / 4f)), new Vector3(1.12f, 0.04f, 0.08f), 0.005f, null, 3);
            // 侧面合格状态灯
            vtMk.AddBeveledBox(new Vector3(-0.82f, 2.18f, -3.20f), new Vector3(0.04f, 0.07f, 2.30f), 0.006f, null, 5);

            // 四台顶置工业面阵相机
            Vector3[] camPos =
            {
                new Vector3(-0.34f, 1.88f, -3.65f), new Vector3(+0.34f, 1.88f, -3.65f),
                new Vector3(-0.34f, 1.88f, -2.75f), new Vector3(+0.34f, 1.88f, -2.75f)
            };
            foreach (var cp in camPos)
            {
                vtMk.AddBeveledBox(cp, new Vector3(0.16f, 0.18f, 0.16f), 0.012f, null, 2);
                vtMk.AddBeveledCylinder(cp + new Vector3(0f, -0.12f, 0f), 0.055f, 0.08f, 16, 0.006f, null, 3);
            }
            // 侧面斜向相机
            vtMk.AddBeveledBox(new Vector3(0.56f, 1.18f, -3.20f), new Vector3(0.14f, 0.14f, 0.20f), 0.010f, null, 2);
            vtMk.AddBeveledCylinder(new Vector3(0.45f, 1.16f, -3.20f), 0.045f, 0.08f, 14, 0.005f, axisX, 3);

            // 顶部环形补光
            vtMk.AddBeveledBox(new Vector3(0f, 1.66f, -3.20f), new Vector3(1.12f, 0.06f, 1.68f), 0.008f, null, 4);
            FactoryUpgradeSharedKit.AttachMesh(p02, MeshSub, "ST09_VisionTunnel_Mesh", vtMk.BuildMesh("VisionTunnel", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.blackOxide, mats.machinedSteel, mats.laserCyan, mats.ledGreen });

            // 西侧透明观察窗
            var glMk = new TrainAR_MeshKit();
            glMk.AddBeveledBox(new Vector3(-0.72f, 1.38f, -3.20f), new Vector3(0.03f, 1.36f, 2.34f), 0.004f, null, 0);
            glMk.AddBeveledBox(new Vector3(0f, 1.66f, -4.52f), new Vector3(1.26f, 0.78f, 0.03f), 0.004f, null, 0);
            glMk.AddBeveledBox(new Vector3(0f, 1.66f, -1.88f), new Vector3(1.26f, 0.78f, 0.03f), 0.004f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(p02, MeshSub, "ST09_VisionAcrylic_Mesh", glMk.BuildMesh("VisionAcrylic", 36f),
                new[] { mats.acrylicGlass }, false, false);

            var laserGo = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "VisionLaserCurtain", new Vector3(0f, 1.24f, -3.20f));
            var lsMk = new TrainAR_MeshKit();
            lsMk.AddBeveledBox(Vector3.zero, new Vector3(0.88f, 0.96f, 0.024f), 0.004f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(laserGo, MeshSub, "ST09_LaserCurtain_Mesh", lsMk.BuildMesh("LaserCurtain", 36f),
                new[] { mats.yarnBalloonGlow }, false, false);
            anim.visionLaserCurtain = laserGo.transform;

            // 故障 A 的镜头积尘标记
            var dustGo = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "Fault_VisionDust", new Vector3(0f, 1.56f, -3.20f));
            var dsMk = new TrainAR_MeshKit();
            dsMk.AddBeveledBox(new Vector3(0f, 0.14f, 0f), new Vector3(0.95f, 0.22f, 1.25f), 0.08f, null, 0);
            dsMk.AddBeveledBox(new Vector3(0f, -0.08f, -1.28f), new Vector3(1.18f, 0.12f, 0.08f), 0.010f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(dustGo, MeshSub, "ST09_FaultVisionDust_Mesh", dsMk.BuildMesh("FaultVisionDust", 45f),
                new[] { mats.cottonFleece, mats.ledRed }, false);
            dustGo.SetActive(false);
            anim.faultVisionDust = dustGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "ai_vision_tunnel",
                displayName = "半剖透明 AI 视觉质检扫描隧道",
                root = p02.transform,
                explodedOffset = new Vector3(0f, 0.85f, -0.45f)
            });

            // 六轴分拣机械臂与防护区
            var p03 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "03_RobotArmSorter");
            var pedMk = new TrainAR_MeshKit();
            // 机械臂底座与警戒环
            pedMk.AddBeveledBox(new Vector3(-1.55f, 0.03f, -0.10f), new Vector3(1.18f, 0.06f, 1.18f), 0.010f, null, 0);
            pedMk.AddBeveledCylinder(new Vector3(-1.55f, 0.24f, -0.10f), 0.44f, 0.42f, 20, 0.018f, null, 0);
            pedMk.AddBeveledCylinder(new Vector3(-1.55f, 0.48f, -0.10f), 0.36f, 0.10f, 20, 0.012f, null, 1);

            // 辊面标高与堆垛机接货平台一致，入叉通道贯通。
            pedMk.AddBeveledBox(new Vector3(0,.24f,1.215f), new Vector3(1.26f,.48f,1.91f),.016f,null,0);
            for(int r=0;r<16;r++)
                pedMk.AddBeveledCylinder(new Vector3(0,.50f,.30f+.122f*r),.032f,1.22f,14,.003f,axisX,3);
            foreach (float side in new[]{-1f,1f})
                pedMk.AddBeveledBox(new Vector3(.64f*side,.51f,1.81f),new Vector3(.05f,.12f,.71f),.007f,null,1);
            pedMk.AddBeveledBox(new Vector3(-.64f,.51f,.84f),new Vector3(.05f,.12f,1.23f),.007f,null,1);
            // 带下出料口的自动供盘仓
            pedMk.AddBeveledBox(new Vector3(1.51f,.261f,.94f),new Vector3(1.76f,.522f,1.18f),.012f,null,0);
            foreach(float z in new[]{.363f,1.517f})
            {
                pedMk.AddBeveledBox(new Vector3(1.73f,.89f,z),new Vector3(1.31f,.78f,.057f),.009f,null,0);
                pedMk.AddBeveledBox(new Vector3(1.73f,1.16f,z),new Vector3(1.39f,.08f,.066f),.006f,null,2);
                for(int i=0;i<7;i++)
                    pedMk.AddSimpleBox(new Vector3(1.38f+.11f*i,.94f,z-.031f),new Vector3(.041f,.201f,.01f),Quaternion.identity,3);
            }
            pedMk.AddBeveledBox(new Vector3(2.37f,.89f,.94f),new Vector3(.05f,.78f,1.13f),.007f,null,0);
            pedMk.AddBeveledBox(new Vector3(1.73f,1.30f,.94f),new Vector3(1.38f,.07f,1.26f),.011f,null,2);
            pedMk.AddBeveledBox(new Vector3(1.1f,.98f,.94f),new Vector3(.06f,.56f,1.14f),.009f,null,0);
            for(int i=0;i<14;i++)
                pedMk.AddBeveledCylinder(new Vector3(.68f+i*.12f,.507f,.94f),.025f,1.07f,12,.003f,Quaternion.Euler(90,0,0),3);

            // 机器人作业区防护栏
            Vector3[] fencePosts =
            {
                new Vector3(-2.52f, 0f, -1.25f),
                new Vector3(-2.52f, 0f, -0.10f),
                new Vector3(-2.52f, 0f, +1.05f),
                new Vector3(-1.45f, 0f, -1.25f)
            };
            foreach (var fp in fencePosts)
            {
                pedMk.AddBeveledBox(fp + new Vector3(0f, 0.03f, 0f), new Vector3(0.18f, 0.06f, 0.18f), 0.008f, null, 0);
                pedMk.AddBeveledBox(fp + new Vector3(0f, 0.56f, 0f), new Vector3(0.08f, 1.08f, 0.08f), 0.008f, null, 1);
            }
            // 西侧横向栏杆
            pedMk.AddBeveledBox(new Vector3(-2.52f, 1.02f, -0.10f), new Vector3(0.05f, 0.06f, 2.34f), 0.006f, null, 1);
            pedMk.AddBeveledBox(new Vector3(-2.52f, 0.56f, -0.10f), new Vector3(0.04f, 0.05f, 2.34f), 0.005f, null, 0);
            pedMk.AddBeveledBox(new Vector3(-1.98f, 1.02f, -1.25f), new Vector3(1.10f, 0.06f, 0.05f), 0.006f, null, 1);
            pedMk.AddBeveledBox(new Vector3(-1.98f, 0.56f, -1.25f), new Vector3(1.10f, 0.05f, 0.04f), 0.005f, null, 0);

            FactoryUpgradeSharedKit.AttachMesh(p03, MeshSub, "ST09_RobotPedestal_Mesh", pedMk.BuildMesh("RobotPedestal", 36f),
                new[] { mats.castIron, mats.safetyYellow, mats.accentTeal, mats.machinedSteel });

            // 透明防护板
            var rfGlMk = new TrainAR_MeshKit();
            rfGlMk.AddBeveledBox(new Vector3(-2.52f, 0.58f, -0.10f), new Vector3(0.02f, 0.82f, 2.22f), 0.003f, null, 0);
            rfGlMk.AddBeveledBox(new Vector3(-1.98f, 0.58f, -1.25f), new Vector3(0.98f, 0.82f, 0.02f), 0.003f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(p03, MeshSub, "ST09_RobotFenceGlass_Mesh", rfGlMk.BuildMesh("RobotFenceGlass", 36f),
                new[] { mats.acrylicGlass }, false, false);

            var deck = new TrainAR_MeshKit();
            deck.AddBeveledBox(new Vector3(0,.1095f,0),new Vector3(1.12f,.035f,1.01f),.006f,null,0);
            foreach(float z in new[]{-.414f,.414f})
                deck.AddBeveledBox(new Vector3(0,.046f,z),new Vector3(1.08f,.092f,.123f),.006f,null,1);
            var emptyMesh = FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub,"ST09_ReturnablePallet",deck.BuildMesh("DockPallet"));
            GameObject Pallet(Transform parent, string label, Vector3 pos)
            {
                var go = FactoryUpgradeSharedKit.CreateSubRoot(parent,label,pos);
                go.AddComponent<MeshFilter>().sharedMesh=emptyMesh;
                go.AddComponent<MeshRenderer>().sharedMaterials=new[]{mats.accentTeal,mats.castIron};
                return go;
            }
            anim.stagingPallet=Pallet(p03.transform,"DockPallet",new Vector3(0,.532f,.94f)).transform;
            anim.emptyPalletSupply=Pallet(p03.transform,"SupplyPallet",new Vector3(1.73f,.532f,.94f)).transform;

            // 按关节父子层级构建机械臂
            var j1 = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "Robot_J1_Turret", new Vector3(-1.55f, 0.54f, -0.10f));
            var j1Mk = new TrainAR_MeshKit();
            j1Mk.AddBeveledCylinder(new Vector3(0f, 0.18f, 0f), 0.28f, 0.36f, 20, 0.016f, null, 0);
            j1Mk.AddBeveledBox(new Vector3(0f, 0.44f, 0.04f), new Vector3(0.42f, 0.34f, 0.44f), 0.025f, null, 1);
            j1Mk.AddBeveledCylinder(new Vector3(0f, 0.46f, 0.08f), 0.18f, 0.52f, 18, 0.014f, axisX, 2);
            FactoryUpgradeSharedKit.AttachMesh(j1, MeshSub, "ST09_RobotJ1_Mesh", j1Mk.BuildMesh("RobotJ1", 36f),
                new[] { mats.castIron, mats.robotOrange, mats.blackOxide });
            anim.robotJ1Turret = j1.transform;

            var j2 = FactoryUpgradeSharedKit.CreateSubRoot(j1.transform, "Robot_J2_Shoulder", new Vector3(0f, 0.46f, 0.08f));
            var j2Mk = new TrainAR_MeshKit();
            j2Mk.AddBeveledBox(new Vector3(0,.625f,0),new Vector3(.235f,1.24f,.255f),.032f,null,0);
            j2Mk.AddBeveledCylinder(new Vector3(0,1.25f,0),.16f,.36f,22,.012f,axisX,1);
            j2Mk.AddBeveledCylinder(new Vector3(0,1.25f,0),.097f,.38f,20,.008f,axisX,2);
            FactoryUpgradeSharedKit.AttachMesh(j2,MeshSub,"ST09_RobotJ2_Mesh",j2Mk.BuildMesh("RobotJ2",36f),
                new[]{mats.robotOrange,mats.blackOxide,mats.machinedSteel});
            anim.robotJ2Shoulder=j2.transform;
            var j3 = FactoryUpgradeSharedKit.CreateSubRoot(j2.transform,"Robot_J3_Elbow",new Vector3(0,1.25f,0));
            var j3Mk=new TrainAR_MeshKit();
            j3Mk.AddBeveledBox(new Vector3(0,0,.625f),new Vector3(.207f,.205f,1.25f),.021f,null,0);
            j3Mk.AddBeveledCylinder(new Vector3(0,0,1.25f),.108f,.271f,20,.008f,axisX,1);
            j3Mk.AddBeveledCylinder(new Vector3(0,0,1.25f),.068f,.284f,20,.005f,axisX,2);
            FactoryUpgradeSharedKit.AttachMesh(j3,MeshSub,"ST09_RobotJ3_Mesh",j3Mk.BuildMesh("RobotJ3",36f),
                new[]{mats.robotOrange,mats.blackOxide,mats.machinedSteel});
            anim.robotJ3Elbow=j3.transform;
            var j5=FactoryUpgradeSharedKit.CreateSubRoot(j3.transform,"Robot_J5_WristGripper",new Vector3(0,0,1.25f));
            var j5Mk=new TrainAR_MeshKit();
            j5Mk.AddBeveledCylinder(new Vector3(0,-.111f,0),.072f,.116f,22,.006f,null,0);
            j5Mk.AddBeveledCylinder(new Vector3(0,-.137f,0),.077f,.023f,22,.003f,null,1);
            j5Mk.AddBeveledBox(new Vector3(0,-.177f,0),new Vector3(.246f,.04f,.098f),.005f,null,1);
            FactoryUpgradeSharedKit.AttachMesh(j5,MeshSub,"ST09_RobotGripper_Mesh",j5Mk.BuildMesh("RobotGripper",36f),
                new[]{mats.blackOxide,mats.machinedSteel});
            anim.robotJ5Wrist=j5.transform;
            var jawMk = new TrainAR_MeshKit();
            jawMk.AddBeveledBox(Vector3.zero,new Vector3(.017f,.056f,.062f),.003f,null,0);
            var jawMesh = FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub,"ST09_ClampingShoe",jawMk.BuildMesh("Shoe"));
            Transform Jaw(string label)
            {
                var go=FactoryUpgradeSharedKit.CreateSubRoot(j5.transform,label);
                go.AddComponent<MeshFilter>().sharedMesh=jawMesh;
                go.AddComponent<MeshRenderer>().sharedMaterial=mats.blackOxide;
                return go.transform;
            }
            anim.gripperLeft=Jaw("JawLeft");
            anim.gripperRight=Jaw("JawRight");

            var jamGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "Fault_RobotGripJam", new Vector3(-0.25f, 0.78f, -0.35f));
            var jmMk = new TrainAR_MeshKit();
            jmMk.AddBeveledCylinder(new Vector3(-1.30f, 0.25f, .25f), .20f, .055f, 16, .006f, null, 0);
            jmMk.AddBeveledCylinder(new Vector3(0f, 0.02f, 0f), 0.42f, 0.04f, 20, 0.006f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(jamGo, MeshSub, "ST09_FaultRobotJam_Mesh", jmMk.BuildMesh("FaultRobotJam", 40f),
                new[] { mats.rovingCream, mats.ledRed }, false);
            jamGo.SetActive(false);
            anim.faultRobotGripJam = jamGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "robot_arm_sorter",
                displayName = "真关节六轴分拣码垛工业机械臂",
                root = p03.transform,
                explodedOffset = new Vector3(-0.95f, 0.35f, -0.35f)
            });

            // 多巷道三轴堆垛系统
            var p04 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "04_ASRS_StackerCrane");
            var railMk = new TrainAR_MeshKit();
            // 地轨与顶部导向轨
            float[] aisleXs = { 0f, -3.95f, +3.95f };
            foreach (float ax in aisleXs)
            {
                railMk.AddBeveledBox(new Vector3(ax, 0.04f, 7.20f), new Vector3(0.42f, 0.08f, 10.80f), 0.010f, null, 0);
                railMk.AddBeveledBox(new Vector3(ax, 0.11f, 7.20f), new Vector3(0.14f, 0.08f, 10.80f), 0.006f, null, 1);
                railMk.AddBeveledBox(new Vector3(ax, 3.42f, 7.20f), new Vector3(0.28f, 0.12f, 10.80f), 0.010f, null, 2);
                // 轨道端部缓冲块
                railMk.AddBeveledBox(new Vector3(ax, 0.20f, 1.88f), new Vector3(0.48f, 0.24f, 0.16f), 0.010f, null, 3);
                railMk.AddBeveledBox(new Vector3(ax, 0.20f, 12.52f), new Vector3(0.48f, 0.24f, 0.16f), 0.010f, null, 3);
            }
            // 相邻巷道的两台辅助堆垛机
            AddStaticSisterCrane(railMk, -3.95f, 9.20f, 1.84f);
            AddStaticSisterCrane(railMk, +3.95f, 5.20f, 1.08f);

            FactoryUpgradeSharedKit.AttachMesh(p04, MeshSub, "ST09_CraneRails_Mesh", railMk.BuildMesh("CraneRails", 36f),
                new[] { mats.castIron, mats.machinedSteel, mats.accentTeal, mats.safetyYellow, mats.robotOrange });

            // 单侧立柱为进盘端留出净空。三节套叉由横移机构等距拉开。
            var craneZ=FactoryUpgradeSharedKit.CreateSubRoot(p04.transform,"CraneMast_MoverZ");
            var cmMk=new TrainAR_MeshKit();
            cmMk.AddBeveledBox(new Vector3(0,.208f,.22f),new Vector3(.77f,.113f,1.58f),.013f,null,0);
            cmMk.AddBeveledBox(new Vector3(0,.42f,.953f),new Vector3(.51f,.30f,.214f),.014f,null,3);
            foreach (float x in new[]{-.205f,.205f}) {
                cmMk.AddBeveledBox(new Vector3(x,1.78f,.74f),new Vector3(.134f,3.08f,.196f),.011f,null,1);
                cmMk.AddBeveledBox(new Vector3(x,1.78f,.637f),new Vector3(.061f,3.02f,.026f),.004f,null,2);
            }
            cmMk.AddBeveledBox(new Vector3(0,3.29f,.735f),new Vector3(.67f,.136f,.37f),.014f,null,0);
            cmMk.AddBeveledBox(new Vector3(0,.231f,-.57f),new Vector3(.81f,.097f,.066f),.01f,null,4);
            FactoryUpgradeSharedKit.AttachMesh(craneZ,MeshSub,"ST09_CraneMast_Mesh",cmMk.BuildMesh("CraneMast",36f),
                new[]{mats.castIron,mats.robotOrange,mats.machinedSteel,mats.housingWhite,mats.safetyYellow});
            anim.craneMastTravelZ=craneZ.transform;
            var craneY=FactoryUpgradeSharedKit.CreateSubRoot(craneZ.transform,"CraneLift_MoverY");
            var cyMk=new TrainAR_MeshKit();
            cyMk.AddBeveledBox(new Vector3(0,.024f,0),new Vector3(1.14f,.092f,1.29f),.008f,null,0);
            cyMk.AddBeveledBox(new Vector3(0,.23f,.582f),new Vector3(.62f,.49f,.085f),.008f,null,1);
            FactoryUpgradeSharedKit.AttachMesh(craneY,MeshSub,"ST09_CraneCarriage_Mesh",cyMk.BuildMesh("CraneCarriage",36f),
                new[]{mats.machinedSteel,mats.safetyYellow});
            anim.craneLiftCarriageY=craneY.transform;
            Transform Slide(string name,string mesh,float lateral,float width,Material mat)
            {
                var rootX=FactoryUpgradeSharedKit.CreateSubRoot(craneY.transform,name);
                var kit=new TrainAR_MeshKit();
                foreach(float sign in new[]{-1,1})
                    kit.AddBeveledBox(new Vector3(0,0,lateral*sign),new Vector3(1.115f,.034f,width),.004f,null,0);
                FactoryUpgradeSharedKit.AttachMesh(rootX,MeshSub,mesh,kit.BuildMesh(name),new[]{mat},false);
                return rootX.transform;
            }
            anim.forkSlideA=Slide("ForkStageA","ST09_InnerSlide",.108f,.074f,mats.castIron);
            anim.forkSlideB=Slide("ForkStageB","ST09_SecondSlide",.181f,.072f,mats.safetyYellow);
            anim.craneShuttleForkX=Slide("CraneFork_MoverX","ST09_CraneFork_Mesh",.272f,.108f,mats.machinedSteel);

            var ovlGo = FactoryUpgradeSharedKit.CreateSubRoot(craneY.transform, "Fault_CraneOverload", new Vector3(0f, 0.86f, 0f));
            var ovlMk = new TrainAR_MeshKit();
            ovlMk.AddBeveledBox(Vector3.zero, new Vector3(0.92f, 0.12f, 1.12f), 0.014f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(ovlGo, MeshSub, "ST09_FaultCraneOverload_Mesh", ovlMk.BuildMesh("FaultCraneOverload", 36f),
                new[] { mats.ledRed }, false);
            ovlGo.SetActive(false);
            anim.faultCraneOverload = ovlGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "asrs_stacker_crane",
                displayName = "三轴伺服有轨巷道堆垛机",
                root = p04.transform,
                explodedOffset = new Vector3(0f, 0.55f, 0.65f)
            });

            // 四排五列四层桁架货架
            var p05 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "05_SmartRackMatrix");
            var rackMk = new TrainAR_MeshKit();
            var rackLedMk = new TrainAR_MeshKit();

            // 四排高位货架
            float[] rackXs = { -2.20f, +2.20f, -5.70f, +5.70f };
            float[] levelYs = { 0.32f, 1.08f, 1.84f, 2.60f };
            float[] uprightZs = { 2.20f, 4.20f, 6.20f, 8.20f, 10.20f, 12.20f };
            float[] bayCenterZs = { 3.20f, 5.20f, 7.20f, 9.20f, 11.20f };

            for (int r = 0; r < rackXs.Length; r++)
            {
                float rx = rackXs[r];
                // 沿纵向布置六组立柱
                for (int u = 0; u < uprightZs.Length; u++)
                {
                    float uz = uprightZs[u];
                    rackMk.AddBeveledBox(new Vector3(rx - 0.68f, 1.68f, uz), new Vector3(0.10f, 3.36f, 0.10f), 0.010f, null, 0);
                    rackMk.AddBeveledBox(new Vector3(rx + 0.68f, 1.68f, uz), new Vector3(0.10f, 3.36f, 0.10f), 0.010f, null, 0);
                    // 柱脚防撞座
                    rackMk.AddBeveledBox(new Vector3(rx, 0.06f, uz), new Vector3(1.56f, 0.12f, 0.24f), 0.008f, null, 2);
                    // 水平与斜向支撑
                    for (int lv = 0; lv < 4; lv++)
                    {
                        float y0 = 0.26f + lv * 0.76f;
                        float y1 = y0 + 0.74f;
                        rackMk.AddBeveledBox(new Vector3(rx, y0, uz), new Vector3(1.26f, 0.045f, 0.045f), 0.005f, null, 3);
                        float diagSign = (lv % 2 == 0) ? 1f : -1f;
                        rackMk.AddBeveledBox(new Vector3(rx, (y0 + y1) * 0.5f, uz), new Vector3(1.42f, 0.042f, 0.042f), 0.004f,
                            Quaternion.Euler(0f, 0f, diagSign * 29f), 3);
                    }
                    // 顶部拉杆
                    rackMk.AddBeveledBox(new Vector3(rx, 3.34f, uz), new Vector3(1.46f, 0.08f, 0.10f), 0.008f, null, 0);
                }

                // 四层承载横梁
                foreach (float ly in levelYs)
                {
                    rackMk.AddBeveledBox(new Vector3(rx - 0.64f, ly, 7.20f), new Vector3(0.08f, 0.10f, 10.16f), 0.008f, null, 1);
                    rackMk.AddBeveledBox(new Vector3(rx + 0.64f, ly, 7.20f), new Vector3(0.08f, 0.10f, 10.16f), 0.008f, null, 1);
                    // 托盘支撑杆
                    for (int b = 0; b < bayCenterZs.Length; b++)
                    {
                        float bz = bayCenterZs[b];
                        rackMk.AddBeveledBox(new Vector3(rx, ly + .028f, bz - .414f), new Vector3(1.20f, 0.04f, 0.06f), 0.004f, null, 3);
                        rackMk.AddBeveledBox(new Vector3(rx, ly + .028f, bz + .414f), new Vector3(1.20f, 0.04f, 0.06f), 0.004f, null, 3);
                    }
                }

                // 各排前端区号牌
                rackMk.AddBeveledBox(new Vector3(rx, 3.24f, 2.10f), new Vector3(1.48f, 0.28f, 0.08f), 0.010f, null, 0);
                rackLedMk.AddBeveledBox(new Vector3(rx, 3.09f, 2.06f), new Vector3(1.36f, 0.03f, 0.03f), 0.004f, null, 0);
            }

            // 巷道顶部连接梁
            foreach (float tz in new[] { 2.20f, 7.20f, 12.20f })
            {
                rackMk.AddBeveledBox(new Vector3(0f, 3.44f, tz), new Vector3(12.86f, 0.14f, 0.16f), 0.012f, null, 0);
            }
            // 巷道导向灯
            rackLedMk.AddBeveledBox(new Vector3(0f, 3.36f, 2.10f), new Vector3(3.10f, 0.04f, 0.04f), 0.004f, null, 0);

            // 仓储管理系统上方显示板
            rackMk.AddBeveledBox(new Vector3(0f, 3.42f, 1.25f), new Vector3(4.56f, 0.56f, 0.18f), 0.016f, null, 0);
            rackMk.AddBeveledBox(new Vector3(0f, 3.72f, 1.25f), new Vector3(4.64f, 0.05f, 0.22f), 0.008f, null, 1);
            rackMk.AddBeveledBox(new Vector3(0f, 3.12f, 1.25f), new Vector3(4.64f, 0.05f, 0.22f), 0.008f, null, 1);
            rackLedMk.AddBeveledBox(new Vector3(0f, 3.66f, 1.15f), new Vector3(4.36f, 0.028f, 0.02f), 0.003f, null, 0);
            rackLedMk.AddBeveledBox(new Vector3(0f, 3.18f, 1.15f), new Vector3(4.36f, 0.028f, 0.02f), 0.003f, null, 0);
            // 两侧悬臂承托
            rackMk.AddBeveledBox(new Vector3(-2.20f, 3.42f, 1.72f), new Vector3(0.10f, 0.14f, 0.96f), 0.008f, null, 3);
            rackMk.AddBeveledBox(new Vector3(+2.20f, 3.42f, 1.72f), new Vector3(0.10f, 0.14f, 0.96f), 0.008f, null, 3);

            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST09_HighBayRacks_Mesh", rackMk.BuildMesh("HighBayRacks", 36f),
                new[] { mats.castIron, mats.accentTeal, mats.safetyYellow, mats.machinedSteel });

            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST09_RackHeaderLEDs_Mesh", rackLedMk.BuildMesh("RackHeaderLEDs", 36f),
                new[] { mats.laserCyan }, false, false);

            // 仅正面显示标牌文字
            var fontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/Fonts/CNC_Sans_Bold_SDF.asset")
                        ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/Fonts/CNC_Sans_Regular_SDF.asset");
            CreateLocalSignText(p05.transform, "WMS_HeaderSign_Text", fontBold,
                new Vector3(0f, 3.42f, 1.13f), Quaternion.identity,
                "<color=#E6FAFF><b>智能立体仓储中心 · AS/RS</b></color>\n<size=42%><color=#38BDF8>AUTOMATED HIGH-BAY WAREHOUSE · 16 TWIN SLOTS</color></size>",
                2.25f, new Vector2(4.2f, 0.52f));
            string[] rowLabels = { "A 区 · 孪生西架", "B 区 · 孪生东架", "C 区 · 成品外箱", "D 区 · 成品筒纱" };
            for (int r = 0; r < rackXs.Length; r++)
            {
                CreateLocalSignText(p05.transform, $"RackZoneLabel_{r}", fontBold,
                    new Vector3(rackXs[r], 3.24f, 2.04f), Quaternion.identity,
                    $"<color=#E2F6FF><b>{rowLabels[r]}</b></color>",
                    1.15f, new Vector2(1.40f, 0.24f));
            }

            // 东西各八个动态货位
            Mesh ledBarMesh = BuildSlotLedMesh();
            anim.warehouseSlotPallets = new GameObject[16];
            anim.warehouseSlotLedIndicators = new Renderer[16];
            for (int i = 0; i < 16; i++)
            {
                bool eastSide = (i >= 8);
                int localIdx = i % 8;
                int heroBay = (localIdx % 2);    // 前两列中心位于 Z 为 3.20 和 5.20 的位置
                int heroLv = (localIdx / 2);     // 四层按 0 至 3 编号
                float sx = eastSide ? +2.20f : -2.20f;
                float sz = bayCenterZs[heroBay];
                float sy = levelYs[heroLv];

                if (i < 11)
                {
                    var palGo = Pallet(p05.transform,$"TwinSlotPallet_{i:D2}",ST09_VisionWarehouseAnimator.SlotCenter(i));
                    for (int j=0;j<4;j++)
                    {
                        var item=FactoryUpgradeSharedKit.CreateSubRoot(palGo.transform, $"Stock_{i:D2}_{j}",
                            ST09_VisionWarehouseAnimator.OnPallet(j));
                        item.AddComponent<MeshFilter>().sharedMesh=coneMesh;
                        item.AddComponent<MeshRenderer>().sharedMaterials=new[]{mats.accentTeal,mats.rovingCream};
                    }
                    anim.warehouseSlotPallets[i]=palGo;
                }

                // 货位占用指示灯
                float ledX = eastSide ? (sx - 0.70f) : (sx + 0.70f);
                var ledGo = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, $"TwinSlotLED_{i:D2}", new Vector3(ledX, sy, sz));
                ledGo.AddComponent<MeshFilter>().sharedMesh = ledBarMesh;
                var lmr = ledGo.AddComponent<MeshRenderer>();
                lmr.sharedMaterial = mats.laserCyan;
                lmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                anim.warehouseSlotLedIndicators[i] = lmr;
            }

            // 后侧 B 区第三列的二层接入封闭式发运通道。
            var ship=new TrainAR_MeshKit();
            foreach (float z in new[]{6.61f,7.79f})
            {
                ship.AddBeveledBox(new Vector3(3.66f,1.465f,z),new Vector3(1.38f,.81f,.065f),.006f,null,0);
                ship.AddBeveledBox(new Vector3(3.63f,1.12f,z),new Vector3(1.49f,.109f,.089f),.008f,null,1);
            }
            ship.AddBeveledBox(new Vector3(3.66f,1.866f,7.2f),new Vector3(1.38f,.08f,1.2f),.008f,null,0);
            ship.AddBeveledBox(new Vector3(4.32f,1.465f,7.2f),new Vector3(.06f,.81f,1.2f),.008f,null,0);
            ship.AddBeveledBox(new Vector3(3.66f,1.036f,7.2f),new Vector3(1.38f,.08f,1.2f),.008f,null,0);
            for(int n=0;n<13;n++)
                ship.AddBeveledCylinder(new Vector3(2.91f+.11f*n,1.104f,7.2f),.026f,1.09f,14,.003f,Quaternion.Euler(90,0,0),2);
            FactoryUpgradeSharedKit.AttachMesh(p05,MeshSub,"ST09_Dispatch",ship.BuildMesh("Dispatch"),
                new[]{mats.castIron,mats.safetyYellow,mats.machinedSteel},false);
            var gate=FactoryUpgradeSharedKit.CreateSubRoot(p05.transform,"ShippingDoor",new Vector3(3f,1.404f,7.2f));
            var gk=new TrainAR_MeshKit();
            for(int n=0;n<8;n++)
                gk.AddBeveledBox(new Vector3(0,-.249f+n*.071f,0),new Vector3(.045f,.071f,1.12f),.004f,null,n==0?1:0);
            FactoryUpgradeSharedKit.AttachMesh(gate,MeshSub,"ST09_DispatchGate",gk.BuildMesh("Gate"),
                new[]{mats.accentTeal,mats.safetyYellow},false);
            anim.shippingGate=gate.transform;

            // 后侧内排布置静态库存
            for (int r = 0; r < rackXs.Length; r++)
            {
                float sx = rackXs[r];
                int startBay = (r < 2) ? 2 : 0; // 跳过已配置的十六个动态货位
                for (int bay = startBay; bay < bayCenterZs.Length; bay++)
                {
                    float sz = bayCenterZs[bay];
                    for (int lv = 0; lv < levelYs.Length; lv++)
                    {
                        if (r==1 && bay==2 && lv==1) continue; // 发运口
                        if ((bay * 3 + lv + r) % 5 == 0) continue; // 静态展示区按约八成占用布置
                        bool useCartons = (r == 2) || ((r == 3) && (bay + lv) % 2 == 0);
                        var bg = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, $"StockPallet_R{r}_B{bay}_L{lv}",
                            new Vector3(sx, levelYs[lv] + 0.05f, sz));
                        bg.AddComponent<MeshFilter>().sharedMesh = useCartons ? cartonPalletMesh : palletMesh;
                        bg.AddComponent<MeshRenderer>().sharedMaterials = useCartons
                            ? new[] { mats.accentTeal, mats.baleWrapWarm, mats.castIron, mats.panelSilver }
                            : new[] { mats.accentTeal, mats.rovingCream, mats.castIron };
                    }
                }
            }

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "smart_rack_matrix",
                displayName = "16 货位数字孪生自动化立体货架",
                root = p05.transform,
                explodedOffset = new Vector3(0f, 0.25f, 1.35f)
            });

            // 仓储控制台和三色灯
            var p06 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "06_WMS_Console");
            var cabMk = new TrainAR_MeshKit();
            // 抬高的设备台与双屏
            cabMk.AddBeveledBox(new Vector3(2.55f, 0.03f, -3.25f), new Vector3(1.55f, 0.06f, 1.95f), 0.010f, null, 2);
            cabMk.AddBeveledBox(new Vector3(2.45f, 0.94f, -3.05f), new Vector3(0.92f, 1.82f, 0.74f), 0.024f, null, 0);
            cabMk.AddBeveledBox(new Vector3(2.45f, 1.90f, -3.05f), new Vector3(0.98f, 0.14f, 0.80f), 0.016f, null, 1);
            // 邻接服务器柜
            cabMk.AddBeveledBox(new Vector3(2.45f, 0.86f, -2.25f), new Vector3(0.84f, 1.66f, 0.68f), 0.020f, null, 2);
            cabMk.AddBeveledBox(new Vector3(2.45f, 1.74f, -2.25f), new Vector3(0.88f, 0.12f, 0.72f), 0.014f, null, 1);
            // 控制区防撞杆
            cabMk.AddBeveledBox(new Vector3(1.86f, 0.22f, -3.20f), new Vector3(0.08f, 0.38f, 1.75f), 0.010f, null, 3);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST09_WMS_Cabinet_Mesh", cabMk.BuildMesh("WMSCabinet", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.castIron, mats.safetyYellow });

            Mesh hmiMesh = FactoryUpgradeSharedKit.BuildHmiConsoleMesh(new Vector3(2.35f, 0.06f, -3.88f), -18f);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST09_HmiConsole_Mesh", hmiMesh,
                new[] { mats.blackOxide, mats.machinedSteel, mats.hmiGlass, mats.ledRed, mats.ledGreen });

            FactoryUpgradeSharedKit.AttachBeaconTower(p06.transform, MeshSub, "ST09", new Vector3(2.45f, 1.97f, -3.05f),
                mats, out anim.beaconGreenRenderer, out anim.beaconAmberRenderer, out anim.beaconRedRenderer, out anim.beaconGlowLight);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "wms_console",
                displayName = "WMS 总控台、发光 HMI 与三色灯塔",
                root = p06.transform,
                explodedOffset = new Vector3(0.85f, 0.35f, -0.55f)
            });

            anim.CacheInitialTransforms();
            anim.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            anim.ApplyAllImmediate(0.28f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[M3 BUILDER] Built Upgraded ST-09 AI Vision, Safety Robot Cell & 4-Row Truss-Braced AS/RS Warehouse Prefab -> " + PrefabPath);
            return prefab;
        }

        private static void AddStaticSisterCrane(TrainAR_MeshKit mk, float aisleX, float zPos, float liftY)
        {
            // 按子网格序号对应不同材质
            mk.AddBeveledBox(new Vector3(aisleX, 0.24f, zPos), new Vector3(0.84f, 0.26f, 1.96f), 0.018f, null, 0);
            mk.AddBeveledBox(new Vector3(aisleX, 1.82f, zPos - 0.72f), new Vector3(0.22f, 3.10f, 0.22f), 0.014f, null, 4);
            mk.AddBeveledBox(new Vector3(aisleX, 1.82f, zPos + 0.72f), new Vector3(0.22f, 3.10f, 0.22f), 0.014f, null, 4);
            mk.AddBeveledBox(new Vector3(aisleX, 3.34f, zPos), new Vector3(0.30f, 0.16f, 1.80f), 0.014f, null, 2);
            mk.AddBeveledBox(new Vector3(aisleX, liftY, zPos), new Vector3(0.92f, 0.14f, 1.32f), 0.012f, null, 1);
            mk.AddBeveledBox(new Vector3(aisleX, liftY + 0.32f, zPos - 0.62f), new Vector3(0.50f, 0.60f, 0.10f), 0.010f, null, 3);
            mk.AddBeveledBox(new Vector3(aisleX, liftY + 0.32f, zPos + 0.62f), new Vector3(0.50f, 0.60f, 0.10f), 0.010f, null, 3);
        }

        private static void CreateLocalSignText(Transform parent, string name, TMP_FontAsset font,
            Vector3 localPos, Quaternion localRot, string richText, float fontSize, Vector2 rectSize)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.localPosition = localPos;
            holder.transform.localRotation = localRot;
            var tmp = holder.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = richText;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
            tmp.rectTransform.sizeDelta = rectSize;
        }

        /// <summary>开槽托盘</summary>
        public static Mesh BuildLoadedYarnPalletMesh()
        {
            var mk = new TrainAR_MeshKit();
            // 托盘面板与三根底梁
            mk.AddBeveledBox(new Vector3(0f, 0.075f, 0f), new Vector3(1.14f, 0.065f, 1.14f), 0.010f, null, 0);
            foreach (float sx in new[] { -0.44f, 0f, +0.44f })
                mk.AddBeveledBox(new Vector3(sx, 0.025f, 0f), new Vector3(0.14f, 0.05f, 1.10f), 0.005f, null, 2);

            // 四个锥形筒纱
            Vector2[] yarnProf =
            {
                new Vector2(0.068f, 0.015f),
                new Vector2(0.165f, 0.015f),
                new Vector2(0.180f, 0.055f),
                new Vector2(0.162f, 0.200f),
                new Vector2(0.130f, 0.340f),
                new Vector2(0.110f, 0.375f),
                new Vector2(0.062f, 0.390f)
            };
            Vector2[] coreProf =
            {
                new Vector2(0f, 0f),
                new Vector2(0.072f, 0f),
                new Vector2(0.058f, 0.435f),
                new Vector2(0.040f, 0.435f),
                new Vector2(0.038f, 0.390f),
                new Vector2(0f, 0.390f)
            };
            float[] ox = { -0.27f, +0.27f };
            float[] oz = { -0.27f, +0.27f };
            foreach (float x in ox)
                foreach (float z in oz)
                {
                    Vector3 pBase = new Vector3(x, 0.105f, z);
                    mk.AddLathe(yarnProf, 16, pBase, Quaternion.identity, 1, 0.88f, 1.0f, 2f, 1.5f);
                    mk.AddLathe(coreProf, 12, pBase, Quaternion.identity, 0, 0.86f, 1.0f);
                }
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST09_LoadedYarnPallet_Mesh", mk.BuildMesh("LoadedYarnPallet", 52f));
        }

        /// <summary>出口纱箱托盘</summary>
        public static Mesh BuildExportCartonPalletMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(new Vector3(0f, 0.075f, 0f), new Vector3(1.14f, 0.065f, 1.14f), 0.010f, null, 0);
            foreach (float sx in new[] { -0.44f, 0f, +0.44f })
                mk.AddBeveledBox(new Vector3(sx, 0.025f, 0f), new Vector3(0.14f, 0.05f, 1.10f), 0.005f, null, 2);

            // 按两行两列两层堆放纸箱
            float[] cx = { -0.265f, +0.265f };
            float[] cz = { -0.265f, +0.265f };
            float[] cy = { 0.225f, 0.455f };
            foreach (float y in cy)
                foreach (float x in cx)
                    foreach (float z in cz)
                    {
                        mk.AddBeveledBox(new Vector3(x, y, z), new Vector3(0.49f, 0.215f, 0.49f), 0.012f, null, 1, 0.86f, 1.0f);
                    }
            // 两道交叉捆扎带
            mk.AddBeveledBox(new Vector3(-0.265f, 0.34f, 0f), new Vector3(0.035f, 0.465f, 1.035f), 0.004f, null, 0);
            mk.AddBeveledBox(new Vector3(+0.265f, 0.34f, 0f), new Vector3(0.035f, 0.465f, 1.035f), 0.004f, null, 0);
            mk.AddBeveledBox(new Vector3(0f, 0.34f, -0.525f), new Vector3(0.32f, 0.16f, 0.012f), 0.003f, null, 3);
            mk.AddBeveledBox(new Vector3(0f, 0.34f, +0.525f), new Vector3(0.32f, 0.16f, 0.012f), 0.003f, null, 3);
            // 前后标签跟随各自包装
            foreach (float side in new[] {-1f,1f})
            {
                for (int j=0;j<14;j++)
                    mk.AddSimpleBox(new Vector3(-.128f+j*.018f,.355f,side*.533f),
                        new Vector3(j%3==0?.011f:.005f,.082f,.003f),Quaternion.identity,2);
                foreach (float x in new[]{-.44f,0,.44f})
                    mk.AddSimpleBox(new Vector3(x,.022f,side*.554f),new Vector3(.106f,.021f,.009f),Quaternion.identity,3);
            }
            foreach(float z in new[]{-.27f,.27f})
                mk.AddSimpleBox(new Vector3(0,.574f,z),new Vector3(1.04f,.004f,.024f),Quaternion.identity,0);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST09_ExportCartonPallet_Mesh", mk.BuildMesh("ExportCartonPallet", 40f));
        }

        private static Mesh BuildSlotLedMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(Vector3.zero, new Vector3(0.06f, 0.08f, 0.92f), 0.006f, null, 0);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST09_SlotLedBar_Mesh", mk.BuildMesh("SlotLedBar", 32f));
        }
    }
}
