using System.Collections.Generic;
using CNC.TrainAR.Editor;
using UnityEngine;
using UnityEngine.Rendering;

namespace CNC.FactoryUpgrade.Editor
{
    /// <summary>生成前纺高架输棉风管、法兰与棉束路径。</summary>
    public static class PreSpinningDuctBuilder
    {
        private const string MeshSub = "Logistics_PreSpinningDucts";

        public static PneumaticCottonDuctFlow BuildTransparentDuctLink(
            Transform parent, string linkName, Vector3[] waypoints, float pipeRadius,
            int packetCount, MonoBehaviour srcUnit, MonoBehaviour dstUnit,
            FactoryUpgradeSharedKit.MaterialSet mats, float ceilingY = 26.2f)
        {
            var go = new GameObject(linkName);
            go.transform.SetParent(parent, false);
            go.transform.position = Vector3.zero;

            var solidMk = new TrainAR_MeshKit();
            var glassMk = new TrainAR_MeshKit();

            // 逐段生成透明直管
            for (int i = 0; i < waypoints.Length - 1; i++)
            {
                Vector3 a = waypoints[i];
                Vector3 b = waypoints[i + 1];
                Vector3 delta = b - a;
                float len = delta.magnitude;
                if (len < 0.1f) continue;
                Vector3 dir = delta / len;
                Quaternion rot = Quaternion.FromToRotation(Vector3.up, dir);

                // 转角处添加弯头与接箍
                solidMk.AddBeveledCylinder(a, pipeRadius * 1.18f, pipeRadius * 1.4f, 18, pipeRadius * 0.14f, rot, 0);
                solidMk.AddBeveledCylinder(b, pipeRadius * 1.18f, pipeRadius * 1.4f, 18, pipeRadius * 0.14f, rot, 0);

                bool isHorizontal = Mathf.Abs(dir.y) < 0.35f;
                if (len >= 5.5f)
                {
                    // 钢套与长观察窗交替排列
                    int windows = Mathf.Clamp(Mathf.FloorToInt(len / 14f), 1, 4);
                    float segStep = len / windows;
                    for (int w = 0; w < windows; w++)
                    {
                        float t0 = w * segStep;
                        float t1 = (w + 1) * segStep;
                        float collarLen = Mathf.Min(1.3f, segStep * 0.16f);
                        float winStart = t0 + collarLen;
                        float winEnd = t1 - collarLen;

                        // 入口钢套和螺栓法兰
                        AddPipeSpan(solidMk, a + dir * t0, a + dir * winStart, pipeRadius, rot, 0);
                        solidMk.AddBeveledCylinder(a + dir * winStart, pipeRadius * 1.28f, 0.24f, 18, 0.04f, rot, 1);

                        // 内嵌透明观察窗
                        AddPipeSpan(glassMk, a + dir * winStart, a + dir * winEnd, pipeRadius * 0.96f, rot, 0);

                        // 两根纵向拉杆
                        Vector3 side = Vector3.Cross(dir, Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up).normalized;
                        Vector3 mid = a + dir * ((winStart + winEnd) * 0.5f);
                        float winLen = winEnd - winStart;
                        solidMk.AddBeveledBox(mid + side * (pipeRadius * 1.04f), new Vector3(0.11f, winLen, 0.11f), 0.02f, rot, 2);
                        solidMk.AddBeveledBox(mid - side * (pipeRadius * 1.04f), new Vector3(0.11f, winLen, 0.11f), 0.02f, rot, 2);

                        // 出口法兰与钢套
                        solidMk.AddBeveledCylinder(a + dir * winEnd, pipeRadius * 1.28f, 0.24f, 18, 0.04f, rot, 1);
                        AddPipeSpan(solidMk, a + dir * winEnd, a + dir * t1, pipeRadius, rot, 0);

                        // 水平管段上方的吊杆
                        if (isHorizontal && mid.y > 10f && mid.y < ceilingY - 1.5f)
                        {
                            float rodH = ceilingY - mid.y;
                            solidMk.AddBeveledCylinder(new Vector3(mid.x, mid.y + rodH * 0.5f, mid.z), 0.09f, rodH, 10, 0.01f, null, 2);
                            solidMk.AddBeveledCylinder(mid, pipeRadius * 1.22f, 0.28f, 16, 0.04f, rot, 2);
                        }
                    }
                }
                else
                {
                    AddPipeSpan(solidMk, a, b, pipeRadius, rot, 0);
                    solidMk.AddBeveledCylinder(a + dir * (len * 0.5f), pipeRadius * 1.26f, 0.22f, 18, 0.04f, rot, 1);
                }
            }

            FactoryUpgradeSharedKit.AttachMesh(go, MeshSub, $"{linkName}_SteelFrame_Mesh",
                solidMk.BuildMesh($"{linkName}_Steel", 36f),
                new[] { mats.machinedSteel, mats.machinedBrass, mats.castIron }, false, true);

            FactoryUpgradeSharedKit.AttachMesh(go, MeshSub, $"{linkName}_AcrylicWindows_Mesh",
                glassMk.BuildMesh($"{linkName}_Glass", 40f),
                new[] { mats.acrylicGlass }, false, false);

            // 生成沿管道飞行的棉束
            Mesh packetMesh = FactoryUpgradeSharedKit.BuildFluffyCottonTuftMesh(MeshSub, "DuctCottonPacket_Mesh", pipeRadius * 0.56f);
            var pktRoot = FactoryUpgradeSharedKit.CreateSubRoot(go.transform, "FlyingCottonPackets");
            var packets = FactoryUpgradeSharedKit.SpawnDynamicInstances(pktRoot.transform, "CottonPkt", packetCount, packetMesh, mats.cottonFleece);

            var flow = go.AddComponent<PneumaticCottonDuctFlow>();
            flow.waypoints = waypoints;
            flow.cottonPackets = packets;
            flow.sourceMachineBehaviour = srcUnit;
            flow.targetMachineBehaviour = dstUnit;
            flow.flowMetersPerSec = 13.5f;
            flow.swirlRadius = pipeRadius * 0.26f;
            flow.ApplyImmediate(0.28f);

            return flow;
        }

        private static void AddPipeSpan(TrainAR_MeshKit mk, Vector3 a, Vector3 b, float r, Quaternion rot, int submesh)
        {
            float len = Vector3.Distance(a, b);
            if (len < 0.05f) return;
            mk.AddBeveledCylinder((a + b) * 0.5f, r, len, 20, Mathf.Min(0.03f, len * 0.1f), rot, submesh);
        }
    }
}
