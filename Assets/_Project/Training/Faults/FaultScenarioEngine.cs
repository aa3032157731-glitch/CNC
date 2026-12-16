using System;
using CNC.FactoryUpgrade;

namespace CNC.DigitalTwin
{
    public enum FaultAction { StopOrRestart, Primary, Secondary }

    /// <summary>按课程中的操作顺序推进故障。只处理训练规则，由展示层把步骤映射到三维动作。</summary>
    internal static class FaultScenarioEngine
    {
        internal static void Begin(TrainingProgress p, MachineFaultScenario scenario, int index, bool red)
        {
            // 重置工况只重放动画，不撤销已完成的工况或清除违规。
            p.faultIdx = index;
            p.escalatedToRed = red;
            p.faultSopStep = 0;
            p.faultStopped = p.faultResolved = p.lastWasViolation = false;
            p.faultFeedback = red ? scenario.initialPromptRed : scenario.initialPromptAmber;
        }

        /// <summary>结合工况和当前步骤把三维部件标识映射为操作。无关部件返回空值，不改变进度。</summary>
        internal static FaultAction? Resolve(TrainingProgress p, MachineFaultScenario sc, string partId)
        {
            bool Matches(string[] ids) => ids != null && Array.IndexOf(ids, partId) >= 0;
            // 同一部件可能同时承担清理和复位。只有辅助操作已经可执行时才优先匹配它。
            // 其余情况保留原始按钮语义，由 Apply 判定违规或顺序提示。
            bool secondaryDue = p.Step == 2 || (sc.amberShortcutSecondary && !p.escalatedToRed);
            if (secondaryDue && Matches(sc.secondaryPartIds)) return FaultAction.Secondary;
            if (Matches(sc.stopPartIds)) return FaultAction.StopOrRestart;
            if (Matches(sc.primaryPartIds)) return FaultAction.Primary;
            if (Matches(sc.secondaryPartIds)) return FaultAction.Secondary;
            return null;
        }

        /// <summary>返回违规提示。普通顺序提示不会增加违规次数，已解决的故障不重复计分。</summary>
        internal static string Apply(TrainingProgress p, MachineFaultScenario sc, FaultAction action)
        {
            if (p.faultResolved) return null;
            p.lastWasViolation = false;
            int step = p.faultSopStep;
            if (action == FaultAction.StopOrRestart)
            {
                int stopStep = sc.inspectFirst ? 1 : 0;
                if (step == stopStep)
                {
                    p.faultStopped = true;
                    p.faultSopStep++;
                    p.faultFeedback = sc.inspectFirst ? sc.step2Feedback : sc.step1Feedback;
                }
                else if (step == 3 && !sc.amberShortcutSecondary)
                    Complete(p, sc);
                else if (step == 0 && sc.inspectFirst)
                    p.faultFeedback = $"提示：请先点「{sc.primaryBtnLabel}」确认异常，再执行停机上锁。";
            }
            else if (action == FaultAction.Primary)
            {
                if (!sc.inspectFirst && !p.faultStopped)
                    return Violate(p, sc.violationPrimaryMsg);
                if (step == (sc.inspectFirst ? 0 : 1))
                {
                    p.faultSopStep++;
                    p.faultFeedback = sc.inspectFirst ? sc.step1Feedback : sc.step2Feedback;
                }
            }
            else if (action == FaultAction.Secondary)
            {
                // 允许预防处置的工况仅在黄灯时跳过前置动作。红灯仍需完成停机和清理。
                if (sc.amberShortcutSecondary && (!p.escalatedToRed || step >= 2))
                    Complete(p, sc);
                else if (!p.faultStopped)
                    return Violate(p, sc.violationSecondaryMsg);
                else if (step < 2)
                    p.faultFeedback = $"提示：请先点「{sc.primaryBtnLabel}」，再执行「{sc.secondaryBtnLabel}」。";
                else if (step == 2)
                {
                    p.faultSopStep = 3;
                    p.faultFeedback = sc.step3Feedback;
                }
            }
            return null;
        }

        private static string Violate(TrainingProgress p, string message)
        {
            p.lastWasViolation = true;
            p.safetyViolations++;
            return message ?? "当前操作不符合本工况的处置顺序。";
        }

        private static void Complete(TrainingProgress p, MachineFaultScenario sc)
        {
            p.faultStopped = false;
            p.faultResolved = true;
            p.faultSopStep = 4;
            p.passedFaults.Add(p.faultIdx);
            p.faultFeedback = sc.resolvedFeedback;
        }
    }
}
