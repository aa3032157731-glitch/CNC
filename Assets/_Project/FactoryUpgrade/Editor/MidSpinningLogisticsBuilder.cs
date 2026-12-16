using CNC.TrainAR.Editor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>构建中纺条筒输送及高架吊轨。车辆和对接辊道共用站点坐标。</summary>
    public static class MidSpinningLogisticsBuilder
    {
        private const string MeshSub = "Logistics_MidSpinning";

        public static SliverCanAgvShuttle BuildSliverAgvLink(
            Transform parent, string linkName,
            Vector3[] outboundWaypoints, Vector3[] returnWaypoints,
            Vector3 upstreamMachinePort, Vector3 downstreamMachinePort,
            int vehicleCount, MonoBehaviour upstreamUnit, MonoBehaviour downstreamUnit,
            FactoryUpgradeSharedKit.MaterialSet mats)
        {
            var linkGo = new GameObject(linkName);
            linkGo.transform.SetParent(parent, false);

            var shuttle = linkGo.AddComponent<SliverCanAgvShuttle>();
            shuttle.outboundWaypoints = outboundWaypoints;
            shuttle.returnWaypoints = returnWaypoints;
            shuttle.upstreamMachinePortPos = upstreamMachinePort;
            shuttle.downstreamMachinePortPos = downstreamMachinePort;
            shuttle.upstreamUnitComponent = upstreamUnit;
            shuttle.downstreamUnitComponent = downstreamUnit;

            // 合并环线供旧版查询
            int combN = outboundWaypoints.Length + returnWaypoints.Length - 2;
            var comb = new Vector3[Mathf.Max(2, combN)];
            int ci = 0;
            for (int i = 0; i < outboundWaypoints.Length && ci < comb.Length; i++) comb[ci++] = outboundWaypoints[i];
            for (int i = 1; i < returnWaypoints.Length - 1 && ci < comb.Length; i++) comb[ci++] = returnWaypoints[i];
            shuttle.loopWaypoints = comb;

            // 在去程和回程铺设磁导带
            var trackMk = new TrainAR_MeshKit();
            AddMagneticSegments(trackMk, outboundWaypoints);
            AddMagneticSegments(trackMk, returnWaypoints);

            // 取放点的钢制定位板
            Vector3 pPick = outboundWaypoints[0]; pPick.y = 1.14f;
            Vector3 pDrop = outboundWaypoints[outboundWaypoints.Length - 1]; pDrop.y = 1.14f;
            trackMk.AddBeveledBox(pPick, new Vector3(4.8f, 0.04f, 4.8f), 0.01f, null, 2);
            trackMk.AddBeveledBox(pDrop, new Vector3(4.8f, 0.04f, 4.8f), 0.01f, null, 2);

            // 条筒交接辊道
            Vector3 pickTan = (outboundWaypoints[1] - outboundWaypoints[0]).normalized;
            Vector3 dropTan = (outboundWaypoints[outboundWaypoints.Length - 1] - outboundWaypoints[outboundWaypoints.Length - 2]).normalized;
            AddRollerTransferBridge(trackMk, upstreamMachinePort, outboundWaypoints[0], pickTan);
            AddRollerTransferBridge(trackMk, downstreamMachinePort, outboundWaypoints[outboundWaypoints.Length - 1], dropTan);

            FactoryUpgradeSharedKit.AttachMesh(linkGo, MeshSub, $"{linkName}_GuideTrack_Mesh",
                trackMk.BuildMesh($"{linkName}_Track", 36f),
                new[] { mats.safetyYellow, mats.laserCyan, mats.castIron, mats.machinedSteel, mats.accentTeal }, false, false);

            // 创建空载平板车
            Mesh chassisMesh = BuildSliverAgvChassisMesh();
            Mesh payloadMesh = BuildSliverAgvFullCansMesh();
            Mesh transferCanMesh = BuildSingleTransferCanMesh();

            var agvGroup = FactoryUpgradeSharedKit.CreateSubRoot(linkGo.transform, "AGV_Fleet");
            shuttle.agvVehicles = new Transform[vehicleCount];
            shuttle.agvLoadedPayloads = new GameObject[vehicleCount];
            for (int v = 0; v < vehicleCount; v++)
            {
                var vGo = new GameObject($"{linkName}_AGV_{v:D2}");
                vGo.transform.SetParent(agvGroup.transform, false);
                vGo.AddComponent<MeshFilter>().sharedMesh = chassisMesh;
                vGo.AddComponent<MeshRenderer>().sharedMaterials = new[]
                {
                    mats.castIron, mats.housingWhite, mats.accentTeal, mats.safetyYellow,
                    mats.laserCyan, mats.machinedSteel
                };

                var loadGo = FactoryUpgradeSharedKit.CreateSubRoot(vGo.transform, "LoadedSliverPayload");
                loadGo.AddComponent<MeshFilter>().sharedMesh = payloadMesh;
                loadGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.sliverCan, mats.machinedSteel, mats.cottonFleece };
                loadGo.SetActive(false);

                shuttle.agvVehicles[v] = vGo.transform;
                shuttle.agvLoadedPayloads[v] = loadGo;
            }

            // 生成可在平台间移动的条筒
            var trGo = new GameObject($"{linkName}_TransferSliverCan");
            trGo.transform.SetParent(linkGo.transform, false);
            trGo.AddComponent<MeshFilter>().sharedMesh = transferCanMesh;
            trGo.AddComponent<MeshRenderer>().sharedMaterials = new[] { mats.sliverCan, mats.machinedSteel, mats.cottonFleece };
            trGo.SetActive(false);
            shuttle.transferCanVisual = trGo.transform;

            shuttle.ApplyImmediate(0.0f);
            return shuttle;
        }

        private static void AddMagneticSegments(TrainAR_MeshKit mk, Vector3[] pts)
        {
            if (pts == null || pts.Length < 2) return;
            for (int i = 1; i < pts.Length; i++)
            {
                Vector3 a = pts[i - 1];
                Vector3 b = pts[i];
                Vector3 delta = b - a;
                float len = delta.magnitude;
                if (len < 0.2f) continue;
                Vector3 mid = (a + b) * 0.5f;
                mid.y = 1.13f;
                Quaternion rot = Quaternion.LookRotation(delta.normalized, Vector3.up);
                mk.AddBeveledBox(mid, new Vector3(0.68f, 0.025f, len), 0.004f, rot, 0);
                mk.AddBeveledBox(mid + new Vector3(0f, 0.012f, 0f), new Vector3(0.14f, 0.015f, len), 0.002f, rot, 1);
            }
        }

        private static void AddRollerTransferBridge(TrainAR_MeshKit mk, Vector3 machinePort, Vector3 agvCenter, Vector3 agvForward)
        {
            Vector3 a = new Vector3(machinePort.x, 1.10f, machinePort.z);
            Vector3 b = new Vector3(agvCenter.x, 1.10f, agvCenter.z);
            Vector3 delta = b - a;
            float dist = delta.magnitude;
            if (dist < 1.8f) return;

            Vector3 dir = delta.normalized;
            // 沿交接方向投影车身半长，确定辊道净距
            Vector3 fwdFlat = new Vector3(agvForward.x, 0f, agvForward.z).normalized;
            float alongFwd = Mathf.Abs(Vector3.Dot(dir, fwdFlat));
            float agvTrim = Mathf.Lerp(1.38f, 2.52f, alongFwd);

            Vector3 trimStart = a + dir * 0.85f;
            Vector3 trimEnd = b - dir * agvTrim;
            float bridgeLen = Vector3.Dot(trimEnd - trimStart, dir);
            if (bridgeLen < 0.55f) return;

            Vector3 mid = (trimStart + trimEnd) * 0.5f;
            Quaternion rot = Quaternion.LookRotation(dir, Vector3.up);

            mk.AddBeveledBox(mid + new Vector3(0f, 0.14f, 0f), new Vector3(2.35f, 0.24f, bridgeLen), 0.03f, rot, 2);
            mk.AddBeveledBox(mid + rot * new Vector3(-1.12f, 0.32f, 0f), new Vector3(0.14f, 0.28f, bridgeLen), 0.02f, rot, 4);
            mk.AddBeveledBox(mid + rot * new Vector3(+1.12f, 0.32f, 0f), new Vector3(0.14f, 0.28f, bridgeLen), 0.02f, rot, 4);
            mk.AddBeveledBox(mid + rot * new Vector3(-1.18f, 0.12f, 0f), new Vector3(0.08f, 0.16f, bridgeLen), 0.01f, rot, 0);
            mk.AddBeveledBox(mid + rot * new Vector3(+1.18f, 0.12f, 0f), new Vector3(0.08f, 0.16f, bridgeLen), 0.01f, rot, 0);

            int rollerCount = Mathf.Clamp(Mathf.RoundToInt(bridgeLen / 0.50f), 2, 12);
            for (int r = 0; r < rollerCount; r++)
            {
                float frac = (r + 0.5f) / rollerCount;
                Vector3 rp = Vector3.Lerp(trimStart, trimEnd, frac) + new Vector3(0f, 0.27f, 0f);
                mk.AddBeveledCylinder(rp, 0.075f, 2.02f, 12, 0.01f, rot * Quaternion.Euler(0f, 0f, 90f), 3);
            }
        }

        public static OverheadBobbinRailFlow BuildOverheadRovingRail(
            Transform parent, string linkName, float xEast, float xWest, float zNorth, float zSouth, float railY,
            int carrierCount, MonoBehaviour upstreamUnit, MonoBehaviour downstreamUnit, FactoryUpgradeSharedKit.MaterialSet mats)
        {
            var linkGo = new GameObject(linkName);
            linkGo.transform.SetParent(parent, false);

            Vector3[] waypoints =
            {
                new Vector3(xEast, railY, zNorth),
                new Vector3(xWest, railY, zNorth),
                new Vector3(xWest, railY, zSouth),
                new Vector3(xEast, railY, zSouth)
            };

            var flow = linkGo.AddComponent<OverheadBobbinRailFlow>();
            flow.railWaypoints = waypoints;
            flow.upstreamUnitComponent = upstreamUnit;
            flow.downstreamUnitComponent = downstreamUnit;

            var railMk = new TrainAR_MeshKit();
            float lenX = Mathf.Abs(xEast - xWest);
            float midX = (xEast + xWest) * 0.5f;
            float lenZ = Mathf.Abs(zNorth - zSouth);
            float midZ = (zNorth + zSouth) * 0.5f;

            // 南北两条吊轨直线段
            railMk.AddBeveledBox(new Vector3(midX, railY + 0.32f, zNorth), new Vector3(lenX + 1.2f, 0.42f, 0.52f), 0.04f, null, 0);
            railMk.AddBeveledBox(new Vector3(midX, railY + 0.58f, zNorth), new Vector3(lenX + 1.2f, 0.16f, 0.62f), 0.03f, null, 1);
            railMk.AddBeveledBox(new Vector3(midX, railY + 0.32f, zSouth), new Vector3(lenX + 1.2f, 0.42f, 0.52f), 0.04f, null, 0);
            railMk.AddBeveledBox(new Vector3(midX, railY + 0.58f, zSouth), new Vector3(lenX + 1.2f, 0.16f, 0.62f), 0.03f, null, 1);
            // 东西两端回转段
            railMk.AddBeveledBox(new Vector3(xEast, railY + 0.32f, midZ), new Vector3(0.52f, 0.42f, lenZ + 0.6f), 0.04f, null, 0);
            railMk.AddBeveledBox(new Vector3(xWest, railY + 0.32f, midZ), new Vector3(0.52f, 0.42f, lenZ + 0.6f), 0.04f, null, 0);

            // 连接厂房顶部的悬杆
            float[] hangerXs = { xEast - 4f, midX + 10f, midX - 10f, xWest + 4f };
            foreach (float hx in hangerXs)
            {
                float hLen = Mathf.Max(1f, 26.2f - (railY + 0.60f));
                float hy = railY + 0.60f + hLen * 0.5f;
                railMk.AddBeveledCylinder(new Vector3(hx, hy, zNorth), 0.10f, hLen, 10, 0.01f, null, 2);
                railMk.AddBeveledCylinder(new Vector3(hx, hy, zSouth), 0.10f, hLen, 10, 0.01f, null, 2);
                railMk.AddBeveledBox(new Vector3(hx, railY + 0.68f, midZ), new Vector3(0.28f, 0.24f, lenZ + 0.8f), 0.03f, null, 0);
            }

            // 落地门式支撑
            float[] colXs = { 21.0f, -4.0f };
            float colH = railY + 0.32f - 1.10f;
            float colMidY = 1.10f + colH * 0.5f;
            foreach (float cx in colXs)
            {
                railMk.AddBeveledBox(new Vector3(cx, colMidY, zNorth), new Vector3(0.55f, colH, 0.55f), 0.04f, null, 2);
                railMk.AddBeveledBox(new Vector3(cx, 1.28f, zNorth), new Vector3(1.15f, 0.36f, 1.15f), 0.04f, null, 3);
                railMk.AddBeveledBox(new Vector3(cx, colMidY, zSouth), new Vector3(0.55f, colH, 0.55f), 0.04f, null, 2);
                railMk.AddBeveledBox(new Vector3(cx, 1.28f, zSouth), new Vector3(1.15f, 0.36f, 1.15f), 0.04f, null, 3);
            }

            // 垂直升降交接位
            float dropTopY = railY + 0.20f;
            float eastDropBot = 12.40f;
            float eastDropH = Mathf.Max(0.5f, dropTopY - eastDropBot);
            railMk.AddBeveledBox(new Vector3(xEast, eastDropBot + eastDropH * 0.5f, zNorth), new Vector3(0.45f, eastDropH, 0.45f), 0.04f, null, 1);
            railMk.AddBeveledBox(new Vector3(xEast, eastDropBot + eastDropH * 0.5f, zSouth), new Vector3(0.45f, eastDropH, 0.45f), 0.04f, null, 1);

            float westDropBot = 10.65f;
            float westDropH = Mathf.Max(0.5f, dropTopY - westDropBot);
            railMk.AddBeveledBox(new Vector3(xWest, westDropBot + westDropH * 0.5f, zNorth), new Vector3(0.45f, westDropH, 0.45f), 0.04f, null, 1);
            railMk.AddBeveledBox(new Vector3(xWest, westDropBot + westDropH * 0.5f, zSouth), new Vector3(0.45f, westDropH, 0.45f), 0.04f, null, 1);

            FactoryUpgradeSharedKit.AttachMesh(linkGo, MeshSub, $"{linkName}_MonorailTruss_Mesh",
                railMk.BuildMesh($"{linkName}_Truss", 36f),
                new[] { mats.machinedSteel, mats.accentTeal, mats.castIron, mats.safetyYellow }, false);

            Mesh carrierFullMesh = BuildBobbinCarrierMesh(true);
            Mesh carrierEmptyMesh = BuildBobbinCarrierMesh(false);

            var carrierGroup = FactoryUpgradeSharedKit.CreateSubRoot(linkGo.transform, "BobbinCarriers");
            flow.bobbinCarriers = new Transform[carrierCount];
            for (int c = 0; c < carrierCount; c++)
            {
                bool full = (c % 3 != 2);
                var cg = new GameObject($"BobbinCarrier_{c:D2}");
                cg.transform.SetParent(carrierGroup.transform, false);
                cg.AddComponent<MeshFilter>().sharedMesh = full ? carrierFullMesh : carrierEmptyMesh;
                var mr = cg.AddComponent<MeshRenderer>();
                mr.sharedMaterials = new[] { mats.machinedSteel, mats.accentTeal, mats.rovingCream, mats.machinedBrass };
                mr.shadowCastingMode = ShadowCastingMode.Off;
                flow.bobbinCarriers[c] = cg.transform;
            }

            flow.ApplyImmediate(0.06f);
            return flow;
        }

        private static Mesh BuildSliverAgvChassisMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(new Vector3(0f, 0.38f, 0f), new Vector3(2.45f, 0.56f, 4.75f), 0.08f, null, 0, 0.78f, 0.96f);
            mk.AddBeveledBox(new Vector3(0f, 0.72f, 0f), new Vector3(2.38f, 0.14f, 4.60f), 0.04f, null, 1);
            mk.AddBeveledBox(new Vector3(-1.24f, 0.42f, 0f), new Vector3(0.08f, 0.34f, 3.90f), 0.02f, null, 2);
            mk.AddBeveledBox(new Vector3(+1.24f, 0.42f, 0f), new Vector3(0.08f, 0.34f, 3.90f), 0.02f, null, 2);
            mk.AddBeveledBox(new Vector3(0f, 0.18f, 2.38f), new Vector3(2.42f, 0.16f, 0.14f), 0.03f, null, 3);
            mk.AddBeveledBox(new Vector3(0f, 0.18f, -2.38f), new Vector3(2.42f, 0.16f, 0.14f), 0.03f, null, 3);
            mk.AddBeveledCylinder(new Vector3(0f, 0.48f, 2.38f), 0.24f, 0.22f, 16, 0.03f, null, 4);

            float[] wx = { -1.16f, 1.16f };
            float[] wz = { -1.45f, 1.45f };
            foreach (float x in wx)
                foreach (float z in wz)
                    mk.AddBeveledCylinder(new Vector3(x, 0.26f, z), 0.26f, 0.18f, 14, 0.03f, Quaternion.Euler(0f, 0f, 90f), 0);

            // 空载吊架托环
            float[] canZ = { -1.12f, +1.12f };
            foreach (float cz in canZ)
            {
                mk.AddBeveledCylinder(new Vector3(0f, 0.82f, cz), 0.96f, 0.10f, 20, 0.02f, null, 5);
                mk.AddBeveledCylinder(new Vector3(0f, 0.87f, cz), 0.84f, 0.04f, 20, 0.01f, null, 0);
            }

            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "SliverAGV_EmptyFlatbed_Mesh", mk.BuildMesh("SliverAGV_EmptyFlatbed", 40f));
        }

        private static Mesh BuildSliverAgvFullCansMesh()
        {
            var mk = new TrainAR_MeshKit();
            float[] canZ = { -1.12f, +1.12f };
            foreach (float cz in canZ)
            {
                mk.AddBeveledCylinder(new Vector3(0f, 2.48f, cz), 0.92f, 3.38f, 20, 0.04f, null, 0, 0.82f, 1.0f);
                mk.AddBeveledCylinder(new Vector3(0f, 4.18f, cz), 0.96f, 0.14f, 20, 0.03f, null, 1);
                mk.AddBeveledCylinder(new Vector3(0f, 0.86f, cz), 0.96f, 0.14f, 20, 0.03f, null, 1);
                mk.AddBeveledCylinder(new Vector3(0f, 4.30f, cz), 0.74f, 0.30f, 16, 0.10f, null, 2);
                mk.AddBeveledCylinder(new Vector3(0.24f, 4.36f, cz + 0.16f), 0.44f, 0.24f, 14, 0.08f, null, 2);
            }
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "SliverAGV_FullCansPayload_Mesh", mk.BuildMesh("SliverAGV_FullCansPayload", 42f));
        }

        private static Mesh BuildSingleTransferCanMesh()
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledCylinder(new Vector3(0f, 1.80f, 0f), 0.92f, 3.42f, 20, 0.04f, null, 0, 0.82f, 1.0f);
            mk.AddBeveledCylinder(new Vector3(0f, 3.52f, 0f), 0.96f, 0.14f, 20, 0.03f, null, 1);
            mk.AddBeveledCylinder(new Vector3(0f, 0.12f, 0f), 0.96f, 0.14f, 20, 0.03f, null, 1);
            mk.AddBeveledCylinder(new Vector3(0f, 3.66f, 0f), 0.76f, 0.32f, 16, 0.10f, null, 2);
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, "TransferSliverCan_Mesh", mk.BuildMesh("TransferSliverCan", 42f));
        }

        private static Mesh BuildBobbinCarrierMesh(bool fullBobbin)
        {
            var mk = new TrainAR_MeshKit();
            mk.AddBeveledBox(new Vector3(0f, 0.06f, 0f), new Vector3(0.32f, 0.24f, 0.56f), 0.03f, null, 0);
            mk.AddBeveledCylinder(new Vector3(0f, -0.52f, 0f), 0.065f, 1.04f, 12, 0.01f, null, 0);
            mk.AddBeveledCylinder(new Vector3(0f, -1.04f, 0f), 0.16f, 0.14f, 14, 0.02f, null, 3);
            mk.AddBeveledCylinder(new Vector3(0f, -1.82f, 0f), 0.14f, 1.48f, 16, 0.02f, null, 1);
            mk.AddBeveledCylinder(new Vector3(0f, -2.52f, 0f), 0.30f, 0.10f, 16, 0.02f, null, 1);
            if (fullBobbin)
            {
                mk.AddBeveledCylinder(new Vector3(0f, -1.82f, 0f), 0.36f, 1.06f, 18, 0.10f, null, 2, 0.88f, 1.0f);
                mk.AddBeveledCylinder(new Vector3(0f, -1.24f, 0f), 0.26f, 0.24f, 16, 0.07f, null, 2);
                mk.AddBeveledCylinder(new Vector3(0f, -2.38f, 0f), 0.26f, 0.24f, 16, 0.07f, null, 2);
            }
            string name = fullBobbin ? "OverheadBobbin_Full_Mesh" : "OverheadBobbin_Empty_Mesh";
            return FactoryUpgradeSharedKit.SaveMeshAsset(MeshSub, name, mk.BuildMesh(name, 42f));
        }
    }
}
