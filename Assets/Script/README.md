# Perfume 核心代码审核说明

核心规则以当前HTML Demo为基础，按用户后续要求新增星星配置及本局拾取，不再保留Hint提示文字。本轮仅修改 `Assets/Script` 下代码、测试和说明，没有创建或修改场景、Prefab、关卡.asset或美术。三关配置仅作为测试样本，不代表已定稿关卡。

## 目录与职责

代码直接放在 `Assets/Script/Core`、`Assets/Script/Data` 和 `Assets/Script/Tests` 下，不再保留额外的Perfume父目录。程序集名称与命名空间仍使用Perfume前缀；目录移动保留各资源原有.meta及GUID，不改变模块依赖或代码行为。

| 目录 | 程序集 | 职责 |
| --- | --- | --- |
| Core | Perfume.Core，无UnityEngine引用 | 坐标/颜色、只读关卡、配置校验、不可变状态、移动和会话撤回 |
| Core/Session | 同上 | GameSession持有当前局面和有效移动历史 |
| Data | Perfume.Data，引用Core和UnityEngine | LevelDefinition提供Inspector静态数据入口，转换为独立LevelData |
| Tests/Editor | Perfume.Core.Tests，仅Editor测试程序集 | 当前Demo回归样本、规则/恢复测试和Inspector适配测试 |

主要入口：

- `LevelData(...)`：构造并校验关卡。数组/集合会复制为只读数据；配置错误抛出带levelId和字段/坐标的ArgumentException。
- `new GameSession(level)`：起点初始化和自动拾桶。
- `session.Move(Direction.Right)`：返回MoveResult；合法移动提交一次，非法移动返回错误码并保持同一个原状态及历史。
- `session.State`：只读局面，含Position/Ink/Heading/Path/ReachedGoalIds/CollectedStars/Won/StepCount。
- `session.TryUndo()`、`session.Reset()`：撤回有效一步，或重新初始化当前关。快照内部没有可写外泄集合，因此保留旧不可变实例即可完整恢复，无须增量逆运算。
- `session.IsStuck`：只检查四个邻格，不是全盘无解判断；不会锁定撤回和重置。
- `LevelValidator.ValidateReferenceRoute(level)`：可选验证参考路线；LevelData构造只校验格式及引用位置，LevelDefinition转换时还会校验已填写路线是否通关。空路线表示尚未提供提示。
- `LevelDefinition.ToLevelData()`：Inspector数据转换；不修改配置资产、不保存运行局面。后续可在已授权目录通过 `Create > Perfume > Level Definition` 创建配置，本批没有创建任何.asset。
- `LevelData.Stars`、`HasStar(position)`：静态星星坐标列表及查询。Inspector中Stars每项填写零基Row/Column；列表为空表示无星星。
- `MoveResult.CollectedStar`：本次成功移动拾到的星星坐标；没有拾取时为null，非法输入不会产生拾取反馈。
- `LevelState.CollectedStars`、`CollectedStarCount`：本局已拾星星的只读位置列表与数量。
- `LevelState.HasCollectedStar(position)`、`IsStarAvailable(position)`：供表现层读取，决定星星显示/隐藏；查询本身不产生拾取。

```csharp
using Perfume.Core;

var level = new LevelData("test", "规则测试", 1, 2,
    new GridPosition(0, 0),
    new[] { new BucketDefinition(new GridPosition(0, 0), PigmentColor.Red, 1) },
    new[] { new GoalDefinition("red-goal", new GridPosition(0, 1), ColorMask.Red) },
    stars: new[] { new GridPosition(0, 1) });
var session = new GameSession(level);
MoveResult result = session.Move(Direction.Right); // 当前格内部红量1、显示0，仍可通关
bool pickedStar = result.CollectedStar.HasValue; // true；同时经过目标和星星
session.TryUndo(); // 恢复起点、油漆及目标格的星星，当前本局收集量归0
```

## 本批规则口径

桶配置字段现为 `paintSteps`，Inspector显示为 **Paint Steps**，核心属性为 `BucketDefinition.PaintSteps`。原字段 `amount` 通过 `FormerlySerializedAs` 保留读取兼容，不需要重新填写已有配置；原始HTML中的amount命名不变。

Hint字段及运行数据属性已移除，改为Stars位置配置。旧提示文字不能转换成星星坐标，不使用FormerlySerializedAs进行不同类型迁移。现有关卡资产未被本轮代码改写；未配置Stars的关卡按无星星处理，需要在Inspector按设计填写位置。Reference Route仍可作为测试/参考路线，不要求经过全部星星。原HTML与早期Docs中的提示文字只代表原Demo参考。

## 星星的当前最小规则

- 每个配置坐标放一颗星星，无需额外填写数量/面值；不得越界、重复或位于空洞/墙。可与起点、桶和目标同格。
- 合法抵达即拾取一次，与当前油漆颜色无关；无色也可拾取，错色目标上的星星也随有效落格拾取。星星不改变油漆、步数成本、目标判断和通关条件，不需要收齐才通关，也不增加计分。
- 起点属于已访问路径，因此起点星星初始化时自动拾取，不消耗一步、没有撤回历史。重置恢复初态时，起点星星仍为已拾取，其他星星恢复未拾取。
- 拾取状态纳入不可变LevelState，由访问路径与星星位置推导。撤回一步恢复此前星星状态，重新走到该格再拾取，本局数量不会重复叠加；重置清空非起点收集状态。不同GameSession互不污染，配置资产不被写入。
- 当前星星仅为路线引导收集物，CollectedStarCount是本局数量，**不是账户货币余额**。没有存档、跨关累计、通关奖励入账、兑换或图鉴解锁。本轮不预设重复通关是否重复发放，后续货币规则定稿后再独立接入。
- 表现层以后可在MoveResult.CollectedStar有值时播放反馈，并始终按State.IsStarAvailable重绘可见性；撤回/重置后同样整帧重绘。初始化起点星星从State读取，不依赖移动反馈。尚未创建星星Sprite/Prefab/UI或自动场景布置功能。

零基Row向下、Column向右；不是世界坐标。显示锚点与整张背景图如何绑定，将由后续布局Prefab/View实现，核心不从Transform判断格子。

每有效步先将各色内部量减1并钳制为0，再拾桶加PaintSteps+1。`Ink.GetRemainingSteps(color)`是HUD数字，`Ink.Mask`按内部量>0混色，不能用HUD数字判断当前格颜色。路径保留抵达时颜色，无色仍可移动。同色叠加，目标精确mask匹配，全部完成才Won。

错色目标暂保持Demo行为：本次移动有效，WrongGoal=true，不记录完成，不硬锁后续动作；因格子不可重访，玩家需撤回或重置。该行为待用户审核，不视为已确认的新规则。移动本身无时间/动画/输入节流，展示层以后处理；不默认排队玩家命令。

配置校验允许起点桶，禁止起点/目标/空洞/墙互相重叠；桶不得占目标/空洞/墙，目标ID唯一。预先检查累计油漆整数上限，不照搬Web编辑器12×12或桶步数99限制；不在运行时穷举求解。

## 验证与当前限制

本机Unity2022.3.60f1c1附带Mono/C#编译器，按C#9和警告视为错误编译Core、Data及测试。Data使用本机实际UnityEngine程序集引用，未使用自制Unity API桩。

使用工程已有Custom NUnit 1.0.6，在Editor外独立执行50个核心测试，50通过、0失败、0跳过。包含原35个移动/颜料/目标/撤回/配置回归，以及星星配置副本只读、越界/重复/阻挡校验、合法拾取/反馈、起点、撤回重拾/重置、非法动作及查询无副作用、多星星/目标同格、错色目标拾取、不改变油漆/通关及会话隔离。测试样本不会生成或修改正式关卡。

另有5个LevelDefinitionTests依赖Unity Editor的原生ScriptableObject/SerializedObject环境：验证Inspector转换、副本隔离、无效配置/路线拒绝，以及星星配置进入GameSession和星星越界拒绝。本轮仅做编译验证，**未执行这5个Editor测试**。

UnitySkills localhost8090–8100健康查询未响应，未获取新的Console/Editor编译/PlayMode结果，不能据离线测试声称全工程已编译通过。测试产物保存在工作区之外的本次visualizations验证目录，未写Library/Temp/obj。

后续已完成布局基础代码与教学关灰盒Prefab，详情见 [Presentation/README.md](Presentation/README.md)。布局直接引用教学关配置，尚未新增Catalog；相机/UI/输入、场景控制、选关/提示显示、存档或Live2D仍未接入。未将Docs任务整体标记完成。

布局交付补充验证：本次已连接UnitySkills并实际完成Editor编译、PrefabUtility创建及Unity Test Runner EditMode测试，**61/61通过**（50核心＋5配置＋6布局）；前文“5个Editor测试未运行”是上一批核心代码交付时的历史限制，本次已补验。当前教学关参考路线仍存在错色目标错误，严格转换保留拒绝；新增`ToLevelData(validateReferenceRoute: false)`仅供明确的编辑布局预览入口使用，仍保留全部规则数据校验并由预览报告路线警告。生成时使用最新5×3配置，未改已有配置或美术。
