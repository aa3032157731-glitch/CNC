using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>往复抓棉机的运动与教学数据。将棉包余量映射为高度，使抓棉臂随棉面下降。</summary>
    public class ST01_BaleOpenerAnimator : FactoryMachineUnitBase
    {
        [Header("Moving Mechanical Parts")]
        public Transform gantryCarriage;
        public Transform[] carriageWheels;
        public Transform pluckingArmElevator;
        public Transform beaterRollerA;
        public Transform beaterRollerB;
        public Transform[] baleTopLayers;

        [Header("Dynamic Material Flow")]
        public Transform[] pluckedTufts;
        public Transform[] riserCottonFlocks;

        [Header("3D Fault Visuals")]
        public GameObject faultWireSparkBurst;
        public GameObject faultDuctCottonPlug;
        public GameObject faultRailCottonHeap;

        [Header("Motion Parameters")]
        public float railTravelHalfSpan = 3.25f;
        public float carriageCycleSpeed = 0.24f;
        public float beaterRpm = 960f;
        public float suctionPressurePa = -580f;
        public float pluckDepthMm = 3.5f;
        [Range(0.2f, 1f)] public float baleBatchRemain = 0.88f;

        private float _carriagePhase = 0.03f;
        private float _tuftPhase;
        private float _riserPhase;
        private bool _faultSparkActive;
        private bool _faultPlugActive;
        private bool _faultRailJamActive;
        private static MachineTrainingProfile _cachedProfile;

        private static readonly Color ColMint = new Color(0.22f, 0.88f, 0.62f, 1f);
        private static readonly Color ColAmber = new Color(0.99f, 0.76f, 0.22f, 1f);
        private static readonly Color ColDanger = new Color(0.98f, 0.42f, 0.42f, 1f);

        public override int StationIndex => 0;
        public override MachineTrainingProfile Profile => _cachedProfile ?? (_cachedProfile = BuildProfile());
        public override bool SupportsDoffAction => true;
        public override string DoffButtonLabel => "排包换批";

        public Vector3 GetSuctionOutletWorldPos() => transform.TransformPoint(new Vector3(-4.65f, 2.55f, 0.58f));

        public void ApplyAllImmediate(float phase = 0.03f)
        {
            _carriagePhase = phase;
            _tuftPhase = phase;
            _riserPhase = phase;
            UpdateCarriageAndBales(0f);
            UpdatePluckedTufts(true);
            UpdateRiserFlocks(true);
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void TriggerDoffOrResetCycle()
        {
            _carriagePhase = 0.08f;
            baleBatchRemain = 1.0f;
            UpdateCarriageAndBales(0f);
        }

        public void SetBaleRemainImmediate(float remain01, float carriagePhase = 0.15f)
        {
            baleBatchRemain = Mathf.Clamp(remain01, 0.24f, 1.0f);
            _carriagePhase = carriagePhase;
            UpdateCarriageAndBales(0f);
            UpdatePluckedTufts(true);
        }

        protected override void TickKinematics(float dtScaled, bool fullDetail)
        {
            if (dtScaled > 0.0001f)
            {
                _carriagePhase = (_carriagePhase + dtScaled * carriageCycleSpeed) % 1f;
                _tuftPhase = (_tuftPhase + dtScaled * 1.15f) % 1f;
                _riserPhase = (_riserPhase + dtScaled * 0.92f) % 1f;

                float rotDeg = dtScaled * (beaterRpm / 960f) * 340f;
                if (beaterRollerA != null) beaterRollerA.Rotate(0f, 0f, -rotDeg, Space.Self);
                if (beaterRollerB != null) beaterRollerB.Rotate(0f, 0f, +rotDeg, Space.Self);

                UpdateCarriageAndBales(dtScaled);
            }

            UpdatePluckedTufts(fullDetail && isRunning && !_faultPlugActive);
            UpdateRiserFlocks(fullDetail && isRunning && !_faultPlugActive);
            UpdateFaultObjects();
        }

        private void UpdateCarriageAndBales(float dtScaled)
        {
            // 用正弦函数在轨道两端之间平滑往复
            float angle = _carriagePhase * Mathf.PI * 2f;
            float xPos = Mathf.Sin(angle) * railTravelHalfSpan;
            float velDir = Mathf.Cos(angle);

            if (gantryCarriage != null)
            {
                var p = gantryCarriage.localPosition;
                gantryCarriage.localPosition = new Vector3(xPos, p.y, p.z);
            }

            if (carriageWheels != null && dtScaled > 0f)
            {
                float wheelSpin = velDir * dtScaled * 180f;
                for (int i = 0; i < carriageWheels.Length; i++)
                    if (carriageWheels[i] != null) carriageWheels[i].Rotate(0f, 0f, -wheelSpin, Space.Self);
            }

            // 持续减少棉包余量
            if (dtScaled > 0f && !_faultPlugActive && !_faultRailJamActive)
            {
                baleBatchRemain -= dtScaled * 0.038f;
                if (baleBatchRemain <= 0.26f)
                    baleBatchRemain = 1.0f;
            }

            // 升降机构跟随棉包顶面
            if (pluckingArmElevator != null)
            {
                // 底面高 0.09，满包高 0.80，按余量插值
                float baleTopY = 0.09f + 0.80f * baleBatchRemain;
                float armTargetLocalY = Mathf.Clamp(baleTopY + 0.14f - 0.18f, 0.36f, 1.08f);
                float depthOffset = Mathf.Lerp(0f, -0.05f, Mathf.InverseLerp(2.5f, 8.0f, pluckDepthMm));
                float bob = Mathf.Sin(angle * 2f) * 0.018f;
                pluckingArmElevator.localPosition = new Vector3(0f, armTargetLocalY + depthOffset + bob, 0f);
            }

            // 同步缩放 14 个棉包
            if (baleTopLayers != null)
            {
                int n = baleTopLayers.Length;
                for (int i = 0; i < n; i++)
                {
                    var b = baleTopLayers[i];
                    if (b == null) continue;
                    float bx = Mathf.Lerp(-3.75f, 3.75f, i / (float)Mathf.Max(1, n - 1));
                    float proximity = Mathf.Clamp01(1f - Mathf.Abs(bx - xPos) / 1.4f);
                    float yScale = Mathf.Clamp(baleBatchRemain - proximity * 0.05f - (i % 3) * 0.015f, 0.22f, 1.0f);
                    b.localScale = new Vector3(1f, yScale, 1f);
                }
            }
        }

        private void UpdatePluckedTufts(bool active)
        {
            if (pluckedTufts == null) return;
            float cx = gantryCarriage != null ? gantryCarriage.localPosition.x : 0f;
            float armWorldY = pluckingArmElevator != null ? (0.18f + pluckingArmElevator.localPosition.y) : 1.06f;
            int n = pluckedTufts.Length;
            for (int i = 0; i < n; i++)
            {
                var t = pluckedTufts[i];
                if (t == null) continue;
                t.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((i / (float)n) + _tuftPhase) % 1f;
                // 棉束起点跟随打手的实际高度
                float zLocal = Mathf.Lerp(-0.72f, +0.38f, u);
                float yLocal = armWorldY - 0.08f + Mathf.Sin(u * Mathf.PI) * 0.16f + u * 0.08f;
                float xJitter = Mathf.Sin(i * 11.7f + u * 5f) * 0.22f;
                t.localPosition = new Vector3(cx + xJitter, yLocal, zLocal);
                t.localRotation = Quaternion.Euler(u * 240f, i * 41f, u * 180f);
                float fade = Mathf.Clamp01(u * 8f) * Mathf.Clamp01((1f - u) * 7f);
                t.localScale = Vector3.one * (0.80f + 0.28f * Mathf.Sin(i * 3.1f)) * fade;
            }
        }

        private void UpdateRiserFlocks(bool active)
        {
            if (riserCottonFlocks == null) return;
            int n = riserCottonFlocks.Length;
            for (int i = 0; i < n; i++)
            {
                var f = riserCottonFlocks[i];
                if (f == null) continue;
                f.gameObject.SetActive(active);
                if (!active) continue;
                float u = ((i / (float)n) + _riserPhase) % 1f;
                float y = Mathf.Lerp(0.45f, 2.46f, u);
                float spiralX = Mathf.Cos(u * 10f + i * 2.1f) * 0.08f;
                float spiralZ = Mathf.Sin(u * 10f + i * 2.1f) * 0.08f;
                f.localPosition = new Vector3(-4.65f + spiralX, y, 0.58f + spiralZ);
                f.localRotation = Quaternion.Euler(u * 300f, i * 53f, 0f);
                float fade = Mathf.Clamp01(u * 8f) * Mathf.Clamp01((1f - u) * 8f);
                f.localScale = Vector3.one * (0.9f + 0.3f * Mathf.Abs(Mathf.Sin(i * 2.7f))) * fade;
            }
        }

        private void UpdateFaultObjects()
        {
            float pulse = Application.isPlaying ? (0.85f + 0.25f * Mathf.Sin(Time.time * 18f)) : 1.0f;
            if (faultWireSparkBurst != null)
            {
                faultWireSparkBurst.SetActive(_faultSparkActive);
                if (_faultSparkActive)
                {
                    float cx = gantryCarriage != null ? gantryCarriage.localPosition.x : 0f;
                    faultWireSparkBurst.transform.localPosition = new Vector3(cx, 1.08f, -1.08f);
                    faultWireSparkBurst.transform.localScale = Vector3.one * (1.38f * pulse);
                    if (Application.isPlaying) faultWireSparkBurst.transform.Rotate(0f, 220f * Time.deltaTime, 140f * Time.deltaTime);
                }
            }
            if (faultDuctCottonPlug != null)
            {
                faultDuctCottonPlug.SetActive(_faultPlugActive);
                if (_faultPlugActive)
                    faultDuctCottonPlug.transform.localScale = Vector3.one * (0.96f + 0.06f * Mathf.Sin(Time.time * 10f));
            }
            if (faultRailCottonHeap != null)
            {
                faultRailCottonHeap.SetActive(_faultRailJamActive);
            }
        }

        public override void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved)
        {
            if (resolved)
            {
                ClearAllFaultVisuals();
                return;
            }

            _faultSparkActive = false;
            _faultPlugActive = false;
            _faultRailJamActive = false;
            suctionPressurePa = -580f;
            pluckDepthMm = 3.5f;
            beaterRpm = 960f;

            if (scenarioIdx == 0) // 工况 A，铁丝异物引起火花
            {
                _faultBlockingOutput = true;
                if (sopStep == 0)
                {
                    _carriagePhase = 0.012f; // 将小车移到故障特写镜头的中心
                    UpdateCarriageAndBales(0f);
                    isRunning = true; speedScale = escalatedToRed ? 0.25f : 0.75f;
                    _faultSparkActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultSparkActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultSparkActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.42f; _faultSparkActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else if (scenarioIdx == 1) // 工况 B，风道堵塞导致负压下降
            {
                _faultBlockingOutput = sopStep < 2;
                suctionPressurePa = sopStep < 2 ? (escalatedToRed ? -140f : -310f) : -575f;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = escalatedToRed ? 0.30f : 0.80f;
                    _faultPlugActive = true;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    isRunning = false; _faultPlugActive = true;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 2)
                {
                    isRunning = false; _faultPlugActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = true; speedScale = 0.55f; _faultPlugActive = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            else // 工况 C，下刀过深与轨道积花，先巡检
            {
                pluckDepthMm = sopStep < 3 ? (escalatedToRed ? 8.2f : 6.4f) : 3.5f;
                _faultRailJamActive = sopStep < 3;
                _faultBlockingOutput = escalatedToRed && sopStep < 3;
                if (sopStep == 0)
                {
                    isRunning = true; speedScale = 0.65f;
                    beaconState = escalatedToRed ? CardingBeaconState.RedAlarm : CardingBeaconState.AmberWarning;
                }
                else if (sopStep == 1)
                {
                    SetFocusedParts(new[] { "bale_array", "plucking_arm" });
                }
                else if (sopStep == 2)
                {
                    isRunning = false;
                    beaconState = CardingBeaconState.AmberWarning;
                }
                else
                {
                    isRunning = false; _faultRailJamActive = false; pluckDepthMm = 3.5f;
                    beaconState = CardingBeaconState.AmberWarning;
                }
            }
            UpdateFaultObjects();
            UpdateBeaconVisuals();
        }

        public override void ClearAllFaultVisuals()
        {
            base.ClearAllFaultVisuals();
            _faultSparkActive = false;
            _faultPlugActive = false;
            _faultRailJamActive = false;
            isRunning = true;
            speedScale = 1.0f;
            beaterRpm = 960f;
            suctionPressurePa = -580f;
            pluckDepthMm = 3.5f;
            SetFocusedParts(null);
            UpdateFaultObjects();
        }

        public override void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0, out string c1, out Color col1, out string c2, out Color col2)
        {
            c0 = !isRunning ? "打手 已刹停" : $"打手 {beaterRpm:F0}r";
            col0 = !isRunning ? ColAmber : ColMint;

            bool badPress = suctionPressurePa > -400f;
            c1 = badPress ? $"负压 {suctionPressurePa:F0}Pa!" : $"负压 {suctionPressurePa:F0}Pa";
            col1 = badPress ? ColDanger : ColMint;

            bool badDepth = pluckDepthMm > 5.0f;
            c2 = badDepth ? $"下刀 {pluckDepthMm:F1}mm!" : $"下刀 {pluckDepthMm:F1}mm";
            col2 = badDepth ? ColDanger : ColMint;
        }

        private static MachineTrainingProfile BuildProfile()
        {
            return new MachineTrainingProfile
            {
                stationIndex = 0,
                deviceName = "往复抓棉机",
                toolsTitle = "抓棉机视角与剖视工具",
                overviewPivot = new Vector3(-0.35f, 1.15f, -0.10f),
                overviewYaw = 166f,
                overviewPitch = 14f,
                overviewDist = 9.2f,
                structureStages = new[]
                {
                    new MachineStructureStage
                    {
                        shortName = "01 排包棉阵", title = "01 · 多批交叉排包原棉阵",
                        oneLine = "14 包不同产地批次原棉按比例交叉排列；排包前必须彻底清除打包铁丝与塑料绳。",
                        inputMat = "多批紧压原棉包", action = "交叉混配 · 逐层剥离", outputMat = "均匀混合原棉层",
                        summary = "通过多批次交叉排包实现全线纤维强力、长度与成熟度均一，消除后续成纱色差与横档。",
                        factorySafety = "• 严禁铁丝、包装带、石块随棉包入阵，防止打手火花起火\n• 棉包顶面须尽量齐平，防止打手啃包产生大块棉团\n• 补包作业必须先停机挂牌并确认红外光栅生效",
                        partIds = new[] { "bale_array" },
                        pivot = new Vector3(0.45f, 0.72f, -0.58f), yaw = 162f, pitch = 15f, dist = 6.2f
                    },
                    new MachineStructureStage
                    {
                        shortName = "02 轨道机车", title = "02 · 往复行走轨道与龙门机车",
                        oneLine = "双工字钢轨与齿轮齿条驱动龙门小车往复扫描棉包；运转中严禁跨越安全护栏。",
                        inputMat = "行程限位指令", action = "平稳往复 · 自动折返", outputMat = "全长均匀抓棉扫描",
                        summary = "变频减速电机驱动高刚性龙门机车沿钢轨自动往复折返，换向时升降塔精准下刀 3～4 mm。",
                        factorySafety = "• 红线：往复机车自动行走力矩大，运转中严禁跨入抓棉通道\n• 巡检：定时清除钢轨及齿条上的积花防止打滑跑偏\n• 联锁：端部行程开关失效须立即停机报修",
                        partIds = new[] { "rail_gantry" },
                        pivot = new Vector3(0.10f, 1.15f, 0.45f), yaw = 168f, pitch = 13f, dist = 5.4f
                    },
                    new MachineStructureStage
                    {
                        shortName = "03 锯齿打手", title = "03 · 半剖抓棉臂与双锯齿打手",
                        oneLine = "双高速对转锯齿打手按“勤抓少抓”原则剥取细小棉束；严禁运转时伸手入抓棉臂。",
                        inputMat = "原棉包表层", action = "勤抓少抓 · 高速开松", outputMat = "细小松散棉束",
                        summary = "960 r/min 对转锯齿打手配合压棉肋条，将紧压原棉包逐层抓取成轻小均匀的纤维棉束。",
                        factorySafety = "• 最高红线：锯齿打手高速旋转杀伤力极强，严禁运转中开罩清花\n• 工艺：严格遵循“勤抓少抓”，严禁私自加大下刀深度啃包\n• 听诊：闻及金属摩擦或火花声立即拍下 HMI 急停",
                        partIds = new[] { "plucking_arm" },
                        pivot = new Vector3(0.25f, 1.08f, -0.45f), yaw = 162f, pitch = 12f, dist = 4.4f
                    },
                    new MachineStructureStage
                    {
                        shortName = "04 吸棉风道", title = "04 · 负压密封吸棉道与透明立管",
                        oneLine = "稳定 -580 Pa 负压气流将棉束吸入立管直送 ST-02；透过透明观察窗可直视飞棉。",
                        inputMat = "抓起细棉束", action = "负压气力悬浮输送", outputMat = "连续棉束气流 -> ST-02",
                        summary = "柔性密封带随小车密封滑行，将抓棉臂吸出的松散棉束经立管与高架透明风道直送重杂除杂机。",
                        factorySafety = "• 巡检：透过立管透明观察窗确认棉束悬浮流畅、无滞留积棉\n• 报警：风压跌破 -400 Pa 即为堵棉前兆，严禁继续强行抓棉\n• 防火：风道配备火星探测联锁，遇火花立即停机排烟",
                        partIds = new[] { "suction_duct" },
                        pivot = new Vector3(-4.20f, 1.55f, 0.30f), yaw = 152f, pitch = 12f, dist = 4.8f
                    },
                    new MachineStructureStage
                    {
                        shortName = "05 安全光栅", title = "05 · 红外安全光栅与防撞缓冲器",
                        oneLine = "四周红外光幕实时守护抓棉通道，人员误闯即刻触发全机联锁刹停。",
                        inputMat = "红外光幕检测", action = "毫秒级越界急停保护", outputMat = "安全联锁停机信号",
                        summary = "四柱式工业安全光幕与轨道两端液压/橡胶缓冲器形成双重物理与光电安全防线。",
                        factorySafety = "• 红线：严禁遮挡、短接或屏蔽红外安全光栅发射柱\n• 班前检查：每次换班排包前测试光栅遮挡自停功能是否灵敏\n• 通道管理：棉包区周边禁止堆放工具杂物",
                        partIds = new[] { "safety_curtain" },
                        pivot = new Vector3(2.85f, 0.95f, -0.85f), yaw = 150f, pitch = 14f, dist = 5.6f
                    },
                    new MachineStructureStage
                    {
                        shortName = "06 电控灯塔", title = "06 · 智能电控柜、HMI 与三色灯塔",
                        oneLine = "HMI 实时监控打手转速、风压与下刀深度；遇异物火花或堵棉第一时间拍急停。",
                        inputMat = "传感器遥测数据", action = "PLC 闭环调度与告警", outputMat = "三色灯塔状态指示",
                        summary = "集成变频控制、火星探测联锁与三色警示灯塔（绿=正常、黄=预警、红=报警停机）。",
                        factorySafety = "• 看灯响应：黄灯预警及时核查风压与下刀，红灯报警立即断电排查\n• 急停位置：熟记操作侧红色蘑菇急停钮位置\n• 权限：打手转速与混棉配比由工艺单锁定",
                        partIds = new[] { "control_tower" },
                        pivot = new Vector3(-3.85f, 1.38f, -0.45f), yaw = 150f, pitch = 12f, dist = 4.5f
                    }
                },
                faultScenarios = new[]
                {
                    new MachineFaultScenario
                    {
                        tabLabel = "A. 异物火花",
                        redTitle = "<color=#F87171>● 红灯火警 · 打包铁丝卷入打手产生金属火花</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯异响 · 打手区检测到硬物摩擦前兆</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 铁丝异物已清除、火警复位</color>",
                        initialPromptRed = "第 1 步：打手区迸发橙色火花！立即点「停机断电」锁停打手与风机防起火。",
                        initialPromptAmber = "黄灯异响前兆：立即点「停机断电」排查铁丝异物，避免发展为风道火灾。",
                        stepsRed = new[] { "1. 立即停机断电(LOTO)切断打手与吸风", "2. 确认静止后打开抓棉臂清除铁丝异物", "3. 复位火星探测器并慢速空转检验", "4. 确认无异响后恢复正常自动抓棉" },
                        stepsAmber = new[] { "1. 停机断电(LOTO)锁定机车与打手", "2. 排查棉包表层及打手锯齿清除硬物", "3. 复位火星探测联锁并低速复测", "4. 恢复正常运转验看三色灯复绿" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机断电", restartBtnLabel = "恢复开机", primaryBtnLabel = "清除铁丝", secondaryBtnLabel = "复位联锁",
                        violationPrimaryMsg = "高速锯齿打手仍在旋转！严禁带电伸手掏取铁丝，请先【停机断电】！",
                        violationSecondaryMsg = "尚未停机清除铁丝异物，严禁直接复位强行开机！",
                        step1Feedback = "✓ 已断电锁机并阻断助燃风流！第 2 步：点击「清除铁丝」取出异物。",
                        step2Feedback = "✓ 铁丝已安全取出、火花熄灭！第 3 步：点击「复位联锁」低速复检。",
                        step3Feedback = "✓ 火星探测联锁已复位且运转平稳！第 4 步：点击「恢复开机」验收。",
                        resolvedFeedback = "✓ 工况 A 通关！抓棉机已安全复产，点击右侧进入工况 B。",
                        stopPartIds = new[] { "control_tower" }, primaryPartIds = new[] { "plucking_arm" }, secondaryPartIds = new[] { "control_tower", "plucking_arm" },
                        pivot = new Vector3(0.25f, 1.15f, -0.35f), yaw = 160f, pitch = 13f, dist = 5.4f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "B. 风道堵棉",
                        redTitle = "<color=#F87171>● 红灯报警 · 吸棉立管堵棉、负压骤降至 -140 Pa</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 吸棉风压偏弱(-310 Pa)棉团滞留</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 透明风道畅通、负压恢复 -580 Pa</color>",
                        initialPromptRed = "第 1 步：透明立管已堆满白色堵棉团！请先点「停机断电」再开窗清堵。",
                        initialPromptAmber = "黄灯负压预警：吸棉立管开始积棉，请先点「停机断电」及时清理防彻底堵死。",
                        stepsRed = new[] { "1. 停机断电(LOTO)停止小车行走与打手", "2. 打开透明立管检视门清理堵棉团", "3. 启动滤尘吸风确认负压回升 -580 Pa", "4. 恢复自动抓棉观察棉束流畅上升" },
                        stepsAmber = new[] { "1. 停机断电(LOTO)停止抓棉喂入", "2. 清理立管滞留棉块并检查密封带", "3. 复测吸棉负压稳定至 -580 Pa", "4. 恢复抓棉验看下游 ST-02 供棉正常" },
                        inspectFirst = false, amberShortcutSecondary = false,
                        stopBtnLabel = "停机断电", restartBtnLabel = "恢复开机", primaryBtnLabel = "清理堵棉", secondaryBtnLabel = "复测风压",
                        violationPrimaryMsg = "未停机锁电严禁强开负压吸棉管检视门！请先点击【停机断电】！",
                        violationSecondaryMsg = "堵棉团尚未清除，负压无法建立，请先停机清堵！",
                        step1Feedback = "✓ 抓棉机已安全锁停！第 2 步：点击「清理堵棉」取出透明立管堵团。",
                        step2Feedback = "✓ 立管堵棉已清空！第 3 步：点击「复测风压」确认负压恢复 -580 Pa。",
                        step3Feedback = "✓ 风压已稳定 -580 Pa！第 4 步：点击「恢复开机」恢复清梳联供棉。",
                        resolvedFeedback = "✓ 工况 B 通关！棉束重新顺畅飞向 ST-02，点击进入工况 C。",
                        stopPartIds = new[] { "control_tower" }, primaryPartIds = new[] { "suction_duct" }, secondaryPartIds = new[] { "suction_duct", "control_tower" },
                        pivot = new Vector3(-4.15f, 1.48f, 0.25f), yaw = 150f, pitch = 13f, dist = 5.2f
                    },
                    new MachineFaultScenario
                    {
                        tabLabel = "C. 啃包积花",
                        redTitle = "<color=#F87171>● 红灯过载 · 下刀 8.2mm 过深啃包 & 轨道积花卡滞</color>",
                        amberTitle = "<color=#FBBF24>● 黄灯预警 · 下刀偏深(6.4mm)抓出粗大棉块</color>",
                        resolvedTitle = "<color=#34D399>● 绿灯恢复 · 恢复 3.5mm 勤抓少抓工艺</color>",
                        initialPromptRed = "第 1 步：轨道堆满撕扯大棉块！请先点「巡检包面」确认啃包原因，再停机调参清轨。",
                        initialPromptAmber = "黄灯预警：棉束明显偏大，请先点「巡检包面」确认后停机恢复 3.5 mm 下刀深度。",
                        stepsRed = new[] { "1. 巡检棉包表面与轨道积花确认过深啃包", "2. 停机挂牌上锁(LOTO)锁定行走机车", "3. 清理轨道积花并校回 3.5mm 勤抓少抓", "4. 恢复自动运行验收棉束细腻均匀" },
                        stepsAmber = new[] { "1. 巡检棉包表面确认抓棉深度偏大", "2. 停机挂牌上锁(LOTO)锁定抓棉臂", "3. 将下刀深度校回标准 3.5mm", "4. 恢复运转验看三色灯复绿" },
                        inspectFirst = true, amberShortcutSecondary = false,
                        stopBtnLabel = "停机上锁", restartBtnLabel = "恢复开机", primaryBtnLabel = "巡检包面", secondaryBtnLabel = "清轨校深",
                        violationPrimaryMsg = "请按规范顺序先巡检确认。",
                        violationSecondaryMsg = "严禁在龙门机车运转中跨入轨道清花或调下刀！请先【停机上锁】！",
                        step1Feedback = "✓ 已确认下刀超标导致啃包！第 2 步：点击「停机上锁」锁停行走机车。",
                        step2Feedback = "✓ 机车已断电锁停！第 3 步：点击「清轨校深」清除积花并校回 3.5 mm。",
                        step3Feedback = "✓ 轨道已净、下刀已复归 3.5 mm！第 4 步：点击「恢复开机」验收。",
                        resolvedFeedback = "✓ 工况 C 通关！往复抓棉机全工况达标，点击进入上岗考核。",
                        stopPartIds = new[] { "control_tower" }, primaryPartIds = new[] { "bale_array", "plucking_arm" }, secondaryPartIds = new[] { "rail_gantry", "plucking_arm" },
                        pivot = new Vector3(0.45f, 1.05f, -0.35f), yaw = 162f, pitch = 14f, dist = 6.4f
                    }
                },
                quizQuestions = new[]
                {
                    new MachineQuizQuestion
                    {
                        question = "第 1/5 题 往复抓棉机在清花工序中必须遵循的核心工艺原则是？",
                        options = new[] { "A. 重抓深抓以加快单次消耗", "B. 勤抓少抓，降低单次抓深以提高开松混和度", "C. 停掉吸风靠重力自然落棉" },
                        correctIndex = 1,
                        explanation = "“勤抓少抓”（通常下刀 3～4 mm）能抓出细小轻薄的棉束，极大提升后续除杂与梳棉质量并防止风道堵塞。",
                        focusPartId = "plucking_arm", pivot = new Vector3(0.25f, 1.08f, -0.45f), yaw = 162f, pitch = 12f, dist = 4.6f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 2/5 题【安全红线】发现抓棉打手卷入打包铁丝并触发火星报警时，第一步应？",
                        options = new[] { "A. 立即停机断电切断打手与吸风，静止后再清除铁丝", "B. 保持吸风高速抽走火花", "C. 直接跨过光栅用手拽出铁丝" },
                        correctIndex = 0,
                        explanation = "金属撞击火花极易顺着高速气力风道点燃棉束引发重大火灾，必须立即断电停机阻断风流再彻底排查。",
                        focusPartId = "control_tower", pivot = new Vector3(-3.85f, 1.38f, -0.45f), yaw = 150f, pitch = 12f, dist = 4.8f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 3/5 题 原棉包排列采用多批次、多产地交叉排包的主要目的是？",
                        options = new[] { "A. 仅为了视觉整齐好看", "B. 实现充分均匀混棉，稳定全线成纱强力与色泽", "C. 降低车间照明能耗" },
                        correctIndex = 1,
                        explanation = "抓棉小车往复同时抓取 14+ 个不同批次原棉包，是天然原棉性能波动均匀化的第一道关键防线。",
                        focusPartId = "bale_array", pivot = new Vector3(0.45f, 0.72f, -0.58f), yaw = 162f, pitch = 15f, dist = 6.2f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 4/5 题【安全红线】向抓棉通道补充新原棉包时，关于安全光栅的规范要求是？",
                        options = new[] { "A. 用纸板挡住光栅让机车继续跑另一半", "B. 必须先停机挂牌上锁并确认光栅联锁有效后再进场", "C. 趁机车走到另一端时快速跑进去摆包" },
                        correctIndex = 1,
                        explanation = "往复机车自动换向力矩大，严禁人机共域作业或屏蔽安全光栅，补包前必须严格停机挂牌。",
                        focusPartId = "safety_curtain", pivot = new Vector3(2.85f, 0.95f, -0.85f), yaw = 150f, pitch = 14f, dist = 5.6f
                    },
                    new MachineQuizQuestion
                    {
                        question = "第 5/5 题 透过透明吸棉立管发现棉束停滞且 HMI 显示负压从 -580Pa 骤降至 -140Pa，说明？",
                        options = new[] { "A. 吸棉管道发生堵棉或风机故障，须停机清理", "B. 原棉品质特别好阻力小", "C. 只需加大打手下刀深度即可冲通" },
                        correctIndex = 0,
                        explanation = "负压骤降伴随观察窗棉束滞留是典型风道堵棉征兆，必须立即停机清堵，切忌继续深抓加重堵塞。",
                        focusPartId = "suction_duct", pivot = new Vector3(-4.20f, 1.55f, 0.30f), yaw = 152f, pitch = 12f, dist = 4.8f
                    }
                }
            };
        }
    }
}
