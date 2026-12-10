# BattleA 1F integration

## Run
Open Assets/_Project/Scenes/StartMenu.unity or CreateRules.unity, then Play.
Assemble four type pieces and confirm: the existing stamp animation emits the Recipe, then WorkshopBattleEntry loads BattleA.
BattleA can also be played directly with no equipped rules.
Transition presentation and settlement are TODO, per current scope. Battle end locks actions and emits onBattleResolved once; its scene event has no listeners.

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
No player build, WeChat/device test, transition or settlement flow was run.

## Assets
No new art, fonts, duplicate packages, extraction folders or generated previews were imported.
All existing Canvas elements and shared asset GUIDs remain in authored scenes. The earlier prototype is still an independent referenced scene and is retained.
