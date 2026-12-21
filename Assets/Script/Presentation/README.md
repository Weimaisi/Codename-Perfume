# 教学关布局审核说明

> 后续更新：教学关已接入 Gameplay 场景，方向键移动、Z撤回、R重置及审核HUD已完成，见 [Gameplay审核说明](../Gameplay/README.md)。下文“未接入场景/输入”和未进行PlayMode验证的描述，记录的是此前布局交付时的范围。当前运行入口显式使用 `Initialize(validateReferenceRoute: false)`，保留参考路线警告及全部实际关卡数据校验；默认 `Initialize()` 仍严格校验。

## 产物与实际配置

- 配置：`Assets/GameData/Levels/Chapter01/Level01.asset`，levelId=`c01_01`，5行3列，4个空洞，11个有效格。
- 布局：`Assets/Prefab/Levels/Chapter01/Level01Layout.prefab`，直接引用上述现有配置。
- 独立占位素材：`Assets/Prefab/Gameplay/Graybox/GrayboxShapes.asset`（方形/菱形/箭头/星星Sprite与纹理）、`GrayboxSprite.mat`（现有URP14的2D Sprite-Unlit Shader）。没有引用、复制或修改Art/Live2D素材。
- 生成时最终读取：起点(0,1)，黄桶(1,1)6步，红桶(2,0)2步；目标(3,1)橙色；星星(2,2)。桶数值读取兼容旧amount字段；本次不保存配置资产。

本次制作过程中观察到配置从旧值变化为上述值，已按最新数据生成。不会把旧的3×3 HTML第一关配置硬套到当前5×3教学关。

## Prefab层次与显示

```text
Level01Layout                  LevelLayoutView，引用教学关配置
├─ BackgroundRoot              预留整张背景图的位置，目前为空
├─ BoardRoot
│  └─ Cell_row_column × 11     CellView，行列唯一绑定
│     ├─ PlayerAnchor          角色站位，可手动校准
│     ├─ Ground                基础方格
│     ├─ PaintOverlay          访问后按当时颜色显示
│     ├─ Bucket / BucketLabel  桶颜色和可继续染色步数
│     ├─ Goal / GoalLabel      目标颜色，G或完成后的+
│     ├─ Star                  星星可见性槽
│     └─ CoordinateLabel       零基行列及起点S标记
├─ PlayerRoot
│  └─ Player                   PlayerView，箭头占位
└─ EffectsRoot                 预留局部表现，目前为空
```

空洞没有CellView。每格保留桶/目标/星星的SpriteRenderer槽，初始化按配置启用，未配置元素不显示。Prefab里没有相机、AudioListener、公共Canvas、EventSystem或输入控制器；不自动实例化到Gameplay场景。

后续已按用户制作的公共Prefab更新：11个Cell根均为 `Assets/Prefab/Gameplay/Cell.prefab` 的嵌套实例，Player为 `Assets/Prefab/Gameplay/Player.prefab` 的嵌套实例。保留每格名称、坐标、根Transform与已有手工差异；没有向公共源资产Apply或保存。首次检查发现Cell_0_1继承公共源的默认(0,0)，已仅在关卡实例恢复(0,1)的坐标Override。

统一修改公共Prefab时，实例中未覆盖的属性会继承；关卡坐标、摆放及其他已有差异保留为Overrides。不要对全部实例直接Revert All，否则可能丢失各格坐标或关卡摆放。Editor菜单 `Perfume > Layouts > Use Shared Cell And Player In Tutorial` 可做同一关的明确来源转换，已有正确嵌套来源会跳过，不解包其他Prefab，不操作当前场景。

美术后续可在Prefab Mode调整装饰、格子位置或PlayerAnchor；不要在运行时根据图片像素重算行列。逻辑位置以CellView的Row/Column为准，视觉位置用实际Transform。当前灰盒只采用居中的等距初始摆放，不宣称已与整张正式地图图像逐格对齐。

## 代码入口

- `CellView`：保存格位绑定及本格显示引用，按快照刷新路径、桶、目标和星星；不会写玩法状态。
- `PlayerView`：吸附到本格PlayerAnchor，显示朝向和当前颜色；无动画或输入。
- `LevelLayoutValidator.Validate(layout, level)`：检查漏格/重格/越界/空洞格、必需Sprite/站位、单个角色及禁止公共相机/UI重复携带。
- `LevelLayoutView.Initialize()`：严格转换配置、检查参考路线和布局，缓存格位，然后显示起点。只在显式调用时执行，不在Awake/OnValidate或打开Prefab时自动写资源。
- `LevelLayoutView.InitializeForPreview()`：专供布局编辑审核，规则数据与布局仍完整校验，未定稿参考路线的错误会显式输出Warning；不代替正常初始化。
- `LevelLayoutView.ApplyState(state)`：刷新整个快照，支持移动/Undo/Reset后的重绘；不能传入另一个LevelData实例的状态。
- `TutorialGrayboxBuilder`：Editor菜单 `Perfume > Layouts > Create Tutorial Graybox`，只创建不存在的目标资产。已有Prefab时拒绝覆盖，防止丢失手工摆放。它在独立PreviewScene构建，关闭后不保存/加载/清空用户当前场景，不使用全局SaveAssets。

后续控制器的基本调用（参考路线修正后使用正常初始化）：

```csharp
layout.Initialize();
var session = new Perfume.Core.GameSession(layout.Level);
session.Move(Perfume.Core.Direction.Down);
layout.ApplyState(session.State);
session.TryUndo();
layout.ApplyState(session.State);
```

必须使用`layout.Level`创建会话，避免Inspector配置转换产生另一个独立定义，导致误把别关状态写到当前布局。本轮未实现键盘、HUD、选关、胜利面板或可玩场景控制器，不应将本Prefab当成已完成的整关游戏。

## 已知配置问题

生成时配置中的参考路线为`D L D R R D L D`。第7步进入(3,1)时红色已经耗尽，目标要求橙色，因此正常`ToLevelData()`/`Initialize()`会拒绝此参考路线；工具首次生成尝试也曾因此被校验阻止。这条错误没有被清除或隐藏，编辑预览入口仍给出警告。

同一最终配置存在可行的7步路线，例如`D R D L L D R`，可以经过(2,2)的星星并以橙色到达目标。此项只作核对建议，不是自动替换方案；本次没有修改Reference Route、桶数值、星星或任何配置内容。请用户审核后决定如何修订教学引导路线。

## 实际验证

- Unity2022.3.60f1c1、URP14.0.12，通过UnitySkills连接项目实例`Perfume_87F5DA90`。
- Editor编译通过，新增脚本无编译错误。
- Unity Test Runner EditMode：嵌套Prefab更新后 **62/62通过，0失败、0跳过**，包括50个核心测试、5个配置测试、7个布局测试。新增检查所有Cell及Player的嵌套源路径。布局测试在独立Prefab内容中执行，不保存测试改动。
- 已验证实际配置绑定、11格覆盖、移动后桶隐藏与染色、撤回恢复、手工站位偏移保持、漏格/重格/空洞/缺引用和状态串用保护。
- 现有参考路线错误单独保留为配置问题，未伪报其通过；测试通过不代表这条路线可通关。
- 已通过Editor的PrefabUtility生成并查询Prefab；没有进入PlayMode或在正式场景操作输入，没有完成正式美术对齐、屏幕适配或游戏手感/连续动画验收。
- 既有Art/Live2D、教学关资产和.meta、场景、包及项目设置的内容摘要核对未发现本次工具修改；已有Gameplay场景未被生成器保存或清空。
