using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>高速精梳机的棉卷消耗、周期梳理及故障演示。</summary>
    public class ST05_ComberAnimator : FactoryMachineUnitBase, IMaterialBatchProducer, IMaterialBatchConsumer
    {
        [Header("Periodic Combing Kinematics")]
        public Transform[] cottonLapRolls;
        public Transform[] nipperJaws;
        public Transform[] combingCylinders;
        public Transform[] topCombs;
        public Transform[] detachingRollers;
        public Transform[] strippingBrushes;
        public Transform coilerDisc;

        [Header("Dynamic Material & Noil Flow")]
        public Transform[] combedSliverBeads;
        public Transform[] noilParticles;
        public Transform deliverySliverStack;
        public DynamicCutawayCanRig deliveryCanRig;
        public Transform noilBinMound;

        [Header("3D Fault Visuals")]
        public GameObject faultTopCombClog;
        public GameObject faultExcessNoil;
        public GameObject faultDetachingWrap;

        [Header("Process Telemetry")]
        public float nipsPerMin = 540f;
        public float noilPct = 16.5f;
        public float piecingCvPct = 2.4f;
        [Range(0f, 1f)] public float lapSupplyLevel = 0.80f;
        [Range(0f, 1f)] public float canFillLevel = 0.54f;
        public bool externalAgvDispatchMode = true;

        private float _cycleRad;
        private float _sliverPhase;
        private float _noilTime;
        private float _noilFill = 0.35f;

        private bool _faultTopCombActive;
        private bool _faultExcessNoilActive;
        private bool _faultWrapActive;
        private static MachineTrainingProfile _cachedProfile;

        private static readonly Color ColMint = new Color(0.22f, 0.88f, 0.62f, 1f);
        private static readonly Color ColAmber = new Color(0.99f, 0.76f, 0.22f, 1f);
        private static readonly Color ColDanger = new Color(0.98f, 0.42f, 0.42f, 1f);

        public override int StationIndex => 4;
        public override MachineTrainingProfile Profile => _cachedProfile ?? (_cachedProfile = BuildProfile());
        public override bool SupportsDoffAction => true;
        public override string DoffButtonLabel => "换棉卷/空筒";

        public Vector3 GetLapInputWorldPos() => transform.TransformPoint(new Vector3(-0.60f, 0f, 0.85f));
        public Vector3 GetCoilerOutputWorldPos() => transform.TransformPoint(new Vector3(2.48f, 0f, 0f));

        // 接收原料并交付精梳条筒
        public float OutputFillProgress => canFillLevel;
        public bool IsBatchReadyForPickup => isRunning && !_faultBlockingOutput && canFillLevel >= 0.985f;
        public Vector3 GetOutputTransferWorldPos() => GetCoilerOutputWorldPos();
        public void NotifyBatchPickedUp() => TriggerDoffOrResetCycle();

        public float InputSupplyLevel => lapSupplyLevel;
        public Vector3 GetInputTransferWorldPos() => GetLapInputWorldPos();
        public void ReceiveReplenishedBatch()
        {
            lapSupplyLevel = 1.0f;
            UpdateDeliveryStack();
        }

        public void SetMaterialLevelsImmediate(float lapLvl, float outFill)
        {
            lapSupplyLevel = Mathf.Clamp01(lapLvl);
            canFillLevel = Mathf.Clamp01(outFill);
            UpdateDeliveryStack();
        }

        public void ApplyAllImmediate(float phase = 0.28f)
        {
            _cycleRad = phase * Mathf.PI * 2f;
            _sliverPhase = phase;
            _noilTime = phase * 3.2f;
            canFillLevel = 0.54f;
            lapSupplyLevel = 0.80f;
            _noilFill = 0.35f;
            ApplyPeriodicPoses();
            UpdateCombedSliverBeads(true);
            UpdateNoilParticles(true);
            UpdateDeliveryStack();
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void TriggerDoffOrResetCycle()
        {
            canFillLevel = 0.06f;
            UpdateDeliveryStack();
        }

        protected override void TickKinematics(float dtScaled, bool fullDetail)
        {
            if (dtScaled > 0.0001f)
            {
                float sp = nipsPerMin / 540f;
                _cycleRad += dtScaled * 5.2f * sp;
                _sliverPhase = (_sliverPhase + dtScaled * 0.95f * sp) % 1f;
                _noilTime += dtScaled * 1.4f * sp;

                if (cottonLapRolls != null)
                    for (int i = 0; i < cottonLapRolls.Length; i++)
                        if (cottonLapRolls[i] != null) cottonLapRolls[i].Rotate(28f * sp * dtScaled, 0f, 0f, Space.Self);

                if (combingCylinders != null)
                    for (int i = 0; i < combingCylinders.Length; i++)
                        if (combingCylinders[i] != null) combingCylinders[i].Rotate(320f * sp * dtScaled, 0f, 0f, Space.Self);

                if (strippingBrushes != null)
                    for (int i = 0; i < strippingBrushes.Length; i++)
                        if (strippingBrushes[i] != null) strippingBrushes[i].Rotate(-480f * sp * dtScaled, 0f, 0f, Space.Self);

                if (coilerDisc != null) coilerDisc.Rotate(0f, 210f * sp * dtScaled, 0f, Space.Self);

                ApplyPeriodicPoses();

                if (!_faultBlockingOutput)
                {
                    lapSupplyLevel = Mathf.Max(0.18f, lapSupplyLevel - dtScaled * 0.045f * sp);
                    _noilFill = (_noilFill + dtScaled * 0.055f * sp) % 1.0f;
                    if (canFillLevel < 1.0f)
                        canFillLevel = Mathf.Min(1.0f, canFillLevel + dtScaled * 0.078f * sp);
                    else if (!externalAgvDispatchMode)
                        canFillLevel = 0.06f;
                }
            }

            bool activeFlow = fullDetail && isRunning && !_faultWrapActive;
            UpdateCombedSliverBeads(activeFlow);
            UpdateNoilParticles(activeFlow);
            UpdateDeliveryStack();
            UpdateFaultObjects();
        }

        private void ApplyPeriodicPoses()
        {
            float osc = Mathf.Sin(_cycleRad);
            float plunge = Mathf.Max(0f, Mathf.Sin(_cycleRad + 1.2f));
            if (nipperJaws != null)
            {
                for (int i = 0; i < nipperJaws.Length; i++)
                {
                    if (nipperJaws[i] == null) continue;
                    nipperJaws[i].localRotation = Quaternion.Euler(osc * 14f, 0f, 0f);
                }
            }
            if (topCombs != null)
            {
                for (int i = 0; i < topCombs.Length; i++)
                {
                    if (topCombs[i] == null) continue;
                    var p = topCombs[i].localPosition;
                    topCombs[i].localPosition = new Vector3(p.x, 1.38f - plunge * 0.11f, p.z);
                }
            }
            if (detachingRollers != null)
            {
                for (int i = 0; i < detachingRollers.Length; i++)
                {
                    if (detachingRollers[i] == null) continue;
                    detachingRollers[i].localRotation = Quaternion.Euler(osc * 45f, 0f, 0f);
                }
            }
        }

        private void UpdateCombedSliverBeads(bool active)
        {
            if (combedSliverBeads == null) return;
            int n = combedSliverBeads.Length;
            for (int i = 0; i < n; i++)
            {
                var b = combedSliverBeads[i];
                if (b == null) continue;
                b.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((i / (float)n) + _sliverPhase) % 1f;
                float x = Mathf.Lerp(-2.15f, 1.44f, u);
                float y = 1.18f;
                float z = -0.58f + Mathf.Sin(u * 12f + i) * 0.015f;
                b.localPosition = new Vector3(x, y, z);
                b.localScale = Vector3.one * (0.75f + 0.35f * Mathf.Clamp01(u * 1.4f));
            }
        }

        private void UpdateNoilParticles(bool active)
        {
            if (noilParticles == null) return;
            int n = noilParticles.Length;
            for (int i = 0; i < n; i++)
            {
                var p = noilParticles[i];
                if (p == null) continue;
                p.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((_noilTime * 0.65f) + (i / (float)n) * 1.27f) % 1f;
                int head = i % 4;
                float hx = Mathf.Lerp(-2.10f, 0.90f, head / 3f);
                float x = hx + Mathf.Sin(i * 9.3f) * 0.20f;
                float y = 0.82f - 0.08f * u - 0.42f * u * u;
                float z = -0.14f + Mathf.Cos(i * 11.7f) * 0.16f;
                p.localPosition = new Vector3(x, y, z);
                p.localRotation = Quaternion.Euler(u * 340f, i * 47f, 0f);
                float scaleBoost = _faultExcessNoilActive ? 1.65f : 1.0f;
                float fade = Mathf.Clamp01(u * 8f) * Mathf.Clamp01((1f - u) * 7f);
                p.localScale = Vector3.one * fade * scaleBoost;
            }
        }

        private void UpdateDeliveryStack()
        {
            if (deliveryCanRig.root != null)
            {
                deliveryCanRig.ApplyFill(canFillLevel);
            }
            else if (deliverySliverStack != null)
            {
                deliverySliverStack.localScale = new Vector3(1f, Mathf.Lerp(0.18f, 1.04f, canFillLevel), 1f);
            }

            // 缩小四个棉卷的直径表现消耗
            if (cottonLapRolls != null)
            {
                float lapR = Mathf.Lerp(0.46f, 1.02f, lapSupplyLevel);
                for (int i = 0; i < cottonLapRolls.Length; i++)
                {
                    if (cottonLapRolls[i] != null)
                        cottonLapRolls[i].localScale = new Vector3(1f, lapR, lapR);
                }
            }

            if (noilBinMound != null)
            {
                noilBinMound.localScale = new Vector3(1f, Mathf.Lerp(0.16f, 1.0f, _noilFill), 1f);
            }
        }

        private void UpdateFaultObjects()
        {
            if (faultTopCombClog != null) faultTopCombClog.SetActive(_faultTopCombActive);
            if (faultExcessNoil != null) faultExcessNoil.SetActive(_faultExcessNoilActive);
            if (faultDetachingWrap != null)
            {
                faultDetachingWrap.SetActive(_faultWrapActive);
                if (_faultWrapActive && Application.isPlaying)
                    faultDetachingWrap.transform.localScale = Vector3.one * (0.95f + 0.07f * Mathf.Sin(Time.time * 11f));
            }
        }

        public override void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved)
        {
            if (resolved)
            {
                ClearAllFaultVisuals();
                return;
            }

            _faultTopCombActive = false;
            _faultExcessNoilActive = false;
            _faultWrapActive = false;
            nipsPerMin = 540f;
            noilPct = 16.5f;
            piecingCvPct = 2.4f;

            if (scenarioIdx == 0) // 工况 A，顶梳嵌花产生云斑
            {
                _faultBlockingOutput = escalatedToRed && sopStep < 2;
                piecingCvPct = sopStep < 2 ? (escalatedToRed ? 5.9f : 3.8f) : 2.4f;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.25f : 0.72f;
                    _faultTopCombActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultTopCombActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultTopCombActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.55f; _faultTopCombActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else if (scenarioIdx == 1) // 工况 B，落棉率异常，先巡检
            {
                noilPct = sopStep < 3 ? (escalatedToRed ? 24.8f : 21.4f) : 16.5f;
                _faultExcessNoilActive = sopStep < 3;
                _faultBlockingOutput = false;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = 0.78f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "noil_brush", "combing_cylinder" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultExcessNoilActive = false; noilPct = 16.5f;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else // 工况 C，分离皮辊缠棉
            {
                _faultBlockingOutput = sopStep < 2;
                piecingCvPct = sopStep < 2 ? (escalatedToRed ? 7.2f : 4.4f) : 2.4f;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.18f : 0.65f;
                    _faultWrapActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultWrapActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultWrapActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.52f; _faultWrapActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }

            UpdateNoilParticles(isRunning && !_faultWrapActive);
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void ClearAllFaultVisuals()
        {
            base.ClearAllFaultVisuals();
            _faultTopCombActive = false;
            _faultExcessNoilActive = false;
            _faultWrapActive = false;
            isRunning = true;
            speedScale = 1.0f;
            nipsPerMin = 540f;
            noilPct = 16.5f;
            piecingCvPct = 2.4f;
            SetFocusedParts(null);
            UpdateFaultObjects();
        }

        public override void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2)
        {
            c0 = !isRunning ? "钳次 已刹停" : $"钳次 {nipsPerMin:F0}/m";
            col0 = !isRunning ? ColAmber : ColMint;

            bool badNoil = noilPct > 20.0f;
            c1 = badNoil ? $"落棉 {noilPct:F1}%!" : $"落棉 {noilPct:F1}%";
            col1 = badNoil ? ColDanger : ColMint;

            bool badCv = piecingCvPct > 3.4f;
            c2 = badCv ? $"搭接CV {piecingCvPct:F1}%!" : $"搭接CV {piecingCvPct:F1}%";
            col2 = badCv ? ColDanger : ColMint;
        }

        private static MachineTrainingProfile BuildProfile()
        {
            return new MachineTrainingProfile
            {
                stationIndex = 4,
                deviceName = "高速精梳机",
                toolsTitle = "精梳机视角与剖视工具",
                overviewPivot = new Vector3(-0.10f, 1.18f, -0.08f),
                overviewYaw = 166f,
                overviewPitch = 15f,
                overviewDist = 7.4f,
                structureStages = new[]
                {
                    new MachineStructureStage
                    {
                        shortName = "01 棉卷退绕", title = "01 · 精梳棉卷退绕与喂给罗拉",
                        oneLine = "高密度均匀棉卷置于双沟槽退绕罗拉上同步回转，平稳向钳板逐次喂入定量棉层。",
                        inputMat = "并卷均匀棉卷", action = "定长喂给 · 均匀退绕", outputMat = "平整精梳棉层",
                        summary = "后上方多眼棉卷与沟槽承卷罗拉同步联动，按每钳次 4.5～5.5 mm 精准给棉，保证各眼定量一致。",
                        factorySafety = "• 换卷搭接棉层须平顺齐头，防止厚块挤伤顶梳与锡林梳针\n• 运转中严禁在退绕棉卷与承卷罗拉间伸手\n• 定期清理给棉罗拉沟槽积花",
                        partIds = new[] { "lap_creel" },
                        pivot = new Vector3(-0.75f, 1.75f, 0.25f), yaw = 158f, pitch = 18f, dist = 4.6f
                    },
                    new MachineStructureStage
                    {
                        shortName = "02 摆动钳板", title = "02 · 高速往复摆动钳板机构",
                        oneLine = "上下黄铜钳唇以 540 钳次/分高频开合摆动，精准夹持棉丛送给锡林分梳。",
                        inputMat = "定量喂入棉丛", action = "周期钳持 · 高速摆动", outputMat = "待梳棉丛须头",
                        summary = "曲柄连杆驱动上下钳板周期性闭合夹持与张开喂给，确保长纤维牢牢受握而短纤维被锡林刷除。",
                        factorySafety = "• 最高红线：钳板以每分钟 540 次高频往复摆动，剪切力极大，严禁运转中开罩触碰\n• 钳口闭合不严会导致长纤维流失、落棉飙升\n• 停机检修须挂牌上锁防止点动误伤",
                        partIds = new[] { "nipper_assembly" },
                        pivot = new Vector3(-0.65f, 1.38f, -0.10f), yaw = 165f, pitch = 12f, dist = 3.6f
                    },
                    new MachineStructureStage
                    {
                        shortName = "03 半圆锡林", title = "03 · 半圆精梳锡林与弓板针排",
                        oneLine = "半圆锡林高速回转，密排锯齿针排深度梳理钳口须头，彻底剔除 16 mm 以下短绒与棉结。",
                        inputMat = "钳持棉丛前端", action = "高密针排 · 深度分梳", outputMat = "顺直长纤须头",
                        summary = "精梳锡林前半周密布由粗到细多排精密梳针，清除 90% 以上短绒、棉结与微尘籽屑。",
                        factorySafety = "• 严禁金属异物或工具掉入锡林梳理区，防止打坏昂贵整体锡林针排\n• 停机清洁须确认锡林完全静止\n• 定期检查弓板针齿完好度",
                        partIds = new[] { "combing_cylinder" },
                        pivot = new Vector3(-0.65f, 0.96f, -0.18f), yaw = 166f, pitch = 11f, dist = 3.5f
                    },
                    new MachineStructureStage
                    {
                        shortName = "04 顶梳分离", title = "04 · 往复顶梳与周期分离罗拉",
                        oneLine = "精梳顶梳向下插入梳理尾端短绒，分离罗拉顺逆周期转动完成前后棉网无痕搭接。",
                        inputMat = "前段已梳须头", action = "尾端补梳 · 周期搭接", outputMat = "高光洁精梳棉网",
                        summary = "分离罗拉先倒转接出前段棉网，再正转拔取经顶梳过滤的长纤维完成精准搭接，消除短纤。",
                        factorySafety = "• 顶梳针齿极细密，清理嵌花必须停机并使用专用细铜刷轻刷\n• 严禁运转中伸手处理分离皮辊缠棉\n• 关注搭接波 CV% 防止出现规律条干恶化",
                        partIds = new[] { "topcomb_detaching" },
                        pivot = new Vector3(-0.20f, 1.24f, -0.45f), yaw = 162f, pitch = 13f, dist = 3.6f
                    },
                    new MachineStructureStage
                    {
                        shortName = "05 毛刷落棉", title = "05 · 高速回转毛刷与透明落棉箱",
                        oneLine = "回转毛刷将锡林梳理下的短绒落棉高速剥离，经透明负压风道集中排入落棉箱。",
                        inputMat = "锡林短绒与棉结", action = "高速刷除 · 负压排落", outputMat = "精梳短绒落棉",
                        summary = "毛刷与锡林高速对转自清针齿，透过透明落棉观察窗可实时判断落棉率是否处于 12%～22% 合理区间。",
                        factorySafety = "• 巡检落棉观察窗：落棉过厚发白代表长纤维流失，须报保全校调落棉隔距\n• 保持负压吸风畅通，防止落棉积聚反卷缠绕毛刷\n• 严禁带电打开透明落棉窗掏花",
                        partIds = new[] { "noil_brush" },
                        pivot = new Vector3(-0.65f, 0.62f, -0.25f), yaw = 166f, pitch = 10f, dist = 3.8f
                    },
                    new MachineStructureStage
                    {
                        shortName = "06 出条与HMI", title = "06 · 多眼并合出条、圈条筒与 HMI",
                        oneLine = "各眼精梳棉网经输出台并合牵伸为高整齐度精梳条盘入条筒，直送 ST-06 粗纱机。",
                        inputMat = "多眼精梳棉网", action = "并合牵伸 · 圈条成筒", outputMat = "高齐度精梳条 -> ST-06",
                        summary = "台面并合进一步均匀搭接波，圈条入筒后由条筒 AGV 转运至悬锭粗纱机；HMI 集中监控钳次与落棉率。",
                        factorySafety = "• 看懂三色灯塔：黄灯预警查落棉或满筒，红灯报警立即锁停排查\n• 落棉隔距与钳次由工艺单锁定，严禁私自改参\n• 熟记 HMI 红色蘑菇急停位置",
                        partIds = new[] { "coiler_console" },
                        pivot = new Vector3(2.05f, 1.12f, -0.25f), yaw = 148f, pitch = 13f, dist = 4.2f
                    }
                },
                faultScenarios = new[]
                {
                    new MachineFaultScenario
                    {
                        tabLabel = "A. 顶梳嵌花",
                        redTitle = "<color=#F87171>● 红灯质量报警 · 顶梳针齿严重嵌花引发棉网云斑</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯前兆 · 搭接 CV 升至 3.8%、顶梳开始挂花</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 顶梳针齿洁净通畅、精梳棉网均匀</color>",
                        initialPromptRed = "第 1 步：顶梳针齿嵌满白色棉结形成云斑！严禁运转中碰触，先点「停机上锁」。",
                        initialPromptAmber = "黄灯前兆：顶梳挂花导致搭接 CV 升高，请先「停机上锁」清理防针齿折断。",
                        stepsRed = new[] { "1. 停机上锁(LOTO)待钳板、锡林与顶梳完全静止", "2. 取出顶梳并用专用细铜刷沿针向轻刷清除嵌花", "3. 检查针排平直无断针后精准复位顶梳", "4. 恢复运转验看搭接 CV 恢复 ≤2.5%" },
                        stepsAmber = new[] { "1. 停机上锁锁定精梳周期运动", "2. 用专用细铜刷清理顶梳表面挂花", "3. 复位顶梳并低速试车验证", "4. 恢复运转验看三色灯复绿" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "铜刷清顶梳", secondaryBtnLabel = "复位试车",
                        violationPrimaryMsg = "钳板与顶梳正在 540 次/分高频往复！带电清顶梳必致重伤，请先【停机上锁】！",
                        violationSecondaryMsg = "尚未清理顶梳嵌花，请先停机并点击「铜刷清顶梳」清理后再复位！",
                        step1Feedback = "第 2 步：已安全停机上锁！请点击「铜刷清顶梳」清除针齿嵌花。",
                        step2Feedback = "第 3 步：顶梳已清净复位！请点击「复位试车」低速验证搭接。",
                        step3Feedback = "第 4 步：低速检验正常！点击「恢复开机」恢复 540 钳次高速精梳。",
                        resolvedFeedback = "排障满分！顶梳针排通畅无云斑，精梳条光洁度与搭接 CV% 全面达标。",
                        stopPartIds = new[] { "coiler_console" }, primaryPartIds = new[] { "topcomb_detaching" }, secondaryPartIds = new[] { "topcomb_detaching" },
                        pivot = new Vector3(-0.20f, 1.24f, -0.45f), yaw = 162f, pitch = 13f, dist = 3.8f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "B. 落棉飙升",
                        redTitle = "<color=#F87171>● 成本告警 · 落棉隔距失调导致落棉率 24.8%!</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 落棉率升至 21.4%，透明箱内长纤偏多</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 落棉隔距校调完成，落棉率稳定 16.5%</color>",
                        initialPromptRed = "第 1 步：透明落棉箱堆满洁白长纤维（落棉 24.8%）！先点「巡检落棉」确认，再停机校距。",
                        initialPromptAmber = "黄灯预警：落棉率逼近上限！先点「巡检落棉」查看透明箱落棉形态，再停机微调隔距。",
                        stepsRed = new[] { "1. 巡检透明落棉箱确认大量可纺长纤维流失", "2. 停机挂牌上锁(LOTO)待锡林与毛刷静止", "3. 报保全用隔距块校准钳板落棉隔距", "4. 恢复运转验看落棉率回归 16.5%" },
                        stepsAmber = new[] { "1. 巡检落棉箱确认长纤流失趋势", "2. 停机上锁锁定钳板与锡林", "3. 校准落棉隔距恢复合理落棉率", "4. 复产验看落棉率回落至 16.5%" },
                        inspectFirst = true, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检落棉", secondaryBtnLabel = "校调隔距",
                        violationPrimaryMsg = "当前步请按 SOP 顺序先确认落棉形态并停机上锁后再校准隔距！",
                        violationSecondaryMsg = "校准落棉隔距前必须先巡检确认并【停机上锁】锁定钳板与锡林！",
                        step1Feedback = "第 2 步：已确认透明箱长纤流失！请点「停机上锁」锁停机械，再点「校调隔距」。",
                        step2Feedback = "第 3 步：设备已安全锁停！请点击「校调隔距」精准恢复落棉隔距。",
                        step3Feedback = "第 4 步：隔距校准完成！点击「恢复开机」验看落棉率回落至 16.5%。",
                        resolvedFeedback = "排障满分！精梳落棉率回落至 16.5%，兼顾高档成纱品质与原棉成本控制。",
                        stopPartIds = new[] { "coiler_console" }, primaryPartIds = new[] { "noil_brush" }, secondaryPartIds = new[] { "combing_cylinder" },
                        pivot = new Vector3(-0.65f, 0.72f, -0.22f), yaw = 166f, pitch = 11f, dist = 4.0f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "C. 分离缠棉",
                        redTitle = "<color=#F87171>● 红灯停机 · 分离皮辊严重缠棉拉断精梳棉网</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯前兆 · 分离皮辊静电粘花导致棉网边缘毛糙</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 缠棉清除且搭接顺畅，绿灯正常运行</color>",
                        initialPromptRed = "第 1 步：分离罗拉裹满白色缠棉导致出条中断！请立刻「停机上锁」严禁带电扯花。",
                        initialPromptAmber = "黄灯前兆：分离皮辊粘花趋势明显，先「停机上锁」清理并核查车间相对湿度。",
                        stepsRed = new[] { "1. 停机上锁(LOTO)切断主电机与分离传动", "2. 卸压并轻柔剥离分离皮辊缠棉（严禁硬撬）", "3. 复压分离皮辊并引通精梳棉网搭接", "4. 恢复运转验看多眼出条连续平滑" },
                        stepsAmber = new[] { "1. 停机上锁确保分离罗拉静止", "2. 清理皮辊表面粘花并检查绒套清洁", "3. 复压试车确认棉网无粘挂", "4. 恢复运转验看绿灯正常" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "清理缠棉", secondaryBtnLabel = "引网复产",
                        violationPrimaryMsg = "分离罗拉仍在高频顺逆回转！严禁运转中手撕缠棉，请先【停机上锁】！",
                        violationSecondaryMsg = "尚未清理皮辊缠棉，严禁直接引网开车！",
                        step1Feedback = "第 2 步：设备已停稳上锁！请点击「清理缠棉」安全剥离皮辊缠花。",
                        step2Feedback = "第 3 步：皮辊已清理干净！请点击「引网复产」恢复精梳棉网搭接。",
                        step3Feedback = "第 4 步：棉网引通顺畅！点击「恢复开机」验看多眼出条复绿。",
                        resolvedFeedback = "排障满分！分离罗拉周期搭接顺畅，洁净精梳条稳定圈入条筒。",
                        stopPartIds = new[] { "coiler_console" }, primaryPartIds = new[] { "topcomb_detaching" }, secondaryPartIds = new[] { "topcomb_detaching" },
                        pivot = new Vector3(-0.20f, 1.20f, -0.45f), yaw = 160f, pitch = 13f, dist = 3.8f
                    }
                },
                quizQuestions = new[]
                {
                    new MachineQuizQuestion
                    {
                        question = "高速精梳机相比普梳梳棉机，最核心的提质工艺作用是？",
                        options = new[] { "A. 精准剔除 16mm 以下短绒与微细棉结，大幅提升纤维长度整齐度", "B. 把棉纤维切短以便降低强力", "C. 省去后续粗纱与细纱工序" },
                        correctIndex = 0, focusPartId = "combing_cylinder",
                        pivot = new Vector3(-0.65f, 0.96f, -0.18f), yaw = 166f, pitch = 11f, dist = 3.5f,
                        explanation = "精梳通过锡林与顶梳双重梳理彻底排除短纤维与棉结，是纺制高支高档精梳纯棉纱的关键。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "精梳机一个完整工作循环的四大核心时空配合顺序是？",
                        options = new[] { "A. 喂给 -> 钳持锡林梳理 -> 顶梳与分离罗拉搭接 -> 刷除落棉", "B. 落棉 -> 喂给 -> 络筒 -> 入库", "C. 随意顺序无须机械同步" },
                        correctIndex = 0, focusPartId = "nipper_assembly",
                        pivot = new Vector3(-0.45f, 1.30f, -0.25f), yaw = 164f, pitch = 13f, dist = 3.9f,
                        explanation = "钳板、锡林、顶梳、分离罗拉按精确相位角周期配合，每秒完成 9 次高精度梳理与搭接。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "若发现透明落棉箱内落棉率飙升至 24% 以上且夹杂大量洁白长纤维，说明？",
                        options = new[] { "A. 产量大幅提升无须处理", "B. 落棉隔距或钳口闭合异常导致好纤流失，应停机报保全校距", "C. 应彻底堵死负压吸风管" },
                        correctIndex = 1, focusPartId = "noil_brush",
                        pivot = new Vector3(-0.65f, 0.62f, -0.25f), yaw = 166f, pitch = 10f, dist = 3.8f,
                        explanation = "精梳落棉率通常控制在 12%～22%，过高会造成昂贵长纤维白白浪费，须停机校准落棉隔距。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "清理高速精梳机顶梳针齿嵌花时，必须遵守的首要安全红线是？",
                        options = new[] { "A. 停机挂牌上锁(LOTO)待钳板锡林全停后，用专用细铜刷轻刷", "B. 趁钳板往复间隙直接用手指抠除", "C. 用铁改锥强行撬开顶梳针排" },
                        correctIndex = 0, focusPartId = "topcomb_detaching",
                        pivot = new Vector3(-0.20f, 1.24f, -0.45f), yaw = 162f, pitch = 13f, dist = 3.6f,
                        explanation = "540 钳次/分的高频钳板具有极强剪切伤害，且顶梳针齿极其精密，严禁带电或硬物硬撬。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "精梳机将 8 眼精梳棉网在台面上并合后再经牵伸出条的主要作用是？",
                        options = new[] { "A. 错开各眼分离搭接波并大幅降低精梳条不匀率", "B. 增加短绒含量", "C. 降低车速" },
                        correctIndex = 0, focusPartId = "coiler_console",
                        pivot = new Vector3(2.05f, 1.12f, -0.25f), yaw = 148f, pitch = 13f, dist = 4.2f,
                        explanation = "多眼精梳棉网并合可有效抵消周期性分离搭接波，使输出精梳条条干极其光洁均匀。"
                    }
                }
            };
        }
    }
}
