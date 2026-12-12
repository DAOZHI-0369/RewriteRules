# BattleA 1F integration

## Run
Open Assets/_Project/Scenes/StartMenu.unity or CreateRules.unity, then Play.
Assemble four type pieces and confirm: the existing stamp animation emits the Recipe, then WorkshopBattleEntry loads BattleA.
BattleA can also be played directly with no equipped rules.
BattleA owns its rule panels and settlement. The workshop still loads BattleA directly after stamping. onBattleResolved signals the core outcome once. CompletePresentation opens the proof sheet after the last rule and HP float, or on explicit skip.

## Configuration
Select Battle HUD > BattleController > Configuration in BattleA.
Temporary test balance is explicitly authorized, not the approved final balance:
- Player 42 HP, enemy 18 HP, turn limit 15 (existing baseline).
- attack.basic / 普攻: damage 5 (test).
- attack.heavy / 重斩: damage 9 (existing baseline).
- attack.break / 破版: direct life loss 4 bypassing shield (test).
- prepare / 整备: shield 9 then heal 2 (test; shield uses old guard baseline).
- Enemy cycle: damage 5, then damage 3 + 3 (existing baseline).
No test chain is installed in production. 1F receives only the one confirmed workshop recipe.
Existing TrialConfig supplies workshop rule damage 4 / heal 2.
Skills use stable IDs and EffectSpec parameters. BindAction replaces the current skill ID, label and availability; duplicate IDs in multiple action slots share availability.
Remaining player shield clears at next player turn start; enemy shield clears before its action.

## Resolution and presentation
CombatSession has no Unity or UI dependencies. It settles a player root, the scheduled enemy root if alive, then an independent next-turn-start root.
Each rule position checks the earliest eligible event once per root. Rule-created events can only reach greater positions.
CombatEvent records type, causer, affected unit, actual amount, requested damage, shield absorption, root action ID, and source rule position (-1 = base).
CombatBatch contains snapshots for playback. BattleController plays HP changes with ShowLifeChange and SetHP(..., false), so damage and healing are not merged into net turn change. SkipPresentation only ends playback.
Status data is exposed per unit with ID, source, stacks and remaining turns. Status button does not consume a choice; no new status panel is included.
SetIntentAccess(Item/Rule/Advertisement, bool) gates the already scheduled move name. All grants reset on BeginBattle. No SDK or advertisement button is included.

## Extension
CombatHandlers.Conditions: register a stable condition ID and event matcher.
CombatHandlers.TriggerObjects: register absolute first-field matching; relative IDs remain excluded.
CombatHandlers.Objects: register effect-object resolution from the actual matched trigger unit.
CombatHandlers.Effects: register a result handler; call atomic settlement methods to record real events. Same behaviors use new IDs/parameters in configuration, not controller branches.

## Verification
Menu: RewriteRules > Tests > Run Combat Resolution Checks.
The retained assertion suite runs the pure C# session without UI. Its temporary fixtures do not change scene configuration.
Play Mode via Unity MCP verified workshop piece installation, existing stamp completion, scene entry and one equipped recipe; 25 rapid clicks; shield absorption; full-health prepare; second-slot rebind and old callback removal; unavailable actions; status free access; intent default/reveal/revoke/reset; two-heavy victory with HP 37 and no extra enemy round; skip playback; terminal lock.
Unity 2022.3.55f1c1 Play Mode: menu, workshop, normal and rule victories, timed defeat, retry, menu exits, double claim, skip and simulated narrow safe area checked. No standalone build or WeChat device test.

## Assets
Rule rows, dots, book, detail, reward and settlement backgrounds are in Art/UI/Battle. Existing workshop sprites, font and portrait hall are reused.
All existing Canvas elements and shared asset GUIDs remain in authored scenes. The earlier prototype is still an independent referenced scene and is retained.

## 首层规则与验版单
在 Battle HUD 的 Safe Area / Battle Stage 下查看 Equipped Rules、Pinned Rule、Rule Book Modal 和 1F Settlement。编辑时可临时启用隐藏层查看，运行前恢复隐藏。规则正文取自 Recipe.Sentence，编号按本场顺序排列。实际效果事件按根行动和来源槽合并高亮。没有数值变化的执行标记只供表现读取。
胜利从本局 FourTypeInventory 已启用种类中按类别、种类两次等概率抽取，已装备种类仍可掉落。领取后新增一个未装配实例。返回菜单结束本局，不跨局存档。失败重试进入 CreateRules 重建库存。当前只有 1F。

## 1F 角色动作
Battle Stage 下的 Player 和 Enemy 各有 Image、Animator 与 BattleActorMotion。Animator 通过 Idle 和 Attack 状态播放 Image 精灵曲线。BattleIdle 和 BattleAttack 存放原始图集，Clips 中的待机循环保留隔轮眨眼。校字工和运字工的攻击分别在 377 ms 和 387 ms 到达第 5 帧（索引 4）。按 attack.used 出招一次，伤害、治疗和规则仍由 CombatSession 结算。换角色时更换控制器中的两段动画、命中时间和编辑态首帧，再对齐脚底阴影。

## 编辑模式预览
双击 Prefabs/Characters 或 Prefabs/VFX 下的预制件，选中根物体，再打开 Window > Animation > Animation（Ctrl+6）。选片段后用播放键或拖动时间轴预览。若窗口仍显示上一个对象，请解除窗口锁定，或退出旧的预制件编辑页后重新打开。
角色和特效的 Clips、Controllers 分别在 Art/Characters 和 Art/VFX 中。每个特效只有一个 Play 状态，末尾重复末帧的关键帧用于保留消散时长。修改动画时保留角色 Idle、Attack 和特效 Play 状态名，命中时间在 BattleActorMotion 中调整。共用预制件的多个技能会同步使用改后的片段。
