using CNC.TrainAR.Editor;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>生成后纺输送带、跨车间车队、连廊与门洞等配套结构。</summary>
    public static class PostSpinningLogisticsBuilder
    {
        private const string MeshSub = "Logistics_PostSpinning";

        public static CopTrayConveyor BuildCopTrayConveyor(
            Transform parent, string linkName, Vector3[] waypoints, int trayCount,
            MonoBehaviour upstreamUnit, MonoBehaviour downstreamUnit, FactoryUpgradeSharedKit.MaterialSet mats)
        {
            var go = new GameObject(linkName);
            go.transform.SetParent(parent, false);

            var conv = go.AddComponent<CopTrayConveyor>();
            conv.waypoints = waypoints;
            conv.upstreamUnitComponent = upstreamUnit;
            conv.downstreamUnitComponent = downstreamUnit;

            var trMk = new TrainAR_MeshKit();
            for (int i = 1; i < waypoints.Length; i++)
            {
                Vector3 a = waypoints[i - 1];
                Vector3 b = waypoints[i];
                Vector3 delta = b - a;
                float len = delta.magnitude;
                if (len < 0.2f) continue;
                Vector3 mid = (a + b) * 0.5f;
                Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
                trMk.AddBeveledBox(mid + new Vector3(0f, -0.18f, 0f), new Vector3(1.15f, 0.28f, len + 0.5f), 0.04f, rot, 0);
                trMk.AddBeveledBox(mid + new Vector3(0f, -0.02f, 0f), new Vector3(0.88f, 0.08f, len + 0.4f), 0.02f, rot, 2);
                trMk.AddBeveledBox(mid + rot * new Vector3(-0.56f, 0.04f, 0f), new Vector3(0.10f, 0.24f, len + 0.4f), 0.02f, rot, 1);
                trMk.AddBeveledBox(mid + rot * new Vector3(+0.56f, 0.04f, 0f), new Vector3(0.10f, 0.24f, len + 0.4f), 0.02f, rot, 1);

                int legs = Mathf.Max(2, Mathf.RoundToInt(len / 9.5f));
                for (int l = 0; l < legs; l++)
                {
                    Vector3 lp = Vector3.Lerp(a, b, l / (float)Mathf.Max(1, legs - 1));
                    float h = Mathf.Max(0.2f, lp.y - 0.30f - 1.10f);
                    trMk.AddBeveledBox(new Vector3(lp.x, 1.10f + h * 0.5f, lp.z), new Vector3(0.28f, h, 0.28f), 0.03f, null, 0);
                    trMk.AddBeveledBox(new Vector3(lp.x, 1.16f, lp.z), new Vector3(0.68f, 0.12f, 0.68f), 0.02f, null, 3);
                }
            }
            FactoryUpgradeSharedKit.AttachMesh(go, MeshSub, $"{linkName}_ConveyorTrack_Mesh",
                trMk.BuildMesh($"{linkName}_Track", 36f),
                new[] { mats.castIron, mats.accentTeal, mats.rubber, mats.safetyYellow }, false);

            Mesh puckMesh = BuildCopPegTrayMesh();
            var trayGroup = FactoryUpgradeSharedKit.CreateSubRoot(go.transform, "CopPegTrays");
            conv.copTrays = new Transform[trayCount];
            for (int i = 0; i < trayCount; i++)
            {
                var tg = new GameObject($"CopTray_{i:D2}");
                tg.transform.SetParent(trayGroup.transform, false);
                tg.AddComponent<MeshFilter>().sharedMesh = puckMesh;
                var mr = tg.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { mats.accentTeal, mats.machinedSteel, mats.rovingCream };
                mr.shadowCastingMode = ShadowCastingMode.Off;
                conv.copTrays[i] = tg.transform;
            }

            conv.ApplyImmediate(0.12f);
            return conv;
        }

        public static CrossHallAgvFleet BuildCrossHallAgvSystem(
            Transform parent, string linkName,
            Vector3[] outboundWaypoints, Vector3[] returnWaypoints,
            int vehicleCount, MonoBehaviour upstreamUnit, MonoBehaviour downstreamUnit,
            FactoryUpgradeSharedKit.MaterialSet mats)
        {
            var go = new GameObject(linkName);
            go.transform.SetParent(parent, false);

            var fleet = go.AddComponent<CrossHallAgvFleet>();
            fleet.outboundWaypoints = outboundWaypoints;
            fleet.returnWaypoints = returnWaypoints;
            fleet.upstreamUnitComponent = upstreamUnit;
            fleet.downstreamUnitComponent = downstreamUnit;

            // 合并去程与回程供兼容查询
            int combN = outboundWaypoints.Length + returnWaypoints.Length - 2;
            var comb = new Vector3[Mathf.Max(2, combN)];
            int ci = 0;
            for (int i = 0; i < outboundWaypoints.Length && ci < comb.Length; i++) comb[ci++] = outboundWaypoints[i];
            for (int i = 1; i < returnWaypoints.Length - 1 && ci < comb.Length; i++) comb[ci++] = returnWaypoints[i];
            fleet.loopWaypoints = comb;

            // 铺设地面磁导带
            var trackMk = new TrainAR_MeshKit();
            AddHighwaySegs(trackMk, outboundWaypoints);
            AddHighwaySegs(trackMk, returnWaypoints);
            FactoryUpgradeSharedKit.AttachMesh(go, MeshSub, $"{linkName}_Highway_Mesh",
                trackMk.BuildMesh($"{linkName}_Highway", 36f),
                new[] { mats.safetyYellow, mats.laserCyan }, false, false);

            // 分拣区门架
            var rampMk = new TrainAR_MeshKit();
            var ledGlowMk = new TrainAR_MeshKit();
            var ledGreenMk = new TrainAR_MeshKit();
            var roofGlMk = new TrainAR_MeshKit();

            // 第一车间 007 号入口
            float portalZ = 313.65f;
            float portalCenterX = 59.70f;
            float leftColX = 50.00f;
            float rightColX = 69.40f;

            // 成对钢柱与防护件
            foreach (float cx in new[] { leftColX, rightColX })
            {
                rampMk.AddBeveledBox(new Vector3(cx, 6.85f, portalZ), new Vector3(0.86f, 11.50f, 0.92f), 0.05f, null, 0);
                rampMk.AddBeveledBox(new Vector3(cx, 1.95f, portalZ - 0.12f), new Vector3(1.06f, 1.70f, 1.12f), 0.06f, null, 2); // 防撞底座
                rampMk.AddBeveledBox(new Vector3(cx, 6.85f, portalZ - 0.48f), new Vector3(0.18f, 9.20f, 0.08f), 0.02f, null, 3); // 前侧加强筋
                float innerFaceX = cx < portalCenterX ? (cx + 0.46f) : (cx - 0.46f);
                ledGlowMk.AddBeveledBox(new Vector3(innerFaceX, 5.20f, portalZ), new Vector3(0.08f, 7.60f, 0.14f), 0.01f, null, 0); // 竖向光幕
                // 灯座与运行指示灯
                rampMk.AddBeveledBox(new Vector3(cx, 13.95f, portalZ), new Vector3(0.56f, 0.35f, 0.56f), 0.03f, null, 1);
                ledGreenMk.AddBeveledCylinder(new Vector3(cx, 14.32f, portalZ), 0.22f, 0.42f, 16, 0.04f, null, 0);
            }

            // 顶部显示面板
            rampMk.AddBeveledBox(new Vector3(portalCenterX, 12.65f, portalZ - 0.05f), new Vector3(20.40f, 2.75f, 0.80f), 0.06f, null, 0);
            rampMk.AddBeveledBox(new Vector3(portalCenterX, 14.08f, portalZ - 0.05f), new Vector3(20.65f, 0.24f, 0.92f), 0.03f, null, 3); // 上横梁
            rampMk.AddBeveledBox(new Vector3(portalCenterX, 11.22f, portalZ - 0.05f), new Vector3(20.65f, 0.22f, 0.92f), 0.03f, null, 3); // 下横梁
            ledGlowMk.AddBeveledBox(new Vector3(portalCenterX, 13.86f, portalZ - 0.47f), new Vector3(19.60f, 0.09f, 0.06f), 0.01f, null, 0); // 上灯带
            ledGlowMk.AddBeveledBox(new Vector3(portalCenterX, 11.44f, portalZ - 0.47f), new Vector3(19.60f, 0.09f, 0.06f), 0.01f, null, 0); // 下灯带

            // 卷起的快速门
            rampMk.AddBeveledBox(new Vector3(portalCenterX, 11.75f, 315.10f), new Vector3(18.90f, 1.50f, 0.86f), 0.08f, null, 1);
            rampMk.AddBeveledBox(new Vector3(portalCenterX, 10.95f, 315.10f), new Vector3(18.80f, 0.20f, 0.42f), 0.03f, null, 2); // 门底防护边

            // 双车道发光标牌
            rampMk.AddBeveledBox(new Vector3(54.50f, 10.35f, portalZ - 0.12f), new Vector3(6.60f, 0.96f, 0.42f), 0.04f, null, 0);
            ledGreenMk.AddBeveledBox(new Vector3(54.50f, 9.90f, portalZ - 0.34f), new Vector3(6.20f, 0.08f, 0.06f), 0.01f, null, 0);
            rampMk.AddBeveledBox(new Vector3(63.20f, 10.35f, portalZ - 0.12f), new Vector3(6.60f, 0.96f, 0.42f), 0.04f, null, 0);
            ledGlowMk.AddBeveledBox(new Vector3(63.20f, 9.90f, portalZ - 0.34f), new Vector3(6.20f, 0.08f, 0.06f), 0.01f, null, 0);

            // 入口缓冲区及分道线
            rampMk.AddBeveledBox(new Vector3(50.65f, 1.125f, 308.5f), new Vector3(0.32f, 0.04f, 14.0f), 0.008f, null, 2); // 左侧黄线
            rampMk.AddBeveledBox(new Vector3(68.75f, 1.125f, 308.5f), new Vector3(0.32f, 0.04f, 14.0f), 0.008f, null, 2); // 右侧黄线
            rampMk.AddBeveledBox(new Vector3(58.60f, 1.130f, 309.0f), new Vector3(0.28f, 0.05f, 13.0f), 0.010f, null, 2); // 中央分隔线
            // 车道导向箭头
            for (int c = 0; c < 3; c++)
            {
                float cz = 303.5f + c * 4.2f;
                AddFloorChevron(ledGreenMk, new Vector3(54.8f, 1.14f, cz), +1f, 1.35f);
                AddFloorChevron(ledGlowMk,  new Vector3(62.4f, 1.14f, cz), -1f, 1.35f);
            }

            // 封闭式玻璃连廊
            Vector3 rStart = CNC.DigitalTwin.TransferPassage.Start;
            Vector3 rEnd   = CNC.DigitalTwin.TransferPassage.End;
            Vector3 rMid = (rStart + rEnd) * 0.5f;
            Vector3 rDir = rEnd - rStart;
            float rLen = rDir.magnitude;
            Quaternion rRot = Quaternion.LookRotation(rDir.normalized, Vector3.up);
            float bridgeW = CNC.DigitalTwin.TransferPassage.Width;
            float halfW = bridgeW * 0.5f;

            // 斜坡桥面与支撑
            rampMk.AddBeveledBox(rMid + new Vector3(0f, -0.24f, 0f), new Vector3(bridgeW, 0.48f, rLen + 0.8f), 0.06f, rRot, 0);
            rampMk.AddBeveledBox(rMid + rRot * new Vector3(-(halfW - 0.28f), 0.28f, 0f), new Vector3(0.45f, 0.56f, rLen + 0.6f), 0.04f, rRot, 2);
            rampMk.AddBeveledBox(rMid + rRot * new Vector3(+(halfW - 0.28f), 0.28f, 0f), new Vector3(0.45f, 0.56f, rLen + 0.6f), 0.04f, rRot, 2);
            // 中央分道矮栏
            Vector3 divA = new Vector3(58.4f, 1.18f, 316.2f);
            Vector3 divB = new Vector3(55.4f, 3.88f, 345.6f);
            Vector3 divMid = (divA + divB) * 0.5f;
            Quaternion divRot = Quaternion.LookRotation((divB - divA).normalized, Vector3.up);
            rampMk.AddBeveledBox(divMid, new Vector3(0.32f, 0.16f, Vector3.Distance(divA, divB)), 0.02f, divRot, 2);

            // 五组钢制拱架
            for (int arch = 0; arch < 5; arch++)
            {
                float frac = Mathf.Lerp(0.03f, 0.96f, arch / 4f);
                Vector3 ap = Vector3.Lerp(rStart, rEnd, frac);
                float clearH = 9.95f;
                rampMk.AddBeveledBox(ap + new Vector3(-(halfW - 0.25f), clearH * 0.5f, 0f), new Vector3(0.46f, clearH, 0.46f), 0.04f, null, 1);
                rampMk.AddBeveledBox(ap + new Vector3(+(halfW - 0.25f), clearH * 0.5f, 0f), new Vector3(0.46f, clearH, 0.46f), 0.04f, null, 1);
                rampMk.AddBeveledBox(ap + new Vector3(0f, clearH - 0.15f, 0f), new Vector3(bridgeW, 0.48f, 0.52f), 0.04f, null, 3);
                // 廊内照明
                ledGlowMk.AddBeveledBox(ap + new Vector3(-3.8f, clearH - 0.52f, 0f), new Vector3(4.2f, 0.12f, 0.16f), 0.02f, null, 0);
                ledGlowMk.AddBeveledBox(ap + new Vector3(+3.8f, clearH - 0.52f, 0f), new Vector3(4.2f, 0.12f, 0.16f), 0.02f, null, 0);
            }
            // 纵向檐梁
            rampMk.AddBeveledBox(rMid + new Vector3(-(halfW - 0.25f), 9.80f, 0f), new Vector3(0.42f, 0.42f, rLen + 0.6f), 0.03f, rRot, 3);
            rampMk.AddBeveledBox(rMid + new Vector3(+(halfW - 0.25f), 9.80f, 0f), new Vector3(0.42f, 0.42f, rLen + 0.6f), 0.03f, rRot, 3);

            // 玻璃顶与侧幕墙
            roofGlMk.AddBeveledBox(rMid + new Vector3(0f, 9.90f, 0f), new Vector3(bridgeW - 0.6f, 0.12f, rLen + 0.6f), 0.02f, rRot, 0);
            roofGlMk.AddBeveledBox(rMid + new Vector3(-(halfW - 0.22f), 5.10f, 0f), new Vector3(0.10f, 8.70f, rLen - 0.2f), 0.02f, rRot, 0);
            roofGlMk.AddBeveledBox(rMid + new Vector3(+(halfW - 0.22f), 5.10f, 0f), new Vector3(0.10f, 8.70f, rLen - 0.2f), 0.02f, rRot, 0);

            // 第二车间南墙门洞
            rampMk.AddBeveledBox(new Vector3(50.60f, 9.75f, 346.55f), new Vector3(5.35f, 0.78f, 0.65f), 0.05f, null, 1);
            rampMk.AddBeveledBox(new Vector3(50.60f, 10.35f, 346.65f), new Vector3(5.60f, 0.65f, 0.32f), 0.03f, null, 0);
            ledGreenMk.AddBeveledBox(new Vector3(50.60f, 9.32f, 346.65f), new Vector3(5.10f, 0.10f, 0.10f), 0.01f, null, 0);
            // 009 号门卷帘
            rampMk.AddBeveledBox(new Vector3(60.34f, 9.75f, 346.55f), new Vector3(5.35f, 0.78f, 0.65f), 0.05f, null, 1);
            rampMk.AddBeveledBox(new Vector3(60.34f, 10.35f, 346.65f), new Vector3(5.60f, 0.65f, 0.32f), 0.03f, null, 0);
            ledGlowMk.AddBeveledBox(new Vector3(60.34f, 9.32f, 346.65f), new Vector3(5.10f, 0.10f, 0.10f), 0.01f, null, 0);

            // 筒纱交接辊道
            Vector3 chuteA = new Vector3(-36.5f, 3.55f, 284.3f);
            Vector3 chuteB = new Vector3(-36.5f, 2.45f, 286.8f);
            Vector3 cMid = (chuteA + chuteB) * 0.5f;
            Vector3 cDir = chuteB - chuteA;
            Quaternion cRot = Quaternion.LookRotation(cDir.normalized, Vector3.up);
            rampMk.AddBeveledBox(cMid, new Vector3(2.20f, 0.22f, cDir.magnitude + 0.4f), 0.03f, cRot, 1);
            rampMk.AddBeveledBox(cMid + cRot * new Vector3(-1.08f, 0.16f, 0f), new Vector3(0.14f, 0.34f, cDir.magnitude + 0.4f), 0.02f, cRot, 3);
            rampMk.AddBeveledBox(cMid + cRot * new Vector3(+1.08f, 0.16f, 0f), new Vector3(0.14f, 0.34f, cDir.magnitude + 0.4f), 0.02f, cRot, 3);
            rampMk.AddBeveledBox(new Vector3(-37.4f, 2.0f, 285.5f), new Vector3(0.24f, 1.85f, 0.24f), 0.02f, null, 0);
            rampMk.AddBeveledBox(new Vector3(-35.6f, 2.0f, 285.5f), new Vector3(0.24f, 1.85f, 0.24f), 0.02f, null, 0);
            rampMk.AddBeveledBox(new Vector3(-36.5f, 1.14f, 288.6f), new Vector3(5.2f, 0.05f, 5.2f), 0.01f, null, 0);

            FactoryUpgradeSharedKit.AttachMesh(go, MeshSub, $"{linkName}_TransferBridge_Mesh",
                rampMk.BuildMesh($"{linkName}_Bridge", 36f),
                new[] { mats.castIron, mats.machinedSteel, mats.safetyYellow, mats.accentTeal }, false);

            FactoryUpgradeSharedKit.AttachMesh(go, MeshSub, $"{linkName}_BridgeCyanLED_Mesh",
                ledGlowMk.BuildMesh($"{linkName}_CyanLED", 36f),
                new[] { mats.laserCyan }, false, false);

            FactoryUpgradeSharedKit.AttachMesh(go, MeshSub, $"{linkName}_BridgeGreenLED_Mesh",
                ledGreenMk.BuildMesh($"{linkName}_GreenLED", 36f),
                new[] { mats.ledGreen }, false, false);

            FactoryUpgradeSharedKit.AttachMesh(go, MeshSub, $"{linkName}_BridgeGlassRoof_Mesh",
                roofGlMk.BuildMesh($"{linkName}_Glass", 36f),
                new[] { mats.acrylicGlass }, false, false);

            // 坡面碰撞体供角色通行
            var rampColGo = new GameObject("TransferRamp_WalkCollider");
            rampColGo.transform.SetParent(go.transform, false);
            rampColGo.transform.position = rMid + new Vector3(0f, -0.24f, 0f);
            rampColGo.transform.rotation = rRot;
            var rampBc = rampColGo.AddComponent<BoxCollider>();
            rampBc.size = new Vector3(bridgeW, 0.48f, rLen + 1.2f);

            // 入口与车道发光标识
            var fontBold = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/Fonts/CNC_Sans_Bold_SDF.asset")
                        ?? AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Project/UI/Fonts/CNC_Sans_Regular_SDF.asset");
            CreatePortalSignText(go.transform, "PortalSign_MainHeader", fontBold,
                new Vector3(portalCenterX, 12.66f, portalZ - 0.50f), Quaternion.identity,
                "<color=#E6FAFF><b>智能视觉分拣与立体仓储区</b></color>\n<size=42%><color=#38BDF8>AI VISION SORTING & AS/RS WAREHOUSE  ·  ST-09</color></size>",
                11.8f, new Vector2(19.2f, 2.5f));
            CreatePortalSignText(go.transform, "PortalSign_LaneInbound", fontBold,
                new Vector3(54.50f, 10.36f, portalZ - 0.36f), Quaternion.identity,
                "<color=#34D399><b>▼ 满载入库 · INBOUND</b></color>",
                3.65f, new Vector2(6.2f, 0.80f));
            CreatePortalSignText(go.transform, "PortalSign_LaneReturn", fontBold,
                new Vector3(63.20f, 10.36f, portalZ - 0.36f), Quaternion.identity,
                "<color=#38BDF8><b>▲ 空车返程 · RETURN</b></color>",
                3.65f, new Vector2(6.2f, 0.80f));
            // 第二车间内侧门楣
            CreatePortalSignText(go.transform, "W2Door008_InboundLabel", fontBold,
                new Vector3(50.60f, 10.36f, 346.84f), Quaternion.Euler(0f, 180f, 0f),
                "<color=#34D399><b>AGV 满载入库口 · INBOUND</b></color>",
                3.8f, new Vector2(5.2f, 0.60f));
            CreatePortalSignText(go.transform, "W2Door009_ReturnLabel", fontBold,
                new Vector3(60.34f, 10.36f, 346.84f), Quaternion.Euler(0f, 180f, 0f),
                "<color=#38BDF8><b>AGV 空车返程口 · RETURN</b></color>",
                3.8f, new Vector2(5.2f, 0.60f));

            // 生成跨车间车辆并关联物流事件
            Mesh chassisMesh = BuildConeBasketAgvChassisMesh();
            Mesh conesPayloadMesh = BuildConeBasketPayloadMesh();
            var fleetGroup = FactoryUpgradeSharedKit.CreateSubRoot(go.transform, "CrossHall_AGV_Fleet");
            fleet.agvVehicles = new Transform[vehicleCount];
            fleet.agvLoadedCones = new GameObject[vehicleCount];
            for (int v = 0; v < vehicleCount; v++)
            {
                var vg = new GameObject($"CrossHall_AGV_{v:D2}");
                vg.transform.SetParent(fleetGroup.transform, false);
                vg.AddComponent<MeshFilter>().sharedMesh = chassisMesh;
                vg.AddComponent<MeshRenderer>().sharedMaterials = new[]
                {
                    mats.castIron, mats.housingWhite, mats.accentTeal, mats.safetyYellow,
                    mats.laserCyan, mats.machinedSteel
                };

                var payGo = FactoryUpgradeSharedKit.CreateSubRoot(vg.transform, "LoadedConePayload");
                payGo.AddComponent<MeshFilter>().sharedMesh = conesPayloadMesh;
                payGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.rovingCream, mats.accentTeal };

                fleet.agvVehicles[v] = vg.transform;
                fleet.agvLoadedCones[v] = payGo;
            }

            fleet.ApplyImmediate(0.08f);
            return fleet;
        }

        private static void AddHighwaySegs(TrainAR_MeshKit mk, Vector3[] pts)
        {
            if (pts == null || pts.Length < 2) return;
            for (int i = 1; i < pts.Length; i++)
            {
                Vector3 a = pts[i - 1];
                Vector3 b = pts[i];
                Vector3 delta = b - a;
                float len = delta.magnitude;
                if (len < 0.2f) continue;
                Vector3 mid = (a + b) * 0.5f + new Vector3(0f, 0.03f, 0f);
                Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
                mk.AddBeveledBox(mid, new Vector3(0.75f, 0.03f, len), 0.005f, rot, 0);
                mk.AddBeveledBox(mid + new Vector3(0f, 0.015f, 0f), new Vector3(0.16f, 0.018f, len), 0.003f, rot, 1);
            }
        }

        private static Mesh BuildCopPegTrayMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledCylinder(new Vector3(0f, 0.09f, 0f), 0.30f, 0.16f, 14, 0.02f, null, 0);
            mk.AddBeveledCylinder(new Vector3(0f, 0.72f, 0f), 0.08f, 1.32f, 12, 0.01f, null, 1);
            mk.AddBeveledCylinder(new Vector3(0f, 0.56f, 0f), 0.17f, 0.72f, 14, 0.04f, null, 2);
            mk.AddBeveledCylinder(new Vector3(0f, 0.98f, 0f), 0.12f, 0.24f, 12, 0.03f, null, 2);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "Link7_CopPegTray_Mesh", mk.BuildMesh("CopPegTray", 42f));
        }

        private static Mesh BuildConeBasketAgvChassisMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(new Vector3(0f, 0.42f, 0f), new Vector3(2.85f, 0.62f, 4.95f), 0.09f, null, 0, 0.78f, 0.96f);
            mk.AddBeveledBox(new Vector3(0f, 0.80f, 0f), new Vector3(2.75f, 0.16f, 4.78f), 0.04f, null, 1);
            mk.AddBeveledBox(new Vector3(-1.44f, 0.46f, 0f), new Vector3(0.09f, 0.38f, 4.10f), 0.02f, null, 2);
            mk.AddBeveledBox(new Vector3(+1.44f, 0.46f, 0f), new Vector3(0.09f, 0.38f, 4.10f), 0.02f, null, 2);
            mk.AddBeveledBox(new Vector3(0f, 0.20f, 2.48f), new Vector3(2.80f, 0.18f, 0.16f), 0.03f, null, 3);
            mk.AddBeveledBox(new Vector3(0f, 0.20f, -2.48f), new Vector3(2.80f, 0.18f, 0.16f), 0.03f, null, 3);
            mk.AddBeveledCylinder(new Vector3(0f, 0.54f, 2.48f), 0.26f, 0.24f, 16, 0.03f, null, 4);

            float[] wx = { -1.35f, 1.35f };
            float[] wz = { -1.55f, 1.55f };
            foreach (float x in wx)
                foreach (float z in wz)
                    mk.AddBeveledCylinder(new Vector3(x, 0.28f, z), 0.28f, 0.20f, 14, 0.03f, Quaternion.Euler(0f, 0f, 90f), 0);

            mk.AddBeveledBox(new Vector3(0f, 1.02f, 0f), new Vector3(2.52f, 0.16f, 4.18f), 0.03f, null, 2);
            float[] px = { -1.20f, +1.20f };
            float[] pz = { -2.02f, +2.02f };
            foreach (float x in px)
                foreach (float z in pz)
                    mk.AddBeveledBox(new Vector3(x, 2.10f, z), new Vector3(0.12f, 2.10f, 0.12f), 0.02f, null, 5);
            mk.AddBeveledBox(new Vector3(0f, 3.12f, -2.02f), new Vector3(2.50f, 0.12f, 0.12f), 0.02f, null, 5);
            mk.AddBeveledBox(new Vector3(0f, 3.12f, +2.02f), new Vector3(2.50f, 0.12f, 0.12f), 0.02f, null, 5);

            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "CrossHallAGV_Chassis_Mesh", mk.BuildMesh("CrossHallAGV_Chassis", 42f));
        }

        private static void AddFloorChevron(TrainAR_MeshKit mk, Vector3 center, float zSign, float halfSpan)
        {
            // 发光方向箭头
            float armLen = halfSpan * 1.15f;
            float yawA = zSign > 0f ? -40f : 40f;
            float yawB = -yawA;
            mk.AddBeveledBox(center + new Vector3(-halfSpan * 0.42f, 0f, -zSign * 0.18f), new Vector3(0.22f, 0.025f, armLen), 0.005f, Quaternion.Euler(0f, yawA, 0f), 0);
            mk.AddBeveledBox(center + new Vector3(+halfSpan * 0.42f, 0f, -zSign * 0.18f), new Vector3(0.22f, 0.025f, armLen), 0.005f, Quaternion.Euler(0f, yawB, 0f), 0);
        }

        private static void CreatePortalSignText(Transform parent, string name, TMP_FontAsset font,
            Vector3 worldPos, Quaternion worldRot, string richText, float fontSize, Vector2 rectSize)
        {
            var holder = new GameObject(name);
            holder.transform.SetParent(parent, false);
            holder.transform.position = worldPos;
            holder.transform.rotation = worldRot;
            var tmp = holder.AddComponent<TextMeshPro>();
            if (font != null) tmp.font = font;
            tmp.text = richText;
            tmp.fontSize = fontSize;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.enableWordWrapping = false;
            tmp.rectTransform.sizeDelta = rectSize;
        }

        private static Mesh BuildConeBasketPayloadMesh()
        {
            var mk = new TrainAR_MeshKit();
            float[] cx = { -0.62f, +0.62f };
            float[] cz = { -1.22f, 0f, +1.22f };
            // 车载锥形筒纱
            Vector2[] yarnProf =
            {
                new Vector2(0.18f, 0.04f),
                new Vector2(0.45f, 0.04f),
                new Vector2(0.50f, 0.16f),
                new Vector2(0.45f, 0.65f),
                new Vector2(0.36f, 1.16f),
                new Vector2(0.30f, 1.28f),
                new Vector2(0.17f, 1.32f)
            };
            Vector2[] coreProf =
            {
                new Vector2(0f, 0f),
                new Vector2(0.20f, 0f),
                new Vector2(0.16f, 1.46f),
                new Vector2(0.11f, 1.46f),
                new Vector2(0.10f, 1.32f),
                new Vector2(0f, 1.32f)
            };
            foreach (float x in cx)
                foreach (float z in cz)
                {
                    Vector3 basePt = new Vector3(x, 1.10f, z);
                    mk.AddLathe(yarnProf, 18, basePt, Quaternion.identity, 0, 0.88f, 1.0f, 2f, 1.5f);
                    mk.AddLathe(coreProf, 14, basePt, Quaternion.identity, 1, 0.86f, 1.0f);
                }
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "CrossHallAGV_ConesPayload_Mesh", mk.BuildMesh("CrossHallAGV_ConesPayload", 52f));
        }
    }
}
