using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>末道并条机的牵伸、集束、圈条与工位教学。</summary>
    public class ST04_DrawFrameAnimator : FactoryMachineUnitBase, IMaterialBatchProducer, IMaterialBatchConsumer
    {
        [Header("Rotating Mechanical Components")]
        public Transform[] bottomDraftingRollers;
        public Transform[] topRubberRollers;
        public Transform autolevelerRoller;
        public Transform calenderRollerA;
        public Transform calenderRollerB;
        public Transform coilerDisc;

        [Header("Dynamic Material & Can Cycle")]
        public Transform[] feedSliverBeads;
        public Transform[] outputSliverBeads;
        public Transform deliverySliverStack;
        public DynamicCutawayCanRig deliveryCanRig;
        public DynamicCutawayCanRig[] feedCanRigs;
        public Transform canChangerPusher;

        [Header("3D Fault Visuals")]
        public GameObject faultBrokenSliverGap;
        public GameObject faultRollerLap;
        public GameObject faultCanOverflow;

        [Header("Process Telemetry")]
        public float deliverySpeedMpm = 880f;
        public float draftRatio = 6.8f;
        public float sliverCvPct = 2.1f;
        [Range(0f, 1f)] public float canFillLevel = 0.48f;
        [Range(0f, 1f)] public float inputSupplyLevel = 0.78f;
        public bool externalAgvDispatchMode = true;

        private float _feedPhase;
        private float _outPhase;
        private float _pusherTimer;
        private bool _faultBreakActive;
        private bool _faultLapActive;
        private bool _faultCanJamActive;
        private static MachineTrainingProfile _cachedProfile;

        private static readonly Color ColMint = new Color(0.22f, 0.88f, 0.62f, 1f);
        private static readonly Color ColAmber = new Color(0.99f, 0.76f, 0.22f, 1f);
        private static readonly Color ColDanger = new Color(0.98f, 0.42f, 0.42f, 1f);

        public override int StationIndex => 3;
        public override MachineTrainingProfile Profile => _cachedProfile ?? (_cachedProfile = BuildProfile());
        public override bool SupportsDoffAction => true;
        public override string DoffButtonLabel => "自动换空筒";

        public Vector3 GetCreelInputWorldPos() => transform.TransformPoint(new Vector3(-3.0f, 0f, 0f));
        public Vector3 GetCoilerOutputWorldPos() => transform.TransformPoint(new Vector3(1.96f, 0f, 0.72f));

        // 接收上游补料，同时向下游交付成筒
        public float OutputFillProgress => canFillLevel;
        public bool IsBatchReadyForPickup => isRunning && !_faultCanJamActive && !_faultBlockingOutput && canFillLevel >= 0.985f;
        public Vector3 GetOutputTransferWorldPos() => GetCoilerOutputWorldPos();
        public void NotifyBatchPickedUp() => TriggerDoffOrResetCycle();

        public float InputSupplyLevel => inputSupplyLevel;
        public Vector3 GetInputTransferWorldPos() => GetCreelInputWorldPos();
        public void ReceiveReplenishedBatch()
        {
            inputSupplyLevel = 1.0f;
            UpdateCoilerCanVisuals();
        }

        public void SetMaterialLevelsImmediate(float inputLvl, float outputLvl)
        {
            inputSupplyLevel = Mathf.Clamp01(inputLvl);
            canFillLevel = Mathf.Clamp01(outputLvl);
            UpdateCoilerCanVisuals();
        }

        public void ApplyAllImmediate(float phase = 0.30f)
        {
            _feedPhase = phase;
            _outPhase = phase;
            canFillLevel = 0.48f;
            inputSupplyLevel = 0.76f;
            UpdateFeedBeads(true);
            UpdateOutputBeads(true);
            UpdateCoilerCanVisuals();
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void TriggerDoffOrResetCycle()
        {
            canFillLevel = 0.08f;
            _pusherTimer = 1.6f;
            _faultCanJamActive = false;
            UpdateCoilerCanVisuals();
            UpdateFaultObjects();
        }

        protected override void TickKinematics(float dtScaled, bool fullDetail)
        {
            if (dtScaled > 0.0001f)
            {
                float sp = deliverySpeedMpm / 880f;
                // 后罗拉较慢，前罗拉较快，用速度差表现牵伸
                if (bottomDraftingRollers != null)
                {
                    for (int i = 0; i < bottomDraftingRollers.Length; i++)
                    {
                        if (bottomDraftingRollers[i] == null) continue;
                        float ratio = Mathf.Lerp(0.32f, 1.35f, i / (float)Mathf.Max(1, bottomDraftingRollers.Length - 1));
                        bottomDraftingRollers[i].Rotate(0f, 0f, -260f * ratio * sp * dtScaled, Space.Self);
                    }
                }
                if (topRubberRollers != null)
                {
                    for (int i = 0; i < topRubberRollers.Length; i++)
                    {
                        if (topRubberRollers[i] == null) continue;
                        float ratio = Mathf.Lerp(0.32f, 1.35f, i / (float)Mathf.Max(1, topRubberRollers.Length - 1));
                        topRubberRollers[i].Rotate(0f, 0f, +260f * ratio * sp * dtScaled, Space.Self);
                    }
                }
                if (autolevelerRoller != null) autolevelerRoller.Rotate(0f, 0f, -110f * sp * dtScaled, Space.Self);
                if (calenderRollerA != null) calenderRollerA.Rotate(0f, 0f, -340f * sp * dtScaled, Space.Self);
                if (calenderRollerB != null) calenderRollerB.Rotate(0f, 0f, +340f * sp * dtScaled, Space.Self);
                if (coilerDisc != null) coilerDisc.Rotate(0f, 240f * sp * dtScaled, 0f, Space.Self);

                _feedPhase = (_feedPhase + dtScaled * 0.55f * sp) % 1f;
                _outPhase = (_outPhase + dtScaled * 1.35f * sp) % 1f;

                if (!_faultCanJamActive && !_faultBlockingOutput)
                {
                    // 输入筒逐渐放空，输出筒逐渐装满
                    inputSupplyLevel = Mathf.Max(0.14f, inputSupplyLevel - dtScaled * 0.052f * sp);

                    if (canFillLevel < 1.0f)
                    {
                        canFillLevel = Mathf.Min(1.0f, canFillLevel + dtScaled * 0.082f * sp);
                    }
                    else if (!externalAgvDispatchMode)
                    {
                        canFillLevel = 0.06f;
                        _pusherTimer = 1.4f;
                    }
                }
            }

            if (_pusherTimer > 0f && Application.isPlaying)
                _pusherTimer = Mathf.Max(0f, _pusherTimer - Time.deltaTime);

            bool activeFlow = fullDetail && isRunning && !_faultLapActive;
            UpdateFeedBeads(activeFlow);
            UpdateOutputBeads(activeFlow && !_faultBreakActive);
            UpdateCoilerCanVisuals();
            UpdateFaultObjects();
        }

        private void UpdateFeedBeads(bool active)
        {
            if (feedSliverBeads == null) return;
            int n = feedSliverBeads.Length;
            for (int i = 0; i < n; i++)
            {
                var b = feedSliverBeads[i];
                if (b == null) continue;
                int lane = i % 6;
                // 断条时隐藏第二根棉条的流动标记
                bool show = active && !(_faultBreakActive && lane == 2);
                b.gameObject.SetActive(show);
                if (!show) continue;
                float u = ((i / (float)n) + _feedPhase) % 1f;
                float zStart = Mathf.Lerp(-0.78f, 0.78f, lane / 5f);
                float zEnd = Mathf.Lerp(-0.22f, 0.22f, lane / 5f);
                float x = Mathf.Lerp(-2.65f, -0.45f, u);
                float y = 1.62f - Mathf.Sin(u * Mathf.PI * 0.5f) * 0.22f;
                float z = Mathf.Lerp(zStart, zEnd, u * u);
                b.localPosition = new Vector3(x, y, z);
                b.localScale = new Vector3(1.1f, 0.85f, 0.85f);
            }
        }

        private void UpdateOutputBeads(bool active)
        {
            if (outputSliverBeads == null) return;
            int n = outputSliverBeads.Length;
            for (int i = 0; i < n; i++)
            {
                var b = outputSliverBeads[i];
                if (b == null) continue;
                b.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((i / (float)n) + _outPhase) % 1f;
                // 沿前罗拉、喇叭口到压辊的路径推进
                Vector3 pos;
                if (u < 0.65f)
                {
                    float t = u / 0.65f;
                    pos = Vector3.Lerp(new Vector3(0.42f, 1.30f, 0f), new Vector3(1.88f, 1.48f, 0f), t);
                    pos.y += Mathf.Sin(t * Mathf.PI) * 0.14f;
                }
                else
                {
                    float t = (u - 0.65f) / 0.35f;
                    pos = Vector3.Lerp(new Vector3(1.88f, 1.48f, 0f), new Vector3(1.96f, 0.96f, 0f), t);
                }
                b.localPosition = pos;
                b.localScale = Vector3.one * 0.82f;
            }
        }

        private void UpdateCoilerCanVisuals()
        {
            if (deliveryCanRig.root != null)
            {
                deliveryCanRig.ApplyFill(canFillLevel);
            }
            else if (deliverySliverStack != null)
            {
                float hScale = Mathf.Lerp(0.18f, 1.05f, canFillLevel);
                deliverySliverStack.localScale = new Vector3(1f, hScale, 1f);
            }

            if (feedCanRigs != null)
            {
                for (int i = 0; i < feedCanRigs.Length; i++)
                {
                    if (feedCanRigs[i].root == null) continue;
                    // 错开六个喂入筒的余量
                    float stagger = (i % 3) * 0.05f - 0.04f;
                    feedCanRigs[i].ApplyFill(Mathf.Clamp(inputSupplyLevel + stagger, 0.10f, 1.0f));
                }
            }

            if (canChangerPusher != null)
            {
                float stroke = _pusherTimer > 0f ? Mathf.Sin((_pusherTimer / 1.4f) * Mathf.PI) * 0.55f : 0f;
                if (_faultCanJamActive) stroke = 0.24f;
                canChangerPusher.localPosition = new Vector3(1.96f, 0.34f, 0.68f - stroke);
            }
        }

        private void UpdateFaultObjects()
        {
            if (faultBrokenSliverGap != null) faultBrokenSliverGap.SetActive(_faultBreakActive);
            if (faultRollerLap != null)
            {
                faultRollerLap.SetActive(_faultLapActive);
                if (_faultLapActive && Application.isPlaying)
                    faultRollerLap.transform.localScale = Vector3.one * (0.96f + 0.06f * Mathf.Sin(Time.time * 10f));
            }
            if (faultCanOverflow != null) faultCanOverflow.SetActive(_faultCanJamActive);
        }

        public override void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved)
        {
            if (resolved)
            {
                ClearAllFaultVisuals();
                return;
            }

            _faultBreakActive = false;
            _faultLapActive = false;
            _faultCanJamActive = false;
            deliverySpeedMpm = 880f;
            sliverCvPct = 2.1f;

            if (scenarioIdx == 0) // 工况 A，单根断条光电自停
            {
                _faultBlockingOutput = sopStep < 2;
                sliverCvPct = sopStep < 2 ? (escalatedToRed ? 5.6f : 3.9f) : 2.1f;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.18f : 0.65f;
                    _faultBreakActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultBreakActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultBreakActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.55f; _faultBreakActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else if (scenarioIdx == 1) // 工况 B，前牵伸胶辊绕花
            {
                _faultBlockingOutput = sopStep < 2;
                sliverCvPct = sopStep < 2 ? (escalatedToRed ? 6.8f : 4.2f) : 2.1f;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.22f : 0.72f;
                    _faultLapActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultLapActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultLapActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.50f; _faultLapActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else // 工况 C，换筒推杆卡滞，先巡检
            {
                canFillLevel = sopStep < 3 ? 0.96f : 0.10f;
                _faultCanJamActive = escalatedToRed && sopStep < 3;
                _faultBlockingOutput = escalatedToRed && sopStep < 3;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.12f : 0.85f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "coiler_changer" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultCanJamActive = false; canFillLevel = 0.10f;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }

            UpdateCoilerCanVisuals();
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void ClearAllFaultVisuals()
        {
            base.ClearAllFaultVisuals();
            _faultBreakActive = false;
            _faultLapActive = false;
            _faultCanJamActive = false;
            isRunning = true;
            speedScale = 1.0f;
            deliverySpeedMpm = 880f;
            sliverCvPct = 2.1f;
            canFillLevel = 0.48f;
            SetFocusedParts(null);
            UpdateCoilerCanVisuals();
            UpdateFaultObjects();
        }

        public override void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2)
        {
            c0 = !isRunning ? "出条 已刹停" : $"出条 {deliverySpeedMpm:F0}m";
            col0 = !isRunning ? ColAmber : ColMint;

            bool badCv = sliverCvPct > 3.2f;
            c1 = badCv ? $"CV {sliverCvPct:F1}%!" : $"CV {sliverCvPct:F1}%";
            col1 = badCv ? ColDanger : ColMint;

            bool fullCan = canFillLevel >= 0.90f;
            c2 = fullCan ? $"满度 {canFillLevel * 100f:F0}%!" : $"满度 {canFillLevel * 100f:F0}%";
            col2 = fullCan ? (escalatedToRed ? ColDanger : ColAmber) : ColMint;
        }

        private static MachineTrainingProfile BuildProfile()
        {
            return new MachineTrainingProfile
            {
                stationIndex = 3,
                deviceName = "末道并条机",
                toolsTitle = "并条机视角与剖视工具",
                overviewPivot = new Vector3(-0.15f, 1.18f, -0.08f),
                overviewYaw = 166f,
                overviewPitch = 15f,
                overviewDist = 6.8f,
                structureStages = new[]
                {
                    new MachineStructureStage
                    {
                        shortName = "01 喂入条筒", title = "01 · 六筒喂入导条架与光电自停",
                        oneLine = "6 筒梳棉生条并行喂入导条架，利用统计学并合抵消长片段重量不匀。",
                        inputMat = "6 根梳棉生条", action = "多根并合 · 断条自停", outputMat = "均衡并合条束",
                        summary = "后部 6 只半剖生条筒经高架导条罗拉平稳送条，每路配光电断条检测器确保少根必停。",
                        factorySafety = "• 换筒搭接须对齐定量并保持接缝平整，避免产生粗节疵点\n• 严禁遮挡导条架光电断条传感器\n• 运转中勿伸手跨入导条罗拉压辊间隙",
                        partIds = new[] { "creel_cans" },
                        pivot = new Vector3(-2.10f, 1.12f, -0.15f), yaw = 155f, pitch = 16f, dist = 4.6f
                    },
                    new MachineStructureStage
                    {
                        shortName = "02 自调匀整", title = "02 · 凹凸检测罗拉与自调匀整",
                        oneLine = "高精度凹凸罗拉毫秒级扫描 6 根棉条总厚度，闭环微调主牵伸伺服转速。",
                        inputMat = "6 根并合厚条", action = "闭环测厚 · 毫秒修正", outputMat = "定量恒定熟条层",
                        summary = "位移传感器实时捕获棉条截面波动，经伺服变频器前馈调节牵伸倍数，将熟条 CV% 压低至 2.8% 以下。",
                        factorySafety = "• 严禁私自改动工艺单锁定的标称牵伸倍数与匀整基准零点\n• 定期吹扫凹凸罗拉沟槽积花防止测厚漂移\n• 报警偏差超 ±4% 须停机核查喂入根数",
                        partIds = new[] { "autoleveler" },
                        pivot = new Vector3(-0.72f, 1.32f, -0.15f), yaw = 162f, pitch = 12f, dist = 3.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "03 四上三下牵伸", title = "03 · 半剖四上三下高速牵伸区",
                        oneLine = "沟槽钢罗拉与加压胶辊形成阶梯速差，拉直后弯钩纤维并均匀抽细至单根定量。",
                        inputMat = "自调匀整条束", action = "阶梯牵伸 · 纤维顺直", outputMat = "高平行度棉网",
                        summary = "四上三下压力棒牵伸配合气动加压摇架，以 880 m/min 稳定出条并消除梳棉生条中的弯钩纤维。",
                        factorySafety = "• 最高红线：高速牵伸罗拉与气动摇架夹手风险极高，严禁运转中伸手清绕花\n• 必须使用专用铜钩清理胶辊绕花，严禁使用钢刀划伤胶面\n• 抬落摇架时双手远离加压锁扣",
                        partIds = new[] { "drafting_rollers" },
                        pivot = new Vector3(0.05f, 1.28f, -0.15f), yaw = 165f, pitch = 13f, dist = 3.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "04 喇叭压辊", title = "04 · 集束喇叭口与高速大压辊",
                        oneLine = "高速牵伸棉网经光洁黄铜喇叭口收束、大压辊紧压成结实顺滑的末道熟条。",
                        inputMat = "平行牵伸棉网", action = "聚拢紧压 · 稳定成型", outputMat = "紧实顺直熟条",
                        summary = "光洁耐磨黄铜喇叭口按熟条定量精准选配口径，配合高速不锈钢大压辊提高熟条抱合力。",
                        factorySafety = "• 严禁在出条运转时用手捅喇叭口堵花\n• 定期检查喇叭口内壁毛刺防止勾挂飞花\n• 大压辊异常跳动须立即停机排查硬杂",
                        partIds = new[] { "trumpet_calender" },
                        pivot = new Vector3(0.95f, 1.32f, -0.10f), yaw = 166f, pitch = 12f, dist = 3.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "05 圈条换筒", title = "05 · 偏心高速圈条盘与自动换筒",
                        oneLine = "高速偏心圈条盘将熟条螺旋盘叠入筒，定长满筒后气动推杆自动推换空筒。",
                        inputMat = "末道紧实熟条", action = "螺旋盘叠 · 自动换筒", outputMat = "满装熟条筒 -> ST-05",
                        summary = "偏心斜管旋转盘叠避免棉条打结，底部弹簧托盘随重量下沉，满筒自动切换并交由条筒 AGV 运往精梳。",
                        factorySafety = "• 巡检备筒区确保空筒对位整齐，避免换筒推杆顶偏卡机\n• 严禁在自动换筒动作期间将手或脚伸入推筒轨道\n• 黄灯满筒预警阶段可提前备妥空筒",
                        partIds = new[] { "coiler_changer" },
                        pivot = new Vector3(1.92f, 0.92f, -0.12f), yaw = 152f, pitch = 14f, dist = 3.8f
                    },
                    new MachineStructureStage
                    {
                        shortName = "06 电控灯塔", title = "06 · 智能 HMI 面板与三色灯塔",
                        oneLine = "HMI 实时显示出条速度、CV% 曲线与满筒进度；看懂三色灯及时响应预警。",
                        inputMat = "全机传感遥测", action = "伺服闭环与联锁保护", outputMat = "三色状态灯塔",
                        summary = "集中展示自调匀整偏差、断条定位与满筒倒计时，顶部三色灯塔供巡检工远距一目了然。",
                        factorySafety = "• 熟记急停红色蘑菇钮位置，遇缠绕异响第一时间拍停\n• 工艺参数由工艺员锁定，挡车工严禁私调\n• 交接班核对 CV% 告警日志",
                        partIds = new[] { "console_beacon" },
                        pivot = new Vector3(1.15f, 1.25f, -0.65f), yaw = 148f, pitch = 12f, dist = 3.6f
                    }
                },
                faultScenarios = new[]
                {
                    new MachineFaultScenario
                    {
                        tabLabel = "A. 单根断条",
                        redTitle = "<color=#F87171>● 红灯自停 · 喂入 3 号生条断裂触发光电报警</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 喂入棉条张力偏松濒临断条</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 断条规范搭接完成、并合恢复</color>",
                        initialPromptRed = "第 1 步：3 号喂入条断裂导致定量骤降！先点「停机上锁」锁停牵伸罗拉后再接头。",
                        initialPromptAmber = "黄灯预警：喂入条出现拉细漂移，请先「停机上锁」检查导条架并规范整理接头。",
                        stepsRed = new[] { "1. 停机上锁(LOTO)确保导条与牵伸罗拉静止", "2. 规范撕斜头搭接 3 号断条理顺入导条槽", "3. 复位光电断条检测器并点动确认无跑偏", "4. 恢复全速出条验看 CV% 回归 ≤2.8%" },
                        stepsAmber = new[] { "1. 停机上锁锁定牵伸传动", "2. 整理松弛条子消除导条卡滞", "3. 复位光电传感器并低速试车", "4. 恢复正常运转验看绿灯" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "搭接断条", secondaryBtnLabel = "复位光电",
                        violationPrimaryMsg = "高速牵伸与压辊仍在带电运转！严禁运转中伸手接断条，请先【停机上锁】！",
                        violationSecondaryMsg = "尚未完成断条搭接，严禁强行复位光电自停以 5 根少条开机！",
                        step1Feedback = "第 2 步：已停机上锁！请点击「搭接断条」规范斜口搭接并理顺导条。",
                        step2Feedback = "第 3 步：断条已接顺！请点击「复位光电」清除报警。",
                        step3Feedback = "第 4 步：光电自停已复位！点击「恢复开机」验看三色灯复绿。",
                        resolvedFeedback = "排障满分！6 根生条并合完整，自调匀整 CV% 恢复 2.1%，下游精梳机供料畅通。",
                        stopPartIds = new[] { "console_beacon" }, primaryPartIds = new[] { "creel_cans" }, secondaryPartIds = new[] { "autoleveler" },
                        pivot = new Vector3(-1.65f, 1.25f, -0.15f), yaw = 158f, pitch = 15f, dist = 4.6f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "B. 胶辊绕花",
                        redTitle = "<color=#F87171>● 红灯告警 · 前牵伸胶辊严重绕花 (CV 6.8%!)</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯前兆 · 胶辊微粘飞花、条干 CV 升至 4.2%</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 绕花已用铜钩清除、条干正常</color>",
                        initialPromptRed = "第 1 步：前牵伸胶辊鼓起白色绕花团！严禁带电掏花，请立即「停机上锁」。",
                        initialPromptAmber = "黄灯前兆：胶辊粘花引发 CV 异常，请先「停机上锁」抬起摇架清花防缠死。",
                        stepsRed = new[] { "1. 停机上锁(LOTO)待牵伸罗拉完全静止", "2. 抬起加压摇架用专用铜钩轻清胶辊绕花", "3. 检查胶面无划伤后放下摇架加压", "4. 恢复运转验看 CV% 降至 2.1%" },
                        stepsAmber = new[] { "1. 停机上锁停止高速罗拉", "2. 抬架使用铜钩清除粘附飞花", "3. 复位摇架加压并确认无异响", "4. 恢复出条验看三色灯复绿" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "铜钩清绕花", secondaryBtnLabel = "复位加压",
                        violationPrimaryMsg = "高速牵伸胶辊正在运转！带电清绕花极易卷伤手指，请先【停机上锁】！",
                        violationSecondaryMsg = "绕花尚未清除，强行放下加压摇架会压毁胶辊并拉断机件！",
                        step1Feedback = "第 2 步：设备已安全锁停！请点击「铜钩清绕花」清除绕花（严禁使用钢刀）。",
                        step2Feedback = "第 3 步：绕花已清净！请点击「复位加压」闭合气动摇架。",
                        step3Feedback = "第 4 步：摇架加压完成！点击「恢复开机」验看 CV% 复绿。",
                        resolvedFeedback = "排障满分！胶辊洁净完好，四上三下牵伸平稳运行，熟条 CV% 恢复 2.1%。",
                        stopPartIds = new[] { "console_beacon" }, primaryPartIds = new[] { "drafting_rollers" }, secondaryPartIds = new[] { "drafting_rollers" },
                        pivot = new Vector3(0.05f, 1.28f, -0.15f), yaw = 164f, pitch = 13f, dist = 3.5f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "C. 满筒卡滞",
                        redTitle = "<color=#F87171>● 红灯卡筒 · 满筒未及时切出导致圈条溢条</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯满筒预警 · 熟条筒满度 96% 即将换筒</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 空筒切换就位、自动圈条平稳</color>",
                        initialPromptRed = "第 1 步：满筒溢条卡住推杆！请先点「巡检圈条」确认卡位，再停机切换空筒。",
                        initialPromptAmber = "黄灯满筒预警：满度 96%！可直接点「切换空筒」预防换筒，或先巡检再停机演练。",
                        stepsRed = new[] { "1. 巡检确认满筒溢条与推杆卡滞位置", "2. 停机上锁清理圈条盘下方溢条", "3. 复位自动换筒推杆并推入空条筒", "4. 恢复运转验看螺旋圈条整齐" },
                        stepsAmber = new[] { "1. 识别黄灯预警与 96% 满度", "2. 直接点「切换空筒」预防卡筒", "3. 核查推杆回位与绿灯正常", "4. （可切红灯演练卡筒排障）" },
                        inspectFirst = true, amberShortcutSecondary = true,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检圈条", secondaryBtnLabel = "切换空筒",
                        violationPrimaryMsg = "当前步请按 SOP 顺序操作，切勿在气动推杆动作时盲目伸手！",
                        violationSecondaryMsg = "红灯溢条卡滞时必须先巡检确认并【停机上锁】锁止推杆，再切换空筒！",
                        step1Feedback = "第 2 步：已确认圈条卡位！请点「停机上锁」锁止换筒推杆，再点「切换空筒」。",
                        step2Feedback = "第 3 步：设备已停稳！请点击「切换空筒」推出满筒并切入空筒。",
                        step3Feedback = "第 4 步：空筒切换完成！点击「恢复开机」验看螺旋圈条平稳。",
                        resolvedFeedback = "排障满分！空筒精准就位，满装熟条筒已交由条筒 AGV 发往精梳工段。",
                        stopPartIds = new[] { "console_beacon" }, primaryPartIds = new[] { "coiler_changer" }, secondaryPartIds = new[] { "coiler_changer" },
                        pivot = new Vector3(1.92f, 0.94f, -0.12f), yaw = 152f, pitch = 14f, dist = 4.0f
                    }
                },
                quizQuestions = new[]
                {
                    new MachineQuizQuestion
                    {
                        question = "末道并条机喂入 6～8 根生条并合的核心目的是？",
                        options = new[] { "A. 利用并合抵消降低棉条长片段不匀率并提升纤维伸直度", "B. 增加棉条中的棉籽壳数量", "C. 给棉条施加高强永久捻度" },
                        correctIndex = 0, focusPartId = "creel_cans",
                        pivot = new Vector3(-2.10f, 1.12f, -0.15f), yaw = 155f, pitch = 16f, dist = 4.6f,
                        explanation = "6～8 根棉条并行并合结合罗拉牵伸，可显著降低定量不匀率（CV%）并将弯钩纤维拉直平行。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "发现前牵伸胶辊发生绕花时，下列哪种工具与操作才符合安全规范？",
                        options = new[] { "A. 运转中直接伸手快速扯下", "B. 停机上锁抬起摇架，使用专用铜钩轻清绕花", "C. 用锋利钢刀紧贴胶辊用力割除" },
                        correctIndex = 1, focusPartId = "drafting_rollers",
                        pivot = new Vector3(0.05f, 1.28f, -0.15f), yaw = 165f, pitch = 13f, dist = 3.2f,
                        explanation = "带电操作有严重卷手风险，钢刀会割伤昂贵的丁腈胶辊表面；必须停机上锁后用软质铜钩清理。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "自调匀整凹凸检测罗拉检测到喂入棉条突然偏厚时，系统会自动？",
                        options = new[] { "A. 毫秒级动态微增主牵伸倍数，维持输出熟条定量恒定", "B. 直接切断整座车间总电源", "C. 自动停止换筒功能" },
                        correctIndex = 0, focusPartId = "autoleveler",
                        pivot = new Vector3(-0.72f, 1.32f, -0.15f), yaw = 162f, pitch = 12f, dist = 3.2f,
                        explanation = "闭环自调匀整根据凹凸罗拉测厚信号前馈微调主牵伸伺服转速，实时抹平中短片段定量波动。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "并条机运转中出现单根喂入棉条断裂且光电自停生效后，应当？",
                        options = new[] { "A. 遮挡光电眼强行以 5 根继续开车", "B. 确认停稳后规范斜口搭接断条并理顺入槽再复产", "C. 拆掉断裂那一路的导条罗拉" },
                        correctIndex = 1, focusPartId = "creel_cans",
                        pivot = new Vector3(-0.95f, 1.25f, -0.15f), yaw = 160f, pitch = 14f, dist = 4.2f,
                        explanation = "少根开车会直接造成严重细条（定量偏差 -16.7%），严禁屏蔽光电自停，必须停机规范接头。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "关于自动换筒推杆与满筒黄灯预警，以下做法最规范的是？",
                        options = new[] { "A. 换筒推杆动作时用手伸入轨道扶筒", "B. 黄灯阶段检查备筒对位整齐，避免卡筒溢条停机", "C. 等溢条缠死圈条盘后再处理" },
                        correctIndex = 1, focusPartId = "coiler_changer",
                        pivot = new Vector3(1.92f, 0.92f, -0.12f), yaw = 152f, pitch = 14f, dist = 3.8f,
                        explanation = "提前确认空筒对位可确保气动换筒一气呵成，且严禁在气动推杆动作区域伸手防挤压。"
                    }
                }
            };
        }
    }
}
