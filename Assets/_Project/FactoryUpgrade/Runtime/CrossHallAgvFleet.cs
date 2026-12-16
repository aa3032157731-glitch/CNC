using CNC.DigitalTwin;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>调度从络筒机经连廊到仓储车间的 AGV，按取货与卸货事件衔接两个工位。</summary>
    public class CrossHallAgvFleet : MonoBehaviour
    {
        public enum FleetState
        {
            WaitingAtST08,
            LoadingCones,
            ClimbingToHall2Full,
            UnloadingAtST09,
            ReturningToHall1Empty,
            StandbyQueue
        }

        [Header("Split Outbound (ST-08 -> Bridge -> ST-09) & Return (ST-09 -> Bridge -> ST-08) Waypoints")]
        public Vector3[] outboundWaypoints;
        public Vector3[] returnWaypoints;
        public Vector3[] loopWaypoints;

        [Header("Cross-Hall AGV Fleet & Dynamic Cone Basket Payloads")]
        public Transform[] agvVehicles;
        public GameObject[] agvLoadedCones;

        [Header("Upstream / Downstream Coupling")]
        public MonoBehaviour upstreamUnitComponent;
        public MonoBehaviour downstreamUnitComponent;

        [Header("Kinematics")]
        public float cruiseSpeedMetersPerSec = 7.4f;
        public float dockTransferSeconds = 1.4f;
        [Range(0f, 1f)] public float fleetFlowFactor = 1.0f;

        private IFactoryMachineUnit _upstream;
        private IFactoryMachineUnit _downstream;
        private IMaterialBatchProducer _producer;
        private IMaterialBatchConsumer _consumer;
        private ST09AgvUnloader _loader;

        private FleetState[] _states;
        private float[] _progress;
        private float[] _outCum;
        private float _outLen = 1f;
        private float[] _retCum;
        private float _retLen = 1f;
        private float _outCross, _retCross;
        private bool _ready;

        private void Awake()
        {
            ResolveUnits();
            CachePath();
            InitFleet();
            if (!_ready || _states.Length == 0) return;
            if (downstreamUnitComponent is ST09_VisionWarehouseAnimator station)
            {
                // 旧场景的合并载荷仅供编辑器预览，运行时由独立筒纱接管。
                if (agvLoadedCones != null)
                    foreach (var preview in agvLoadedCones)
                        if (preview) preview.SetActive(false);
                _loader = new ST09AgvUnloader(station, agvVehicles, outboundWaypoints[0],
                    Quaternion.LookRotation(outboundWaypoints[1] - outboundWaypoints[0]), transform);
                for (int i = 0; i < _states.Length; ++i)
                    if (_states[i] == FleetState.ClimbingToHall2Full) _loader.Load(i, true);
            }
            UpdateVehicles(true);
        }

        private void ResolveUnits()
        {
            _upstream = upstreamUnitComponent as IFactoryMachineUnit;
            _downstream = downstreamUnitComponent as IFactoryMachineUnit;
            _producer = upstreamUnitComponent as IMaterialBatchProducer;
            _consumer = downstreamUnitComponent as IMaterialBatchConsumer;
        }

        public void CachePath()
        {
            if ((outboundWaypoints == null || outboundWaypoints.Length < 2) && loopWaypoints != null && loopWaypoints.Length >= 6)
            {
                int half = loopWaypoints.Length / 2;
                outboundWaypoints = new Vector3[half];
                for (int i = 0; i < half; i++) outboundWaypoints[i] = loopWaypoints[i];
                int retN = loopWaypoints.Length - half + 2;
                returnWaypoints = new Vector3[retN];
                returnWaypoints[0] = loopWaypoints[half - 1];
                for (int i = 0; i < loopWaypoints.Length - half; i++)
                    returnWaypoints[i + 1] = loopWaypoints[half + i];
                returnWaypoints[retN - 1] = loopWaypoints[0];
            }

            if (outboundWaypoints == null || outboundWaypoints.Length < 2 || returnWaypoints == null || returnWaypoints.Length < 2)
            {
                _ready = false;
                return;
            }
            // 车头和转向半径都留在带端之外，空车向东退出，无需倒穿输送线。
            if (downstreamUnitComponent is ST09_VisionWarehouseAnimator station)
            {
                Vector3 dock = station.transform.TransformPoint(ST09AgvUnloader.TruckDock);
                outboundWaypoints[outboundWaypoints.Length - 1] = returnWaypoints[0] = dock;
                if (returnWaypoints.Length > 2) returnWaypoints[1].z = dock.z;
            }
            _outLen = BuildCum(outboundWaypoints, out _outCum);
            _retLen = BuildCum(returnWaypoints, out _retCum);
            LocateCrossing();
            _ready = true;
        }

        // 两条车道只在主车间有一处平交。端点处的共用装卸位由排队逻辑单独处理。
        private void LocateCrossing()
        {
            _outCross = _retCross = -1;
            for (int i = 1; i < outboundWaypoints.Length; ++i)
            for (int j = 1; j < returnWaypoints.Length; ++j)
            {
                Vector3 a = outboundWaypoints[i] - outboundWaypoints[i - 1];
                Vector3 b = returnWaypoints[j] - returnWaypoints[j - 1];
                Vector3 gap = returnWaypoints[j - 1] - outboundWaypoints[i - 1];
                float det = Vector3.Cross(a, b).y;
                if (Mathf.Abs(det) < .0001f) continue;
                float u = Vector3.Cross(gap, b).y / det;
                float v = Vector3.Cross(gap, a).y / det;
                if (u <= 0 || u >= 1 || v <= 0 || v >= 1) continue;
                _outCross = _outCum[i - 1] + a.magnitude * u;
                _retCross = _retCum[j - 1] + b.magnitude * v;
                return;
            }
        }

        private static float BuildCum(Vector3[] pts, out float[] cum)
        {
            cum = new float[pts.Length];
            float acc = 0f;
            for (int i = 1; i < pts.Length; i++)
            {
                acc += Vector3.Distance(pts[i - 1], pts[i]);
                cum[i] = acc;
            }
            return Mathf.Max(0.1f, acc);
        }

        private void InitFleet()
        {
            int n = agvVehicles != null ? agvVehicles.Length : 0;
            _states = new FleetState[n];
            _progress = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i == 0) { _states[i] = FleetState.WaitingAtST08; _progress[i] = 0f; }
                else if (i == 1) { _states[i] = FleetState.ClimbingToHall2Full; _progress[i] = 0.68f; } // 沿连廊坡道进入第二车间
                else if (i == 2) { _states[i] = FleetState.ReturningToHall1Empty; _progress[i] = 0.34f; } // 沿回程车道驶离 007 号泊位
                else { _states[i] = FleetState.StandbyQueue; _progress[i] = Mathf.Clamp(0.88f - (i - 3) * 0.12f, 0.3f, 0.88f); }
            }
        }

        public void ApplyImmediate(float phase = 0.08f)
        {
            // 播放中调试缓冲值时保留已在途的车辆及其载荷。
            if (_loader != null) return;
            ResolveUnits();
            CachePath();
            InitFleet();
            UpdateVehicles(true);
        }

        private void Update()
        {
            if (!_ready) { CachePath(); InitFleet(); }
            if (!_ready || agvVehicles == null || agvVehicles.Length == 0) return;
            if (_upstream == null && upstreamUnitComponent != null) ResolveUnits();
            if (_states == null || _states.Length != agvVehicles.Length) InitFleet();

            var sim = SimulationState.Instance;
            if (sim != null && !sim.isRunning) return;
            float simSpeed = sim != null ? Mathf.Clamp(sim.simSpeed, 0.25f, 4f) : 1f;
            float dt = Time.deltaTime * simSpeed;

            float upRate = _upstream != null ? _upstream.OutputDeliveryRate : 1f;
            fleetFlowFactor = Mathf.MoveTowards(fleetFlowFactor, upRate > 0.05f ? 1f : 0f, dt * 0.20f);
            if (_downstream != null)
                _downstream.UpstreamFeedFactor = Mathf.Lerp(0.20f, 1.0f, fleetFlowFactor);

            for (int i = 0; i < agvVehicles.Length; i++)
            {
                switch (_states[i])
                {
                    case FleetState.WaitingAtST08:
                        bool ready = _producer != null ? _producer.IsBatchReadyForPickup : (upRate > 0.05f && _progress[i] >= 1f);
                        if (_producer == null) _progress[i] += dt * 0.14f;
                        if (ready && Aligned(i, outboundWaypoints[1] - outboundWaypoints[0]))
                        {
                            _loader?.Load(i, false);
                            _states[i] = FleetState.LoadingCones;
                            _progress[i] = 0f;
                        }
                        break;

                    case FleetState.LoadingCones:
                        if (_upstream != null && !_upstream.IsRunning) break;
                        _progress[i] += dt / Mathf.Max(_loader != null ? 2.3f : .3f, dockTransferSeconds);
                        _loader?.PositionLoader(i, _progress[i]);
                        if (_progress[i] >= 1f)
                        {
                            _producer?.NotifyBatchPickedUp();
                            _states[i] = FleetState.ClimbingToHall2Full;
                            _progress[i] = 0f;
                        }
                        break;

                    case FleetState.ClimbingToHall2Full:
                        if (Drive(i, true, dt))
                        {
                            _states[i] = FleetState.UnloadingAtST09;
                            _progress[i] = 0f;
                        }
                        break;

                    case FleetState.UnloadingAtST09:
                        int end = outboundWaypoints.Length - 1;
                        if (!Aligned(i, outboundWaypoints[end] - outboundWaypoints[end - 1])) break;
                        if (_loader != null)
                        {
                            if (!_loader.Unload(i, dt)) break;
                        }
                        else
                        {
                            _progress[i] += dt / Mathf.Max(.3f, dockTransferSeconds);
                            if (_progress[i] < 1f) break;
                            _consumer?.ReceiveReplenishedBatch();
                        }
                        _states[i] = FleetState.ReturningToHall1Empty;
                        _progress[i] = 0f;
                        break;

                    case FleetState.ReturningToHall1Empty:
                    case FleetState.StandbyQueue:
                        _states[i] = FleetState.ReturningToHall1Empty;
                        if (Drive(i, false, dt))
                        {
                            _states[i] = FleetState.WaitingAtST08;
                            _progress[i] = 0f;
                        }
                        break;
                }
            }

            UpdateVehicles(false, dt);
        }

        private bool Aligned(int index, Vector3 direction) =>
            Vector3.Dot(agvVehicles[index].forward, direction.normalized) > .99999f;

        // 纵向间距大于两车包围圆之和的 sqrt(2) 倍，折线直角处同样留有间隙。
        // 卸料受阻时后车沿路径逐级停车，不能共同挤到同一个等候点。
        private bool Drive(int index, bool outbound, float dt)
        {
            const float gap = 10f;
            float length = outbound ? _outLen : _retLen;
            float crossing = outbound ? _outCross : _retCross;
            float limit = length;
            for (int j = 0; j < _states.Length; ++j)
            {
                if (j == index) continue;
                var state = _states[j];
                bool onOutbound = state == FleetState.ClimbingToHall2Full;
                bool onReturn = state == FleetState.ReturningToHall1Empty || state == FleetState.StandbyQueue;
                if (outbound ? onOutbound : onReturn)
                {
                    if (_progress[j] > _progress[index])
                        limit = Mathf.Min(limit, _progress[j] * length - gap);
                }
                else if (outbound
                    ? state == FleetState.UnloadingAtST09 || (onReturn && _progress[j] * _retLen < gap)
                    : state == FleetState.WaitingAtST08 || state == FleetState.LoadingCones ||
                      (onOutbound && _progress[j] * _outLen < gap))
                    limit = Mathf.Min(limit, length - gap);
                // 已进入交叉口的车辆优先，另一侧等到整个车身离开再放行。
                if (_progress[index] * length < crossing - 6.5f && (outbound ? onReturn : onOutbound))
                {
                    float away = _progress[j] * (outbound ? _retLen : _outLen) - (outbound ? _retCross : _outCross);
                    if (Mathf.Abs(away) <= 6.5f) limit = Mathf.Min(limit, crossing - 6.7f);
                }
            }
            float advance = cruiseSpeedMetersPerSec * (outbound ? 1f : 1.1f) * dt;
            _progress[index] = Mathf.Max(_progress[index], Mathf.Min(limit / length, _progress[index] + advance / length));
            return _progress[index] >= 1f;
        }

        private void UpdateVehicles(bool snap, float dt = 0f)
        {
            if (agvVehicles == null || !_ready) return;
            for (int i = 0; i < agvVehicles.Length; i++)
            {
                var v = agvVehicles[i];
                if (v == null) continue;
                Vector3 pos, tan;
                bool full = false;

                switch (_states[i])
                {
                    case FleetState.WaitingAtST08:
                        pos = outboundWaypoints[0];
                        tan = (outboundWaypoints[1] - outboundWaypoints[0]).normalized;
                        full = false;
                        break;
                    case FleetState.LoadingCones:
                        pos = outboundWaypoints[0];
                        tan = (outboundWaypoints[1] - outboundWaypoints[0]).normalized;
                        full = _progress[i] > 0.5f;
                        break;
                    case FleetState.ClimbingToHall2Full:
                        pos = EvalPoly(outboundWaypoints, _outCum, _outLen, _progress[i], out tan);
                        full = true;
                        break;
                    case FleetState.UnloadingAtST09:
                        pos = outboundWaypoints[outboundWaypoints.Length - 1];
                        tan = (outboundWaypoints[outboundWaypoints.Length - 1] - outboundWaypoints[outboundWaypoints.Length - 2]).normalized;
                        full = true;
                        break;
                    default:
                        pos = EvalPoly(returnWaypoints, _retCum, _retLen, _progress[i], out tan);
                        full = false;
                        break;
                }

                v.position = pos;
                if (tan.sqrMagnitude > 0.0001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(tan.normalized, Vector3.up);
                    v.rotation = snap ? targetRot : Quaternion.RotateTowards(v.rotation, targetRot, dt * 165f);
                }
                if (_loader == null && agvLoadedCones != null && i < agvLoadedCones.Length && agvLoadedCones[i] != null)
                    agvLoadedCones[i].SetActive(full);
            }
        }

        private static Vector3 EvalPoly(Vector3[] pts, float[] cum, float total, float u01, out Vector3 tan)
        {
            tan = Vector3.forward;
            float d = Mathf.Clamp01(u01) * total;
            for (int i = 1; i < pts.Length; i++)
            {
                if (d <= cum[i] || i == pts.Length - 1)
                {
                    float seg = Mathf.Max(0.0001f, cum[i] - cum[i - 1]);
                    float t = Mathf.Clamp01((d - cum[i - 1]) / seg);
                    tan = (pts[i] - pts[i - 1]).normalized;
                    return Vector3.Lerp(pts[i - 1], pts[i], t);
                }
            }
            return pts[pts.Length - 1];
        }

        public Vector3 EvaluateLoopPoint(float u01, out Vector3 tangent)
        {
            if (!_ready) CachePath();
            if (!_ready) { tangent = Vector3.forward; return transform.position; }
            float u = Mathf.Repeat(u01, 1f);
            if (u < 0.5f) return EvalPoly(outboundWaypoints, _outCum, _outLen, u * 2f, out tangent);
            return EvalPoly(returnWaypoints, _retCum, _retLen, (u - 0.5f) * 2f, out tangent);
        }
    }
}
