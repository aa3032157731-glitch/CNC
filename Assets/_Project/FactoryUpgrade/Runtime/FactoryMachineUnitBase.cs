using System.Collections.Generic;
using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>除梳棉机外各工位的公共动画基类。负责装配视图、零件高亮、状态灯与距离分级，子类使用折算后的时间步推进机构运动。</summary>
    public abstract class FactoryMachineUnitBase : MonoBehaviour, IFactoryMachineUnit
    {
        [Header("Core Assembly Parts (Cutaway / Solid / Exploded)")]
        public List<TrainARAssemblyPart> parts = new List<TrainARAssemblyPart>();

        [Header("3-Color Live HDR Status Beacon")]
        public Renderer beaconGreenRenderer;
        public Renderer beaconAmberRenderer;
        public Renderer beaconRedRenderer;
        public Light beaconGlowLight;
        public CardingBeaconState beaconState = CardingBeaconState.GreenNormal;

        [Header("Runtime Simulation & LOD")]
        public bool isRunning = true;
        [Range(0f, 2.5f)] public float speedScale = 1.0f;
        [Range(0f, 1f)] public float upstreamFeedFactor = 1.0f;
        public TrainARViewMode viewMode = TrainARViewMode.Cutaway;

        protected int _lodTier = 0;
        protected bool _faultBlockingOutput = false;
        protected float _targetExplode;
        protected float _explodeFactor;
        protected readonly HashSet<string> _pulsingPartIds = new HashSet<string>();
        protected readonly Dictionary<string, float> _partExplodeCurrent = new Dictionary<string, float>();
        protected readonly Dictionary<string, float> _partExplodeTarget = new Dictionary<string, float>();

        private MaterialPropertyBlock _highlightMpb;
        private MaterialPropertyBlock _beaconMpb;
        private bool _transformsCached;

        private static readonly int HighlightAmountId = Shader.PropertyToID("_HighlightAmount");
        private static readonly int HighlightColorId = Shader.PropertyToID("_HighlightColor");
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public abstract int StationIndex { get; }
        public Transform MachineRoot => transform;
        public abstract MachineTrainingProfile Profile { get; }

        public TrainARViewMode CurrentViewMode => viewMode;
        public bool IsRunning { get => isRunning; set => isRunning = value; }
        public float SpeedScale { get => speedScale; set => speedScale = value; }
        public float UpstreamFeedFactor { get => upstreamFeedFactor; set => upstreamFeedFactor = Mathf.Clamp01(value); }
        public virtual float OutputDeliveryRate => (isRunning && !_faultBlockingOutput) ? Mathf.Clamp01(speedScale * Mathf.Max(0.15f, upstreamFeedFactor)) : 0f;

        public virtual bool SupportsDoffAction => false;
        public virtual string DoffButtonLabel => "复位循环";
        public virtual bool SupportsStyleSwitch => false;
        public virtual string StyleButtonLabel => "写实 PBR";

        protected virtual void Awake()
        {
            _highlightMpb = new MaterialPropertyBlock();
            _beaconMpb = new MaterialPropertyBlock();
            CacheInitialTransforms();
            ApplyViewModeImmediate(viewMode);
            UpdateBeaconVisuals();
        }

        public void CacheInitialTransforms()
        {
            if (_transformsCached && Application.isPlaying) return;
            _transformsCached = true;
            foreach (var p in parts)
            {
                if (p == null || p.root == null) continue;
                p.baseLocalPos = p.root.localPosition;
                p.renderers = p.root.GetComponentsInChildren<Renderer>(true);
                if (!string.IsNullOrEmpty(p.partId))
                {
                    if (!_partExplodeCurrent.ContainsKey(p.partId)) _partExplodeCurrent[p.partId] = 0f;
                    if (!_partExplodeTarget.ContainsKey(p.partId)) _partExplodeTarget[p.partId] = 0f;
                }
            }
        }

        public void SetViewMode(TrainARViewMode mode)
        {
            viewMode = mode;
            _targetExplode = (mode == TrainARViewMode.Exploded) ? 1f : 0f;
            foreach (var p in parts)
            {
                if (p != null && !string.IsNullOrEmpty(p.partId))
                    _partExplodeTarget[p.partId] = _targetExplode;
            }
            UpdatePartVisibility();
        }

        public void ApplyViewModeImmediate(TrainARViewMode mode)
        {
            CacheInitialTransforms();
            viewMode = mode;
            _targetExplode = (mode == TrainARViewMode.Exploded) ? 1f : 0f;
            _explodeFactor = _targetExplode;
            foreach (var p in parts)
            {
                if (p != null && !string.IsNullOrEmpty(p.partId))
                {
                    _partExplodeCurrent[p.partId] = _targetExplode;
                    _partExplodeTarget[p.partId] = _targetExplode;
                }
            }
            UpdatePartVisibility();
            ApplyExplodePositions();
        }

        public void SetFocusedParts(string[] partIds)
        {
            _pulsingPartIds.Clear();
            if (partIds != null)
            {
                for (int i = 0; i < partIds.Length; i++)
                    if (!string.IsNullOrEmpty(partIds[i])) _pulsingPartIds.Add(partIds[i]);
            }
            UpdateFocusHighlights();
        }

        public string ResolvePartIdFromCollider(Transform hitTransform)
        {
            if (hitTransform == null) return "";
            foreach (var p in parts)
            {
                if (p == null || p.root == null) continue;
                if (hitTransform == p.root || hitTransform.IsChildOf(p.root))
                    return p.partId;
            }
            return "";
        }

        public abstract void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved);

        public virtual void ClearAllFaultVisuals()
        {
            _faultBlockingOutput = false;
            beaconState = CardingBeaconState.GreenNormal;
            UpdateBeaconVisuals();
        }

        public abstract void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0,
            out string c1, out Color col1,
            out string c2, out Color col2);

        public virtual void TriggerDoffOrResetCycle() { }
        public virtual void ToggleVisualStyle() { }

        public virtual void ApplyDistanceLod(int lodTier)
        {
            _lodTier = Mathf.Clamp(lodTier, 0, 2);
        }

        protected virtual void Update()
        {
            float dt = Time.deltaTime;
            bool anyMoved = false;
            foreach (var p in parts)
            {
                if (p == null || p.root == null || string.IsNullOrEmpty(p.partId)) continue;
                float cur = _partExplodeCurrent.TryGetValue(p.partId, out float c) ? c : _explodeFactor;
                float tgt = _partExplodeTarget.TryGetValue(p.partId, out float t) ? t : _targetExplode;
                if (Mathf.Abs(cur - tgt) > 0.0005f)
                {
                    cur = Mathf.MoveTowards(cur, tgt, dt * 2.6f);
                    _partExplodeCurrent[p.partId] = cur;
                    anyMoved = true;
                }
            }
            if (anyMoved) ApplyExplodePositions();

            UpdateBeaconVisuals();

            if (_pulsingPartIds.Count > 0)
                UpdateFocusHighlights();

            if (_lodTier >= 2) return;

            // 供料不足时保留低速空转，停机则完全冻结机构时间。
            float effDt = isRunning ? dt * speedScale * Mathf.Max(0.25f, upstreamFeedFactor) : 0f;
            TickKinematics(effDt, _lodTier == 0);
        }

        /// <summary>推进机型特有的传动、物料和教学动画。远距休眠时不会调用。</summary>
        /// <param name="dtScaled">已计入启停、速度和供料比例的时间步，以秒为单位。</param>
        /// <param name="fullDetail">近景使用完整机构，中景可跳过细小部件。</param>
        protected abstract void TickKinematics(float dtScaled, bool fullDetail);

        protected void UpdatePartVisibility()
        {
            foreach (var p in parts)
            {
                if (p == null || p.root == null) continue;
                bool visible = true;
                if (viewMode == TrainARViewMode.Cutaway && p.hideInCutaway) visible = false;
                if (viewMode == TrainARViewMode.Exploded && p.onlyInSolid) visible = false;
                p.root.gameObject.SetActive(visible);
            }
        }

        protected void ApplyExplodePositions()
        {
            foreach (var p in parts)
            {
                if (p == null || p.root == null) continue;
                float f = (!string.IsNullOrEmpty(p.partId) && _partExplodeCurrent.TryGetValue(p.partId, out float c)) ? c : _explodeFactor;
                float eased = f * f * (3f - 2f * f);
                p.root.localPosition = p.baseLocalPos + p.explodedOffset * eased;
            }
        }

        protected void UpdateFocusHighlights()
        {
            if (_highlightMpb == null) _highlightMpb = new MaterialPropertyBlock();
            Color focusCol = new Color(0.18f, 0.78f, 1.0f, 1f);
            float pulse = Application.isPlaying ? (0.65f + 0.35f * Mathf.Sin(Time.time * 4.2f)) : 0.85f;

            foreach (var p in parts)
            {
                if (p == null || p.root == null) continue;
                if (p.renderers == null || p.renderers.Length == 0)
                    p.renderers = p.root.GetComponentsInChildren<Renderer>(true);

                bool isFocused = _pulsingPartIds.Contains(p.partId);
                foreach (var r in p.renderers)
                {
                    if (r == null) continue;
                    string n = r.gameObject.name;
                    if (n.StartsWith("Beacon_") || n.Contains("Glass") || n.Contains("Acrylic") || n.Contains("Spark") || n.Contains("Laser"))
                        continue;

                    if (isFocused)
                    {
                        r.GetPropertyBlock(_highlightMpb);
                        _highlightMpb.SetFloat(HighlightAmountId, 0.65f);
                        _highlightMpb.SetColor(HighlightColorId, focusCol);
                        _highlightMpb.SetColor(EmissionColorId, new Color(0.05f, 0.34f, 0.52f, 1f) * pulse);
                        r.SetPropertyBlock(_highlightMpb);
                    }
                    else
                    {
                        r.SetPropertyBlock(null);
                    }
                }
            }
        }

        public void UpdateBeaconVisuals()
        {
            if (_beaconMpb == null) _beaconMpb = new MaterialPropertyBlock();
            float blinkAmber = Application.isPlaying ? (0.55f + 0.45f * Mathf.Sin(Time.time * 5.2f)) : 1.0f;
            float blinkRed = Application.isPlaying ? (Mathf.Sin(Time.time * 9.5f) > -0.15f ? 1.0f : 0.22f) : 1.0f;

            bool gOn = beaconState == CardingBeaconState.GreenNormal;
            bool aOn = beaconState == CardingBeaconState.AmberWarning;
            bool rOn = beaconState == CardingBeaconState.RedAlarm;

            ApplyLens(beaconGreenRenderer,
                gOn ? new Color(0.16f, 0.94f, 0.50f, 1f) : new Color(0.14f, 0.28f, 0.20f, 1f),
                gOn ? new Color(0.20f, 2.20f, 0.85f, 1f) : Color.black);
            ApplyLens(beaconAmberRenderer,
                aOn ? new Color(1.00f, 0.78f, 0.14f, 1f) : new Color(0.32f, 0.25f, 0.10f, 1f),
                aOn ? new Color(2.60f, 1.65f, 0.12f, 1f) * blinkAmber : Color.black);
            ApplyLens(beaconRedRenderer,
                rOn ? new Color(1.00f, 0.20f, 0.18f, 1f) : new Color(0.30f, 0.12f, 0.12f, 1f),
                rOn ? new Color(3.20f, 0.28f, 0.22f, 1f) * blinkRed : Color.black);

            if (beaconGlowLight != null)
            {
                if (rOn) { beaconGlowLight.color = new Color(1.0f, 0.22f, 0.18f); beaconGlowLight.intensity = 2.8f * blinkRed; }
                else if (aOn) { beaconGlowLight.color = new Color(1.0f, 0.72f, 0.14f); beaconGlowLight.intensity = 2.2f * blinkAmber; }
                else { beaconGlowLight.color = new Color(0.20f, 0.92f, 0.54f); beaconGlowLight.intensity = 1.0f; }
            }
        }

        private void ApplyLens(Renderer r, Color baseCol, Color emissiveCol)
        {
            if (r == null) return;
            r.GetPropertyBlock(_beaconMpb);
            _beaconMpb.SetColor(BaseColorId, baseCol);
            _beaconMpb.SetColor(EmissionColorId, emissiveCol);
            r.SetPropertyBlock(_beaconMpb);
        }
    }
}
