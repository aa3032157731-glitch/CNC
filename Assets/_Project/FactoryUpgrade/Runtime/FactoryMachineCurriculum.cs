using System;
using CNC.TrainAR;
using UnityEngine;

namespace CNC.FactoryUpgrade
{
    /// <summary>结构步骤对应的工艺说明、部件标识和观察视角。</summary>
    [Serializable]
    public struct MachineStructureStage
    {
        public string shortName;
        public string title;
        public string oneLine;
        public string inputMat;
        public string action;
        public string outputMat;
        public string summary;
        public string factorySafety;
        public string[] partIds;
        public Vector3 pivot;
        public float yaw;
        public float pitch;
        public float dist;
    }

    /// <summary>描述操作次序、不同等级的处置路径及对应反馈。</summary>
    [Serializable]
    public struct MachineFaultScenario
    {
        public string tabLabel;            // 场景页签，如异物火花
        public string redTitle;
        public string amberTitle;
        public string resolvedTitle;
        public string initialPromptRed;
        public string initialPromptAmber;
        public string[] stepsRed;          // 红灯故障的四步提示
        public string[] stepsAmber;        // 黄灯预警的四步提示

        public bool inspectFirst;          // 为真时先巡检，再停机上锁、校调和复机
        public bool amberShortcutSecondary;// 黄灯时可直接执行预防处置，红灯仍需完成前置步骤

        public string stopBtnLabel;        // 停机按钮
        public string restartBtnLabel;     // 复机按钮
        public string primaryBtnLabel;     // 主操作，如巡检或清理
        public string secondaryBtnLabel;   // 辅助操作，如复位或校调

        public string violationPrimaryMsg;
        public string violationSecondaryMsg;

        public string step1Feedback;       // 停机或巡检后的反馈
        public string step2Feedback;       // 清理或上锁后的反馈
        public string step3Feedback;       // 复位或校调后的反馈
        public string resolvedFeedback;

        public string[] stopPartIds;       // 点击这些部件等同于停机或复机
        public string[] primaryPartIds;    // 触发主操作的部件
        public string[] secondaryPartIds;  // 触发辅助操作的部件

        public Vector3 pivot;
        public float yaw;
        public float pitch;
        public float dist;
    }

    /// <summary>单选题及答题时要聚焦的部件。</summary>
    [Serializable]
    public struct MachineQuizQuestion
    {
        public string question;
        public string[] options;
        public int correctIndex;
        public string explanation;
        public string focusPartId;
        public Vector3 pivot;
        public float yaw;
        public float pitch;
        public float dist;
    }

    /// <summary>一个工位的教学内容与视角预设，不保存学员进度。</summary>
    public class MachineTrainingProfile
    {
        public int stationIndex;
        public string deviceName;
        public string toolsTitle;
        public Vector3 overviewPivot;
        public float overviewYaw;
        public float overviewPitch;
        public float overviewDist;
        public MachineStructureStage[] structureStages; // 结构认知步骤
        public MachineFaultScenario[] faultScenarios;   // 故障工况
        public MachineQuizQuestion[] quizQuestions;     // 考核题目
    }

    /// <summary>九个工位的统一设备契约。实训、物流调度和距离分级通过此接口访问设备，各机型负责具体动作。</summary>
    public interface IFactoryMachineUnit
    {
        int StationIndex { get; }
        Transform MachineRoot { get; }
        MachineTrainingProfile Profile { get; }

        TrainARViewMode CurrentViewMode { get; }
        bool IsRunning { get; set; }
        float SpeedScale { get; set; }
        float UpstreamFeedFactor { get; set; } // 上游供料比例，范围为 0 到 1
        float OutputDeliveryRate { get; }      // 向下游输送的相对流量，范围为 0 到 1

        bool SupportsDoffAction { get; }
        string DoffButtonLabel { get; }
        bool SupportsStyleSwitch { get; }
        string StyleButtonLabel { get; }

        void SetViewMode(TrainARViewMode mode);
        void SetFocusedParts(string[] partIds);
        string ResolvePartIdFromCollider(Transform hitTransform);

        /// <summary>根据教学状态设置机械动作和故障标记，设备本身不累计成绩。</summary>
        /// <param name="scenarioIdx">当前设备课程中的工况序号，从零开始。</param>
        /// <param name="escalatedToRed">是否为红灯报警，假表示黄灯预警。</param>
        /// <param name="sopStep">已推进的操作步骤，0 为初始工况，4 为完成。</param>
        /// <param name="resolved">是否已完成本次处置。</param>
        void ApplyFaultVisuals(int scenarioIdx, bool escalatedToRed, int sopStep, bool resolved);
        void ClearAllFaultVisuals();
        void GetHmiChips(int scenarioIdx, bool escalatedToRed, bool resolved,
            out string c0, out Color col0,
            out string c1, out Color col1,
            out string c2, out Color col2);

        void TriggerDoffOrResetCycle();
        void ToggleVisualStyle();
        void ApplyDistanceLod(int lodTier); // 0 为完整显示，1 为简化，2 为远距休眠
    }
}
