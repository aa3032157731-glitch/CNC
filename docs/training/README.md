# CNC 棉纺智能工厂 · 数字孪生与虚拟仿真实训系统

**答辩入口**　[五分钟演示](答辩演示.md) · [验证报告](验证报告.md) · [离线图文版](index.html) · [可拷贝的 Windows 包](../../Builds/Training/CNC-Windows-x64.zip) · [Windows 客户端](../../Builds/Training/Windows/CNC.exe)

在 Windows 电脑上解压完整的 `CNC-Windows-x64.zip` 后运行 `CNC.exe`。同目录下的 `CNC_Data`、`MonoBleedingEdge` 和运行库需要一同保留。首次演示从「进入产线监控」开始，进入「自动巡检」后再手动选择「03 梳棉」。

## 1　系统总体架构

![系统总体四层架构图](figures/01-layers.svg)

系统在 Unity 2022.3.62f3 的单个客户端中运行。四层按职责划分，共用原有场景、模型、材质与渲染管线。主场景以 `SimulationState` 持有本次运行的实训会话与交互模式，退出程序或重载主场景后进度清空。工艺、产量、质量和报警数据来自仿真。当前版本没有接入 PLC、数据库、服务器或数字人。

| 层次 | 实现范围 | 示例 |
| --- | --- | --- |
| 表现与交互 | 工厂面板、单机界面、视角与部件拾取 | TrainingView、TrainingUIBuilder、DigitalTwinHUD、MachineInspectionController |
| 业务逻辑 | 实训会话、结构访问、故障流程、评分、交互模式 | TrainingSessionController、FaultScenarioEngine、AssessmentEngine、InteractionModeController |
| 数字孪生仿真 | 仿真时钟、设备运动、八段输送、故障表现和距离分级 | SimulationState、FullLineMaterialFlowManager、FactoryMachineUnitBase、TrainAR 组件 |
| 数据与资源 | 工艺目录、工位课程、学习记录、三维模型和材质 | WorkshopCatalog、MachineTrainingProfile、TrainingProgress、StationEncyclopediaCatalog |

## 2　核心功能

![核心功能模块结构图](figures/02-modules.svg)

启动场景 `Play` 负责选择入口，`SampleScene` 承载九工段。主物流依次使用两段风管、三段条筒 AGV、一段粗细联吊轨、一段细络联输送带和一段跨车间 AGV。物流组件给出缓冲量，下游工位运行且缓冲低于 30% 时进入待料预警，恢复至 72% 后解除。下游停机也会退出待料状态。

| 操作 | 交互模式 | 学习记录 |
| --- | --- | --- |
| 自由漫游、鸟瞰 | Factory | 保持原记录 |
| 自动巡检 | Tour | 只切换镜头和观察工位 |
| 棉旅追踪 | Journey | 只跟随批次 |
| 手动选择工位、工艺实训入口 | Training | 打开该站记录，首次进入计入已学 |

## 3　单机实训 MVP

![MVP 教学模块架构图](figures/03-mvp.svg)

原 `UnifiedSingleMachineHUD` 仍是场景中的 MonoBehaviour，保留相机、设备、字体、精灵和旧工具入口。它负责绑定当前主机，组装会话、视图、展示协调器与观察控制器。新模块沿用项目的 C# 命名空间，逻辑分层没有引入额外程序集。

| 修改目的 | 代码入口 |
| --- | --- |
| 增加结构步骤、工况或题目 | [课程结构](../../Assets/_Project/FactoryUpgrade/Runtime/FactoryMachineCurriculum.cs) 与各工位的 Profile，例如 [ST-03](../../Assets/_Project/FactoryUpgrade/Runtime/ST03_CardingUnitAdapter.cs) |
| 修改进度、去重与重练 | [会话](../../Assets/_Project/Training/Session/TrainingSessionController.cs)、[结构学习](../../Assets/_Project/Training/Structure/StructureLearningService.cs)、[单站进度](../../Assets/_Project/Core/State/TrainingProgress.cs) |
| 修改故障处置或权重 | [排障状态机](../../Assets/_Project/Training/Faults/FaultScenarioEngine.cs)、[评分引擎](../../Assets/_Project/Training/Assessment/AssessmentEngine.cs) |
| 调整按钮、视图与业务的配合 | [场景入口](../../Assets/_Project/Scripts/UnifiedSingleMachineHUD.cs)、[Presenter](../../Assets/_Project/Presentation/Presenters/TrainingPresenter.cs)、[视图契约](../../Assets/_Project/Core/Interfaces/ITrainingView.cs)、[界面刷新](../../Assets/_Project/Presentation/Views/TrainingView.cs)、[布局](../../Assets/_Project/Presentation/Components/TrainingUIBuilder.cs) |
| 调整镜头和拾取 | [交互模式](../../Assets/_Project/Application/Interaction/InteractionModeController.cs)、[单机观察](../../Assets/_Project/Application/Interaction/MachineInspectionController.cs)、[车间相机](../../Assets/_Project/Scripts/CameraRigManager.cs) |
| 调整工厂指令和统计 | [全厂状态](../../Assets/_Project/Scripts/SimulationState.cs)、[进度事件](../../Assets/_Project/Core/Events/TrainingChanged.cs)、[物流调度](../../Assets/_Project/FactoryUpgrade/Runtime/FullLineMaterialFlowManager.cs) |

## 4　统一设备接口

![设备统一接口类图](figures/04-machines.svg)

八种设备沿用通用运动基类，ST-03 通过适配器复用原有梳棉机动画、物流与样式组件。Presenter 通过 `IFactoryMachineUnit` 取得课程、切换视图、设置高亮和故障表现。设备向物流系统提供相对产出，物流组件把供料比例传回下游。近景、简化和远景三个显示等级按距离选择，进入详细教学时目标设备切回完整显示。

实训临时接管当前主机的展示，其他主机继续遵循工厂调度。返回工厂、切换工位或确认重练时，先清理旧工况和高亮，再通过 `ApplyFactoryState` 读取最新全厂启停、局部启停、待料标记与倍速。是否运行取全厂与本工位启停的逻辑与。

## 5　教学状态与达标

![教学实训状态转换图](figures/05-states.svg)

推荐顺序是结构认知、故障排查、知识考核，学员也可以直接切换阶段。结构按访问过的步骤去重，排障按完成过的工况去重，答题只采纳每道题最近一次选择。切回排障会重新演示该工况，已完成记录及违规次数保留。点击同一零件时，状态机会结合当前步骤区分主操作和辅助操作。

**总分** = round(25 × 已学结构数 / 结构总数) + round(45 × 已完成工况数 / 工况总数) + round(30 × 答对题数 / 题目总数)。各项单独舍入，中点取偶，空项计零。

**当前通过**要求总分至少 80 分且本轮零违规。实际九站课程各含 6 项结构、3 个工况和 5 道题。完成全部结构和排障得到 70 分，再答对两题得到 82 分。将其中一道改错会降到 76 分并撤销通过。违规独立于分数，即使 100 分也可以转为未达标。

「重新实训」在考核详情内。取消时保留原记录，确认后只移除当前工位，返回工厂总览，再次进入从第一项结构开始。「下一工位」是自由导航，不能据此判断当前工位是否通过。

## 6　提交答案的调用时序

![教学交互时序图](figures/06-sequence.svg)

会话更新记录后调用评分引擎，先写入成绩快照，再发布 `TrainingChanged`。原场景中保留的已学和通过数组用于兼容旧界面。只有这两个标记变化时，总览才刷新统计，通过状态变化才产生达标或撤销日志。成绩面板展开、收起和重复查看只读取现有结果。

本轮保持渐进迁移。场景生命周期和旧工具仍通过原有入口及部分单例接入，设备课程仍由各设备提供。新的业务代码、界面和测试放在独立目录，未批量搬迁已有 Unity 资源。
