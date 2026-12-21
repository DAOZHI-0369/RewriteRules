# 项目目录

- Art/Backgrounds：战斗、工坊、商店背景。
- Art/Characters：战斗角色与商人。
- Art/Props：场景及道具图片。
- Art/UI：Buttons、Panels、RuleIcons、RuleSlots、Titles，通用界面图片仅在此保留一份。
- Art/StartMenu/Textures：开始菜单的建筑、人物、纸带和装饰原图。
- Art/StartMenu/Sprites：从原图有效矩形生成的 Sprite 资源，不是重复贴图；场景引用它们。
- Data/StartMenu：封面位置、层级和动画时序说明；总层级表含明确 assetPath 与 spriteAssetPath。
- Data/UI：UI 九切边距清单，含明确 assetPath。
- Resources/Fonts：运行时按路径加载的唯一 Noto 字体及许可证。
- Scenes：StartMenu 开始菜单、CreateRules 铸字间；BattleA 战斗与结算。
- Scripts/StartMenu、Scripts/Workshop：开始菜单和铸字间运行脚本。
- Editor/StartMenu：手动重建菜单工具，不会启动时自动重建。
- RewriteRulesPrototype：早期原型及其独立测试场景。

素材按用途归类，不按交付包版本重复堆放。移动资源时同时移动 .meta 保持 GUID；删除旧资源前检查引用。运行时 Resources 路径、编辑器构建路径及清单中的 assetPath 必须一起更新。


## 五层试玩交接

- 已定：从 15 种活字中随机开局五枚，确保可拼，盖章消耗四枚，跳过不消耗。胜利一次领取两枚独立随机活字，允许重复，旧规则按楼层顺序保留。眩晕结束获得两回合抵抗，每次被晕概率降低 50%。
- 已实现：StartMenu → CreateRules → BattleA，胜利后进入下一层铸字间，五层结束返回菜单。失败重试从第一层开始。Resources/TowerBalance.asset 定义楼层与技能排程，TowerFloors.cs 读取楼层，TowerRun.cs 管进度，RuleCompiler.cs 转换配方，CombatSession.cs 负责战斗，BattleUI/FloorSettlement.cs 展示结算，RunFlow.cs 负责切换场景。
- 试玩暂定：每层满血，敌招首回合就绪，CD 按回合间隔，毒雾按两次各 15 点伤害、治疗降低 30% 向下取整。触发者仅用于第三槽。任意一方在同一根只取首个匹配，回合开始我方在前。重复规则允许。
- 角色：运字工、巡墨犬、封蜡偶、裁纸机、总校官。来源为用户提供的 RewriteRules-8帧角色动画-实现包.zip 中对应的十张图集及 timing.json。未附独立商用许可证，发行前确认授权。现有控制器驱动待机和攻击，四个覆盖控制器共用状态机，TowerBalance 的每层记录绑定动画和命中时间。
- 已实测：66 项战斗检查通过，含 500 组开局试拼。Play 模式盖章并领取，后续跳过至五层，战败；另测装满后跳过，五枚保留。五套角色 80 帧引用及攻击回位已检查。未验证微信真机、完整触控和新掉落下的通关率。
- 候选：若缺字导致连续多层无法组装，考虑对奖励按缺失类别加权，当前在全部 15 种中等概率抽取。

## R1 阅读路线与回归验收

从一个问题开始：同样进入战斗，为什么盖章扣四枚而跳过不扣？

1. 在 Scripts/StartMenu/StartMenuLayout.cs 的 StartGame 断点，查看 RunFlow.StartGame 如何创建新一局。
2. 在 Scripts/Workshop/WorkshopScene.cs 的 ResetAssembly 进入 WorkshopView.Open。场景已经保存 Canvas 和按钮，FourTypeAssembler 只更新活字、选择和盖章反馈。
3. 跟进 WorkshopBattleEntry.LoadBattle → RunFlow.EnterBattle。两条路径都到这里。盖章由 AcceptRecipe 发布配方，跳过传 null。观察 recipe.HasValue、Stock.Count 和 Carry 返回的库存。
4. 在 Scripts/Battle/BattleController.cs 的 BeginBattle 观察上一场景交出的配方和库存。按普攻时，从 Submit 跟到 CombatSession.TryAct，再回到 BattleHud.SetHP 看实际显示值。
5. 在 Scripts/Battle/TowerRun.cs 的 Resolve 看抽取时机，在 Exit 看领取入库和楼层推进。

布局：Scripts/PortraitLayout.cs 统一处理竖屏安全区缩放和背景铺满。各场景布局脚本保留自己的组件位置。修改已有序列化字段前先核查场景引用。

编辑器：先打开 CreateRules，再选 RewriteRules → Tests → Check Workshop Scene，检查槽位、按钮和入口。此检查不会创建、覆盖或保存场景。旧重建菜单已移除。

R1 实测：Unity MCP 运行 66 项检查通过。Play 模式通过菜单开局、跳过、普攻五次、领取、二层拼装盖章。库存 5 → 7 → 3，二层初始化显示巡墨犬。未验证微信真机和不同屏幕安全区。

## R2 战斗核心阅读地图

以下文件位于 Scripts/Battle。先跟一次普攻，再看状态和扩展注册。

- CombatConfig.cs 定义技能、效果、规则和战斗配置。CombatUnit.cs 保存单位生命、护盾和状态。CombatEvent.cs 定义事件、快照和批次。
- BattleController.Submit 提交操作。CombatSession.TryAct 决定行动顺序和胜负，SkillResolver.Resolve 拆分直击段，CombatSession.Apply 解析作用对象。
- CombatHandlers.cs 注册事件条件和效果。DamageResolver.cs 处理伤害、治疗、护盾与吸取，StatusResolver.cs 处理眩晕、抵抗、中毒和状态更新。整备次数留在每场会话里。
- RuleCompiler.Compile 在进战斗时将配方转换为 RuleSpec。RuleResolver.Resolve 在战斗中按槽位顺序执行，FirstMatch 取首个合格事件。二者分别回答规则是什么、现在能否触发。
- 新增一条现有效果的组合时先看配方。新增直击行为时检查 CombatHandlers.Effects 与 HitEffects。需要改变画面时看 BattleController.Play，避免在 UI 再次扣血。

R2 验证记录：66 项回归通过。五层 × 四组规则 × 八种操作序列共 160 场，固定眩晕随机输入，逐帧事件与快照摘要和拆分前一致（13,636 帧）。三种触发对象 × 五个条件 × 四种目标 × 五个结果的转换摘要一致。此项验证不检查库存是否能凑齐。Play 模式验证无规则首层五次普攻及定向四层连击反伤。未跑微信真机。

## 读代码练习：裁纸机的一次连击

1. 在 Resources/TowerBalance.asset 的 Floors 第四项找到裁纸机。攻击 10，Opening 的 Effects 中有两个 amount 为 60 的 strike，各造成 6 点伤害。
2. 在 BattleController.Submit 下断点。按钮提交技能 ID，CombatSession.TryAct 负责推进玩家、敌方和下一回合开始。
3. 跟进 SkillResolver.Resolve。skill.used 和 attack.used 只发一次。Handlers.HitEffects 识别直击，每个后续直击前先调用 Chain，再以 NewRoot 开下一段。整备回复与防护仍是同一根。若新效果是独立直击，在 Effects 和 HitEffects 注册，并将每段配成单独效果。
4. 看 DamageResolver.Damage 和 RuleResolver.Resolve。只有实际受伤才满足 hurt。每段中按顺序扫描规则，规则追加事件只能流向下方，不会重开一段。败退立即停止。BattleController.Play 根据根编号和槽位点亮规则。
5. 打开 Editor/Tests/CombatResolutionChecks.cs 的 CheckMultiHit。试着预测第一击加盾、第二击被挡时的生命值，再从 RewriteRules/Tests/Run Combat Resolution Checks 运行验证。

Play 模式定向实测：4F 我方受到伤害时让触发者的对方流失 3。普攻后敌方 24，连击第一段双方 36/21，第二段 30/18。每组数字按我方、敌方排列。

## R3 配置迁移

已实现。选中 Assets/_Project/Resources/TowerBalance.asset，退出 Play 后在 Inspector 调整。保留资源名和 Resources 路径。Player HP 为初始生命，Turn Limit 为回合上限。Skills 中 attack.basic 的 Effects 第一项 Amount 为普攻伤害。Action Slots 按技能 ID 绑定现有按钮。

楼层按 Floors 顺序读取。新增楼层时填写名称、生命、攻击、Opening、Interval、Animator 和 Contact Seconds（秒）。Interval 为 2 表示第 1、3、5 回合出招，中间普攻。连击每段单列一个 strike，单条 120% 只触发一次受伤。新增效果仍需在 CombatHandlers 注册。

断点顺序为 BattleController.BeginBattle → TowerFloors.Get → TowerBalance.CreateConfig → Floor.Configure。每场复制技能、效果和槽位。CombatSession 只收普通 C# 数据。铸字间与战斗共用同一份表。

已实测。五层配置、排程、动画路径、命中时间迁移前后摘要一致。RewriteRules/Tests/Run Combat Resolution Checks 通过 76 项。BattleA 直接 Play 跳过表现，首层普攻五次剩 2 HP 胜利。定向第四层首回合普攻后双方 30/24，裁纸机命中时间 0.393 秒。未测微信真机。活字迁移见下节。

## R3-2 活字配置与验收

已实现。退出 Play 后选中 Resources/PieceCatalog.asset。Kind 是身份，勿重复或随意改名。Label 是活字文案，{n} 取 Amount，规则整句去掉空格和换行。Handler 对应 CombatHandlers 注册的对象、条件或效果 ID。Skill Id 用于筛选技能事件，例如整备的 skill.used 配 prepare。调整流失生命请改 LoseLife 的 Amount，铸字间、战斗和领奖共用此表。眩晕固定一次行动，Amount 保持 1，清除异常保持 0。

学习入口为 FourTypeInventory.TryRecipe → PieceCatalog.Assemble → Recipe.Sentence / RuleCompiler.Compile → RuleResolver.Resolve。PieceCatalog 的四组映射决定槽位资格。添加全新身份时扩充 PieceKind 和对应的配方枚举、槽位映射及表行，保留旧枚举数值。新增行为要向 CombatHandlers 注册。整备专属开局限制仍在 FourTypeInventory.Opening。现有开局和奖励共用全表。

已实测。77 项检查通过，CheckCatalog 遍历 300 种配方。迁移前后字池顺序、15 种文字、60 种槽位判断、300 种整句和编译结果汇总一致。Play 模式指定手牌，普通攻击触发对方流失 3，首击敌人从 30 到 21，第四击获胜。盖章剩 1 枚，领取 2 枚后 2F 有 3 枚、1 条历史规则。反例为触发者的对方放第一槽应拒绝。未测微信真机。

## R4 流程与结算

已实现。RunFlow 持有本局 TowerRun，统一加载三张场景。EnterBattle 同时移交配方和剩余库存，TakeBattle 只取一次。BattleController.NotifyResult 在终局调用 TowerRun.Resolve。奖励数量仍在 BattleA 的 FloorSettlement 上配置。奖励抽取提前到战果确定时，随机序列可能与旧版不同。动画结束后 FloorSettlement.Open 展示已抽好的奖励。

断点顺序为 FloorSettlement.Submit → RunFlow.ExitFloor → TowerRun.Exit → RunFlow.Load。领取时整批入库，有盖章才加入历史，末层领取后结束本局。失败可重试或返回菜单。测试入口为 Editor/Tests/CombatResolutionChecks.cs 的 CheckRun，使用独立两层实例和固定抽取，不影响试玩。

已实测。87 项检查通过。Unity Play 从菜单进入，首层跳过、普攻五次、跳过表现、连续触发领取两次，2F 有 7 枚、0 条历史。2F 只整备至失败，重试回到 1F 有 5 枚。指定手牌盖章后普攻四次，等结算动画播完再领取，2F 有 3 枚、1 条历史。末层返回与失败回菜单仅做逻辑测试，未测微信真机。

## R5 固定种子与自动化验收

已实现。普通开局和失败重试各自生成新种子，编辑器在进入 1F 铸字间时输出种子。RunFlow.StartGame(21729) 可指定种子。TowerRun.SetSeed 从局种子生成开局、掉落和战斗三条序列，掉落和战斗再按楼层区分。断点可放在 TowerRun.CreateBattle、StatusResolver.Apply、TowerRun.Resolve。多一次抵抗判定不会改变奖励。复现需保持配置、运行环境和输入一致，没有录制玩家操作，也没有跨版本或跨平台保证。

- 在 StartMenu 进入 Play，选择 RewriteRules/Tests/Start Seed 21729 From Menu。跳过盖章，连续普攻五次。
- Unity Test Runner 的 EditMode 中运行 RewriteRules.Tests。沿用 Assembly-CSharp-Editor。CombatResolutionChecks 分战斗、楼层与库存、进度、配置四项。BattleReplayChecks 分随机序列和逐帧复现两项。原菜单 Run Combat Resolution Checks 只跑原有四组的 87 项断言。
- RewriteRules/Tests/Simulate Battles 按当前楼层数遍历。group 0 至 3 分别是无规则、普攻追加流失、受伤反击、回合开始眩晕敌人。mask 0 至 7 按低位优先循环三个操作，0 普攻，1 整备。失败信息包含种子、楼层、规则组和输入编号。用相同输入重复执行，逐帧对比事件、双方生命和护盾。独立样例不检查手牌能否凑齐，胜场数不能直接当作爬塔胜率。

已实测。EditMode 6/6 通过，原有 87 项断言通过。当前五层共 160 个样例，每个执行两次，每轮 12,297 帧、82 胜。Play 模式下固定种子分别跳过动画与正常播放，两局起手均为敌方、血量变动、解除所有异常状态、触发者的对方、受到伤害。首层跳过盖章，五次普攻剩 2 HP，依次掉落攻击力提高和触发者自己。未测微信真机。
