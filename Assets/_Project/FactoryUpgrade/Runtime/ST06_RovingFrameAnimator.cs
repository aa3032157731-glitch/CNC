using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>悬锭粗纱机的锭翼、卷绕及故障演示。</summary>
    public class ST06_RovingFrameAnimator : FactoryMachineUnitBase, IMaterialBatchProducer, IMaterialBatchConsumer
    {
        [Header("Rotating & Reciprocating Kinematics")]
        public Transform[] suspendedFlyers;
        public Transform bobbinRailMover;
        public Transform[] rovingPackages;
        public Transform[] draftingRollers;
        public Transform[] headstockGears;
        public Transform dofferArmMover;
        public DynamicCutawayCanRig[] creelCanRigs;

        [Header("3D Fault Visuals")]
        public GameObject faultBrokenRovingFluff;
        public GameObject faultApronSlub;
        public GameObject faultBobbinOverbuild;

        [Header("Process Telemetry")]
        public float flyerRpm = 1320f;
        public float rovingTensionDeltaPct = 0.4f;
        [Range(0f, 1f)] public float bobbinFillLevel = 0.62f;
        [Range(0f, 1f)] public float inputSupplyLevel = 0.82f;

        private float _railPhase = 0.25f;
        private float _doffAnimTimer;
        private bool _faultBreakActive;
        private bool _faultSlubActive;
        private bool _faultOverbuildActive;
        private static MachineTrainingProfile _cachedProfile;

        private static readonly Color ColMint = new Color(0.22f, 0.88f, 0.62f, 1f);
        private static readonly Color ColAmber = new Color(0.99f, 0.76f, 0.22f, 1f);
        private static readonly Color ColDanger = new Color(0.98f, 0.42f, 0.42f, 1f);

        public override int StationIndex => 5;
        public override MachineTrainingProfile Profile => _cachedProfile ?? (_cachedProfile = BuildProfile());
        public override bool SupportsDoffAction => true;
        public override string DoffButtonLabel => "集体落纱";

        public Vector3 GetCreelInputWorldPos() => transform.TransformPoint(new Vector3(0f, 0f, 1.48f));
        public Vector3 GetOverheadTransferWorldPos() => transform.TransformPoint(new Vector3(0f, 3.05f, -0.35f));

        // 接收条筒并向吊轨交付粗纱
        public float OutputFillProgress => bobbinFillLevel;
        public bool IsBatchReadyForPickup => isRunning && !_faultOverbuildActive && !_faultBlockingOutput && bobbinFillLevel >= 0.98f;
        public Vector3 GetOutputTransferWorldPos() => GetOverheadTransferWorldPos();
        public void NotifyBatchPickedUp() => TriggerDoffOrResetCycle();

        public float InputSupplyLevel => inputSupplyLevel;
        public Vector3 GetInputTransferWorldPos() => GetCreelInputWorldPos();
        public void ReceiveReplenishedBatch()
        {
            inputSupplyLevel = 1.0f;
            UpdateBobbinRailAndPackages();
        }

        public void SetMaterialLevelsImmediate(float inLvl, float bobLvl)
        {
            inputSupplyLevel = Mathf.Clamp01(inLvl);
            bobbinFillLevel = Mathf.Clamp01(bobLvl);
            UpdateBobbinRailAndPackages();
        }

        public void ApplyAllImmediate(float phase = 0.30f)
        {
            _railPhase = phase;
            bobbinFillLevel = 0.62f;
            inputSupplyLevel = 0.80f;
            UpdateBobbinRailAndPackages();
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void TriggerDoffOrResetCycle()
        {
            bobbinFillLevel = 0.14f;
            _doffAnimTimer = 1.6f;
            _faultOverbuildActive = false;
            UpdateBobbinRailAndPackages();
            UpdateFaultObjects();
        }

        // 主机始终为左右机段提供姿态，即使镜头只对准了最外侧的一台。
        public override void ApplyDistanceLod(int tier) => base.ApplyDistanceLod(Mathf.Min(1, tier));

        protected override void TickKinematics(float dtScaled, bool fullDetail)
        {
            if (dtScaled > 0.0001f)
            {
                float sp = flyerRpm / 1320f;
                if (suspendedFlyers != null)
                {
                    for (int i = 0; i < suspendedFlyers.Length; i++)
                    {
                        if (suspendedFlyers[i] == null) continue;
                        // 断头时只让第五锭停转或抖动
                        if (_faultBreakActive && i == 5) continue;
                        suspendedFlyers[i].Rotate(0f, 540f * sp * dtScaled, 0f, Space.Self);
                        // 筒管与锭翼同向差速卷绕，满筒时降低速度差。
                        if (rovingPackages != null && i < rovingPackages.Length && rovingPackages[i])
                            rovingPackages[i].Rotate(0f, Mathf.Lerp(594f, 564f, bobbinFillLevel) * sp * dtScaled, 0f, Space.Self);
                    }
                }
                if (draftingRollers != null)
                {
                    for (int i = 0; i < draftingRollers.Length; i++)
                        if (draftingRollers[i] != null) draftingRollers[i].Rotate(220f * sp * dtScaled, 0f, 0f, Space.Self);
                }
                if (headstockGears != null)
                {
                    for (int i = 0; i < headstockGears.Length; i++)
                        if (headstockGears[i] != null)
                            headstockGears[i].Rotate(0f, 0f, (i % 2 == 0 ? -150f : +210f) * sp * dtScaled, Space.Self);
                }

                _railPhase = (_railPhase + dtScaled * 0.42f * sp) % 1f;
                if (!_faultOverbuildActive && !_faultBlockingOutput)
                {
                    inputSupplyLevel = Mathf.Max(0.14f, inputSupplyLevel - dtScaled * 0.044f * sp);
                    bobbinFillLevel += dtScaled * 0.055f * sp;
                    if (bobbinFillLevel >= 1.0f)
                    {
                        bobbinFillLevel = 0.14f;
                        _doffAnimTimer = 1.6f;
                    }
                }
            }

            if (_doffAnimTimer > 0f && Application.isPlaying)
                _doffAnimTimer = Mathf.Max(0f, _doffAnimTimer - dtScaled);

            UpdateBobbinRailAndPackages();
            UpdateFaultObjects();
        }

        private void UpdateBobbinRailAndPackages()
        {
            if (bobbinRailMover != null)
            {
                // 上止点时龙筋顶面 0.823 m，低于锭翼腿底端 0.84 m。
                float lift = Mathf.Sin(_railPhase * Mathf.PI * 2f) * 0.095f;
                bobbinRailMover.localPosition = new Vector3(0f, 0.65f + lift, -0.34f);
            }
            if (rovingPackages != null)
            {
                float rScale = Mathf.Lerp(0.46f, 1.14f, bobbinFillLevel);
                for (int i = 0; i < rovingPackages.Length; i++)
                    if (rovingPackages[i] != null)
                        rovingPackages[i].localScale = new Vector3(rScale, 1f, rScale);
            }
            SetCreelLevels(creelCanRigs, inputSupplyLevel);
            if (dofferArmMover != null)
            {
                float swing = _doffAnimTimer > 0f ? Mathf.Sin((_doffAnimTimer / 1.6f) * Mathf.PI) * 32f : 0f;
                if (_faultOverbuildActive) swing = 12f;
                dofferArmMover.localRotation = Quaternion.Euler(swing, 0f, 0f);
            }
        }

        internal static void SetCreelLevels(DynamicCutawayCanRig[] rigs, float level)
        {
            if (rigs == null) return;
            for (int i = 0; i < rigs.Length; i++)
            {
                if (rigs[i].root == null) continue;
                float stagger = (i % 3) * .04f - .03f;
                rigs[i].ApplyFill(Mathf.Clamp(level + stagger, .10f, 1f));
            }
        }

        private void UpdateFaultObjects()
        {
            if (faultBrokenRovingFluff != null)
            {
                faultBrokenRovingFluff.SetActive(_faultBreakActive);
                if (_faultBreakActive && Application.isPlaying)
                    faultBrokenRovingFluff.transform.Rotate(0f, 140f * Time.deltaTime, 0f);
            }
            if (faultApronSlub != null) faultApronSlub.SetActive(_faultSlubActive);
            if (faultBobbinOverbuild != null) faultBobbinOverbuild.SetActive(_faultOverbuildActive);
        }

        public override void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved)
        {
            if (resolved)
            {
                ClearAllFaultVisuals();
                return;
            }

            _faultBreakActive = false;
            _faultSlubActive = false;
            _faultOverbuildActive = false;
            flyerRpm = 1320f;
            rovingTensionDeltaPct = 0.4f;

            if (scenarioIdx == 0) // 工况 A，张力断头飞花
            {
                _faultBlockingOutput = escalatedToRed && sopStep < 2;
                rovingTensionDeltaPct = sopStep < 2 ? (escalatedToRed ? 19.5f : 11.2f) : 0.4f;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.25f : 0.72f;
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
            else if (scenarioIdx == 1) // 工况 B，双皮圈打滑，先巡检
            {
                rovingTensionDeltaPct = sopStep < 3 ? (escalatedToRed ? 18.2f : 12.6f) : 0.4f;
                _faultSlubActive = sopStep < 3;
                _faultBlockingOutput = escalatedToRed && sopStep < 3;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = 0.75f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "drafting_aprons" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultSlubActive = false; rovingTensionDeltaPct = 0.4f;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else // 工况 C，满纱落纱卡位，先巡检
            {
                bobbinFillLevel = sopStep < 3 ? 0.96f : 0.14f;
                _faultOverbuildActive = escalatedToRed && sopStep < 3;
                _faultBlockingOutput = escalatedToRed && sopStep < 3;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.15f : 0.85f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "bobbin_rail", "doffer_overhead" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultOverbuildActive = false; bobbinFillLevel = 0.14f;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }

            UpdateBobbinRailAndPackages();
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void ClearAllFaultVisuals()
        {
            base.ClearAllFaultVisuals();
            _faultBreakActive = false;
            _faultSlubActive = false;
            _faultOverbuildActive = false;
            isRunning = true;
            speedScale = 1.0f;
            flyerRpm = 1320f;
            rovingTensionDeltaPct = 0.4f;
            bobbinFillLevel = 0.62f;
            SetFocusedParts(null);
            UpdateBobbinRailAndPackages();
            UpdateFaultObjects();
        }

        public override void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2)
        {
            c0 = !isRunning ? "锭翼 已刹停" : $"锭翼 {flyerRpm:F0}r";
            col0 = !isRunning ? ColAmber : ColMint;

            bool badTens = rovingTensionDeltaPct > 8.0f;
            c1 = badTens ? $"张力 +{rovingTensionDeltaPct:F1}%!" : $"张力 +{rovingTensionDeltaPct:F1}%";
            col1 = badTens ? ColDanger : ColMint;

            bool fullBob = bobbinFillLevel >= 0.90f;
            c2 = fullBob ? $"卷装 {bobbinFillLevel * 100f:F0}%!" : $"卷装 {bobbinFillLevel * 100f:F0}%";
            col2 = fullBob ? (escalatedToRed ? ColDanger : ColAmber) : ColMint;
        }

        private static MachineTrainingProfile BuildProfile()
        {
            return new MachineTrainingProfile
            {
                stationIndex = 5,
                deviceName = "悬锭粗纱机",
                toolsTitle = "粗纱机视角与剖视工具",
                overviewPivot = new Vector3(0.0f, 1.35f, -0.15f),
                overviewYaw = 166f,
                overviewPitch = 14f,
                overviewDist = 8.4f,
                structureStages = new[]
                {
                    new MachineStructureStage
                    {
                        shortName = "01 高架导条架", title = "01 · 后部精梳条筒与高架导条架",
                        oneLine = "高架不锈钢导条架将精梳熟条无意外伸长地送入四罗拉牵伸区，保持各锭定量一致。",
                        inputMat = "高齐度精梳条", action = "恒张力导条 · 平稳喂入", outputMat = "顺直喂入条束",
                        summary = "后部双排条筒与高架旋转导条罗拉同步运行，消除熟条爬升重力拉伸造成的细条疵点。",
                        factorySafety = "• 严禁拉扯正在高架上升的精梳条，换筒须平顺搭接\n• 导条架光电断条传感器严禁遮挡\n• 保持条筒对中防止条子磨挂立柱",
                        partIds = new[] { "sliver_creel" },
                        pivot = new Vector3(0.20f, 1.85f, 0.85f), yaw = 148f, pitch = 18f, dist = 6.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "02 双皮圈牵伸", title = "02 · 四罗拉双短皮圈精密牵伸区",
                        oneLine = "四罗拉双短皮圈将熟条平稳抽细 5～12 倍，输出定量精准的粗纱须条。",
                        inputMat = "顺直精梳条", action = "双皮圈控纤 · 抽细 8 倍", outputMat = "均匀粗纱须条",
                        summary = "双短皮圈紧贴控制浮游纤维运动，配合气动加压摇架实现均匀大倍数牵伸，为加捻卷绕打牢基础。",
                        factorySafety = "• 清理皮圈与前胶辊绕花必须先停机上锁抬架，严禁带电伸手\n• 定期检查上下皮圈松紧防打滑冒粗纱\n• 严禁使用利器划伤皮圈与胶辊",
                        partIds = new[] { "drafting_aprons" },
                        pivot = new Vector3(0.25f, 1.78f, -0.18f), yaw = 166f, pitch = 12f, dist = 4.5f
                    },
                    new MachineStructureStage
                    {
                        shortName = "03 12锭悬锭翼", title = "03 · 半剖 12 锭高速闭口悬锭翼",
                        oneLine = "12 只封闭式高速悬锭锭翼以 1320 r/min 旋转，为须条施加保护性弱捻并通过压掌精准卷绕。",
                        inputMat = "弱力粗纱须条", action = "高速弱捻 · 压掌卷绕", outputMat = "保护弱捻粗纱",
                        summary = "悬锭结构取消传统下锭杆大幅提升转速与卷装容量；弱捻既保证搬运退绕不断头，又不妨碍细纱牵伸。",
                        factorySafety = "• 最高红线：1320 r/min 高速金属锭翼击打力极强，运转中严禁伸手入锭翼区接头\n• 粗纱捻度不可私自加大，否则后道细纱将出硬头断头\n• 断头自停光电有效方允许开机",
                        partIds = new[] { "suspended_flyers" },
                        pivot = new Vector3(0.25f, 1.32f, -0.34f), yaw = 165f, pitch = 11f, dist = 4.4f
                    },
                    new MachineStructureStage
                    {
                        shortName = "04 升降龙筋", title = "04 · 伺服升降龙筋与双锥粗纱卷装",
                        oneLine = "伺服升降龙筋上下匀速往复并随卷径增大自动降速，卷成两头锥形不塌边的满管粗纱。",
                        inputMat = "弱捻粗纱", action = "恒张力差速 · 双锥成型", outputMat = "满装大卷粗纱管",
                        summary = "四电机同步精确控制锭翼与筒管转速差，每层自动缩短动程形成双锥体大卷装，恒定张力不拉细。",
                        factorySafety = "• 龙筋上下升降期间严禁在筒管底座与导柱间隙放置工具\n• 巡检张力微调：纱条过松易冒纱，过紧易拉断\n• 严禁手动推拉正在定位的升降龙筋",
                        partIds = new[] { "bobbin_rail" },
                        pivot = new Vector3(0.25f, 0.92f, -0.34f), yaw = 164f, pitch = 12f, dist = 4.4f
                    },
                    new MachineStructureStage
                    {
                        shortName = "05 落纱与吊轨", title = "05 · 自动集体落纱臂与粗细联吊轨接驳",
                        oneLine = "满纱后集体落纱抓手一键换管，经顶部接驳机构直接挂上 Link 6 高架吊轨送往 ST-07 细纱机。",
                        inputMat = "12 管满装粗纱", action = "集体落纱 · 自动挂轨", outputMat = "吊轨粗纱管 -> ST-07",
                        summary = "无缝衔接粗细联自动物流，彻底取消人工扛纱筐搬运，避免粗纱表面起毛与机械损伤。",
                        factorySafety = "• 集体落纱与高架挂轨动作区严禁人员站立停留\n• 黄灯 90%+ 满纱预警时提前确认空管到位\n• 落纱卡位必须按急停并挂牌后再人工复位",
                        partIds = new[] { "doffer_overhead" },
                        pivot = new Vector3(0.25f, 2.05f, -0.45f), yaw = 158f, pitch = 12f, dist = 5.6f
                    },
                    new MachineStructureStage
                    {
                        shortName = "06 机头与灯塔", title = "06 · 半剖机头传动箱、HMI 与三色灯塔",
                        oneLine = "半剖展示精密啮合传动齿轮组、发光 HMI 张力曲线与顶部三色状态灯塔。",
                        inputMat = "四电机伺服同步指令", action = "精密传动 · 张力闭环", outputMat = "三色灯塔监控",
                        summary = "PLC 同步四轴伺服消除传统铁炮锥轮滑差，HMI 实时显示锭翼转速、张力漂移与卷装满度。",
                        factorySafety = "• 严禁运转中打开机头传动齿轮箱门\n• 粗纱捻系数与总牵伸由工艺单锁定\n• 熟记红色蘑菇急停位置",
                        partIds = new[] { "drive_console" },
                        pivot = new Vector3(-3.05f, 1.25f, -0.35f), yaw = 152f, pitch = 13f, dist = 4.4f
                    }
                },
                faultScenarios = new[]
                {
                    new MachineFaultScenario
                    {
                        tabLabel = "A. 悬锭断头",
                        redTitle = "<color=#F87171>● 红灯自停 · 5 号悬锭粗纱张力过紧拉断并缠绕锭翼</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 5 号锭张力偏高 (+11.2%) 粗纱紧绷颤动</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 断头已规范穿锭接妥、12 锭张力均衡</color>",
                        initialPromptRed = "第 1 步：5 号悬锭断头缠翼飘起白色飞花！严禁带电伸手入锭翼，先点「停机上锁」。",
                        initialPromptAmber = "黄灯预警：粗纱张力偏高濒临断头，请先「停机上锁」核查压掌绕圈与导纱张力。",
                        stepsRed = new[] { "1. 停机上锁(LOTO)待 12 只高速悬锭翼完全静止", "2. 清理 5 号锭翼缠花并按规范穿入顶孔压掌接头", "3. 复位光电断头传感器并微核张力系数", "4. 低速点动确认无飘头后恢复 1320 r/min 运转" },
                        stepsAmber = new[] { "1. 停机上锁锁定悬锭翼传动", "2. 校核压掌绕圈数与张力补偿曲线", "3. 复位光电报警并点动试车", "4. 恢复高速卷绕验看绿灯" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "穿翼接头", secondaryBtnLabel = "复位试车",
                        violationPrimaryMsg = "12 只钢制悬锭翼正在 1320 r/min 飞转！带电伸手接头必致重伤，请先【停机上锁】！",
                        violationSecondaryMsg = "尚未清理缠翼断头，请先停机并点击「穿翼接头」完成接头后再试车！",
                        step1Feedback = "第 2 步：锭翼已完全刹停上锁！请点击「穿翼接头」清花并规范穿过空心臂接头。",
                        step2Feedback = "第 3 步：5 号锭接头完成！请点击「复位试车」低速点动检验。",
                        step3Feedback = "第 4 步：点动检验平稳！点击「恢复开机」恢复 12 锭高速卷绕。",
                        resolvedFeedback = "排障满分！12 锭弱捻粗纱张力一致，平稳卷绕成型。",
                        stopPartIds = new[] { "drive_console" }, primaryPartIds = new[] { "suspended_flyers" }, secondaryPartIds = new[] { "suspended_flyers" },
                        pivot = new Vector3(-0.20f, 1.32f, -0.34f), yaw = 165f, pitch = 11f, dist = 4.2f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "B. 皮圈冒纱",
                        redTitle = "<color=#F87171>● 质量报警 · 牵伸双皮圈打滑产生严重粗节冒纱 (张力 +18.2%!)</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯前兆 · 牵伸皮圈轻微打滑，须条出现不匀粗节</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 牵伸皮圈已清洁复位，须条均匀顺直</color>",
                        initialPromptRed = "第 1 步：前牵伸口鼓出粗节冒纱团！先点「巡检牵伸」定位打滑皮圈，再停机处理。",
                        initialPromptAmber = "黄灯前兆：皮圈打滑苗头显现，先点「巡检牵伸」确认位置再停机清洁换新。",
                        stepsRed = new[] { "1. 巡检定位四罗拉双皮圈打滑与冒纱锭位", "2. 停机挂牌上锁(LOTO)待牵伸罗拉与锭翼静止", "3. 抬起加压摇架清除冒纱并更换/张紧短皮圈", "4. 放下摇架恢复运转验看张力回归正常" },
                        stepsAmber = new[] { "1. 巡检确认皮圈偏移与积花位置", "2. 停机上锁抬起牵伸摇架", "3. 清洁皮圈与钳口隔距块并复压", "4. 恢复生产验看绿灯正常" },
                        inspectFirst = true, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检牵伸", secondaryBtnLabel = "换皮圈复压",
                        violationPrimaryMsg = "当前步请按 SOP 顺序先定位并停机上锁后再处理牵伸皮圈！",
                        violationSecondaryMsg = "处理皮圈冒纱须先巡检定位并【停机上锁】抬架，严禁带电触碰罗拉！",
                        step1Feedback = "第 2 步：已定位冒纱皮圈！请点击「停机上锁」锁停机械，再点「换皮圈复压」。",
                        step2Feedback = "第 3 步：设备已停稳上锁！请点击「换皮圈复压」清除冒纱并复位摇架。",
                        step3Feedback = "第 4 步：皮圈复位加压完成！点击「恢复开机」验看张力回归正常。",
                        resolvedFeedback = "排障满分！双皮圈握持稳定，粗纱定量恢复标准，避免后道细纱断头。",
                        stopPartIds = new[] { "drive_console" }, primaryPartIds = new[] { "drafting_aprons" }, secondaryPartIds = new[] { "drafting_aprons" },
                        pivot = new Vector3(0.25f, 1.78f, -0.18f), yaw = 166f, pitch = 12f, dist = 4.4f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "C. 满纱落纱",
                        redTitle = "<color=#F87171>● 红灯卡位 · 卷装达 96% 超限触发落纱抓手限位报警</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯满纱预警 · 12 管粗纱卷装达 96%，准备集体落纱</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 集体落纱完成，满管已挂入 Link 6 吊轨</color>",
                        initialPromptRed = "第 1 步：满纱龙筋越限触发落纱卡位！先点「巡检落纱」确认抓手姿态，再停机执行集体落纱。",
                        initialPromptAmber = "黄灯满纱预警：卷装 96%！可直接点「集体落纱」预防换管，或先巡检再停机演练。",
                        stepsRed = new[] { "1. 巡检确认满纱卷径与落纱抓手卡位", "2. 停机上锁释放限位并校准龙筋低位", "3. 启动自动集体落纱换入空管并将满管送上吊轨", "4. 恢复新一轮自动生头卷绕" },
                        stepsAmber = new[] { "1. 识别黄灯预警与 96% 卷装满度", "2. 直接点「集体落纱」换管上轨", "3. 确认新一轮生头平稳绿灯亮起", "4. （可切红灯演练落纱卡位排障）" },
                        inspectFirst = true, amberShortcutSecondary = true,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检落纱", secondaryBtnLabel = "集体落纱",
                        violationPrimaryMsg = "当前步请按 SOP 顺序操作，落纱动作区严禁盲目靠近！",
                        violationSecondaryMsg = "红灯落纱卡位须先巡检并【停机上锁】校准限位后再执行集体落纱！",
                        step1Feedback = "第 2 步：已核查落纱位姿！请点击「停机上锁」锁止龙筋，再点「集体落纱」。",
                        step2Feedback = "第 3 步：龙筋已归零解锁！请点击「集体落纱」完成换管并送上粗细联吊轨。",
                        step3Feedback = "第 4 步：满管已上轨、空管就位！点击「恢复开机」开启新一轮生头。",
                        resolvedFeedback = "排障满分！12 管满装粗纱已平稳挂上 Link 6 高架吊轨发往 ST-07 环锭细纱机。",
                        stopPartIds = new[] { "drive_console" }, primaryPartIds = new[] { "bobbin_rail" }, secondaryPartIds = new[] { "doffer_overhead" },
                        pivot = new Vector3(0.25f, 1.15f, -0.34f), yaw = 160f, pitch = 13f, dist = 5.0f
                    }
                },
                quizQuestions = new[]
                {
                    new MachineQuizQuestion
                    {
                        question = "悬锭粗纱机给须条施加“保护性弱捻”时，严禁将捻度加得过大的根本原因是？",
                        options = new[] { "A. 捻度过大会导致后道细纱机无法顺利牵伸，极易出硬头断头", "B. 捻度过大会让粗纱管无法挂上高架吊轨", "C. 捻度过大会让棉花变成黑色" },
                        correctIndex = 0, focusPartId = "suspended_flyers",
                        pivot = new Vector3(0.25f, 1.32f, -0.34f), yaw = 165f, pitch = 11f, dist = 4.4f,
                        explanation = "粗纱捻度只需满足卷绕、吊轨搬运与细纱退绕不断头即可，过大捻度会显著增大细纱牵伸阻力导致出硬头。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "当悬锭粗纱机在 1320 r/min 运转中出现单锭断头缠翼时，挡车工必须？",
                        options = new[] { "A. 立即停机上锁待锭翼完全静止后再清花穿翼接头", "B. 趁锭翼旋转间隙迅速伸手拉出纱头", "C. 拆下安全光栅继续高速运转" },
                        correctIndex = 0, focusPartId = "suspended_flyers",
                        pivot = new Vector3(0.25f, 1.32f, -0.34f), yaw = 165f, pitch = 11f, dist = 4.4f,
                        explanation = "高速钢制悬锭翼打击力极大，任何带电伸入锭翼区的违章操作都会造成严重机械伤害。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "粗纱机在筒管卷绕直径不断增大的过程中，为保持卷绕张力恒定，系统会？",
                        options = new[] { "A. 伺服闭环自动微降筒管与龙筋升降速度，匹配逐层增大周长", "B. 不断加速拉伸粗纱使其越来越细", "C. 随机停机再重启" },
                        correctIndex = 0, focusPartId = "bobbin_rail",
                        pivot = new Vector3(0.25f, 0.92f, -0.34f), yaw = 164f, pitch = 12f, dist = 4.4f,
                        explanation = "每卷绕一层直径增大，伺服控制系统按卷径方程自动下调筒管差速与龙筋升降速度以保持恒张力与双锥成型。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "四罗拉双短皮圈牵伸区若出现皮圈打滑，最直接产生的工艺疵点是？",
                        options = new[] { "A. 浮游纤维失控产生严重粗节冒纱与条干恶化", "B. 粗纱强力翻倍提高", "C. 车间照明亮度下降" },
                        correctIndex = 0, focusPartId = "drafting_aprons",
                        pivot = new Vector3(0.25f, 1.78f, -0.18f), yaw = 166f, pitch = 12f, dist = 4.5f,
                        explanation = "双短皮圈负责紧密控制牵伸区浮游纤维，打滑将直接造成纤维成团滑移形成冒粗纱疵点。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "现代智能棉纺车间中，粗纱机满纱后与后道细纱机最高效无损的衔接方式是？",
                        options = new[] { "A. 集体自动落纱并经高架粗细联悬挂吊轨直运 ST-07 细纱机吊锭架", "B. 人工装麻袋拖行至细纱车间", "C. 用高压吹风机吹过去" },
                        correctIndex = 0, focusPartId = "doffer_overhead",
                        pivot = new Vector3(0.25f, 2.05f, -0.45f), yaw = 158f, pitch = 12f, dist = 5.6f,
                        explanation = "粗细联高架悬挂吊轨实现落纱、挂轨、定位换管全自动化，彻底消除人工搬运对弱捻粗纱的磨毛与拉伸损伤。"
                    }
                }
            };
        }
    }
}
