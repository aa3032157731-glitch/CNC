#if UNITY_EDITOR || CNC_TRAINING_TESTS
using System;
using System.Collections;
using CNC.FactoryUpgrade;
using CNC.TrainAR;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CNC.DigitalTwin.Tests
{
    /// <summary>在全新主场景中运行。仅用于编辑器和专用测试包，正式播放器不包含自动操作。</summary>
    public static class TrainingPlayChecks
    {
#if UNITY_EDITOR
        [UnityEditor.MenuItem("CNC/验证/实训回归（全新运行场景）")]
        public static void CheckScene()
        {
            var sim = SimulationState.Instance;
            if (!Application.isPlaying || sim == null || sim.GetLearnedCount() != 0)
                throw new InvalidOperationException("请从生产监控进入全新车间后再运行回归。");
            sim.StartCoroutine(Run((ok, message) =>
            {
                if (!ok) throw new InvalidOperationException(message);
                Debug.Log("PASS " + message);
            }));
        }
#endif
        private static void Click(string name)
        {
            var go = GameObject.Find(name);
            if (go == null) throw new InvalidOperationException("当前界面未找到按钮 " + name);
            go.GetComponent<Button>().onClick.Invoke();
        }

        /// <summary>检查巡检、九工位实训和重练隔离。可向独立测试包注入分辨率与截图回调。</summary>
        public static IEnumerator Run(Action<bool, string> check, Action<int, int> size = null, Action<string> capture = null)
        {
            var sim = SimulationState.Instance;
            var hud = UnifiedSingleMachineHUD.Instance;
            var rig = CameraRigManager.Instance;
            var line = FullLineMaterialFlowManager.Instance;
            var overview = DigitalTwinHUD.Instance;
            var summary = GameObject.Find("TrainingSummary").GetComponent<TextMeshProUGUI>();
            check(line.link1Duct && line.link2Duct && line.link3Agv && line.link4Agv && line.link5Agv &&
                line.link6Rail && line.link7Conveyor && line.link8CrossHallAgv, "八段物流全部绑定");
            check(summary.text.Contains("已学 0/9") && !summary.isTextTruncated, "初始统计");
            // 固定三档缓冲量，让八个实际输送组件和主机调度器各更新一帧。
            // 在两个阈值之间仍应维持预警，只有缓冲恢复充足时才清除。
            foreach (float fill in new[] { 0.08f, 0.5f, 1f })
            {
                line.link1Duct.ductFillFactor = line.link2Duct.ductFillFactor = fill;
                line.link3Agv.bufferLevel = line.link4Agv.bufferLevel = line.link5Agv.bufferLevel = fill;
                line.link6Rail.lineFillLevel = line.link7Conveyor.beltFillLevel = line.link8CrossHallAgv.fleetFlowFactor = fill;
                yield return null;
                for (int k = 0; k < 8; k++)
                {
                    bool recovered = fill == 1f;
                    float feed = line.GetUnit(k + 1).UpstreamFeedFactor;
                    check(line.stationStarved[k + 1] == !recovered &&
                        (recovered ? feed > 0.85f : feed < 0.8f),
                        $"物流 {k + 1} 缓冲 {fill:P0} 下游供料及待料标志");
                }
            }
            foreach (var mode in new[] { CameraViewMode.BirdEyeOrbit, CameraViewMode.FirstPersonWalk })
            {
                rig.SetViewMode(mode);
                yield return null;
                check(sim.Interaction.Mode == InteractionMode.Factory && !hud.IsActive &&
                    sim.GetLearnedCount() == 0 && sim.GetQuizPassedCount() == 0, mode + " 不计分");
            }
            // 保留真实飞行插值和超时切站，仅缩短每站停留时长。
            float dwell = rig.tourDwellSeconds;
            rig.tourDwellSeconds = 0.15f;
            rig.SetViewMode(CameraViewMode.AutoTour);
            for (int i = 0; i < 9; ++i)
            {
                float deadline = Time.realtimeSinceStartup + 4f;
                while (sim.Interaction.Station != i && Time.realtimeSinceStartup < deadline) yield return null;
                yield return null;
                check(sim.Interaction.Mode == InteractionMode.Tour && sim.Interaction.Station == i &&
                    !hud.IsActive && !rig.ExternalCameraControl && sim.GetLearnedCount() == 0 &&
                    sim.GetQuizPassedCount() == 0, "巡检不计分 ST-" + (i + 1).ToString("00"));
            }
            // 最后一次自动换站后才算完成第九段飞行。
            float end = Time.realtimeSinceStartup + 4f;
            while (sim.Interaction.Station == 8 && Time.realtimeSinceStartup < end) yield return null;
            rig.tourDwellSeconds = dwell;
            check(sim.Interaction.Station == 0 && sim.GetLearnedCount() == 0 &&
                sim.GetQuizPassedCount() == 0, "自动巡检完成一圈");
            var batch = BatchJourneyController.Instance;
            batch.StartJourney(.5f, true);
            yield return null;
            check(sim.Interaction.Mode == InteractionMode.Journey && sim.GetLearnedCount() == 0, "追踪不计分");
            batch.StopJourney();
            overview.btnModeTeaching.onClick.Invoke();
            yield return null;
            check(hud.IsActive && hud.ActiveStationIndex == 0 && sim.GetLearnedCount() == 1, "教学入口");
            hud.ExitToFactory();
            sim.SetSimSpeed(2);
            sim.ToggleStationRun(2);
            rig.SetViewMode(CameraViewMode.AutoTour);
            overview.flowNodeButtons[2].onClick.Invoke();
            size?.Invoke(1920, 1080);
            yield return null;
            check(hud.IsActive && sim.Interaction.TrainingStation == 2 && sim.GetLearnedCount() == 2,
                "巡检中手动进入梳棉实训");
            Click("TrainingStage1");
            hud.OnFaultPrimaryAction();
            yield return null;
            check(hud.Progress.SafetyViolations == 1, "违规记录");
            capture?.Invoke("st03_violation");
            Click("TrainingStage2");
            hud.SetDetailsOpen(true);
            yield return null;
            Click("Btn_重新实训");
            yield return null;
            capture?.Invoke("st03_retry");
            Click("Btn_取消");
            check(hud.Progress.SafetyViolations == 1 && hud.IsActive, "取消重练保留记录");
            Click("Btn_重新实训");
            Click("Btn_确认重练");
            yield return null;
            check(sim.GetLearnedCount() == 1 && sim.stationLearned[0] && !sim.stationLearned[2] &&
                sim.Training.GetProgress(2) == null && sim.Training.GetProgress(0) != null &&
                !hud.IsActive && !line.GetUnit(2).IsRunning && line.GetUnit(2).SpeedScale == 2f &&
                sim.Interaction.Mode == InteractionMode.Factory && overview.hudMainContainer.activeInHierarchy,
                "重练只清除梳棉记录，恢复局部停机和倍速");
            sim.ToggleStationRun(2);
            sim.ToggleGlobalRun();
            rig.FocusStation(2, true);
            check(hud.Progress.Module == TrainingModule.Structure && hud.Progress.SafetyViolations == 0 &&
                hud.Progress.AnsweredCount == 0 && hud.Progress.CompletedFaultCount == 0, "重练从结构页开始");
            hud.ExitToFactory();
            check(!line.GetUnit(2).IsRunning && !sim.isRunning && sim.simSpeed == 2, "退出时全厂暂停仍有效");
            sim.ToggleGlobalRun();
            sim.SetSimSpeed(1);
            int[] order = { 2, 0, 1, 3, 4, 5, 6, 7, 8 };
            foreach (int i in order)
            {
                rig.FocusStation(i, true);
                yield return null;
                var course = hud.ActiveUnit.Profile;
                check(hud.ActiveUnit == line.GetUnit(i) && course.structureStages.Length == 6 &&
                    course.faultScenarios.Length == 3 && course.quizQuestions.Length == 5, "设备与课程一致 " + i);
                Click("TrainingStage0");
                for (int k = 0; k < course.structureStages.Length; ++k) hud.SelectUnitStructureStage(k, true);
                if (i == 2) { yield return null; capture?.Invoke("st03_structure"); }
                Click("TrainingStage1");
                for (int k = 0; k < course.faultScenarios.Length; ++k)
                {
                    var sc = course.faultScenarios[k];
                    hud.StartUnitFault(k, !sc.amberShortcutSecondary, true);
                    if (!sc.amberShortcutSecondary)
                    {
                        if (sc.inspectFirst) hud.OnFaultPrimaryAction();
                        hud.OnFaultStopOrRestart();
                        if (!sc.inspectFirst) hud.OnFaultPrimaryAction();
                    }
                    // 复用零件的工况须能从三维拾取得到与按钮一致的下一步。
                    var part = sc.secondaryPartIds[0];
                    var resolved = FaultScenarioEngine.Resolve(hud.Progress, sc, part);
                    check(resolved == FaultAction.Secondary, $"工位 {i + 1} 工况 {k + 1} 识别辅助操作部件");
                    hud.OnFaultSecondaryAction();
                    if (!sc.amberShortcutSecondary) hud.OnFaultStopOrRestart();
                }
                Click("TrainingStage2");
                for (int k = 0; k < 5; ++k)
                {
                    hud.SelectUnitQuiz(k, true);
                    int answer = course.quizQuestions[k].correctIndex;
                    hud.SubmitUnitQuizChoice(answer);
                    if (i == 2 && k == 1)
                    {
                        check(hud.Progress.Result.Total == 82 && sim.stationQuizPassed[i], "82 分达标");
                        hud.SubmitUnitQuizChoice((answer + 1) % 3);
                        check(hud.Progress.Result.Total == 76 && !sim.stationQuizPassed[i], "76 分撤销");
                        hud.SubmitUnitQuizChoice(answer);
                    }
                }
                check(hud.Progress.Result.Total == 100 && sim.stationQuizPassed[i], "结构排障答题闭环 " + i);
                if (i == 2)
                {
                    int logs = sim.eventLogs.Count;
                    hud.SelectUnitQuiz(4, true);
                    hud.SetDetailsOpen(false);
                    hud.SetDetailsOpen(true);
                    check(logs == sim.eventLogs.Count, "重开成绩不刷日志");
                    // 编辑器菜单只测游戏窗口的实际尺寸，测试包可额外提供多分辨率渲染回调。
                    var sizes = size == null ? new[] { new Vector2Int(Screen.width, Screen.height) } :
                        new[] { new Vector2Int(1366,768), new Vector2Int(2560,1440),
                            new Vector2Int(2560,1080), new Vector2Int(1920,1080) };
                    foreach (var resolution in sizes)
                    {
                        size?.Invoke(resolution.x, resolution.y);
                        yield return null;
                        yield return null;
                        Canvas.ForceUpdateCanvases();
                        var retry = GameObject.Find("Btn_重新实训").GetComponent<RectTransform>();
                        var bounds = RectTransformUtility.CalculateRelativeRectTransformBounds(
                            retry.GetComponentInParent<Canvas>().transform, retry);
                        var rect = ((RectTransform)retry.GetComponentInParent<Canvas>().transform).rect;
                        check(rect.Contains(bounds.min) && rect.Contains(bounds.max) && retry.rect.height > 20,
                            "重练按钮在画布内 " + resolution);
                        var title = GameObject.Find("Btn_下一题 →").GetComponentInChildren<TextMeshProUGUI>();
                        check(!title.isTextTruncated && title.textInfo.lineCount == 1, "下一工位单行显示 " + resolution);
                        capture?.Invoke("st03_score_" + resolution.x + "x" + resolution.y);
                    }
                    hud.ExitToFactory();
                    yield return null;
                    check(summary.text.Contains("当前通过 1/9") && !summary.isTextTruncated, "总览显示当前通过");
                    capture?.Invoke("training_summary");
                    rig.FocusStation(i, true);
                    Click("TrainingStage1");
                    hud.StartUnitFault(0, true, true);
                    hud.OnFaultPrimaryAction();
                    check(hud.Progress.Result.Total == 100 && !sim.stationQuizPassed[i], "满分后违规撤销");
                    hud.ExitToFactory();
                    check(summary.text.Contains("当前通过 0/9"), "总览同步撤销");
                }
            }
            hud.ExitToFactory();
            check(sim.GetLearnedCount() == 9 && sim.GetQuizPassedCount() == 8, "九个工位独立累计");
            rig.SetViewMode(CameraViewMode.AutoTour);
            for (int i = 1; i < 9; ++i) rig.NextTourStation();
            check(sim.GetLearnedCount() == 9 && sim.GetQuizPassedCount() == 8, "再次巡检保留原成绩");
            rig.SetViewMode(CameraViewMode.FirstPersonWalk);
            yield return null;
        }
    }
}
#endif
