using System;
using CNC.FactoryUpgrade;

namespace CNC.DigitalTwin
{
    /// <summary>成绩快照。通过状态始终由当前总分和本轮违规次数共同决定。</summary>
    public readonly struct AssessmentResult
    {
        public readonly int Structure, Faults, Quiz, Violations;
        public int Total => Structure + Faults + Quiz;
        public bool Passed => Total >= 80 && Violations == 0;

        internal AssessmentResult(int structure, int faults, int quiz, int violations)
        {
            Structure = structure;
            Faults = faults;
            Quiz = quiz;
            Violations = violations;
        }
    }

    /// <summary>只计算当前成绩，不修改进度、界面或运行中的设备。</summary>
    public static class AssessmentEngine
    {
        // 分项单独取整，中点取偶，沿用原界面的评分口径。
        private static int Weight(int count, int length, int points) =>
            length == 0 ? 0 : (int)Math.Round((double)count * points / length);

        /// <summary>只采纳每道题最近一次选择，未作答按零分处理。</summary>
        /// <param name="p">当前工位的学习与操作记录。</param>
        /// <param name="profile">对应设备的课程，包含结构步骤、故障和题目。</param>
        /// <returns>结构、排障、答题三项分数及当前达标判定。</returns>
        public static AssessmentResult Evaluate(TrainingProgress p, MachineTrainingProfile profile)
        {
            int correct = 0;
            var questions = profile.quizQuestions;
            for (int i = 0; i < questions.Length; i++)
                if (p.quizAnswers.TryGetValue(i, out int selected) && selected == questions[i].correctIndex)
                    correct++;
            return new AssessmentResult(
                Weight(p.VisitedCount, profile.structureStages.Length, 25),
                Weight(p.CompletedFaultCount, profile.faultScenarios.Length, 45),
                Weight(correct, questions.Length, 30), p.SafetyViolations);
        }
    }
}
