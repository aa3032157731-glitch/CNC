using CNC.DigitalTwin;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>调度并条、精梳与粗纱之间的条筒 AGV。满筒后取货，抵达下游后再补料。</summary>
    public class SliverCanAgvShuttle : MonoBehaviour
    {
        public enum AgvState
        {
            WaitingAtPickup,
            LoadingFromMachine,
            OutboundFull,
            UnloadingToMachine,
            ReturningEmpty,
            StandbyQueue
        }

        [Header("Split Outbound (Pickup -> Dropoff) & Return (Dropoff -> Pickup) Waypoints")]
        public Vector3[] outboundWaypoints;
        public Vector3[] returnWaypoints;
        [Tooltip("Legacy combined loop kept for backward compatibility & path queries")]
        public Vector3[] loopWaypoints;

        [Header("Exact Machine Transfer World Anchors (Roller Bridge Endpoints)")]
        public Vector3 upstreamMachinePortPos;
        public Vector3 downstreamMachinePortPos;

        [Header("AGV Fleet & Dynamic Payloads")]
        public Transform[] agvVehicles;
        public GameObject[] agvLoadedPayloads;
        public Transform transferCanVisual;

        [Header("Upstream / Downstream Process Coupling")]
        public MonoBehaviour upstreamUnitComponent;
        public MonoBehaviour downstreamUnitComponent;

        [Header("Kinematics & Timing")]
        public float speedMetersPerSec = 5.4f;
        public float transferDurationSec = 1.45f;
        [Range(0f, 1f)] public float bufferLevel = 1.0f;

        private IFactoryMachineUnit _upstreamUnit;
        private IFactoryMachineUnit _downstreamUnit;
        private IMaterialBatchProducer _producer;
        private IMaterialBatchConsumer _consumer;

        private AgvState[] _states;
        private float[] _progress; // 当前路径或交接动作的归一化进度
        private float[] _outCum;
        private float _outLen = 1f;
        private float[] _retCum;
        private float _retLen = 1f;
        private float _timeSinceLastDelivery;
        private bool _ready;

        private void Awake()
        {
            ResolveUnits();
            CachePaths();
            InitFleetStates();
        }

        private void ResolveUnits()
        {
            _upstreamUnit = upstreamUnitComponent as IFactoryMachineUnit;
            _downstreamUnit = downstreamUnitComponent as IFactoryMachineUnit;
            _producer = upstreamUnitComponent as IMaterialBatchProducer;
            _consumer = downstreamUnitComponent as IMaterialBatchConsumer;
        }

        public void CachePaths()
        {
            if ((outboundWaypoints == null || outboundWaypoints.Length < 2) && loopWaypoints != null && loopWaypoints.Length >= 4)
            {
                int half = loopWaypoints.Length / 2;
                outboundWaypoints = new Vector3[half + 1];
                for (int i = 0; i <= half; i++) outboundWaypoints[i] = loopWaypoints[i];
                int retN = loopWaypoints.Length - half + 1;
                returnWaypoints = new Vector3[retN];
                for (int i = 0; i < retN - 1; i++) returnWaypoints[i] = loopWaypoints[half + i];
                returnWaypoints[retN - 1] = loopWaypoints[0];
            }

            if (outboundWaypoints == null || outboundWaypoints.Length < 2 || returnWaypoints == null || returnWaypoints.Length < 2)
            {
                _ready = false;
                return;
            }

            _outLen = BuildCumLengths(outboundWaypoints, out _outCum);
            _retLen = BuildCumLengths(returnWaypoints, out _retCum);
            _ready = true;
        }

        private static float BuildCumLengths(Vector3[] pts, out float[] cum)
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

        private void InitFleetStates()
        {
            int n = agvVehicles != null ? agvVehicles.Length : 0;
            _states = new AgvState[n];
            _progress = new float[n];
            for (int i = 0; i < n; i++)
            {
                if (i == 0)
                {
                    // 首车空载停在上游交接处等待满筒
                    _states[i] = AgvState.WaitingAtPickup;
                    _progress[i] = 0f;
                }
                else
                {
                    // 后车在回程直道等待，保留车距
                    _states[i] = AgvState.StandbyQueue;
                    _progress[i] = Mathf.Clamp(0.68f - (i - 1) * 0.14f, 0.25f, 0.72f);
                }
            }
        }

        public void ApplyImmediate(float initialPhase = 0.0f)
        {
            ResolveUnits();
            CachePaths();
            InitFleetStates();
            if (transferCanVisual != null) transferCanVisual.gameObject.SetActive(false);
            ApplyAllVehicleTransforms(true);
        }

        /// <summary>固定车辆所处阶段与进度，供特写和分阶段验证使用。</summary>
        public void SetDemoStateImmediate(int mode, float subPhase = 0.5f)
        {
            ResolveUnits();
            CachePaths();
            InitFleetStates();
            if (agvVehicles == null || agvVehicles.Length == 0 || !_ready) return;

            if (mode == 0)
            {
                _states[0] = AgvState.WaitingAtPickup;
                _progress[0] = 0f;
            }
            else if (mode == 1)
            {
                _states[0] = AgvState.LoadingFromMachine;
                _progress[0] = Mathf.Clamp01(subPhase);
            }
            else if (mode == 2)
            {
                _states[0] = AgvState.OutboundFull;
                _progress[0] = Mathf.Clamp01(subPhase);
            }
            else
            {
                _states[0] = AgvState.UnloadingToMachine;
                _progress[0] = Mathf.Clamp01(subPhase);
            }

            ApplyAllVehicleTransforms(true);
        }

        private void Update()
        {
            if (!_ready) { CachePaths(); InitFleetStates(); }
            if (!_ready || agvVehicles == null || agvVehicles.Length == 0) return;
            if (_upstreamUnit == null && upstreamUnitComponent != null) ResolveUnits();
            if (_states == null || _states.Length != agvVehicles.Length) InitFleetStates();

            var sim = SimulationState.Instance;
            if (sim != null && !sim.isRunning) return;
            float simSpeed = sim != null ? Mathf.Clamp(sim.simSpeed, 0.25f, 4f) : 1f;
            float dt = Time.deltaTime * simSpeed;

            // 按上游运行状态更新缓冲
            float upRate = _upstreamUnit != null ? _upstreamUnit.OutputDeliveryRate : 1f;
            if (upRate > 0.05f)
            {
                _timeSinceLastDelivery = 0f;
                bufferLevel = Mathf.MoveTowards(bufferLevel, 1f, dt * 0.35f);
            }
            else
            {
                _timeSinceLastDelivery += dt;
                bufferLevel = Mathf.MoveTowards(bufferLevel, 0f, dt * 0.18f);
            }
            if (_downstreamUnit != null)
                _downstreamUnit.UpstreamFeedFactor = Mathf.Lerp(0.18f, 1.0f, bufferLevel);

            bool anyAtPickup = false;
            for (int i = 0; i < agvVehicles.Length; i++)
                if (_states[i] == AgvState.WaitingAtPickup || _states[i] == AgvState.LoadingFromMachine)
                    anyAtPickup = true;

            for (int i = 0; i < agvVehicles.Length; i++)
            {
                switch (_states[i])
                {
                    case AgvState.WaitingAtPickup:
                        // 等待上游条筒装满后再开始装车
                        bool fullReady = _producer != null
                            ? _producer.IsBatchReadyForPickup
                            : (upRate > 0.05f && _progress[i] >= 1f);
                        if (_producer == null) _progress[i] += dt * 0.12f;

                        if (fullReady)
                        {
                            _states[i] = AgvState.LoadingFromMachine;
                            _progress[i] = 0f;
                        }
                        break;

                    case AgvState.LoadingFromMachine:
                        _progress[i] += dt / Mathf.Max(0.3f, transferDurationSec);
                        if (_progress[i] >= 1f)
                        {
                            // 取货完成后通知上游换空筒，车辆开始运输
                            _producer?.NotifyBatchPickedUp();
                            _states[i] = AgvState.OutboundFull;
                            _progress[i] = 0f;
                        }
                        break;

                    case AgvState.OutboundFull:
                        _progress[i] += (speedMetersPerSec * dt) / _outLen;
                        if (_progress[i] >= 1f)
                        {
                            _states[i] = AgvState.UnloadingToMachine;
                            _progress[i] = 0f;
                        }
                        break;

                    case AgvState.UnloadingToMachine:
                        _progress[i] += dt / Mathf.Max(0.3f, transferDurationSec);
                        if (_progress[i] >= 1f)
                        {
                            // 卸货完成才增加下游原料余量
                            _consumer?.ReceiveReplenishedBatch();
                            _states[i] = AgvState.ReturningEmpty;
                            _progress[i] = 0f;
                        }
                        break;

                    case AgvState.ReturningEmpty:
                        float maxU = anyAtPickup ? 0.68f : 1.0f;
                        _progress[i] += (speedMetersPerSec * 1.15f * dt) / _retLen;
                        if (_progress[i] >= maxU)
                        {
                            _progress[i] = maxU;
                            if (!anyAtPickup && maxU >= 0.99f)
                            {
                                _states[i] = AgvState.WaitingAtPickup;
                                _progress[i] = 0f;
                                anyAtPickup = true;
                            }
                            else
                            {
                                _states[i] = AgvState.StandbyQueue;
                            }
                        }
                        break;

                    case AgvState.StandbyQueue:
                        if (!anyAtPickup)
                        {
                            _states[i] = AgvState.ReturningEmpty;
                            anyAtPickup = true; // 前进时预留取货位
                        }
                        break;
                }
            }

            ApplyAllVehicleTransforms(false);
        }

        private void ApplyAllVehicleTransforms(bool snapRot)
        {
            if (!_ready || agvVehicles == null) return;

            bool transferVisible = false;
            Vector3 transferPos = Vector3.zero;

            for (int i = 0; i < agvVehicles.Length; i++)
            {
                var v = agvVehicles[i];
                if (v == null) continue;

                Vector3 pos;
                Vector3 tan;
                bool showFullPayload = false;

                switch (_states[i])
                {
                    case AgvState.WaitingAtPickup:
                        pos = outboundWaypoints[0];
                        tan = (outboundWaypoints[1] - outboundWaypoints[0]).normalized;
                        showFullPayload = false;
                        break;

                    case AgvState.LoadingFromMachine:
                        pos = outboundWaypoints[0];
                        tan = (outboundWaypoints[1] - outboundWaypoints[0]).normalized;
                        showFullPayload = _progress[i] > 0.94f;
                        if (!transferVisible)
                        {
                            transferVisible = true;
                            Vector3 src = upstreamMachinePortPos.sqrMagnitude > 0.1f
                                ? upstreamMachinePortPos
                                : (_producer != null ? _producer.GetOutputTransferWorldPos() : pos);
                            Vector3 dst = pos + new Vector3(0f, 0.78f, 0f);
                            src.y = pos.y + 0.30f;
                            float k = SmoothStep01(_progress[i]);
                            transferPos = Vector3.Lerp(src, dst, k);
                        }
                        break;

                    case AgvState.OutboundFull:
                        pos = EvalPolyline(outboundWaypoints, _outCum, _outLen, _progress[i], out tan);
                        showFullPayload = true;
                        break;

                    case AgvState.UnloadingToMachine:
                        pos = outboundWaypoints[outboundWaypoints.Length - 1];
                        tan = (outboundWaypoints[outboundWaypoints.Length - 1] - outboundWaypoints[outboundWaypoints.Length - 2]).normalized;
                        showFullPayload = _progress[i] < 0.06f;
                        if (!transferVisible)
                        {
                            transferVisible = true;
                            Vector3 src = pos + new Vector3(0f, 0.78f, 0f);
                            Vector3 dst = downstreamMachinePortPos.sqrMagnitude > 0.1f
                                ? downstreamMachinePortPos
                                : (_consumer != null ? _consumer.GetInputTransferWorldPos() : pos);
                            dst.y = pos.y + 0.30f;
                            float k = SmoothStep01(_progress[i]);
                            transferPos = Vector3.Lerp(src, dst, k);
                        }
                        break;

                    case AgvState.ReturningEmpty:
                    case AgvState.StandbyQueue:
                    default:
                        pos = EvalPolyline(returnWaypoints, _retCum, _retLen, _progress[i], out tan);
                        showFullPayload = false;
                        break;
                }

                v.position = pos;
                if (tan.sqrMagnitude > 0.0001f)
                {
                    Quaternion targetRot = Quaternion.LookRotation(tan, Vector3.up);
                    v.rotation = snapRot ? targetRot : Quaternion.Slerp(v.rotation, targetRot, Time.deltaTime * 9f);
                }

                if (agvLoadedPayloads != null && i < agvLoadedPayloads.Length && agvLoadedPayloads[i] != null)
                    agvLoadedPayloads[i].SetActive(showFullPayload);
            }

            if (transferCanVisual != null)
            {
                transferCanVisual.gameObject.SetActive(transferVisible);
                if (transferVisible)
                    transferCanVisual.position = transferPos;
            }
        }

        private static float SmoothStep01(float t)
        {
            t = Mathf.Clamp01(t);
            return t * t * (3f - 2f * t);
        }

        private static Vector3 EvalPolyline(Vector3[] pts, float[] cum, float totalLen, float u01, out Vector3 tangent)
        {
            tangent = Vector3.forward;
            if (pts == null || pts.Length < 2) return Vector3.zero;
            float d = Mathf.Clamp01(u01) * totalLen;
            for (int i = 1; i < pts.Length; i++)
            {
                if (d <= cum[i] || i == pts.Length - 1)
                {
                    float seg = Mathf.Max(0.0001f, cum[i] - cum[i - 1]);
                    float t = Mathf.Clamp01((d - cum[i - 1]) / seg);
                    tangent = (pts[i] - pts[i - 1]).normalized;
                    return Vector3.Lerp(pts[i - 1], pts[i], t);
                }
            }
            return pts[pts.Length - 1];
        }

        public Vector3 EvaluateLoopPoint(float u01, out Vector3 tangent)
        {
            if (!_ready) CachePaths();
            if (!_ready) { tangent = Vector3.forward; return transform.position; }
            float u = Mathf.Repeat(u01, 1f);
            if (u < 0.5f)
                return EvalPolyline(outboundWaypoints, _outCum, _outLen, u * 2f, out tangent);
            return EvalPolyline(returnWaypoints, _retCum, _retLen, (u - 0.5f) * 2f, out tangent);
        }
    }
}
