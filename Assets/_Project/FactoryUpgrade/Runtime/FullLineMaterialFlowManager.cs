using CNC.DigitalTwin;
using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>协调九个主工位与八段输送链路。输送组件计算缓冲量，本模块同步运行指令并根据缓冲量更新待料报警。</summary>
    public class FullLineMaterialFlowManager : MonoBehaviour
    {
        public static FullLineMaterialFlowManager Instance { get; private set; }

        [Header("9 Hero Machine Units (Index 0 = ST-01 .. Index 8 = ST-09)")]
        public MonoBehaviour[] heroMachineUnits = new MonoBehaviour[9];

        [Header("8 Physical Inter-Machine Material Transport Links")]
        public PneumaticCottonDuctFlow link1Duct;
        public PneumaticCottonDuctFlow link2Duct;
        public SliverCanAgvShuttle link3Agv;
        public SliverCanAgvShuttle link4Agv;
        public SliverCanAgvShuttle link5Agv;
        public OverheadBobbinRailFlow link6Rail;
        public CopTrayConveyor link7Conveyor;
        public CrossHallAgvFleet link8CrossHallAgv;

        [Header("Live Coupling Telemetry (Read-Only at Runtime)")]
        [Range(0f, 1f)] public float[] linkBufferLevels = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };
        public bool[] stationStarved = new bool[9];
        [Range(0f, 1f)] public float[] stationThroughput = { 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f, 1f };

        private readonly IFactoryMachineUnit[] _units = new IFactoryMachineUnit[9];
        private bool _resolved;

        private static readonly string[] StationCodes =
            { "ST-01 抓棉", "ST-02 除杂", "ST-03 梳棉", "ST-04 并条", "ST-05 精梳", "ST-06 粗纱", "ST-07 细纱", "ST-08 络筒", "ST-09 立体库" };

        private static readonly string[] LinkNames =
        {
            "Link1 负压输棉风管",
            "Link2 除杂-梳棉风管",
            "Link3 生条筒 AGV",
            "Link4 熟条筒 AGV",
            "Link5 精梳条筒 AGV",
            "Link6 粗细联高架吊轨",
            "Link7 细络联钉盘输送带",
            "Link8 跨车间筒纱 AGV"
        };

        public float LineHealthRatio
        {
            get
            {
                float sum = 0f;
                for (int i = 0; i < 9; i++) sum += stationThroughput[i];
                return sum / 9f;
            }
        }

        /// <summary>按从零开始的工位索引取得教学主机，未绑定或越界时返回空引用。</summary>
        public IFactoryMachineUnit GetUnit(int stationIndex)
        {
            if (!_resolved) ResolveReferences();
            if (stationIndex < 0 || stationIndex >= 9) return null;
            return _units[stationIndex];
        }

        private void Awake()
        {
            Instance = this;
            ResolveReferences();
        }

        private void Start()
        {
            ResolveReferences();
            SyncBuffersFromLinks();
        }

        public void ResolveReferences()
        {
            if (heroMachineUnits == null || heroMachineUnits.Length != 9)
                heroMachineUnits = new MonoBehaviour[9];

            for (int i = 0; i < 9; i++)
            {
                if (heroMachineUnits[i] is IFactoryMachineUnit u && u.StationIndex == i)
                    _units[i] = u;
            }

            // 仅补齐缺失引用，避免副机覆盖场景指定的主机
            bool anyMissing = false;
            for (int i = 0; i < 9; i++) if (_units[i] == null) { anyMissing = true; break; }
            if (anyMissing)
            {
                foreach (var mb in FindObjectsOfType<MonoBehaviour>(true))
                {
                    if (mb is IFactoryMachineUnit u && u.StationIndex >= 0 && u.StationIndex < 9)
                    {
                        if (_units[u.StationIndex] == null)
                        {
                            _units[u.StationIndex] = u;
                            heroMachineUnits[u.StationIndex] = mb;
                        }
                    }
                }
            }

            // 旧场景缺少引用时按生成器约定的名称寻找链路
            if (link1Duct == null) link1Duct = FindLinkByName<PneumaticCottonDuctFlow>("Link1A_ST01Hero_to_ST02Hero");
            if (link2Duct == null) link2Duct = FindLinkByName<PneumaticCottonDuctFlow>("Link2A_ST02Hero_to_ST03Hero");
            if (link3Agv == null) link3Agv = FindLinkByName<SliverCanAgvShuttle>("Link3_ST03_to_ST04_SliverAGV");
            if (link4Agv == null) link4Agv = FindLinkByName<SliverCanAgvShuttle>("Link4_ST04_to_ST05_SliverAGV");
            if (link5Agv == null) link5Agv = FindLinkByName<SliverCanAgvShuttle>("Link5_ST05_to_ST06_SliverAGV");
            if (link6Rail == null) link6Rail = FindLinkByName<OverheadBobbinRailFlow>("Link6_ST06_to_ST07_OverheadBobbinRail");
            if (link7Conveyor == null) link7Conveyor = FindLinkByName<CopTrayConveyor>("Link7_ST07_to_ST08_CopConveyor");
            if (link8CrossHallAgv == null) link8CrossHallAgv = FindLinkByName<CrossHallAgvFleet>("Link8_ST08_to_ST09_CrossHallAGV");

            _resolved = true;
        }

        private static T FindLinkByName<T>(string goName) where T : Component
        {
            var go = GameObject.Find(goName);
            return go != null ? go.GetComponent<T>() : null;
        }

        /// <summary>日常调度与退出实训共用的设备指令，避免退出时强制开机或复位至一倍速。</summary>
        internal static void ApplyFactoryState(IFactoryMachineUnit unit, SimulationState sim)
        {
            int i = unit.StationIndex;
            unit.IsRunning = sim == null || (sim.isRunning && sim.stationRunning[i]);
            unit.SpeedScale = sim != null ? Mathf.Clamp(sim.simSpeed, 0.25f, 4f) : 1f;
            bool starved = Instance != null && Instance.stationStarved[i];
            SetStationBeacon(unit, !unit.IsRunning ? CardingBeaconState.RedAlarm :
                starved ? CardingBeaconState.AmberWarning : CardingBeaconState.GreenNormal);
        }

        private void Update()
        {
            if (!_resolved) ResolveReferences();

            var sim = SimulationState.Instance;
            int singleStation = sim != null ? sim.Interaction.TrainingStation : -1;

            // 单机实训临时接管目标工位，其他设备继续遵循全厂启停和倍速
            for (int i = 0; i < 9; i++)
            {
                var u = _units[i];
                if (u == null) continue;
                if (i == singleStation) continue;

                ApplyFactoryState(u, sim);
            }

            // 缓冲低于 30% 时报警，回升至 72% 才解除，避免临界值附近反复切换
            SyncBuffersFromLinks();

            for (int k = 0; k < 8; k++)
            {
                int downstreamIdx = k + 1;
                var downUnit = _units[downstreamIdx];
                if (downUnit == null) continue;

                float buf = linkBufferLevels[k];
                // 实训期间由故障工况决定当前设备的灯色
                if (downstreamIdx == singleStation) continue;

                bool downRunning = downUnit.IsRunning;
                if (!stationStarved[downstreamIdx] && buf < 0.30f && downRunning)
                {
                    stationStarved[downstreamIdx] = true;
                    SetStationBeacon(downUnit, CardingBeaconState.AmberWarning);
                    sim?.PushLog("WARN", $"[产线耦合] {StationCodes[k]} 停料，{LinkNames[k]} 缓冲排空 -> {StationCodes[downstreamIdx]} 黄灯待料降速");
                }
                else if (stationStarved[downstreamIdx] && (buf >= 0.72f || !downRunning))
                {
                    stationStarved[downstreamIdx] = false;
                    if (downRunning)
                    {
                        SetStationBeacon(downUnit, CardingBeaconState.GreenNormal);
                        sim?.PushLog("OK", $"[产线耦合] {LinkNames[k]} 恢复供料，{StationCodes[downstreamIdx]} 恢复正常全速");
                    }
                }
            }

            // 按工位记录瞬时相对产出
            for (int i = 0; i < 9; i++)
            {
                stationThroughput[i] = _units[i] != null ? _units[i].OutputDeliveryRate : 0f;
            }
        }

        private void SyncBuffersFromLinks()
        {
            if (linkBufferLevels == null || linkBufferLevels.Length != 8)
                linkBufferLevels = new float[8];

            linkBufferLevels[0] = link1Duct != null ? link1Duct.ductFillFactor : ComputeFallbackBuffer(0);
            linkBufferLevels[1] = link2Duct != null ? link2Duct.ductFillFactor : ComputeFallbackBuffer(1);
            linkBufferLevels[2] = link3Agv != null ? link3Agv.bufferLevel : ComputeFallbackBuffer(2);
            linkBufferLevels[3] = link4Agv != null ? link4Agv.bufferLevel : ComputeFallbackBuffer(3);
            linkBufferLevels[4] = link5Agv != null ? link5Agv.bufferLevel : ComputeFallbackBuffer(4);
            linkBufferLevels[5] = link6Rail != null ? link6Rail.lineFillLevel : ComputeFallbackBuffer(5);
            linkBufferLevels[6] = link7Conveyor != null ? link7Conveyor.beltFillLevel : ComputeFallbackBuffer(6);
            linkBufferLevels[7] = link8CrossHallAgv != null ? link8CrossHallAgv.fleetFlowFactor : ComputeFallbackBuffer(7);
        }

        private float ComputeFallbackBuffer(int linkIndex)
        {
            var up = _units[linkIndex];
            return (up != null && up.OutputDeliveryRate > 0.05f) ? 1f : 0f;
        }

        private static void SetStationBeacon(IFactoryMachineUnit unit, CardingBeaconState state)
        {
            if (unit is FactoryMachineUnitBase b)
            {
                b.beaconState = state;
                b.UpdateBeaconVisuals();
            }
            else if (unit is ST03_CardingUnitAdapter st03 && st03.materialFlowAnimator != null)
            {
                st03.materialFlowAnimator.beaconState = state;
                st03.materialFlowAnimator.ApplyAllImmediate(st03.materialFlowAnimator.canFillProgress, 0.45f);
            }
        }

        /// <summary>固定上游停机与缓冲余量，用于课堂演示和可重复的联动测试。</summary>
        public void ApplyCouplingDemoState(int stoppedIdx, float drainedBuffer = 0.08f)
        {
            ResolveReferences();
            if (stoppedIdx < 0 || stoppedIdx >= 8) return;

            var up = _units[stoppedIdx];
            var down = _units[stoppedIdx + 1];
            if (up != null)
            {
                up.IsRunning = false;
                SetStationBeacon(up, CardingBeaconState.RedAlarm);
            }

            SetLinkBufferImmediate(stoppedIdx, drainedBuffer);
            linkBufferLevels[stoppedIdx] = drainedBuffer;

            if (down != null)
            {
                down.IsRunning = true;
                down.UpstreamFeedFactor = Mathf.Lerp(0.18f, 1f, drainedBuffer);
                stationStarved[stoppedIdx + 1] = true;
                SetStationBeacon(down, CardingBeaconState.AmberWarning);
            }

            var sim = SimulationState.Instance;
            if (sim != null)
            {
                sim.stationRunning[stoppedIdx] = false;
                sim.PushLog("WARN", $"[产线耦合] {StationCodes[stoppedIdx]} 停机停料，{LinkNames[stoppedIdx]} 缓冲仅余 {Mathf.RoundToInt(drainedBuffer * 100f)}% -> {StationCodes[stoppedIdx + 1]} 黄灯待料降速");
            }
        }

        public void RestoreAllNominal()
        {
            ResolveReferences();
            for (int i = 0; i < 9; i++)
            {
                stationStarved[i] = false;
                var u = _units[i];
                if (u != null)
                {
                    u.IsRunning = true;
                    u.SpeedScale = 1f;
                    u.UpstreamFeedFactor = 1f;
                    u.ClearAllFaultVisuals();
                    SetStationBeacon(u, CardingBeaconState.GreenNormal);
                }
                if (SimulationState.Instance != null)
                    SimulationState.Instance.stationRunning[i] = true;
            }
            for (int k = 0; k < 8; k++)
            {
                SetLinkBufferImmediate(k, 1.0f);
                linkBufferLevels[k] = 1.0f;
            }
        }

        private void SetLinkBufferImmediate(int linkIdx, float level)
        {
            float clamped = Mathf.Clamp01(level);
            switch (linkIdx)
            {
                case 0: if (link1Duct != null) link1Duct.SetFillImmediate(clamped, 0.25f); break;
                case 1: if (link2Duct != null) link2Duct.SetFillImmediate(clamped, 0.25f); break;
                case 2: if (link3Agv != null) { link3Agv.bufferLevel = clamped; link3Agv.ApplyImmediate(0.14f); } break;
                case 3: if (link4Agv != null) { link4Agv.bufferLevel = clamped; link4Agv.ApplyImmediate(0.18f); } break;
                case 4: if (link5Agv != null) { link5Agv.bufferLevel = clamped; link5Agv.ApplyImmediate(0.22f); } break;
                case 5: if (link6Rail != null) { link6Rail.lineFillLevel = clamped; link6Rail.ApplyImmediate(0.08f); } break;
                case 6: if (link7Conveyor != null) { link7Conveyor.beltFillLevel = clamped; link7Conveyor.ApplyImmediate(0.12f); } break;
                case 7: if (link8CrossHallAgv != null) { link8CrossHallAgv.fleetFlowFactor = clamped; link8CrossHallAgv.ApplyImmediate(0.10f); } break;
            }
        }
    }
}
