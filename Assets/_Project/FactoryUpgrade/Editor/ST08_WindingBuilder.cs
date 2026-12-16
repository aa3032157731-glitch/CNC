using CNC.TrainAR;
using CNC.TrainAR.Editor;
using UnityEditor;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>生成自动络筒主机与配套机段，按工序构建清纱、捻接、卷绕和输出机构。</summary>
    public static class ST08_WindingBuilder
    {
        public const string PrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST08_Winding_PBR.prefab";
        public const string ExtBayPrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST08_WindingExtensionBay_PBR.prefab";
        private const string MeshSub = "ST08_Winding";

        public static GameObject BuildHeroPrefab()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();

            var root = new GameObject("ST08_Winding_PBR");
            var anim = root.AddComponent<ST08_WindingAnimator>();

            Mesh copMesh = FactoryUpgradeSharedKit.BuildSpinningCopMesh(MeshSub, "ST08_FeedCop_Mesh", 0.022f, 0.048f, 0.36f);
            Mesh coneMesh = FactoryUpgradeSharedKit.BuildYarnConeMesh(MeshSub, "ST08_FinishedCone_Mesh", 0.145f, 0.092f, 0.34f);
            Mesh drumMesh = BuildGroovedDrumMesh();
            Mesh splicerArmMesh = BuildSplicerArmMesh();

            const int headCount = 8;
            float[] headXs = new float[headCount];
            for (int i = 0; i < headCount; i++)
                headXs[i] = Mathf.Lerp(-2.25f, +3.05f, i / (float)(headCount - 1));

            // 底架和剖视背板
            var baseGo = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00_MainChassis");
            var baseMk = new TrainAR_MeshKit();
            float[] fxs = { -3.65f, -1.35f, +1.15f, +3.45f };
            float[] fzs = { -0.62f, +0.68f };
            foreach (float fx in fxs)
                foreach (float fz in fzs)
                    baseMk.AddBeveledCylinder(new Vector3(fx, 0.03f, fz), 0.078f, 0.06f, 14, 0.008f, null, 1);
            // 铸铁机座
            baseMk.AddBeveledBox(new Vector3(-0.08f, 0.16f, 0.04f), new Vector3(7.45f, 0.24f, 1.48f), 0.022f, null, 0, 0.78f, 0.96f);
            // 后壁与剖视内腔
            baseMk.AddBeveledBox(new Vector3(0.42f, 1.18f, 0.36f), new Vector3(6.08f, 1.88f, 0.24f), 0.020f, null, 2, 0.84f, 1.0f);
            baseMk.AddBeveledBox(new Vector3(0.42f, 1.24f, 0.20f), new Vector3(5.86f, 1.66f, 0.06f), 0.010f, null, 3);
            // 尾柜和上梁
            baseMk.AddBeveledBox(new Vector3(3.52f, 1.16f, 0.04f), new Vector3(0.32f, 1.92f, 1.38f), 0.020f, null, 2);
            baseMk.AddBeveledBox(new Vector3(0.42f, 2.18f, 0.22f), new Vector3(6.16f, 0.16f, 0.90f), 0.018f, null, 4);
            baseMk.AddBeveledBox(new Vector3(0.42f, 0.32f, -0.62f), new Vector3(5.88f, 0.14f, 0.14f), 0.010f, null, 5);
            // 锭位隔板
            for (int d = 0; d < 7; d++)
            {
                float dx = (headXs[d] + headXs[d + 1]) * 0.5f;
                baseMk.AddBeveledBox(new Vector3(dx, 1.22f, 0.02f), new Vector3(0.032f, 1.56f, 0.42f), 0.005f, null, 0);
            }
            FactoryUpgradeSharedKit.AttachMesh(baseGo, MeshSub, "ST08_MainChassis_Mesh", baseMk.BuildMesh("MainChassis", 36f),
                new[] { mats.castIron, mats.rubber, mats.housingWhite, mats.chamberDark, mats.accentTeal, mats.cutawayAlloy });

            // 实体模式前护罩
            var solidGuard = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00B_SolidFrontPanels");
            var sgMk = new TrainAR_MeshKit();
            sgMk.AddBeveledBox(new Vector3(0.42f, 1.22f, -0.66f), new Vector3(5.92f, 1.64f, 0.05f), 0.012f, null, 0);
            sgMk.AddBeveledBox(new Vector3(0.42f, 1.28f, -0.695f), new Vector3(5.48f, 1.12f, 0.02f), 0.004f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(solidGuard, MeshSub, "ST08_SolidGuard_Mesh", sgMk.BuildMesh("SolidGuard", 36f),
                new[] { mats.housingWhite, mats.acrylicGlass }, false);
            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "solid_guard",
                displayName = "络筒前防护罩门",
                root = solidGuard.transform,
                hideInCutaway = true,
                onlyInSolid = true
            });

            // 钉盘管纱供给库
            var p01 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "01_CopMagazine");
            var magMk = new TrainAR_MeshKit();
            // 底部进料轨与八个钉盘
            magMk.AddBeveledBox(new Vector3(0.42f, 0.42f, -0.46f), new Vector3(6.18f, 0.08f, 0.24f), 0.010f, null, 0);
            for (int i = 0; i < headCount; i++)
            {
                float hx = headXs[i];
                magMk.AddBeveledCylinder(new Vector3(hx, 0.48f, -0.46f), 0.088f, 0.036f, 16, 0.006f, null, 1); // 钉盘
                magMk.AddBeveledCylinder(new Vector3(hx, 0.90f, -0.46f), 0.068f, 0.045f, 14, 0.006f, null, 2); // 破气圈环
                magMk.AddBeveledCylinder(new Vector3(hx, 1.32f, -0.42f), 0.008f, 0.96f, 6, 0.002f, null, 3);  // 运行纱线
            }
            FactoryUpgradeSharedKit.AttachMesh(p01, MeshSub, "ST08_CopMagazine_Mesh", magMk.BuildMesh("CopMagazine", 36f),
                new[] { mats.machinedSteel, mats.accentTeal, mats.machinedBrass, mats.rovingCream });

            anim.feedCops = new Transform[headCount];
            for (int i = 0; i < headCount; i++)
            {
                var cg = FactoryUpgradeSharedKit.CreateSubRoot(p01.transform, $"FeedCop_{i:D2}", new Vector3(headXs[i], 0.50f, -0.46f));
                cg.AddComponent<MeshFilter>().sharedMesh = copMesh;
                cg.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.accentTeal, mats.rovingCream };
                anim.feedCops[i] = cg.transform;
            }

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "cop_magazine",
                displayName = "细络联钉盘供管库与退绕区",
                root = p01.transform,
                explodedOffset = new Vector3(0f, -0.26f, -0.62f)
            });

            // 双通道电子清纱器
            var p02 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "02_YarnClearer");
            var clMk = new TrainAR_MeshKit();
            for (int i = 0; i < headCount; i++)
            {
                float hx = headXs[i];
                // 传感器及光学检测口
                clMk.AddBeveledBox(new Vector3(hx, 1.12f, -0.40f), new Vector3(0.24f, 0.14f, 0.12f), 0.012f, null, 0);
                clMk.AddBeveledBox(new Vector3(hx, 1.12f, -0.465f), new Vector3(0.16f, 0.036f, 0.016f), 0.003f, null, 1); // 检测狭缝
                clMk.AddBeveledBox(new Vector3(hx + 0.09f, 1.05f, -0.44f), new Vector3(0.035f, 0.045f, 0.045f), 0.004f, null, 2); // 陶瓷切刀
            }
            FactoryUpgradeSharedKit.AttachMesh(p02, MeshSub, "ST08_YarnClearer_Mesh", clMk.BuildMesh("YarnClearer", 36f),
                new[] { mats.blackOxide, mats.laserCyan, mats.machinedBrass });

            // 故障 A 的闪烁红灯
            var clAlarm = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "Fault_ClearerRedAlarm", new Vector3(headXs[3], 1.14f, -0.48f));
            var caMk = new TrainAR_MeshKit();
            caMk.AddBeveledBox(new Vector3(0f, 0.04f, 0f), new Vector3(0.28f, 0.14f, 0.08f), 0.014f, null, 0);
            caMk.AddBeveledBox(new Vector3(0f, -0.10f, -0.02f), new Vector3(0.22f, 0.18f, 0.18f), 0.06f, Quaternion.Euler(10f, 18f, -8f), 1);
            FactoryUpgradeSharedKit.AttachMesh(clAlarm, MeshSub, "ST08_FaultClearerRed_Mesh", caMk.BuildMesh("FaultClearerRed", 45f),
                new[] { mats.ledRed, mats.rovingCream }, false);
            clAlarm.SetActive(false);
            anim.faultClearerRedAlarm = clAlarm;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "yarn_clearer",
                displayName = "光电/电容双通道电子清纱器",
                root = p02.transform,
                explodedOffset = new Vector3(0f, 0.04f, -0.78f)
            });

            // 空气捻接器与吸纱臂
            var p03 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "03_AirSplicer");
            var spMk = new TrainAR_MeshKit();
            // 通长压缩空气管
            spMk.AddBeveledCylinder(new Vector3(0.42f, 1.38f, -0.24f), 0.032f, 5.90f, 14, 0.004f, Quaternion.Euler(0f, 0f, 90f), 0);
            for (int i = 0; i < headCount; i++)
            {
                float hx = headXs[i];
                spMk.AddBeveledBox(new Vector3(hx, 1.38f, -0.36f), new Vector3(0.22f, 0.18f, 0.16f), 0.014f, null, 1);
                spMk.AddBeveledCylinder(new Vector3(hx - 0.12f, 1.38f, -0.36f), 0.034f, 0.08f, 12, 0.004f, Quaternion.Euler(0f, 0f, 90f), 0);
            }
            FactoryUpgradeSharedKit.AttachMesh(p03, MeshSub, "ST08_AirSplicer_Mesh", spMk.BuildMesh("AirSplicer", 36f),
                new[] { mats.machinedBrass, mats.flatAluminum });

            anim.splicerArms = new Transform[headCount];
            for (int i = 0; i < headCount; i++)
            {
                var sa = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, $"SplicerArm_{i:D2}", new Vector3(headXs[i] + 0.14f, 1.38f, -0.34f));
                sa.AddComponent<MeshFilter>().sharedMesh = splicerArmMesh;
                sa.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.accentTeal };
                anim.splicerArms[i] = sa.transform;
            }

            // 故障 B 的未捻接纱线
            var spFail = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "Fault_SpliceFailTangle", new Vector3(headXs[3], 1.42f, -0.44f));
            var sfMk = new TrainAR_MeshKit();
            sfMk.AddBeveledBox(new Vector3(0f, 0f, 0f), new Vector3(0.38f, 0.24f, 0.24f), 0.08f, Quaternion.Euler(14f, 18f, -12f), 0);
            sfMk.AddBeveledBox(new Vector3(0.55f, -0.04f, 0f), new Vector3(0.32f, 0.22f, 0.20f), 0.07f, Quaternion.Euler(-10f, -15f, 8f), 0);
            FactoryUpgradeSharedKit.AttachMesh(spFail, MeshSub, "ST08_FaultSpliceTangle_Mesh", sfMk.BuildMesh("FaultSpliceTangle", 50f),
                new[] { mats.rovingCream }, false);
            spFail.SetActive(false);
            anim.faultSpliceFailTangle = spFail;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "air_splicer",
                displayName = "无结空气捻接器与大小吸嘴",
                root = p03.transform,
                explodedOffset = new Vector3(0f, 0.24f, -0.74f)
            });

            // 防叠槽筒与八个成品卷装
            var p04 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "04_GroovedDrums");
            var crdMk = new TrainAR_MeshKit();
            for (int i = 0; i < headCount; i++)
            {
                float hx = headXs[i];
                // 筒纱托臂
                crdMk.AddBeveledBox(new Vector3(hx - 0.20f, 1.88f, -0.26f), new Vector3(0.036f, 0.26f, 0.34f), 0.006f, null, 0);
                crdMk.AddBeveledBox(new Vector3(hx + 0.20f, 1.88f, -0.26f), new Vector3(0.036f, 0.26f, 0.34f), 0.006f, null, 0);
            }
            FactoryUpgradeSharedKit.AttachMesh(p04, MeshSub, "ST08_ConeCradles_Mesh", crdMk.BuildMesh("ConeCradles", 36f),
                new[] { mats.accentTeal });

            anim.groovedDrums = new Transform[headCount];
            anim.windingCones = new Transform[headCount];
            for (int i = 0; i < headCount; i++)
            {
                var dg = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, $"GroovedDrum_{i:D2}", new Vector3(headXs[i], 1.66f, -0.30f));
                dg.AddComponent<MeshFilter>().sharedMesh = drumMesh;
                dg.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.blackOxide, mats.machinedSteel };
                anim.groovedDrums[i] = dg.transform;

                // 水平放置的成品筒纱
                var cg = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, $"WindingCone_{i:D2}", new Vector3(headXs[i] + 0.17f, 1.92f, -0.26f));
                cg.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
                cg.AddComponent<MeshFilter>().sharedMesh = coneMesh;
                cg.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.accentTeal, mats.rovingCream };
                var bc = cg.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.17f, 0f); bc.size = new Vector3(0.32f, 0.36f, 0.32f);
                anim.windingCones[i] = cg.transform;
            }

            // 故障 C 的满筒警示
            var ovfGo = FactoryUpgradeSharedKit.CreateSubRoot(p04.transform, "Fault_ConeOverfill", new Vector3(0.42f, 2.08f, -0.46f));
            var ovfMk = new TrainAR_MeshKit();
            ovfMk.AddBeveledBox(Vector3.zero, new Vector3(5.60f, 0.055f, 0.055f), 0.008f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(ovfGo, MeshSub, "ST08_FaultOverfill_Mesh", ovfMk.BuildMesh("FaultOverfill", 36f),
                new[] { mats.ledRed }, false);
            ovfGo.SetActive(false);
            anim.faultConeOverfill = ovfGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "grooved_drum",
                displayName = "防叠沟槽滚筒与精密大筒子纱",
                root = p04.transform,
                explodedOffset = new Vector3(0f, 0.56f, -0.52f)
            });

            // 巡回落筒器与后方输送带
            var p05 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "05_ConeDofferBelt");
            var dbMk = new TrainAR_MeshKit();
            // 前移上方导轨
            dbMk.AddBeveledBox(new Vector3(0.42f, 2.44f, -0.56f), new Vector3(6.30f, 0.08f, 0.18f), 0.008f, null, 0);
            dbMk.AddBeveledBox(new Vector3(-2.65f, 2.30f, -0.36f), new Vector3(0.10f, 0.30f, 0.44f), 0.008f, null, 1); // 左支架
            dbMk.AddBeveledBox(new Vector3(+3.48f, 2.30f, -0.36f), new Vector3(0.10f, 0.30f, 0.44f), 0.008f, null, 1); // 右支架
            dbMk.AddBeveledBox(new Vector3(0.42f, 0.62f, 0.58f), new Vector3(6.40f, 0.14f, 0.42f), 0.012f, null, 1);
            dbMk.AddBeveledBox(new Vector3(0.42f, 0.70f, 0.58f), new Vector3(6.32f, 0.03f, 0.34f), 0.004f, null, 2); // 橡胶输送带
            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST08_DofferBelt_Mesh", dbMk.BuildMesh("DofferBelt", 36f),
                new[] { mats.machinedSteel, mats.castIron, mats.rubber });

            var doffGo = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "OverheadDoffer_Mover", new Vector3(0.35f, 2.48f, -0.56f));
            var dfMk = new TrainAR_MeshKit();
            dfMk.AddBeveledBox(new Vector3(0f, 0.22f, 0f), new Vector3(0.72f, 0.38f, 0.44f), 0.024f, null, 0);
            dfMk.AddBeveledBox(new Vector3(0f, 0.42f, 0f), new Vector3(0.76f, 0.09f, 0.48f), 0.012f, null, 1);
            dfMk.AddBeveledBox(new Vector3(0f, -0.14f, 0.06f), new Vector3(0.18f, 0.32f, 0.08f), 0.010f, null, 2); // 为抓取臂留出顶罩净距
            FactoryUpgradeSharedKit.AttachMesh(doffGo, MeshSub, "ST08_DofferTrolley_Mesh", dfMk.BuildMesh("DofferTrolley", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.safetyYellow });
            anim.overheadDofferTrolley = doffGo.transform;

            // 沿后带送出的六个成品筒纱
            anim.beltFinishedCones = new Transform[6];
            for (int c = 0; c < 6; c++)
            {
                var bc = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, $"BeltCone_{c:D2}", new Vector3(Mathf.Lerp(-2.2f, 3.1f, c / 5f), 0.72f, 0.56f));
                bc.AddComponent<MeshFilter>().sharedMesh = coneMesh;
                bc.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.accentTeal, mats.rovingCream };
                anim.beltFinishedCones[c] = bc.transform;
            }

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "cone_doffer_belt",
                displayName = "顶部巡回落筒小车与成品出筒带",
                root = p05.transform,
                explodedOffset = new Vector3(0f, 0.65f, 0.42f)
            });

            // 吸风柜、操作屏和信号灯
            var p06 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "06_ConsoleBeacon");
            var hsMk = new TrainAR_MeshKit();
            hsMk.AddBeveledBox(new Vector3(-3.22f, 1.18f, 0.04f), new Vector3(1.12f, 1.94f, 1.38f), 0.024f, null, 0, 0.84f, 1.0f);
            hsMk.AddBeveledBox(new Vector3(-3.22f, 2.22f, 0.04f), new Vector3(1.18f, 0.16f, 1.44f), 0.018f, null, 1);
            hsMk.AddBeveledBox(new Vector3(-3.22f, 1.24f, -0.66f), new Vector3(0.84f, 1.46f, 0.04f), 0.008f, null, 2);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST08_HeadstockCab_Mesh", hsMk.BuildMesh("HeadstockCab", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.panelSilver });

            Mesh hmiMesh = FactoryUpgradeSharedKit.BuildHmiConsoleMesh(new Vector3(-3.02f, 0f, -1.04f), 14f);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST08_HmiConsole_Mesh", hmiMesh,
                new[] { mats.blackOxide, mats.machinedSteel, mats.hmiGlass, mats.ledRed, mats.ledGreen });

            FactoryUpgradeSharedKit.AttachBeaconTower(p06.transform, MeshSub, "ST08", new Vector3(-3.22f, 2.30f, -0.16f),
                mats, out anim.beaconGreenRenderer, out anim.beaconAmberRenderer, out anim.beaconRedRenderer, out anim.beaconGlowLight);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "console_beacon",
                displayName = "智能车头风箱、HMI 与三色灯塔",
                root = p06.transform,
                explodedOffset = new Vector3(-0.78f, 0.25f, -0.45f)
            });

            anim.CacheInitialTransforms();
            anim.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            anim.ApplyAllImmediate(0.30f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[M3 BUILDER] Built ST-08 8-Spindle Automatic Winding Hero CAD-PBR Prefab -> " + PrefabPath);
            return prefab;
        }

        public static GameObject BuildExtensionBayPrefab()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();
            var root = new GameObject("ST08_WindingExtensionBay_PBR");

            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(new Vector3(0f, 0.16f, 0.04f), new Vector3(7.00f, 0.24f, 1.48f), 0.020f, null, 0, 0.78f, 0.96f);
            mk.AddBeveledBox(new Vector3(0f, 1.18f, 0.36f), new Vector3(6.98f, 1.88f, 0.24f), 0.018f, null, 1, 0.84f, 1.0f);
            mk.AddBeveledBox(new Vector3(0f, 1.24f, 0.20f), new Vector3(6.82f, 1.66f, 0.06f), 0.008f, null, 2);
            mk.AddBeveledBox(new Vector3(0f, 2.18f, 0.02f), new Vector3(7.02f, 0.16f, 1.30f), 0.016f, null, 3);
            mk.AddBeveledBox(new Vector3(0f, 2.34f, -0.18f), new Vector3(7.00f, 0.08f, 0.18f), 0.008f, null, 4);
            mk.AddBeveledBox(new Vector3(0f, 0.42f, -0.46f), new Vector3(6.96f, 0.08f, 0.22f), 0.008f, null, 4);
            // 扩展段的八组卷装、清纱器和管纱
            for (int i = 0; i < 8; i++)
            {
                float hx = Mathf.Lerp(-3.05f, 3.05f, i / 7f);
                mk.AddBeveledCylinder(new Vector3(hx, 0.68f, -0.46f), 0.045f, 0.34f, 10, 0.010f, null, 5);
                mk.AddBeveledBox(new Vector3(hx, 1.12f, -0.44f), new Vector3(0.20f, 0.06f, 0.06f), 0.005f, null, 6); // 清纱器
                mk.AddBeveledCylinder(new Vector3(hx, 1.66f, -0.30f), 0.088f, 0.32f, 12, 0.008f, Quaternion.Euler(0f, 0f, 90f), 0);
                mk.AddBeveledCylinder(new Vector3(hx, 1.92f, -0.26f), 0.132f, 0.32f, 14, 0.032f, Quaternion.Euler(0f, 0f, 90f), 5);
            }
            FactoryUpgradeSharedKit.AttachMesh(root, MeshSub, "ST08_ExtensionBay_Mesh", mk.BuildMesh("ExtensionBay", 38f),
                new[] { mats.castIron, mats.housingWhite, mats.chamberDark, mats.accentTeal, mats.machinedSteel, mats.rovingCream, mats.laserCyan });

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, ExtBayPrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[M3 BUILDER] Built ST-08 Matching GPU-Instanced Extension Bay Prefab -> " + ExtBayPrefabPath);
            return prefab;
        }

        private static Mesh BuildGroovedDrumMesh()
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisX = Quaternion.Euler(0f, 0f, 90f);
            mk.AddBeveledCylinder(Vector3.zero, 0.092f, 0.34f, 20, 0.008f, axisX, 0);
            mk.AddBeveledCylinder(Vector3.zero, 0.032f, 0.44f, 12, 0.004f, axisX, 1);
            // 螺旋交叉槽纹
            mk.AddBeveledCylinder(new Vector3(-0.08f, 0f, 0f), 0.095f, 0.022f, 18, 0.004f, axisX, 1);
            mk.AddBeveledCylinder(new Vector3(+0.08f, 0f, 0f), 0.095f, 0.022f, 18, 0.004f, axisX, 1);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST08_GroovedDrum_Mesh", mk.BuildMesh("GroovedDrum", 36f));
        }

        private static Mesh BuildSplicerArmMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(new Vector3(0f, 0.14f, -0.06f), new Vector3(0.042f, 0.30f, 0.042f), 0.006f, Quaternion.Euler(-16f, 0f, 0f), 0);
            mk.AddBeveledBox(new Vector3(-0.06f, 0.28f, -0.10f), new Vector3(0.14f, 0.048f, 0.065f), 0.008f, null, 1);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST08_SplicerArm_Mesh", mk.BuildMesh("SplicerArm", 36f));
        }
    }
}
