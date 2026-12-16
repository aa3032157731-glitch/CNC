using CNC.DigitalTwin;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>沿负压风管路径推进棉束，并根据风管存量向下游传递供料系数。</summary>
    public class PneumaticCottonDuctFlow : MonoBehaviour
    {
        [Header("Duct Centerline Waypoints (World Space)")]
        public Vector3[] waypoints;

        [Header("Dynamic Flying Cotton Flock Instances")]
        public Transform[] cottonPackets;

        [Header("Upstream / Downstream Machine Coupling")]
        public MonoBehaviour sourceMachineBehaviour;
        public MonoBehaviour targetMachineBehaviour;

        [Header("Flow Parameters")]
        public float flowMetersPerSec = 14.0f;
        public float swirlRadius = 0.24f;
        [Range(0f, 1f)] public float ductFillFactor = 1.0f;

        private float[] _cumLen;
        private float _totalLen = 1f;
        private float _phase;
        private IFactoryMachineUnit _src;
        private IFactoryMachineUnit _dst;

        private void Awake()
        {
            _src = sourceMachineBehaviour as IFactoryMachineUnit;
            _dst = targetMachineBehaviour as IFactoryMachineUnit;
            BuildLengthTable();
        }

        private void Start()
        {
            ApplyImmediate(0.25f);
        }

        public void BuildLengthTable()
        {
            if (waypoints == null || waypoints.Length < 2) return;
            _cumLen = new float[waypoints.Length];
            _totalLen = 0f;
            _cumLen[0] = 0f;
            for (int i = 1; i < waypoints.Length; i++)
            {
                _totalLen += Vector3.Distance(waypoints[i - 1], waypoints[i]);
                _cumLen[i] = _totalLen;
            }
            if (_totalLen < 0.01f) _totalLen = 1f;
        }

        public void ApplyImmediate(float phase = 0.25f)
        {
            SetFillImmediate(1.0f, phase);
        }

        public void SetFillImmediate(float fill, float phase = 0.25f)
        {
            BuildLengthTable();
            _phase = phase;
            ductFillFactor = Mathf.Clamp01(fill);
            UpdatePackets();
        }

        public Vector3 EvaluatePathPoint(float u01, out Vector3 tangent)
        {
            tangent = Vector3.forward;
            if (waypoints == null || waypoints.Length < 2) return transform.position;
            if (_cumLen == null || _cumLen.Length != waypoints.Length) BuildLengthTable();
            SamplePath(u01, out Vector3 pos, out tangent);
            return pos;
        }

        private void Update()
        {
            var sim = SimulationState.Instance;
            float globalSpeed = (sim == null || sim.isRunning) ? (sim != null ? sim.simSpeed : 1f) : 0f;

            float srcRate = _src != null ? _src.OutputDeliveryRate : 1f;
            float targetFill = globalSpeed > 0.001f ? srcRate : 0f;

            // 缓冲约在三秒内逐步排空或恢复，使上游停机对下游产生延迟影响
            float rate = targetFill < ductFillFactor ? 0.35f : 0.65f;
            ductFillFactor = Mathf.MoveTowards(ductFillFactor, targetFill, Time.deltaTime * rate);

            if (_dst != null)
                _dst.UpstreamFeedFactor = Mathf.Clamp01(ductFillFactor);

            if (globalSpeed > 0.001f && ductFillFactor > 0.02f)
            {
                float speedNorm = (flowMetersPerSec * globalSpeed * Mathf.Max(0.25f, ductFillFactor)) / _totalLen;
                _phase = (_phase + Time.deltaTime * speedNorm) % 1f;
            }

            UpdatePackets();
        }

        private void UpdatePackets()
        {
            if (cottonPackets == null || waypoints == null || waypoints.Length < 2) return;
            if (_cumLen == null || _cumLen.Length != waypoints.Length) BuildLengthTable();

            int n = cottonPackets.Length;
            int activeThreshold = Mathf.RoundToInt(n * Mathf.Clamp01(ductFillFactor));

            for (int i = 0; i < n; i++)
            {
                var p = cottonPackets[i];
                if (p == null) continue;
                bool show = ductFillFactor > 0.04f && ((i * 7) % n) < activeThreshold;
                p.gameObject.SetActive(show);
                if (!show) continue;

                float u = ((i / (float)n) + _phase) % 1f;
                SamplePath(u, out Vector3 pos, out Vector3 dir);

                // 轻微扰动棉束位置，表现气流中的漂移
                Vector3 up = Mathf.Abs(dir.y) > 0.9f ? Vector3.right : Vector3.up;
                Vector3 sideA = Vector3.Cross(dir, up).normalized;
                Vector3 sideB = Vector3.Cross(dir, sideA).normalized;
                float a = u * 18f + i * 2.17f;
                float r = swirlRadius * (0.4f + 0.6f * Mathf.Abs(Mathf.Sin(i * 3.9f)));
                pos += (sideA * Mathf.Cos(a) + sideB * Mathf.Sin(a)) * r;

                p.position = pos;
                if (dir.sqrMagnitude > 1e-5f)
                    p.rotation = Quaternion.LookRotation(dir) * Quaternion.Euler(u * 260f, i * 47f, 0f);

                float edgeFade = Mathf.Clamp01(u * 18f) * Mathf.Clamp01((1f - u) * 18f);
                float baseScale = 0.88f + 0.34f * Mathf.Abs(Mathf.Sin(i * 5.3f));
                p.localScale = Vector3.one * (baseScale * edgeFade);
            }
        }

        private void SamplePath(float u, out Vector3 pos, out Vector3 dir)
        {
            float target = Mathf.Clamp01(u) * _totalLen;
            int idx = 0;
            while (idx < _cumLen.Length - 2 && _cumLen[idx + 1] < target)
                idx++;
            float segLen = Mathf.Max(0.001f, _cumLen[idx + 1] - _cumLen[idx]);
            float t = Mathf.Clamp01((target - _cumLen[idx]) / segLen);
            pos = Vector3.Lerp(waypoints[idx], waypoints[idx + 1], t);
            dir = (waypoints[idx + 1] - waypoints[idx]).normalized;
        }
    }
}
