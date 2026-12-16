using CNC.TrainAR;
using CNC.TrainAR.Editor;
using UnityEditor;
using UnityEngine;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>生成环锭细纱主机与扩展机段。主要教学交互由主机提供。</summary>
    public static class ST07_RingSpinningBuilder
    {
        public const string PrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST07_RingSpinning_PBR.prefab";
        public const string ExtBayPrefabPath = FactoryUpgradeSharedKit.UpgradePrefabDir + "/PF_ST07_RingExtensionBay_PBR.prefab";
        private const string MeshSub = "ST07_RingSpinning";

        public static GameObject BuildHeroPrefab()
        {
            var mats = FactoryUpgradeSharedKit.LoadOrCreateMaterials();

            var root = new GameObject("ST07_RingSpinning_PBR");
            var anim = root.AddComponent<ST07_RingSpinningAnimator>();

            Mesh rovingBobbinMesh = FactoryUpgradeSharedKit.BuildRovingBobbinMesh(MeshSub, "ST07_CreelRoving_Mesh", 0.032f, 0.078f, 0.36f);
            Mesh copMesh = FactoryUpgradeSharedKit.BuildSpinningCopMesh(MeshSub, "ST07_SpinningCop_Mesh", 0.020f, 0.046f, 0.36f);
            Mesh balloonMesh = BuildBalloonSheathMesh();
            Mesh spindleMesh = BuildSpindleWharveMesh();

            const int spindleCount = 16;
            float[] spindleXs = new float[spindleCount];
            for (int i = 0; i < spindleCount; i++)
                spindleXs[i] = Mathf.Lerp(-2.45f, +3.18f, i / (float)(spindleCount - 1));

            // 床身、后罩和前防护板
            var baseGo = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00_MainChassis");
            var baseMk = new TrainAR_MeshKit();
            float[] fxs = { -3.75f, -1.45f, +1.05f, +3.45f };
            float[] fzs = { -0.60f, +0.60f };
            foreach (float fx in fxs)
                foreach (float fz in fzs)
                    baseMk.AddBeveledCylinder(new Vector3(fx, 0.03f, fz), 0.075f, 0.06f, 14, 0.008f, null, 1);
            // 铸铁长床身
            baseMk.AddBeveledBox(new Vector3(-0.12f, 0.16f, 0f), new Vector3(7.55f, 0.24f, 1.32f), 0.022f, null, 0, 0.78f, 0.96f);
            // 中央支撑与剖面内壁
            baseMk.AddBeveledBox(new Vector3(0.38f, 1.05f, 0.16f), new Vector3(6.22f, 1.62f, 0.44f), 0.020f, null, 2, 0.84f, 1.0f);
            baseMk.AddBeveledBox(new Vector3(0.38f, 1.12f, -0.07f), new Vector3(5.96f, 1.44f, 0.06f), 0.010f, null, 3);
            // 右端尾柜
            baseMk.AddBeveledBox(new Vector3(3.52f, 1.10f, 0f), new Vector3(0.32f, 1.84f, 1.24f), 0.020f, null, 2);
            // 收窄顶罩以露出机构
            baseMk.AddBeveledBox(new Vector3(0.38f, 1.94f, 0.19f), new Vector3(6.30f, 0.14f, 0.54f), 0.016f, null, 4);
            baseMk.AddBeveledBox(new Vector3(0.38f, 0.32f, -0.58f), new Vector3(6.00f, 0.14f, 0.14f), 0.010f, null, 5);
            // 背侧管纱
            for (int i = 0; i < 12; i++)
            {
                float bx = Mathf.Lerp(-2.30f, 3.05f, i / 11f);
                baseMk.AddBeveledCylinder(new Vector3(bx, 0.96f, 0.50f), 0.044f, 0.34f, 10, 0.010f, null, 2);
            }
            FactoryUpgradeSharedKit.AttachMesh(baseGo, MeshSub, "ST07_MainChassis_Mesh", baseMk.BuildMesh("MainChassis", 36f),
                new[] { mats.castIron, mats.rubber, mats.housingWhite, mats.chamberDark, mats.accentTeal, mats.cutawayAlloy });

            // 实体模式前护罩
            var solidGuard = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "00B_SolidFrontGuard");
            var sgMk = new TrainAR_MeshKit();
            sgMk.AddBeveledBox(new Vector3(0.38f, 1.12f, -0.64f), new Vector3(6.02f, 1.44f, 0.05f), 0.012f, null, 0);
            sgMk.AddBeveledBox(new Vector3(0.38f, 1.16f, -0.675f), new Vector3(5.60f, 1.02f, 0.02f), 0.004f, null, 1);
            FactoryUpgradeSharedKit.AttachMesh(solidGuard, MeshSub, "ST07_SolidGuard_Mesh", sgMk.BuildMesh("SolidGuard", 36f),
                new[] { mats.housingWhite, mats.acrylicGlass }, false);
            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "solid_guard",
                displayName = "细纱前防护透明罩",
                root = solidGuard.transform,
                hideInCutaway = true,
                onlyInSolid = true
            });

            // 接收吊轨粗纱的上置纱架
            var p01 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "01_RovingCreel");
            var crMk = new TrainAR_MeshKit();
            // 纱架立柱及悬挂件
            for (int p = 0; p < 4; p++)
            {
                float px = Mathf.Lerp(-2.45f, 3.18f, p / 3f);
                crMk.AddBeveledBox(new Vector3(px, 2.24f, 0f), new Vector3(0.08f, 0.62f, 0.14f), 0.010f, null, 0);
            }
            crMk.AddBeveledBox(new Vector3(0.38f, 2.52f, 0f), new Vector3(6.16f, 0.10f, 0.68f), 0.012f, null, 1);
            // 十六根喂入纱线
            for (int i = 0; i < spindleCount; i++)
            {
                float sx = spindleXs[i];
                crMk.AddBeveledCylinder(new Vector3(sx,2.431f,-.14f),.023f,.124f,12,.003f,null,0);
                crMk.AddBeveledCylinder(new Vector3(sx, 1.98f, -0.14f), 0.009f, 0.42f, 6, 0.002f, Quaternion.Euler(14f, 0f, 0f), 2);
            }
            FactoryUpgradeSharedKit.AttachMesh(p01, MeshSub, "ST07_RovingCreel_Mesh", crMk.BuildMesh("RovingCreel", 36f),
                new[] { mats.machinedSteel, mats.accentTeal, mats.rovingCream });

            // 每个牵伸位上方独立供纱，并对齐导纱线
            anim.creelRovingBobbins = new Transform[spindleCount];
            for (int r = 0; r < spindleCount; r++)
            {
                float rx = spindleXs[r];
                var rb = FactoryUpgradeSharedKit.CreateSubRoot(p01.transform, $"CreelRoving_{r:D2}", new Vector3(rx, 2.04f, -0.14f));
                rb.AddComponent<MeshFilter>().sharedMesh = rovingBobbinMesh;
                rb.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.accentTeal, mats.rovingCream, mats.machinedSteel };
                anim.creelRovingBobbins[r] = rb.transform;
            }

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "roving_creel",
                displayName = "粗细联顶部粗纱吊锭架",
                root = p01.transform,
                explodedOffset = new Vector3(0f, 0.62f, 0f)
            });

            // 集聚纺三罗拉牵伸
            var p02 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "02_CompactDrafting");
            var drMk = new TrainAR_MeshKit();
            // 倾斜罗拉架与八组加压件
            drMk.AddBeveledBox(new Vector3(0.38f, 1.60f, -0.18f), new Vector3(5.96f, 0.08f, 0.48f), 0.008f, Quaternion.Euler(34f, 0f, 0f), 0);
            for (int a = 0; a < 8; a++)
            {
                float ax = Mathf.Lerp(-2.25f, 2.98f, a / 7f);
                drMk.AddBeveledBox(new Vector3(ax, 1.78f, -0.14f), new Vector3(0.24f, 0.11f, 0.36f), 0.012f, Quaternion.Euler(34f, 0f, 0f), 1);
                drMk.AddBeveledBox(new Vector3(ax, 1.70f, -0.22f), new Vector3(0.34f, 0.055f, 0.22f), 0.006f, Quaternion.Euler(34f, 0f, 0f), 2); // 集聚皮圈
            }
            // 带孔负压集聚装置
            drMk.AddBeveledCylinder(new Vector3(0.38f, 1.54f, -0.34f), 0.036f, 5.98f, 16, 0.005f, Quaternion.Euler(0f, 0f, 90f), 3);
            drMk.AddBeveledBox(new Vector3(0.38f, 1.56f, -0.378f), new Vector3(5.80f, 0.018f, 0.012f), 0.002f, null, 4); // 吸风槽指示
            FactoryUpgradeSharedKit.AttachMesh(p02, MeshSub, "ST07_CompactDrafting_Mesh", drMk.BuildMesh("CompactDrafting", 36f),
                new[] { mats.castIron, mats.accentTeal, mats.rubberApron, mats.machinedSteel, mats.laserCyan });

            Mesh drRollMesh = BuildLongRoller(5.94f);
            anim.draftingRollers = new Transform[2];
            for (int r = 0; r < 2; r++)
            {
                var rg = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, $"DraftRoller_{r}", new Vector3(0.38f, 1.66f + r * 0.09f, -0.26f + r * 0.12f));
                rg.AddComponent<MeshFilter>().sharedMesh = drRollMesh;
                rg.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide };
                anim.draftingRollers[r] = rg.transform;
            }

            // 故障 C 的网格圈堵塞
            var clogGo = FactoryUpgradeSharedKit.CreateSubRoot(p02.transform, "Fault_CompactSuctionClog", new Vector3(0.10f, 1.58f, -0.38f));
            var clMk = new TrainAR_MeshKit();
            clMk.AddBeveledBox(new Vector3(-0.35f, 0f, 0f), new Vector3(0.46f, 0.16f, 0.16f), 0.05f, Quaternion.Euler(8f, 12f, -6f), 0);
            clMk.AddBeveledBox(new Vector3(+0.38f, 0f, 0f), new Vector3(0.48f, 0.18f, 0.18f), 0.06f, Quaternion.Euler(-6f, -15f, 10f), 0);
            FactoryUpgradeSharedKit.AttachMesh(clogGo, MeshSub, "ST07_FaultSuctionClog_Mesh", clMk.BuildMesh("FaultSuctionClog", 50f),
                new[] { mats.cottonFleece }, false);
            clogGo.SetActive(false);
            anim.faultCompactSuctionClog = clogGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "compact_drafting",
                displayName = "三罗拉双皮圈与集聚纺负压区",
                root = p02.transform,
                explodedOffset = new Vector3(0f, 0.42f, -0.45f)
            });

            // 十六锭与钢领气圈
            var p03 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "03_RingSpindles");
            var spBeamMk = new TrainAR_MeshKit();
            // 固定锭架
            spBeamMk.AddBeveledBox(new Vector3(0.38f, 0.68f, -0.38f), new Vector3(6.02f, 0.11f, 0.24f), 0.012f, null, 0);
            // 上部导纱板
            spBeamMk.AddBeveledBox(new Vector3(0.38f, 1.44f, -0.38f), new Vector3(6.00f, 0.045f, 0.10f), 0.006f, null, 1);
            for (int i = 0; i < spindleCount; i++)
            {
                // 各锭上方的导纱钩
                spBeamMk.AddBeveledCylinder(new Vector3(spindleXs[i], 1.41f, -0.38f), 0.020f, 0.028f, 12, 0.004f, null, 2);
                // 锭间隔纱板
                if (i < spindleCount - 1)
                {
                    float sepX = (spindleXs[i] + spindleXs[i + 1]) * 0.5f;
                    spBeamMk.AddBeveledBox(new Vector3(sepX, 1.22f, -0.38f), new Vector3(0.012f, 0.24f, 0.18f), 0.003f, null, 3);
                }
            }
            FactoryUpgradeSharedKit.AttachMesh(p03, MeshSub, "ST07_SpindleRails_Mesh", spBeamMk.BuildMesh("SpindleRails", 36f),
                new[] { mats.castIron, mats.machinedSteel, mats.machinedBrass, mats.flatAluminum });

            // 带十六个钢领的往复钢领板
            var ringRail = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "RingRail_Mover", new Vector3(0f, 0.86f, -0.38f));
            var rrMk = new TrainAR_MeshKit();
            rrMk.AddBeveledBox(new Vector3(0.38f, 0f, -.099f), new Vector3(6.00f, 0.055f, 0.042f), 0.008f, null, 0);
            for (int i = 0; i < spindleCount; i++)
            {
                // 环形通孔与管纱之间保留径向间隙，龙筋沿前缘支承钢领。
                rrMk.AddLathe(new[]{new Vector2(.061f,.008f),new Vector2(.083f,.008f),
                    new Vector2(.083f,.041f),new Vector2(.061f,.041f),new Vector2(.061f,.008f)},
                    24,new Vector3(spindleXs[i],0,0),Quaternion.identity,1);
                rrMk.AddBeveledBox(new Vector3(spindleXs[i] + 0.072f, 0.048f, 0f), new Vector3(0.018f, 0.018f, 0.018f), 0.003f, null, 2); // 钢丝圈
            }
            FactoryUpgradeSharedKit.AttachMesh(ringRail, MeshSub, "ST07_RingRail_Mesh", rrMk.BuildMesh("RingRail", 36f),
                new[] { mats.accentTeal, mats.machinedSteel, mats.machinedBrass });
            anim.ringRailMover = ringRail.transform;

            // 锭子与渐增管纱
            anim.spindles = new Transform[spindleCount];
            anim.copBuilds = new Transform[spindleCount];
            anim.yarnBalloons = new Transform[spindleCount];
            for (int i = 0; i < spindleCount; i++)
            {
                var spGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, $"Spindle_{i:D2}", new Vector3(spindleXs[i], 0.74f, -0.38f));
                spGo.AddComponent<MeshFilter>().sharedMesh = spindleMesh;
                spGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.machinedSteel, mats.blackOxide };
                var bc = spGo.AddComponent<BoxCollider>();
                bc.center = new Vector3(0f, 0.28f, 0f); bc.size = new Vector3(0.16f, 0.62f, 0.16f);
                anim.spindles[i] = spGo.transform;

                var copGo = FactoryUpgradeSharedKit.CreateSubRoot(spGo.transform, $"Cop_{i:D2}", new Vector3(0f, 0.02f, 0f));
                copGo.AddComponent<MeshFilter>().sharedMesh = copMesh;
                copGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.accentTeal, mats.rovingCream };
                anim.copBuilds[i] = copGo.transform;

                var balGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, $"YarnBalloon_{i:D2}", new Vector3(spindleXs[i], 1.397f, -0.38f));
                balGo.AddComponent<MeshFilter>().sharedMesh = balloonMesh;
                var bmr = balGo.AddComponent<MeshRenderer>();
                bmr.sharedMaterial = mats.rovingCream;
                bmr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                anim.yarnBalloons[i] = balGo.transform;
            }

            // 故障 A 的断头缠花
            var brkGo = FactoryUpgradeSharedKit.CreateSubRoot(p03.transform, "Fault_BrokenEndFluff", new Vector3(spindleXs[6], 1.16f, -0.38f));
            var bkMk = new TrainAR_MeshKit();
            bkMk.AddBeveledBox(new Vector3(0f, 0f, 0f), new Vector3(0.24f, 0.24f, 0.24f), 0.08f, Quaternion.Euler(14f, 20f, -10f), 0);
            bkMk.AddBeveledBox(new Vector3(0.08f, -0.16f, -0.06f), new Vector3(0.14f, 0.22f, 0.14f), 0.05f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(brkGo, MeshSub, "ST07_FaultBrokenEnd_Mesh", bkMk.BuildMesh("FaultBrokenEnd", 50f),
                new[] { mats.cottonFleece }, false);
            brkGo.SetActive(false);
            anim.faultBrokenEndFluff = brkGo;

            // 故障 B 的红色警示
            var derGo = FactoryUpgradeSharedKit.CreateSubRoot(ringRail.transform, "Fault_RingDerail", new Vector3(0.38f, 0.08f, -0.13f));
            var drfMk = new TrainAR_MeshKit();
            drfMk.AddBeveledBox(Vector3.zero, new Vector3(5.80f, 0.045f, 0.045f), 0.008f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(derGo, MeshSub, "ST07_FaultRingDerail_Mesh", drfMk.BuildMesh("FaultRingDerail", 36f),
                new[] { mats.ledRed }, false);
            derGo.SetActive(false);
            anim.faultRingRailDerail = derGo;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "ring_spindles",
                displayName = "18,500 r/min 钢领、钢丝圈与气圈",
                root = p03.transform,
                explodedOffset = new Vector3(0f, 0.08f, -0.75f)
            });

            // 集体落纱和钉盘出口
            var p04 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "04_DofferTrayOut");
            var dfMk = new TrainAR_MeshKit();
            // 下方夹持横梁与钉盘
            dfMk.AddBeveledBox(new Vector3(0.38f, 0.44f, -0.58f), new Vector3(6.10f, 0.08f, 0.16f), 0.010f, null, 0);
            for (int i = 0; i < 8; i++)
            {
                float tx = Mathf.Lerp(-2.15f, 3.05f, i / 7f);
                dfMk.AddBeveledCylinder(new Vector3(tx, 0.50f, -0.58f), 0.068f, 0.032f, 14, 0.005f, null, 1); // 钉盘底座
                dfMk.AddBeveledCylinder(new Vector3(tx, 0.62f, -0.58f), 0.038f, 0.22f, 12, 0.010f, null, 2); // 待送入链路 7 的管纱
            }
            FactoryUpgradeSharedKit.AttachMesh(p04, MeshSub, "ST07_DofferTrayOut_Mesh", dfMk.BuildMesh("DofferTrayOut", 36f),
                new[] { mats.safetyYellow, mats.accentTeal, mats.rovingCream });

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "doffer_tray_out",
                displayName = "自动集体落纱与细络联出管接口",
                root = p04.transform,
                explodedOffset = new Vector3(0f, -0.25f, -0.72f)
            });

            // 上置巡回吹吸清洁器
            var p05 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "05_OverheadCleaner");
            var clTrackMk = new TrainAR_MeshKit();
            clTrackMk.AddBeveledBox(new Vector3(0.38f, 2.86f, 0f), new Vector3(6.80f, 0.07f, 0.14f), 0.008f, null, 0);
            FactoryUpgradeSharedKit.AttachMesh(p05, MeshSub, "ST07_CleanerRail_Mesh", clTrackMk.BuildMesh("CleanerRail", 36f),
                new[] { mats.machinedSteel });

            var trolley = FactoryUpgradeSharedKit.CreateSubRoot(p05.transform, "OverheadCleaner_Mover", new Vector3(0.55f, 2.86f, 0f));
            var trMk = new TrainAR_MeshKit();
            trMk.AddBeveledBox(new Vector3(0f, 0.16f, 0f), new Vector3(0.76f, 0.34f, 0.48f), 0.025f, null, 0);
            trMk.AddBeveledBox(new Vector3(0f, 0.34f, 0f), new Vector3(0.78f, 0.08f, 0.52f), 0.012f, null, 1);
            // 风机支臂
            trMk.AddBeveledBox(new Vector3(0f, 0.10f, 0f), new Vector3(0.14f, 0.08f, 1.52f), 0.010f, null, 1);
            trMk.AddBeveledCylinder(new Vector3(0f, -0.58f, -0.74f), 0.044f, 1.32f, 12, 0.008f, null, 2);
            trMk.AddBeveledCylinder(new Vector3(0f, -0.58f, +0.74f), 0.044f, 1.32f, 12, 0.008f, null, 2);
            FactoryUpgradeSharedKit.AttachMesh(trolley, MeshSub, "ST07_CleanerTrolley_Mesh", trMk.BuildMesh("CleanerTrolley", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.rubber });
            anim.overheadCleanerTrolley = trolley.transform;

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "overhead_cleaner",
                displayName = "顶部轨道巡回吹吸风清洁小车",
                root = p05.transform,
                explodedOffset = new Vector3(0f, 0.72f, 0f)
            });

            // 剖视传动箱、操作台与信号灯
            var p06 = FactoryUpgradeSharedKit.CreateSubRoot(root.transform, "06_HeadstockHmi");
            var hsMk = new TrainAR_MeshKit();
            hsMk.AddBeveledBox(new Vector3(-3.30f, 1.08f, 0.32f), new Vector3(1.16f, 1.82f, 0.56f), 0.024f, null, 0);
            hsMk.AddBeveledBox(new Vector3(-3.84f, 1.08f, 0f), new Vector3(0.14f, 1.82f, 1.24f), 0.018f, null, 0);
            hsMk.AddBeveledBox(new Vector3(-3.30f, 2.02f, 0f), new Vector3(1.22f, 0.16f, 1.28f), 0.018f, null, 1);
            hsMk.AddBeveledBox(new Vector3(-3.30f, 1.08f, 0.04f), new Vector3(0.98f, 1.52f, 0.06f), 0.010f, null, 2);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST07_Headstock_Mesh", hsMk.BuildMesh("Headstock", 36f),
                new[] { mats.housingWhite, mats.accentTeal, mats.chamberDark });

            Mesh gearL = BuildGear("ST07_GearL_Mesh", 0.27f, 0.10f, 18);
            Mesh gearS = BuildGear("ST07_GearS_Mesh", 0.17f, 0.10f, 12);
            anim.headstockGears = new Transform[3];
            Vector3[] gp = { new Vector3(-3.34f, 1.38f, -0.18f), new Vector3(-3.04f, 1.04f, -0.18f), new Vector3(-3.44f, 0.76f, -0.18f) };
            for (int g = 0; g < 3; g++)
            {
                var gg = FactoryUpgradeSharedKit.CreateSubRoot(p06.transform, $"Gear_{g}", gp[g]);
                gg.AddComponent<MeshFilter>().sharedMesh = (g == 1) ? gearS : gearL;
                gg.AddComponent<MeshRenderer>().sharedMaterials = new[] { (g == 1) ? mats.machinedBrass : mats.machinedSteel, mats.blackOxide };
                anim.headstockGears[g] = gg.transform;
            }

            Mesh hmiMesh = FactoryUpgradeSharedKit.BuildHmiConsoleMesh(new Vector3(-3.12f, 0f, -0.96f), 14f);
            FactoryUpgradeSharedKit.AttachMesh(p06, MeshSub, "ST07_HmiConsole_Mesh", hmiMesh,
                new[] { mats.blackOxide, mats.machinedSteel, mats.hmiGlass, mats.ledRed, mats.ledGreen });

            FactoryUpgradeSharedKit.AttachBeaconTower(p06.transform, MeshSub, "ST07", new Vector3(-3.30f, 2.10f, -0.18f),
                mats, out anim.beaconGreenRenderer, out anim.beaconAmberRenderer, out anim.beaconRedRenderer, out anim.beaconGlowLight);

            anim.parts.Add(new TrainARAssemblyPart
            {
                partId = "headstock_hmi",
                displayName = "半剖车头传动箱、HMI 与三色灯塔",
                root = p06.transform,
                explodedOffset = new Vector3(-0.78f, 0.24f, -0.42f)
            });

            anim.CacheInitialTransforms();
            anim.ApplyViewModeImmediate(TrainARViewMode.Cutaway);
            anim.ApplyAllImmediate(0.28f);

            var prefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            Object.DestroyImmediate(root);
            Debug.Log("[M3 BUILDER] Built ST-07 16-Spindle Ring Spinning Hero CAD-PBR Prefab -> " + PrefabPath);
            return prefab;
        }

        public static GameObject BuildExtensionBayPrefab() => RingBayBuilder.BuildFollower();

        private static Mesh BuildSpindleWharveMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledCylinder(new Vector3(0f, 0.04f, 0f), 0.036f, 0.08f, 14, 0.004f, null, 1);
            mk.AddBeveledCylinder(new Vector3(0f, 0.24f, 0f), 0.014f, 0.42f, 12, 0.002f, null, 0);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST07_SpindleWharve_Mesh", mk.BuildMesh("SpindleWharve", 36f));
        }

        private static Mesh BuildBalloonSheathMesh()
        {
            var mk = new TrainAR_MeshKit();
            // 气圈是绕锭旋转的一根纱，顶部固定在导纱钩，下端随钢领板升降。
            mk.AddSweptTube(new[]{Vector3.zero,new Vector3(.032f,-.072f,.013f),
                new Vector3(.071f,-.157f,.025f),new Vector3(.084f,-.265f,.042f),
                new Vector3(.085f,-.367f,.027f),new Vector3(.072f,-.46f,0)},
                new[]{.004f,.005f,.005f,.005f,.005f,.004f},7);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST07_YarnBalloon_Mesh", mk.BuildMesh("YarnBalloon", 48f));
        }

        private static Mesh BuildLongRoller(float lenX)
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisX = Quaternion.Euler(0f, 0f, 90f);
            mk.AddBeveledCylinder(Vector3.zero, 0.032f, lenX, 14, 0.004f, axisX, 0);
            for (int k = 0; k < 8; k++)
                mk.AddBeveledCylinder(new Vector3(Mathf.Lerp(-lenX * 0.46f, lenX * 0.46f, k / 7f), 0f, 0f), 0.040f, 0.036f, 12, 0.004f, axisX, 1);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "ST07_LongRoller_Mesh", mk.BuildMesh("LongRoller", 36f));
        }

        private static Mesh BuildGear(string name, float r, float thickness, int teeth)
        {
            var mk = new TrainAR_MeshKit();
            Quaternion axisZ = Quaternion.Euler(90f, 0f, 0f);
            mk.AddBeveledCylinder(Vector3.zero, r, thickness, 22, 0.008f, axisZ, 0);
            mk.AddBeveledCylinder(Vector3.zero, r * 0.34f, thickness + 0.06f, 14, 0.005f, axisZ, 1);
            for (int t = 0; t < teeth; t++)
            {
                float a = (t * 360f / teeth) * Mathf.Deg2Rad;
                Vector3 p = new Vector3(Mathf.Cos(a) * (r + 0.018f), Mathf.Sin(a) * (r + 0.018f), 0f);
                mk.AddBeveledBox(p, new Vector3(0.030f, 0.036f, thickness * 0.90f), 0.004f, Quaternion.Euler(0f, 0f, t * 360f / teeth), 0);
            }
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, name, mk.BuildMesh(name, 36f));
        }
    }
}
