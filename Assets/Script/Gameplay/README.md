# 教学关可玩版本审核说明

## 运行方式

打开 `Assets/Scenes/Gameplay.unity`，点击 Unity Play，再点击 Game 窗口使其获得焦点。

- 方向键：每次按下移动一格，长按不连续移动。
- Z：撤回一步，包括位置、朝向、染色、桶、目标与星星状态。
- R：重置本关；左上角也有撤回和重置按钮。
- 通关后仍可撤回或重置；非法移动不会增加步数或撤回记录。

当前教学关可按“下、右、下、左、左、下、右”拾取星星并以橙色完成目标，共7步。该路线仅作审核用，没有写回关卡配置。

## 实现及文件

- `TutorialGameController.cs`：场景入口，实例化现有 `Level01Layout.prefab`，读取其现有 `LevelDefinition` 创建 `GameSession`。命令处理后以快照刷新布局；负责运行时相机取景和旧展示对象的隐藏/恢复。
- `TutorialKeyboardInput.cs`：读取项目已启用的 Legacy Input，将方向键、Z、R转成控制器命令；失焦或按住系统组合键时不处理。
- `TutorialHud.cs`：本阶段审核用 IMGUI 状态面板，显示步数、目标、星星、颜色、剩余染色步数和操作反馈；不是正式美术UI。
- `Perfume.Gameplay.asmdef`：运行时场景组件程序集，依赖已有 Core、Data、Presentation。
- `../Editor/Layouts/TutorialGameplayInstaller.cs`：场景接入工具，菜单 `Perfume > Gameplay > Install Tutorial In Gameplay Scene`。已执行，无须再次运行；重复入口会拒绝安装。只保存指定 Gameplay 场景。
- `../Tests/PlayMode/TutorialGameplayTests.cs`：实际场景加载、可通关路线、非法移动、撤回/重置及组件停用/恢复回归测试。

Gameplay 场景仅新增 `TutorialGameplay` 入口和 `LevelRoot` 容器；布局在运行时实例化，不另存一套 Cell/Player。原有15个展示根对象保留，教学运行时暂时隐藏，停用入口时恢复原状态。相机调整也只在运行时生效，停用时恢复。

`LevelLayoutView.Initialize()` 仍默认严格检查参考路线。控制器明确调用 `Initialize(validateReferenceRoute: false)`：规则数据、格位与资源引用仍必须通过校验，参考路线错误输出 Warning，不阻止玩家自由解题。没有改动核心移动规则。

## 实际验证与范围

- Unity 2022.3.60f1c1、URP 14.0.12；通过 unity-skills 的本地 Unity Editor 接口完成编译、场景安装及 Test Runner 检查，结合 computer-use 实际操作 Game 窗口。
- Editor 编译通过；EditMode **62/62**、PlayMode **4/4**，均0失败、0跳过。
- 已实际按方向键完成7步通关，星星1/1、目标1/1；验证 Z 回到初始状态、R 从通关状态恢复起点/桶/目标/星星。
- 没有修改 Art、Live2D、教学关配置、Cell/Player公共Prefab、关卡布局Prefab、既有.meta、项目设置或依赖。未改 Build Settings；当前验证目标为 Editor 中直接打开 Gameplay 运行。

最终摘要检查发现运行验证令 `runInBackground` 自动变为1；已只恢复该项为0，并确认整个 `ProjectSettings.asset` 与任务开始时的SHA256完全一致。

## 保留问题

配置现有参考路线 `D L D R R D L D` 第7步到目标时颜色不符，仍会产生明确警告；请审核后决定是否更换配置路线。当前星星只计本局拾取，不存档、不兑换；没有新增选关、下一关、正式结算UI、移动动画或音效。本版本使用现有布局灰盒，不宣称完成正式地图背景对齐或全屏幕比例适配。
