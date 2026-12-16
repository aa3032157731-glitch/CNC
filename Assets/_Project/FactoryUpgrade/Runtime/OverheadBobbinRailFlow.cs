using CNC.DigitalTwin;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>驱动粗细联高架吊轨，用吊轨上的物料余量调节细纱机供料。</summary>
    public class OverheadBobbinRailFlow : MonoBehaviour
    {
        [Header("Closed Overhead Monorail Loop Waypoints (World Space)")]
        public Vector3[] railWaypoints;

        [Header("Suspended Roving Bobbin Carrier Hangers")]
        public Transform[] bobbinCarriers;

        [Header("Upstream / Downstream Coupling")]
        public MonoBehaviour upstreamUnitComponent;
        public MonoBehaviour downstreamUnitComponent;

        [Header("Motion Parameters")]
        public float chainSpeedMetersPerSec = 3.2f;
        [Range(0f, 1f)] public float lineFillLevel = 1.0f;

        private IFactoryMachineUnit _upstream;
        private IFactoryMachineUnit _downstream;
        private float[] _cumLen;
        private float _totalLen;
        private float _phase;
        private bool _ready;

        private void Awake()
        {
            ResolveUnits();
            CachePath();
        }

        private void ResolveUnits()
        {
            _upstream = upstreamUnitComponent as IFactoryMachineUnit;
            _downstream = downstreamUnitComponent as IFactoryMachineUnit;
        }

        public void CachePath()
        {
            if (railWaypoints == null || railWaypoints.Length < 2)
            {
                _ready = false;
                return;
            }
            int n = railWaypoints.Length;
            _cumLen = new float[n + 1];
            _cumLen[0] = 0f;
            float acc = 0f;
            for (int i = 0; i < n; i++)
            {
                acc += Vector3.Distance(railWaypoints[i], railWaypoints[(i + 1) % n]);
                _cumLen[i + 1] = acc;
            }
            _totalLen = Mathf.Max(0.1f, acc);
            _ready = true;
        }

        public void ApplyImmediate(float phase = 0.08f)
        {
            ResolveUnits();
            CachePath();
            _phase = phase;
            UpdateCarriers();
        }

        private void Update()
        {
            if (!_ready) CachePath();
            if (!_ready) return;
            if (_upstream == null && upstreamUnitComponent != null) ResolveUnits();

            var sim = SimulationState.Instance;
            if (sim != null && !sim.isRunning) return;
            float simSpeed = sim != null ? Mathf.Clamp(sim.simSpeed, 0.25f, 4f) : 1f;

            float upRate = _upstream != null ? _upstream.OutputDeliveryRate : 1f;
            lineFillLevel = Mathf.MoveTowards(lineFillLevel, upRate > 0.05f ? 1f : 0f, Time.deltaTime * 0.22f * simSpeed);
            if (_downstream != null)
                _downstream.UpstreamFeedFactor = Mathf.Lerp(0.20f, 1.0f, lineFillLevel);

            float speed = chainSpeedMetersPerSec * simSpeed * Mathf.Lerp(0.12f, 1.0f, Mathf.Max(upRate, lineFillLevel));
            _phase = (_phase + (speed / _totalLen) * Time.deltaTime) % 1f;
            UpdateCarriers();
        }

        private void UpdateCarriers()
        {
            if (bobbinCarriers == null || !_ready) return;
            int n = bobbinCarriers.Length;
            for (int i = 0; i < n; i++)
            {
                var c = bobbinCarriers[i];
                if (c == null) continue;
                float u = (_phase + i / (float)n) % 1f;
                Vector3 pos = EvaluateLoopPoint(u, out Vector3 tangent);
                c.position = pos;
                if (tangent.sqrMagnitude > 0.0001f)
                    c.rotation = Quaternion.LookRotation(tangent, Vector3.up);
            }
        }

        public Vector3 EvaluateLoopPoint(float u01, out Vector3 tangent)
        {
            tangent = Vector3.left;
            if (!_ready) CachePath();
            if (!_ready || railWaypoints == null || railWaypoints.Length < 2) return transform.position;

            float d = Mathf.Repeat(u01, 1f) * _totalLen;
            int n = railWaypoints.Length;
            for (int i = 0; i < n; i++)
            {
                if (d <= _cumLen[i + 1] || i == n - 1)
                {
                    float segLen = Mathf.Max(0.001f, _cumLen[i + 1] - _cumLen[i]);
                    float t = Mathf.Clamp01((d - _cumLen[i]) / segLen);
                    Vector3 a = railWaypoints[i];
                    Vector3 b = railWaypoints[(i + 1) % n];
                    tangent = (b - a).normalized;
                    return Vector3.Lerp(a, b, t);
                }
            }
            return railWaypoints[0];
        }
    }
}
