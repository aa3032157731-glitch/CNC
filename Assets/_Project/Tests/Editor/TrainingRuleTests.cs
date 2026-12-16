using System;
using CNC.FactoryUpgrade;
using UnityEditor;
using UnityEngine;

namespace CNC.DigitalTwin.Tests
{
    /// <summary>在编辑器菜单或批处理运行。使用内存课程，不打开或保存用户场景。</summary>
    public static class TrainingRuleTests
    {
        [MenuItem("CNC/验证/实训规则")]
        public static void Run()
        {
            var course = new MachineTrainingProfile
            {
                structureStages = new MachineStructureStage[6],
                faultScenarios = new[] {
                    new MachineFaultScenario { violationPrimaryMsg = "顺序错误" },
                    new MachineFaultScenario { inspectFirst = true },
                    new MachineFaultScenario { amberShortcutSecondary = true }
                },
                quizQuestions = new MachineQuizQuestion[3]
            };
            for (int i = 0; i < course.quizQuestions.Length; ++i)
                course.quizQuestions[i] = new MachineQuizQuestion { options = new[]{"甲","乙"}, correctIndex = 0 };
            var session = new TrainingSessionController();
            int changes = 0;
            session.Changed += e => ++changes;
            session.Enter(0, course);
            session.Visit(0);
            session.Enter(2, course);
            var p = session.Current;
            for (int i = 0; i < 6; ++i) session.Visit(i);
            session.Visit(0);
            Check(p.VisitedCount == 6 && p.Result.Structure == 25, "结构去重");
            session.BeginFault(0, true);
            session.Act(FaultAction.StopOrRestart);
            session.Act(FaultAction.Secondary);
            Check(p.Step == 1 && p.SafetyViolations == 0, "已停机，缺步骤只提示");
            session.Act(FaultAction.Primary);
            session.Act(FaultAction.Secondary);
            session.Act(FaultAction.StopOrRestart);
            session.Act(FaultAction.Primary);
            Check(p.CompletedFaultCount == 1 && p.SafetyViolations == 0, "普通工况及重复操作");
            session.BeginFault(1, true);
            session.Act(FaultAction.StopOrRestart);
            Check(p.Step == 0, "先巡检工况");
            session.Act(FaultAction.Primary);
            session.Act(FaultAction.StopOrRestart);
            session.Act(FaultAction.Secondary);
            session.Act(FaultAction.StopOrRestart);
            session.BeginFault(2, false);
            session.Act(FaultAction.Secondary);
            Check(p.CompletedFaultCount == 3 && p.Result.Total == 70 && !p.Result.Passed, "黄灯预防处置");
            session.BeginFault(2, true);
            session.Act(FaultAction.StopOrRestart);
            session.Act(FaultAction.Primary);
            session.Act(FaultAction.Secondary);
            Check(p.Step == 4 && p.CompletedFaultCount == 3, "红灯处置与同工况去重");
            session.Answer(0);
            Check(p.Result.Total == 80 && p.Result.Passed, "临界分数");
            int n = changes;
            session.Answer(0);
            session.SelectQuestion(0);
            Check(n == changes, "重复浏览不通知");
            session.Answer(1);
            Check(!p.Result.Passed && p.Result.Total == 70, "改答撤销");
            session.Answer(0);
            session.BeginFault(0, true);
            session.Act(FaultAction.Primary);
            Check(p.Result.Total == 80 && !p.Result.Passed && p.SafetyViolations == 1, "违规撤销");
            session.Leave();
            session.Enter(2, course);
            Check(session.Current == p, "换站保留");
            session.ResetCurrent();
            Check(session.GetProgress(2) == null && session.GetProgress(0).VisitedCount == 1, "重练隔离");
            session.Enter(2, course);
            Check(session.Current.Result.Total == 0 && session.Current.SafetyViolations == 0, "新一轮记录");
            Debug.Log("CNC 实训规则验证全部通过");
        }

        private static void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException("实训规则验证失败 " + name);
            Debug.Log("PASS " + name);
        }
    }
}
