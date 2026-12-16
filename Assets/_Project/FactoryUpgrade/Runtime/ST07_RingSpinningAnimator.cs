using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>环锭细纱长车的主驱动。各扩展机段共享同一运动时钟和产出状态。</summary>
    public class ST07_RingSpinningAnimator : FactoryMachineUnitBase, IMaterialBatchProducer, IMaterialBatchConsumer
    {
        [Header("Rotating & Reciprocating Mechanical Parts")]
        public Transform[] spindles;
        public Transform[] yarnBalloons;
        public Transform[] copBuilds;
        public Transform[] creelRovingBobbins;
        public Transform ringRailMover;
        public Transform rearRingRail;
        public Transform rearDraft;
        public Transform[] draftingRollers;
        public Transform overheadCleanerTrolley;
        public Transform[] headstockGears;

        [Header("3D Fault Visuals")]
        public GameObject faultBrokenEndFluff;
        public GameObject faultRingRailDerail;
        public GameObject faultCompactSuctionClog;

        [Header("Process Telemetry")]
        public float spindleRpm = 18500f;
        public float breaksPer1000SpindleHr = 4.2f;
        public float compactSuctionPa = -2450f;
        [Range(0f, 1f)] public float copFillLevel = 0.66f;
        [Range(0f, 1f)] public float creelRovingLevel = 0.80f;

        public double DriveSeconds { get; private set; }
        public bool RailJammed => _faultRingActive;

        // 即使主机远离相机也要推进时钟，以便近处的扩展机段保持同步
        protected override void Update()
        {
            base.Update();
            if (_lodTier == 2 && isRunning)
                TickKinematics(Time.deltaTime * speedScale * Mathf.Max(.25f, upstreamFeedFactor), false);
        }

        private float _ringPhase = 0.28f;
        private float _cleanerPhase = 0.18f;
        private bool _faultBreakActive;
        private bool _faultRingActive;
        private bool _faultSuctionActive;
        private static MachineTrainingProfile _cachedProfile;

        private static readonly Color ColMint = new Color(0.22f, 0.88f, 0.62f, 1f);
        private static readonly Color ColAmber = new Color(0.99f, 0.76f, 0.22f, 1f);
        private static readonly Color ColDanger = new Color(0.98f, 0.42f, 0.42f, 1f);

        public override int StationIndex => 6;
        public override MachineTrainingProfile Profile => _cachedProfile ?? (_cachedProfile = BuildProfile());
        public override bool SupportsDoffAction => true;
        public override string DoffButtonLabel => "自动落管纱";

        public Vector3 GetOverheadCreelWorldPos() => transform.TransformPoint(new Vector3(0f, 2.52f, 0f));
        public Vector3 GetCopOutletWorldPos() => transform.TransformPoint(new Vector3(3.65f, 0.44f, -0.58f));

        public float OutputFillProgress => copFillLevel;
        public bool IsBatchReadyForPickup => isRunning && !_faultRingActive && !_faultBlockingOutput && copFillLevel >= 0.98f;
        public Vector3 GetOutputTransferWorldPos() => GetCopOutletWorldPos();
        public void NotifyBatchPickedUp() => TriggerDoffOrResetCycle();

        public float InputSupplyLevel => creelRovingLevel;
        public Vector3 GetInputTransferWorldPos() => GetOverheadCreelWorldPos();
        public void ReceiveReplenishedBatch()
        {
            creelRovingLevel = 1.0f;
            UpdateRingRailAndCleaner();
        }

        public void ApplyAllImmediate(float phase = 0.28f)
        {
            _ringPhase = phase;
            _cleanerPhase = 0.18f;
            copFillLevel = 0.66f;
            creelRovingLevel = 0.78f;
            UpdateRingRailAndCleaner();
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void TriggerDoffOrResetCycle()
        {
            copFillLevel = 0.12f;
            _faultRingActive = false;
            UpdateRingRailAndCleaner();
            UpdateFaultObjects();
        }

        protected override void TickKinematics(float dtScaled, bool fullDetail)
        {
            if (dtScaled > 0.0001f)
            {
                float sp = spindleRpm / 18500f;
                DriveSeconds += dtScaled * sp;
                if (_lodTier < 2 && spindles != null)
                {
                    for (int i = 0; i < spindles.Length; i++)
                    {
                        if (spindles[i] == null) continue;
                        if (_faultBreakActive && i == 6) continue;
                        spindles[i].Rotate(0f, 1180f * sp * dtScaled, 0f, Space.Self);
                    }
                }
                if (yarnBalloons != null)
                {
                    for (int i = 0; i < yarnBalloons.Length; i++)
                    {
                        if (yarnBalloons[i] == null) continue;
                        bool showBalloon = fullDetail && isRunning && !(_faultBreakActive && i == 6) && !_faultRingActive;
                        yarnBalloons[i].gameObject.SetActive(showBalloon);
                        if (showBalloon)
                        {
                            yarnBalloons[i].Rotate(0f, 920f * sp * dtScaled, 0f, Space.Self);
                        }
                    }
                }
                if (_lodTier < 2 && draftingRollers != null)
                {
                    for (int i = 0; i < draftingRollers.Length; i++)
                        if (draftingRollers[i] != null) draftingRollers[i].Rotate(280f * sp * dtScaled, 0f, 0f, Space.Self);
                }
                if (_lodTier < 2 && headstockGears != null)
                {
                    for (int i = 0; i < headstockGears.Length; i++)
                        if (headstockGears[i] != null)
                            headstockGears[i].Rotate(0f, 0f, (i % 2 == 0 ? -180f : 240f) * sp * dtScaled, Space.Self);
                }

                if (!_faultRingActive) _ringPhase = (_ringPhase + dtScaled * 0.55f * sp) % 1f;
                _cleanerPhase = (_cleanerPhase + dtScaled * 0.14f) % 1f;
                if (!_faultRingActive && !_faultBlockingOutput)
                {
                    creelRovingLevel -= dtScaled * 0.036f * sp;
                    if (creelRovingLevel <= 0.22f) creelRovingLevel = 1.0f; // 由链路 6 的高架吊轨补充粗纱

                    copFillLevel += dtScaled * 0.052f * sp;
                    if (copFillLevel >= 1.0f) copFillLevel = 0.14f;
                }
            }
            UpdateRingRailAndCleaner();
            UpdateFaultObjects();
        }

        private void UpdateRingRailAndCleaner()
        {
            if (ringRailMover != null)
            {
                // 将升降范围限制在局部高度 0.80 至 1.00 之间
                float lift = Mathf.Sin(_ringPhase * Mathf.PI * 2f) * 0.09f;
                float tiltZ = _faultRingActive ? 4.8f : 0f;
                ringRailMover.localPosition = new Vector3(0f, 0.89f + lift, -0.38f);
                ringRailMover.localRotation = Quaternion.Euler(0f, 0f, tiltZ);
            }
            if (ringRailMover && yarnBalloons != null && _lodTier == 0)
            {
                float length=(1.397f-ringRailMover.localPosition.y-.048f)/.46f;
                foreach (var strand in yarnBalloons)
                    if(strand) strand.localScale=new Vector3(1,length,1);
            }
            if (rearRingRail && ringRailMover) rearRingRail.localPosition = Vector3.up * ringRailMover.localPosition.y;
            if (rearDraft && _lodTier < 2) rearDraft.localRotation = Quaternion.Euler((float)(DriveSeconds*280 % 360),0,0);
            if (copBuilds != null)
            {
                float rScale = Mathf.Lerp(0.46f, 1.14f, copFillLevel);
                float hScale = Mathf.Lerp(0.68f, 1.06f, copFillLevel);
                for (int i = 0; i < copBuilds.Length; i++)
                    if (copBuilds[i] != null) copBuilds[i].localScale = new Vector3(rScale, hScale, rScale);
            }
            if (creelRovingBobbins != null)
            {
                float rovR = Mathf.Lerp(0.46f, 1.06f, creelRovingLevel);
                for (int i = 0; i < creelRovingBobbins.Length; i++)
                    if (creelRovingBobbins[i] != null) creelRovingBobbins[i].localScale = new Vector3(rovR, 1f, rovR);
            }
            if (overheadCleanerTrolley != null)
            {
                float cx = Mathf.Sin(_cleanerPhase * Mathf.PI * 2f) * 2.55f;
                overheadCleanerTrolley.localPosition = new Vector3(cx, 2.86f, 0f);
            }
        }

        private void UpdateFaultObjects()
        {
            if (faultBrokenEndFluff != null)
            {
                faultBrokenEndFluff.SetActive(_faultBreakActive);
                if (_faultBreakActive && Application.isPlaying)
                    faultBrokenEndFluff.transform.Rotate(0f, 180f * Time.deltaTime, 0f);
            }
            if (faultRingRailDerail != null) faultRingRailDerail.SetActive(_faultRingActive);
            if (faultCompactSuctionClog != null) faultCompactSuctionClog.SetActive(_faultSuctionActive);
        }

        public override void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved)
        {
            if (resolved)
            {
                ClearAllFaultVisuals();
                return;
            }

            _faultBreakActive = false;
            _faultRingActive = false;
            _faultSuctionActive = false;
            spindleRpm = 18500f;
            breaksPer1000SpindleHr = 4.2f;
            compactSuctionPa = -2450f;

            if (scenarioIdx == 0) // 工况 A，单锭断头飞花
            {
                _faultBlockingOutput = escalatedToRed && sopStep < 2;
                breaksPer1000SpindleHr = sopStep < 2 ? (escalatedToRed ? 24.5f : 12.8f) : 4.2f;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.35f : 0.80f;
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
                    isRunning = true; speedScale = 0.60f; _faultBreakActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else if (scenarioIdx == 1) // 工况 B，钢丝圈飞圈卡板
            {
                _faultBlockingOutput = sopStep < 2;
                _faultRingActive = sopStep < 2;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.15f : 0.60f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultRingActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.50f; _faultRingActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else // 工况 C，集聚纺网格圈堵花，先巡检
            {
                compactSuctionPa = sopStep < 3 ? (escalatedToRed ? -820f : -1540f) : -2450f;
                _faultSuctionActive = sopStep < 3;
                _faultBlockingOutput = escalatedToRed && sopStep < 3;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = 0.78f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "compact_drafting" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultSuctionActive = false; compactSuctionPa = -2450f;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }

            if (yarnBalloons != null)
            {
                for (int i = 0; i < yarnBalloons.Length; i++)
                    if (yarnBalloons[i] != null)
                        yarnBalloons[i].gameObject.SetActive(isRunning && !(_faultBreakActive && i == 6) && !_faultRingActive);
            }
            UpdateRingRailAndCleaner();
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void ClearAllFaultVisuals()
        {
            base.ClearAllFaultVisuals();
            _faultBreakActive = false;
            _faultRingActive = false;
            _faultSuctionActive = false;
            isRunning = true;
            speedScale = 1.0f;
            spindleRpm = 18500f;
            breaksPer1000SpindleHr = 4.2f;
            compactSuctionPa = -2450f;
            SetFocusedParts(null);
            if (yarnBalloons != null)
                for (int i = 0; i < yarnBalloons.Length; i++)
                    if (yarnBalloons[i] != null) yarnBalloons[i].gameObject.SetActive(true);
            UpdateRingRailAndCleaner();
            UpdateFaultObjects();
        }

        public override void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2)
        {
            c0 = !isRunning ? "锭速 已刹停" : $"锭速 {spindleRpm:F0}r";
            col0 = !isRunning ? ColAmber : ColMint;

            bool badBrk = breaksPer1000SpindleHr > 10f;
            c1 = badBrk ? $"断头 {breaksPer1000SpindleHr:F1}!" : $"断头 {breaksPer1000SpindleHr:F1}";
            col1 = badBrk ? ColDanger : ColMint;

            bool badSuc = compactSuctionPa > -1800f;
            c2 = badSuc ? $"集聚 {compactSuctionPa:F0}Pa!" : $"集聚 {compactSuctionPa:F0}Pa";
            col2 = badSuc ? ColDanger : ColMint;
        }

        private static MachineTrainingProfile BuildProfile()
        {
            return new MachineTrainingProfile
            {
                stationIndex = 6,
                deviceName = "环锭细纱长车",
                toolsTitle = "细纱长车视角与剖视工具",
                overviewPivot = new Vector3(0.05f, 1.38f, -0.15f),
                overviewYaw = 166f,
                overviewPitch = 14f,
                overviewDist = 8.4f,
                structureStages = new[]
                {
                    new MachineStructureStage
                    {
                        shortName = "01 粗纱吊锭架", title = "01 · 粗细联顶部粗纱吊锭架",
                        oneLine = "承接 Link 6 高架吊轨送来的满装弱捻粗纱管，低张力平稳退绕喂入细纱牵伸区。",
                        inputMat = "吊轨满装粗纱管", action = "自动挂锭 · 无伸长退绕", outputMat = "平稳粗纱喂入流",
                        summary = "双排吊锭架直接对接粗细联悬挂系统，旋转伞形吊锭确保弱捻粗纱退绕无意外拉伸断头。",
                        factorySafety = "• 换纱严禁猛拉粗纱防产生细条与断头\n• 严禁倚靠或攀爬高位粗纱吊锭架\n• 定期清理吊锭旋转轴承缠花",
                        partIds = new[] { "roving_creel" },
                        pivot = new Vector3(0.25f, 2.22f, 0.05f), yaw = 160f, pitch = 14f, dist = 5.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "02 集聚纺牵伸", title = "02 · 三罗拉双皮圈与集聚纺负压区",
                        oneLine = "将粗纱大倍数抽细 25～45 倍，并通过 -2450 Pa 集聚负压消除加捻三角区毛羽。",
                        inputMat = "弱捻粗纱", action = "大倍数牵伸 · 负压集聚", outputMat = "紧密光滑细纱须条",
                        summary = "前罗拉增设多孔负压网格圈吸风槽，把扁平须条收拢为紧密圆柱形进入加捻区，成纱毛羽降低 70%。",
                        factorySafety = "• 最高红线：严禁在高速牵伸罗拉与网格圈运转时伸手清绕花\n• 定期巡检集聚负压表，跌破 -1800 Pa 须停机清堵\n• 使用专用铜钩轻清前皮辊",
                        partIds = new[] { "compact_drafting" },
                        pivot = new Vector3(0.25f, 1.66f, -0.18f), yaw = 165f, pitch = 12f, dist = 4.5f
                    },
                    new MachineStructureStage
                    {
                        shortName = "03 钢领钢丝圈", title = "03 · 18,500 r/min 钢领、钢丝圈与气圈",
                        oneLine = "高速锭子带动钢丝圈沿精密钢领飞转，形成闪烁高速加捻气圈并同步卷绕成管纱。",
                        inputMat = "紧密细纱须条", action = "高速真捻 · 气圈卷绕", outputMat = "高强力细纱管纱",
                        summary = "锭子旋转一周即赋予一个真捻回，钢丝圈滞后锭子完成精准卷绕；钢领板短动程渐升成形。",
                        factorySafety = "• 严禁触摸 18,500 r/min 高速旋转钢丝圈与气圈区\n• 钢丝圈达使用寿命周期须按计划集体更换防飞圈断头\n• 严禁在钢领板升降时伸手擦拭导柱",
                        partIds = new[] { "ring_spindles" },
                        pivot = new Vector3(0.25f, 1.12f, -0.38f), yaw = 165f, pitch = 11f, dist = 4.4f
                    },
                    new MachineStructureStage
                    {
                        shortName = "04 集体落纱带", title = "04 · 自动集体落纱与细络联出管接口",
                        oneLine = "全车满管后自动拔管插空管，并将锥形细纱管纱直接送上 Link 7 细络联钉盘输送带。",
                        inputMat = "满装细纱管纱", action = "集体自动落管 · 上钉盘", outputMat = "钉盘管纱 -> ST-08",
                        summary = "现代长车配全自动集体落纱装置与细络联直连接口，3 分钟内完成千锭换管且零人工接触。",
                        factorySafety = "• 自动集体落纱动作期间严禁人员靠拢落纱导轨\n• 确认出口钉盘输送带无卡管堵管\n• 发现歪管须停机复位后再启动",
                        partIds = new[] { "doffer_tray_out" },
                        pivot = new Vector3(0.25f, 0.56f, -0.52f), yaw = 162f, pitch = 13f, dist = 4.8f
                    },
                    new MachineStructureStage
                    {
                        shortName = "05 巡回清洁车", title = "05 · 顶部轨道巡回吹吸风清洁小车",
                        oneLine = "沿长车顶轨往复自动吹吸飞花与短绒，保障千锭洁净运行、大幅减少飘花断头。",
                        inputMat = "高速吹吸气流", action = "往复巡回 · 吹吸除尘", outputMat = "洁净牵伸与气圈环境",
                        summary = "双侧软管喷嘴沿牵伸区与地沟同步吹扫回收飞花，消除积花卷入纱条造成的竹节疵点。",
                        factorySafety = "• 严禁阻挡巡回清洁车顶轨行程或拉扯吹风软管\n• 定期清空集尘箱防止负压衰减\n• 检修长车顶部须先关闭清洁小车电源",
                        partIds = new[] { "overhead_cleaner" },
                        pivot = new Vector3(0.20f, 2.55f, -0.20f), yaw = 158f, pitch = 10f, dist = 5.6f
                    },
                    new MachineStructureStage
                    {
                        shortName = "06 车头与灯塔", title = "06 · 半剖车头传动箱、HMI 与三色灯塔",
                        oneLine = "半剖展示变频主传动齿轮、发光 HMI 锭速/断头率看板与三色状态灯塔。",
                        inputMat = "工艺单设定参数", action = "变频闭环与断头监控", outputMat = "三色状态灯塔",
                        summary = "实时采集千锭时断头率、主轴锭速、集聚负压与落纱进度，红黄绿三色灯直观指引巡检。",
                        factorySafety = "• 严禁运转中开启车头齿轮箱防护罩\n• 锭速与捻度工艺单锁定，挡车工严禁私自超速\n• 熟记红色蘑菇急停位置",
                        partIds = new[] { "headstock_hmi" },
                        pivot = new Vector3(-3.05f, 1.25f, -0.35f), yaw = 152f, pitch = 13f, dist = 4.4f
                    }
                },
                faultScenarios = new[]
                {
                    new MachineFaultScenario
                    {
                        tabLabel = "A. 高速断头",
                        redTitle = "<color=#F87171>● 红灯告警 · 7 号锭高速断头飞花 (24.5!)</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 断头率升至 12.8，气圈张力波动增大</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 断头已规范停锭接妥、16 锭气圈平稳</color>",
                        initialPromptRed = "第 1 步：7 号高速锭位断头卷起飞花团、气圈消失！先点「停机刹车」锁停再清花接头。",
                        initialPromptAmber = "黄灯预警：单锭断头率升高，请先「停机刹车」清理导纱钩与气圈环积花。",
                        stepsRed = new[] { "1. 踩下刹锭/停机上锁待 18,500 r/min 锭子完全静止", "2. 清理吸棉笛管与钢丝圈飞花，规范穿环生头", "3. 复位单锭断头传感器并确认气圈圆整", "4. 恢复高速成纱验看千锭断头率回归 ≤5" },
                        stepsAmber = new[] { "1. 停机刹车锁定高速锭子", "2. 清除导纱钩与钢领积花", "3. 复位传感器并低速试转", "4. 恢复运转验看绿灯" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机刹车", restartBtnLabel = "恢复开机", primaryBtnLabel = "清花穿环", secondaryBtnLabel = "复位生头",
                        violationPrimaryMsg = "18,500 r/min 锭子与钢丝圈仍在高速飞转！未刹停直接伸手极易割伤手指，请先【停机刹车】！",
                        violationSecondaryMsg = "尚未清理飞花穿入钢丝圈，直接复位生头将导致反复断头！",
                        step1Feedback = "第 2 步：锭子已安全刹停！请点击「清花穿环」清净飞花并穿入钢丝圈。",
                        step2Feedback = "第 3 步：穿环完成！请点击「复位生头」建立平稳高速气圈。",
                        step3Feedback = "第 4 步：气圈圆整稳定！点击「恢复开机」验看三色灯复绿。",
                        resolvedFeedback = "排障满分！16 锭高速气圈均匀闪烁，细纱管纱平稳送往 Link 7 细络联。",
                        stopPartIds = new[] { "headstock_hmi" }, primaryPartIds = new[] { "ring_spindles" }, secondaryPartIds = new[] { "ring_spindles" },
                        pivot = new Vector3(-0.05f, 1.12f, -0.38f), yaw = 165f, pitch = 11f, dist = 4.2f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "B. 钢领脱圈",
                        redTitle = "<color=#F87171>● 红灯急停 · 钢丝圈磨损飞圈导致钢领板倾斜卡滞</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯前兆 · 钢领摩擦发热异常、钢丝圈抖动预警</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 已换新钢丝圈并校准钢领板水平</color>",
                        initialPromptRed = "第 1 步：钢领板偏斜卡滞并触发红灯报警！严禁带电撬动，请立刻「停机上锁」。",
                        initialPromptAmber = "黄灯前兆：钢丝圈超期磨损抖动，请先「停机上锁」提前换新防飞圈。",
                        stepsRed = new[] { "1. 停机上锁(LOTO)切断主电机与升降传动", "2. 取出飞脱磨损钢丝圈并换装同号新钢丝圈", "3. 校准钢领板水平度与同心度", "4. 恢复低速磨合后升至 18,500 r/min" },
                        stepsAmber = new[] { "1. 停机上锁锁定锭子与钢领板", "2. 更换磨损钢丝圈并清洁钢领跑道", "3. 复核钢领对中与张力", "4. 恢复运转验看绿灯" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "更换钢丝圈", secondaryBtnLabel = "校准钢领板",
                        violationPrimaryMsg = "高速钢领板与锭子仍在带电运行！严禁运转中碰触钢领，请先【停机上锁】！",
                        violationSecondaryMsg = "尚未换装新钢丝圈，直接复位钢领板会立刻再次飞圈断头！",
                        step1Feedback = "第 2 步：已安全停机上锁！请点击「更换钢丝圈」换装全新耐磨钢丝圈。",
                        step2Feedback = "第 3 步：钢丝圈已换好！请点击「校准钢领板」恢复水平同心。",
                        step3Feedback = "第 4 步：钢领板复位精准！点击「恢复开机」验看气圈复绿。",
                        resolvedFeedback = "排障满分！钢领跑道顺滑同心，成纱强力与条干恢复最佳状态。",
                        stopPartIds = new[] { "headstock_hmi" }, primaryPartIds = new[] { "ring_spindles" }, secondaryPartIds = new[] { "ring_spindles" },
                        pivot = new Vector3(0.25f, 1.02f, -0.38f), yaw = 164f, pitch = 12f, dist = 4.4f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "C. 集聚堵花",
                        redTitle = "<color=#F87171>● 负压告警 · 集聚网格圈积花堵塞 (负压跌至 -820Pa!)</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 集聚负压降至 -1540Pa，成纱毛羽开始抬头</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 网格圈疏通清洁，集聚负压恢复 -2450Pa</color>",
                        initialPromptRed = "第 1 步：前牵伸集聚区堆起白色堵花、负压暴跌！先点「巡检负压」定位再停机清堵。",
                        initialPromptAmber = "黄灯预警：集聚负压偏低！先点「巡检负压」确认积花位置再停机清理网格圈。",
                        stepsRed = new[] { "1. 巡检确认集聚网格圈堵花位置与 -820Pa 负压", "2. 停机上锁(LOTO)抬起前牵伸加压摇架", "3. 疏通吸风异形管并清洁多孔网格圈", "4. 恢复运转验看集聚负压重回 -2450Pa" },
                        stepsAmber = new[] { "1. 巡检确认网格圈微堵位置", "2. 停机上锁抬架清理网格圈", "3. 复压检查吸风密封良好", "4. 恢复运转验看负压绿灯" },
                        inspectFirst = true, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检负压", secondaryBtnLabel = "疏通网格圈",
                        violationPrimaryMsg = "当前步请按 SOP 顺序先定位再停机上锁清理集聚网格圈！",
                        violationSecondaryMsg = "清洁集聚纺网格圈前必须先巡检定位并【停机上锁】抬架，严禁带电操作！",
                        step1Feedback = "第 2 步：已定位网格圈堵花处！请点击「停机上锁」锁停罗拉，再点「疏通网格圈」。",
                        step2Feedback = "第 3 步：设备已停稳上锁！请点击「疏通网格圈」清净吸风槽并复位摇架。",
                        step3Feedback = "第 4 步：集聚负压恢复 -2450Pa！点击「恢复开机」验看毛羽受控。",
                        resolvedFeedback = "排障满分！集聚负压充沛稳定，纺出低毛羽高强力精品环锭细纱。",
                        stopPartIds = new[] { "headstock_hmi" }, primaryPartIds = new[] { "compact_drafting" }, secondaryPartIds = new[] { "compact_drafting" },
                        pivot = new Vector3(0.25f, 1.66f, -0.18f), yaw = 165f, pitch = 12f, dist = 4.4f
                    }
                },
                quizQuestions = new[]
                {
                    new MachineQuizQuestion
                    {
                        question = "环锭细纱机完成“高速真捻加捻 + 同步卷绕成管纱”的核心执行组合是？",
                        options = new[] { "A. 高速锭子、精密钢领与钢丝圈", "B. 往复抓棉打手与风道", "C. 顶梳与分离罗拉" },
                        correctIndex = 0, focusPartId = "ring_spindles",
                        pivot = new Vector3(0.25f, 1.12f, -0.38f), yaw = 165f, pitch = 11f, dist = 4.4f,
                        explanation = "锭子高速旋转带动钢丝圈沿钢领滑行，两者转速差实现精准卷绕，锭子每转一周加上一个真捻回。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "现代集聚纺（紧密纺）在前罗拉增设负压网格圈吸风槽的主要工艺价值是？",
                        options = new[] { "A. 收拢加捻三角区边缘纤维，大幅降低成纱毛羽并提升单纱强力", "B. 增加车间粉尘浓度", "C. 让细纱无需加捻直接成布" },
                        correctIndex = 0, focusPartId = "compact_drafting",
                        pivot = new Vector3(0.25f, 1.66f, -0.18f), yaw = 165f, pitch = 12f, dist = 4.5f,
                        explanation = "负压集聚把离散的加捻三角区压缩为紧密圆柱须条，使成纱有害毛羽降低 70% 以上且强力显著提高。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "面对 18,500 r/min 运转中的细纱单锭断头或钢领飞圈，必须遵守的安全红线是？",
                        options = new[] { "A. 先停机刹车上锁待锭子完全静止，再清花穿环或更换钢丝圈", "B. 直接用手按住飞转的钢丝圈使其停下", "C. 用金属镊子伸进运转中的皮圈钳口" },
                        correctIndex = 0, focusPartId = "ring_spindles",
                        pivot = new Vector3(0.25f, 1.12f, -0.38f), yaw = 165f, pitch = 11f, dist = 4.4f,
                        explanation = "18,500 r/min 线速度极高，带电徒手碰触钢丝圈或牵伸罗拉极易造成严重割伤和卷伤事故。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "细纱长车顶部的巡回吹吸风清洁小车往复运行的主要作用是？",
                        options = new[] { "A. 持续吹吸清除牵伸区与气圈区飞花，大幅降低飞花断头与竹节疵点", "B. 给细纱管纱进行高温烘干", "C. 替代粗细联吊轨运输粗纱" },
                        correctIndex = 0, focusPartId = "overhead_cleaner",
                        pivot = new Vector3(0.20f, 2.55f, -0.20f), yaw = 158f, pitch = 10f, dist = 5.6f,
                        explanation = "高密长车极易产生微细飞花，巡回清洁小车持续保持牵伸和锭翼洁净，是稳定低断头率的必备辅助装置。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "细纱满管集体落纱后，通过 Link 7 细络联钉盘输送带直接送往下一道工序的设备是？",
                        options = new[] { "A. ST-08 全自动络筒机", "B. ST-01 往复抓棉机", "C. ST-02 重杂除杂机" },
                        correctIndex = 0, focusPartId = "doffer_tray_out",
                        pivot = new Vector3(0.25f, 0.56f, -0.52f), yaw = 162f, pitch = 13f, dist = 4.8f,
                        explanation = "细络联将落纱后的锥形细纱管纱逐个插在钉盘上直输 ST-08 自动络筒机，完成清纱捻接卷绕成大筒子纱。"
                    }
                }
            };
        }
    }
}
