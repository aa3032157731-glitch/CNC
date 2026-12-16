using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>自动络筒机的管纱喂入、卷绕与落筒演示。</summary>
    public class ST08_WindingAnimator : FactoryMachineUnitBase, IMaterialBatchProducer, IMaterialBatchConsumer
    {
        [Header("Rotating & Articulated Components")]
        public Transform[] groovedDrums;
        public Transform[] windingCones;
        public Transform[] feedCops;
        public Transform[] splicerArms;
        public Transform overheadDofferTrolley;
        public Transform[] beltFinishedCones;

        [Header("3D Fault Visuals")]
        public GameObject faultClearerRedAlarm;
        public GameObject faultSpliceFailTangle;
        public GameObject faultConeOverfill;

        [Header("Process Telemetry")]
        public float windingSpeedMpm = 1950f;
        public float airPressureMpa = 0.68f;
        public int clearerCutsPer100km = 28;
        [Range(0f, 1f)] public float coneFillLevel = 0.68f;
        [Range(0f, 1f)] public float copInputLevel = 0.76f;
        public bool externalAgvDispatchMode = true;

        private float _spliceCycle;
        private float _dofferPhase = 0.25f;
        private float _beltPhase;
        private bool _faultClearerActive;
        private bool _faultSpliceActive;
        private bool _faultOverfillActive;
        private static MachineTrainingProfile _cachedProfile;

        private static readonly Color ColMint = new Color(0.22f, 0.88f, 0.62f, 1f);
        private static readonly Color ColAmber = new Color(0.99f, 0.76f, 0.22f, 1f);
        private static readonly Color ColDanger = new Color(0.98f, 0.42f, 0.42f, 1f);

        public override int StationIndex => 7;
        public override MachineTrainingProfile Profile => _cachedProfile ?? (_cachedProfile = BuildProfile());
        public override bool SupportsDoffAction => true;
        public override string DoffButtonLabel => "自动落大筒";

        public Vector3 GetCopIntakeWorldPos() => transform.TransformPoint(new Vector3(-3.80f, 0.42f, -0.46f));
        public Vector3 GetConeOutputWorldPos() => transform.TransformPoint(new Vector3(3.65f, 0.72f, 0.56f));

        public float OutputFillProgress => coneFillLevel;
        public bool IsBatchReadyForPickup => isRunning && !_faultOverfillActive && !_faultBlockingOutput && coneFillLevel >= 0.985f;
        public Vector3 GetOutputTransferWorldPos() => GetConeOutputWorldPos();
        public void NotifyBatchPickedUp() => TriggerDoffOrResetCycle();

        public float InputSupplyLevel => copInputLevel;
        public Vector3 GetInputTransferWorldPos() => GetCopIntakeWorldPos();
        public void ReceiveReplenishedBatch()
        {
            copInputLevel = 1.0f;
            UpdateDynamicPoses(true);
        }

        public void ApplyAllImmediate(float phase = 0.30f)
        {
            _spliceCycle = phase * 6f;
            _dofferPhase = 0.25f;
            _beltPhase = phase;
            coneFillLevel = 0.68f;
            copInputLevel = 0.76f;
            UpdateDynamicPoses(true);
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void TriggerDoffOrResetCycle()
        {
            coneFillLevel = 0.16f;
            _faultOverfillActive = false;
            UpdateDynamicPoses(true);
            UpdateFaultObjects();
        }

        // 仓内观察时仍需推进络筒供料，否则车队送完首批就会停驶。
        public override void ApplyDistanceLod(int tier) => base.ApplyDistanceLod(Mathf.Min(1, tier));

        protected override void TickKinematics(float dtScaled, bool fullDetail)
        {
            if (dtScaled > 0.0001f)
            {
                float sp = windingSpeedMpm / 1950f;
                if (groovedDrums != null)
                {
                    for (int i = 0; i < groovedDrums.Length; i++)
                    {
                        if (groovedDrums[i] == null) continue;
                        if (_faultClearerActive && i == 3) continue;
                        groovedDrums[i].Rotate(680f * sp * dtScaled, 0f, 0f, Space.Self);
                    }
                }
                if (windingCones != null)
                {
                    for (int i = 0; i < windingCones.Length; i++)
                    {
                        if (windingCones[i] == null) continue;
                        if (_faultClearerActive && i == 3) continue;
                        windingCones[i].Rotate(-420f * sp * dtScaled, 0f, 0f, Space.Self);
                    }
                }

                _spliceCycle += dtScaled * 1.4f * sp;
                _dofferPhase = (_dofferPhase + dtScaled * 0.12f) % 1f;
                _beltPhase = (_beltPhase + dtScaled * 0.18f * sp) % 1f;

                if (!_faultOverfillActive && !_faultBlockingOutput)
                {
                    copInputLevel -= dtScaled * 0.065f * sp;
                    if (copInputLevel <= 0.18f) copInputLevel = 1.0f; // 链路 7 的钉盘输送带补充管纱

                    if (coneFillLevel < 1.0f)
                        coneFillLevel = Mathf.Min(1.0f, coneFillLevel + dtScaled * 0.080f * sp);
                    else if (!externalAgvDispatchMode)
                        coneFillLevel = 0.16f;
                }
            }
            UpdateDynamicPoses(fullDetail && isRunning);
            UpdateFaultObjects();
        }

        private void UpdateDynamicPoses(bool active)
        {
            if (windingCones != null)
            {
                float rScale = Mathf.Lerp(0.46f, 1.14f, coneFillLevel);
                for (int i = 0; i < windingCones.Length; i++)
                    if (windingCones[i] != null)
                        windingCones[i].localScale = new Vector3(1f, rScale, rScale);
            }
            if (feedCops != null)
            {
                float copR = Mathf.Lerp(0.42f, 1.04f, copInputLevel);
                float copH = Mathf.Lerp(0.58f, 1.00f, copInputLevel);
                for (int i = 0; i < feedCops.Length; i++)
                    if (feedCops[i] != null)
                        feedCops[i].localScale = new Vector3(copR, copH, copR);
            }
            if (splicerArms != null)
            {
                for (int i = 0; i < splicerArms.Length; i++)
                {
                    if (splicerArms[i] == null) continue;
                    float phase = Mathf.Repeat(_spliceCycle * 0.35f + i * 0.13f, 1f);
                    float swing = phase < 0.18f ? Mathf.Sin((phase / 0.18f) * Mathf.PI) * 28f : 0f;
                    splicerArms[i].localRotation = Quaternion.Euler(swing, 0f, 0f);
                }
            }
            if (overheadDofferTrolley != null)
            {
                // 抓取机构前移至局部 Z 为 -0.56、高度为 2.48 的位置
                float x = Mathf.Sin(_dofferPhase * Mathf.PI * 2f) * 2.40f + 0.35f;
                overheadDofferTrolley.localPosition = new Vector3(x, 2.48f, -0.56f);
            }
            if (beltFinishedCones != null)
            {
                int n = beltFinishedCones.Length;
                for (int i = 0; i < n; i++)
                {
                    var c = beltFinishedCones[i];
                    if (c == null) continue;
                    c.gameObject.SetActive(active);
                    if (!active) continue;
                    float u = ((i / (float)n) + _beltPhase) % 1f;
                    float x = Mathf.Lerp(-2.45f, 3.35f, u);
                    c.localPosition = new Vector3(x, 0.72f, 0.56f);
                }
            }
        }

        private void UpdateFaultObjects()
        {
            if (faultClearerRedAlarm != null) faultClearerRedAlarm.SetActive(_faultClearerActive);
            if (faultSpliceFailTangle != null) faultSpliceFailTangle.SetActive(_faultSpliceActive);
            if (faultConeOverfill != null) faultConeOverfill.SetActive(_faultOverfillActive);
        }

        public override void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved)
        {
            if (resolved)
            {
                ClearAllFaultVisuals();
                return;
            }

            _faultClearerActive = false;
            _faultSpliceActive = false;
            _faultOverfillActive = false;
            windingSpeedMpm = 1950f;
            airPressureMpa = 0.68f;
            clearerCutsPer100km = 28;

            if (scenarioIdx == 0) // 工况 A，电子清纱器连续切疵
            {
                _faultBlockingOutput = escalatedToRed && sopStep < 2;
                clearerCutsPer100km = sopStep < 2 ? (escalatedToRed ? 142 : 68) : 28;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.30f : 0.78f;
                    _faultClearerActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultClearerActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultClearerActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.55f; _faultClearerActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else if (scenarioIdx == 1) // 工况 B，捻接滑脱，先巡检
            {
                airPressureMpa = sopStep < 3 ? (escalatedToRed ? 0.38f : 0.50f) : 0.68f;
                _faultSpliceActive = sopStep < 3;
                _faultBlockingOutput = escalatedToRed && sopStep < 3;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = 0.68f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "air_splicer" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultSpliceActive = false; airPressureMpa = 0.68f;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else // 工况 C，满筒待落，先巡检
            {
                coneFillLevel = sopStep < 3 ? 0.96f : 0.16f;
                _faultOverfillActive = escalatedToRed && sopStep < 3;
                _faultBlockingOutput = escalatedToRed && sopStep < 3;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.18f : 0.85f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "grooved_drum", "cone_doffer_belt" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultOverfillActive = false; coneFillLevel = 0.16f;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }

            UpdateDynamicPoses(isRunning);
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void ClearAllFaultVisuals()
        {
            base.ClearAllFaultVisuals();
            _faultClearerActive = false;
            _faultSpliceActive = false;
            _faultOverfillActive = false;
            isRunning = true;
            speedScale = 1.0f;
            windingSpeedMpm = 1950f;
            airPressureMpa = 0.68f;
            clearerCutsPer100km = 28;
            coneFillLevel = 0.68f;
            SetFocusedParts(null);
            UpdateDynamicPoses(true);
            UpdateFaultObjects();
        }

        public override void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2)
        {
            c0 = !isRunning ? "络速 已刹停" : $"络速 {windingSpeedMpm:F0}m";
            col0 = !isRunning ? ColAmber : ColMint;

            bool badAir = airPressureMpa < 0.56f;
            c1 = badAir ? $"气压 {airPressureMpa:F2}M!" : $"气压 {airPressureMpa:F2}M";
            col1 = badAir ? ColDanger : ColMint;

            bool badCut = clearerCutsPer100km > 60;
            bool fullCone = coneFillLevel >= 0.90f;
            if (badCut) { c2 = $"切疵 {clearerCutsPer100km}!"; col2 = ColDanger; }
            else if (fullCone) { c2 = $"筒径 {coneFillLevel * 100f:F0}%!"; col2 = escalatedToRed ? ColDanger : ColAmber; }
            else { c2 = $"筒径 {coneFillLevel * 100f:F0}%"; col2 = ColMint; }
        }

        private static MachineTrainingProfile BuildProfile()
        {
            return new MachineTrainingProfile
            {
                stationIndex = 7,
                deviceName = "全自动络筒机",
                toolsTitle = "络筒机视角与剖视工具",
                overviewPivot = new Vector3(0.05f, 1.32f, -0.15f),
                overviewYaw = 166f,
                overviewPitch = 14f,
                overviewDist = 8.2f,
                structureStages = new[]
                {
                    new MachineStructureStage
                    {
                        shortName = "01 细络联供管", title = "01 · 细络联钉盘供管库与退绕区",
                        oneLine = "承接 Link 7 细络联送来的细纱管纱，经自动找头定位与张力盘高速平稳退绕。",
                        inputMat = "细纱锥形管纱", action = "自动找头 · 恒张力退绕", outputMat = "高速连续单纱流",
                        summary = "气圈破裂器有效抑制 1950 m/min 高速退绕脱圈，预清纱器与张力盘保证单纱张力均匀。",
                        factorySafety = "• 严禁运转中伸手调整气圈破裂器或张力加压片\n• 定期吹扫张力盘积尘防止纱线跳槽\n• 空管自动返回通道严禁堆放杂物",
                        partIds = new[] { "cop_magazine" },
                        pivot = new Vector3(0.25f, 0.72f, -0.45f), yaw = 164f, pitch = 13f, dist = 4.5f
                    },
                    new MachineStructureStage
                    {
                        shortName = "02 电子清纱器", title = "02 · 光电/电容双通道电子清纱器",
                        oneLine = "毫秒级在线监测 1950 m/min 飞驰单纱，精准切除粗节、细节、棉结与彩色异纤。",
                        inputMat = "高速退绕单纱", action = "光电检测 · 毫秒切疵", outputMat = "无疵洁净棉纱",
                        summary = "蓝青激光光学狭缝实时扫描纱径与异纤反射光谱，是纺纱品质把关的最后一道精密防线。",
                        factorySafety = "• 严禁使用硬物刮擦清纱器光学玻璃狭缝，须停机用无尘气枪轻吹\n• 清纱分级门限由工艺单锁定，严禁私自放宽放行疵点\n• 切刀处于带电待命状态，检修须先停锭",
                        partIds = new[] { "yarn_clearer" },
                        pivot = new Vector3(0.25f, 1.14f, -0.42f), yaw = 166f, pitch = 12f, dist = 4.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "03 空气捻接手", title = "03 · 无结空气捻接器与大小吸嘴",
                        oneLine = "清纱切疵或换管后，大小吸嘴自动抓取上下纱头送入压缩空气腔完成高强无结捻接。",
                        inputMat = "上下断裂纱头", action = "涡流解捻 · 气压无结捻接", outputMat = "强力 85%+ 无结接头",
                        summary = "0.68 MPa 洁净压缩空气驱动无结捻接，接头外观与原纱几乎一致，彻底消除传统打结织疵。",
                        factorySafety = "• 严禁在吸嘴摆臂与捻接腔自动循环期间伸手干预\n• 监控空压管路压力，低于 0.56 MPa 易出现滑脱弱捻\n• 定期检查捻接腔退捻气压与喷嘴洁净",
                        partIds = new[] { "air_splicer" },
                        pivot = new Vector3(0.25f, 1.38f, -0.40f), yaw = 165f, pitch = 12f, dist = 4.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "04 沟槽大筒子", title = "04 · 防叠沟槽滚筒与精密大筒子纱",
                        oneLine = "2000 m/min 防叠沟槽滚筒摩擦卷绕，将 10 余支管纱接成 2.2 kg 高密度大筒子纱。",
                        inputMat = "无结洁净细纱", action = "防叠交叉 · 高速大卷绕", outputMat = "无疵成品大筒子纱",
                        summary = "变频电子防叠系统打破重叠速比，形成透气均匀、边缘挺括的锥形大筒子，满足高速织造退绕。",
                        factorySafety = "• 最高红线：沟槽滚筒线速度高达 33 m/s，运转中严禁触碰滚筒与摇架\n• 发现大筒子端面塌边或网眼须立即停锭检查张力\n• 抬放摇架双手远离夹点",
                        partIds = new[] { "grooved_drum" },
                        pivot = new Vector3(0.25f, 1.78f, -0.25f), yaw = 164f, pitch = 12f, dist = 4.4f
                    },
                    new MachineStructureStage
                    {
                        shortName = "05 落筒与出筒", title = "05 · 顶部巡回落筒小车与成品出筒带",
                        oneLine = "大筒子定长满筒后，巡回落筒小车自动换空筒并将成品送上后部皮带装入 Link 8 跨车间 AGV。",
                        inputMat = "满装大筒子纱", action = "巡回自动落筒 · 装筐转运", outputMat = "成品筒筐 -> ST-09 立体库",
                        summary = "全程无需人工拔筒装筐，定长定重一致性极佳，直接对接跨车间 AGV 编队送往二号检测立体库。",
                        factorySafety = "• 自动落筒小车运行轨道严禁伸手或堆放工具\n• 巡检后部皮带防止大筒子碰撞掉筒\n• 落筒卡位先停机上锁再复位",
                        partIds = new[] { "cone_doffer_belt" },
                        pivot = new Vector3(0.30f, 2.25f, -0.10f), yaw = 156f, pitch = 14f, dist = 5.6f
                    },
                    new MachineStructureStage
                    {
                        shortName = "06 车头与灯塔", title = "06 · 智能车头风箱、HMI 与三色灯塔",
                        oneLine = "HMI 实时统计百公里切疵曲线、气压与满筒进度，三色灯塔联动全厂数字孪生。",
                        inputMat = "全机清纱与气压遥测", action = "单锭变频与质量追溯", outputMat = "三色状态灯塔",
                        summary = "集中监控清纱效率、异纤拦截次数与压缩空气压力，实现每只大筒子批次质量可追溯。",
                        factorySafety = "• 严禁屏蔽电子清纱器单锭红灯报警\n• 熟记红色蘑菇急停钮位置\n• 工艺门限由工艺员锁定，挡车工严禁私改",
                        partIds = new[] { "console_beacon" },
                        pivot = new Vector3(-3.05f, 1.25f, -0.35f), yaw = 152f, pitch = 13f, dist = 4.4f
                    }
                },
                faultScenarios = new[]
                {
                    new MachineFaultScenario
                    {
                        tabLabel = "A. 清纱红灯",
                        redTitle = "<color=#F87171>● 红灯锁锭 · 4 号清纱器连续切疵 (142 次!)</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 清纱器切疵率攀升至 68 次，疑似狭缝积花</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 光学狭缝洁净校准、清纱切疵回归正常</color>",
                        initialPromptRed = "第 1 步：4 号单锭清纱器爆红报警并堆满切疵断纱！先点「停机锁锭」严禁带电伸手。",
                        initialPromptAmber = "黄灯预警：百公里切疵升高，先点「停机锁锭」吹扫光学狭缝排除误切。",
                        stepsRed = new[] { "1. 停机锁锭(LOTO)切断 4 号单锭槽筒电机与切刀电源", "2. 清理切疵废纱并用无尘气枪轻吹光学清纱狭缝", "3. 复位清纱报警门限并试捻接头", "4. 恢复 1950 m/min 运转验看切疵回归 28 次" },
                        stepsAmber = new[] { "1. 停机锁锭确保滚筒静止", "2. 吹扫清纱器光学通道积花", "3. 复位单锭传感器并试转", "4. 恢复运转验看绿灯" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机锁锭", restartBtnLabel = "恢复开机", primaryBtnLabel = "清理光学缝", secondaryBtnLabel = "复位清纱器",
                        violationPrimaryMsg = "防叠沟槽滚筒与电子切刀仍在带电待命！运转中触碰极易割手卷伤，请先【停机锁锭】！",
                        violationSecondaryMsg = "光学狭缝积花与废纱未清理，强行复位会立即再次连续切疵红灯！",
                        step1Feedback = "第 2 步：已安全停机锁锭！请点击「清理光学缝」用无尘气流清净清纱通道。",
                        step2Feedback = "第 3 步：通道洁净无尘！请点击「复位清纱器」消除红灯并准备试车。",
                        step3Feedback = "第 4 步：清纱器复位完成！点击「恢复开机」验看百公里切疵复绿。",
                        resolvedFeedback = "排障满分！电子清纱器精准护航，源源不断卷出无疵大筒子纱。",
                        stopPartIds = new[] { "console_beacon" }, primaryPartIds = new[] { "yarn_clearer" }, secondaryPartIds = new[] { "yarn_clearer" },
                        pivot = new Vector3(-0.05f, 1.18f, -0.42f), yaw = 165f, pitch = 12f, dist = 4.0f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "B. 捻接滑脱",
                        redTitle = "<color=#F87171>● 气压告警 · 压缩气压跌至 0.38 MPa 导致空气捻接滑脱</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 捻接气压偏低 (0.50 MPa)，接头强力下降</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 气压恢复 0.68 MPa、无结捻接牢固</color>",
                        initialPromptRed = "第 1 步：压缩空气跌至 0.38 MPa，捻接腔缠出松散废纱！先点「巡检气压」定位再停机处理。",
                        initialPromptAmber = "黄灯预警：气压偏低影响无结捻接强力！先点「巡检气压」核查管路再停机排障。",
                        stepsRed = new[] { "1. 巡检确认气压表跌至 0.38 MPa 与捻接腔滑脱废纱", "2. 停机锁锭(LOTO)清理捻接腔与吸嘴废纱", "3. 切换备用气源/调压阀恢复 0.68 MPa 标准气压", "4. 复产抽检无结接头强力达原纱 85% 以上" },
                        stepsAmber = new[] { "1. 巡检气压表与气源滤水杯", "2. 停机锁锭清理捻接腔微尘", "3. 恢复 0.68 MPa 供气压力", "4. 恢复运转验看绿灯" },
                        inspectFirst = true, amberShortcutSecondary = false,
                        stopBtnLabel = "停机锁锭", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检气压", secondaryBtnLabel = "恢复稳压",
                        violationPrimaryMsg = "当前步请按 SOP 顺序先巡检气压再停机锁锭处理捻接腔！",
                        violationSecondaryMsg = "调压清腔前必须先巡检定位并【停机锁锭】，严禁在吸嘴摆动时伸手！",
                        step1Feedback = "第 2 步：已确认气压跌落与捻接滑脱！请点「停机锁锭」，再点「恢复稳压」。",
                        step2Feedback = "第 3 步：设备已停稳锁锭！请点击「恢复稳压」清废纱并恢复 0.68 MPa。",
                        step3Feedback = "第 4 步：气压已稳定至 0.68 MPa！点击「恢复开机」验看无结捻接牢固。",
                        resolvedFeedback = "排障满分！空气捻接无结牢固，大筒子纱畅通发往二号视觉检测库。",
                        stopPartIds = new[] { "console_beacon" }, primaryPartIds = new[] { "air_splicer" }, secondaryPartIds = new[] { "air_splicer" },
                        pivot = new Vector3(0.25f, 1.38f, -0.40f), yaw = 165f, pitch = 12f, dist = 4.2f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "C. 满筒待落",
                        redTitle = "<color=#F87171>● 红灯超限 · 满筒筒径达 96% 未及时落筒触发摇架限位</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯满筒预警 · 8 锭大筒子满度 96% 准备自动落筒</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 巡回落筒完成，成品已装入 Link 8 AGV 筐</color>",
                        initialPromptRed = "第 1 步：满筒摇架触限红灯！先点「巡检满筒」核查摇架姿态，再停机执行自动落筒。",
                        initialPromptAmber = "黄灯满筒预警：满度 96%！可直接点「巡回落筒」预防超限，或先巡检演练。",
                        stepsRed = new[] { "1. 巡检确认大筒子满径 96% 与摇架限位状态", "2. 停机锁锭释放限位并确认后部出筒带畅通", "3. 触发巡回小车自动落筒换上空纸管", "4. 恢复高速卷绕验看新一轮生头平稳" },
                        stepsAmber = new[] { "1. 识别黄灯满筒预警 96%", "2. 直接点「巡回落筒」平稳换空管", "3. 确认成品大筒落入后部皮带线", "4. （可切红灯演练超限排障）" },
                        inspectFirst = true, amberShortcutSecondary = true,
                        stopBtnLabel = "停机锁锭", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检满筒", secondaryBtnLabel = "巡回落筒",
                        violationPrimaryMsg = "当前步请按 SOP 顺序操作，落筒动作区严禁伸手！",
                        violationSecondaryMsg = "红灯摇架超限时必须先巡检并【停机锁锭】再执行自动落筒！",
                        step1Feedback = "第 2 步：已核查摇架限位！请点「停机锁锭」锁停槽筒，再点「巡回落筒」。",
                        step2Feedback = "第 3 步：设备已停稳！请点击「巡回落筒」换装空管并将满筒送出。",
                        step3Feedback = "第 4 步：成品大筒已平稳落带！点击「恢复开机」开始新一轮络筒。",
                        resolvedFeedback = "排障满分！成品大筒子纱正随 Link 8 跨车间 AGV 驶向二号智能检测立体库。",
                        stopPartIds = new[] { "console_beacon" }, primaryPartIds = new[] { "grooved_drum" }, secondaryPartIds = new[] { "cone_doffer_belt" },
                        pivot = new Vector3(0.25f, 1.85f, -0.25f), yaw = 160f, pitch = 13f, dist = 4.6f
                    }
                },
                quizQuestions = new[]
                {
                    new MachineQuizQuestion
                    {
                        question = "全自动络筒机在棉纺与织造之间起到“承上启下”桥梁作用的三大核心功能是？",
                        options = new[] { "A. 电子清纱除疵、空气无结捻接、防叠高速卷绕大筒子纱", "B. 将原棉包开松混棉", "C. 对棉条进行并合牵伸" },
                        correctIndex = 0, focusPartId = "yarn_clearer",
                        pivot = new Vector3(0.25f, 1.14f, -0.42f), yaw = 166f, pitch = 12f, dist = 4.2f,
                        explanation = "络筒既通过电子清纱为纺纱质量最终把关，又通过无结大卷装满足后道高速整经织造需求。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "光电/电容双通道电子清纱器若发生连续切疵红灯，正确的清理维护方式是？",
                        options = new[] { "A. 停机锁锭后用无尘气枪轻吹光学玻璃狭缝，严禁硬物刮擦", "B. 运转中用铁螺丝刀直接捅进清纱狭缝", "C. 调大清纱门限直接放行所有粗节异纤" },
                        correctIndex = 0, focusPartId = "yarn_clearer",
                        pivot = new Vector3(0.25f, 1.14f, -0.42f), yaw = 166f, pitch = 12f, dist = 4.2f,
                        explanation = "光学通道极其精密且切刀带电待命，必须停锭断电后采用无尘气流轻吹维护。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "全自动络筒机采用空气捻接器取代传统机械打结的核心优势是？",
                        options = new[] { "A. 无结头、外观接近原纱且强力可达原纱 85% 以上，减少织造断经", "B. 让纱线出现更大的疙瘩结头", "C. 完全不需要压缩空气即可工作" },
                        correctIndex = 0, focusPartId = "air_splicer",
                        pivot = new Vector3(0.25f, 1.38f, -0.40f), yaw = 165f, pitch = 12f, dist = 4.2f,
                        explanation = "涡流压缩空气解捻再抱合实现无结高强接头，是高品质织物无结疵的关键保障。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "防叠沟槽滚筒以近 2000 m/min 高速运转时，其“防叠”控制的主要目的是？",
                        options = new[] { "A. 避免纱圈重叠形成硬棱，保证大筒子高速退绕不脱圈不断头", "B. 让纱线全部叠在筒子最左端", "C. 降低大筒子卷装重量" },
                        correctIndex = 0, focusPartId = "grooved_drum",
                        pivot = new Vector3(0.25f, 1.78f, -0.25f), yaw = 164f, pitch = 12f, dist = 4.4f,
                        explanation = "电子防叠周期微调槽筒速比破坏重叠比，使筒子成形均匀透气、后道退绕极其顺畅。"
                    },
                    new MachineQuizQuestion
                    {
                        question = "成品大筒子纱从 ST-08 后部皮带线自动落筐后，将如何流转至 ST-09 检测与立体库？",
                        options = new[] { "A. 由 Link 8 跨车间 AGV 编队沿走廊爬升连廊直运二号视觉检测上料口", "B. 通过透明负压风道吹进立体库", "C. 退回 ST-01 重新抓棉开松" },
                        correctIndex = 0, focusPartId = "cone_doffer_belt",
                        pivot = new Vector3(0.30f, 2.25f, -0.10f), yaw = 156f, pitch = 14f, dist = 5.6f,
                        explanation = "Link 8 跨车间 AGV 编队满载成品大筒子纱筐，跨越两车间高差连廊直达 ST-09 AI 视觉检测隧道。"
                    }
                }
            };
        }
    }
}
