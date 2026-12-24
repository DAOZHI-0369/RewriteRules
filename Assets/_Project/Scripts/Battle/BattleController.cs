using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using RewriteRules.BattleUI;
using RewriteRules.Workshop;

namespace RewriteRules.Battle
{
    // 预告权限的三个独立来源，分别为道具、规则和广告。枚举只标识来源，不负责获取权限。
    public enum IntentAccessSource { Item, Rule, Advertisement }
    // 携带最终战果的 Unity 事件，可在 Inspector 中连接后续结算入口。
    [Serializable] public sealed class BattleResolvedEvent:UnityEvent<CombatOutcome>{}
    // 连接场景中的战斗界面与纯结算核心。接收技能请求，同步取得结果，再按事件顺序播放。
    public sealed class BattleController:MonoBehaviour
    {
        // 场景中已搭建的战斗界面，负责行动键、血条、状态数据和飘字。
        public BattleHud hud;
        // 分别引用舞台上我方和敌方的动作播放器，由事件造成者选择出招角色。
        public BattleActorMotion playerMotion, enemyMotion;
        // 场景特效层，按动作命中时刻和真实效果事件播放。
        public BattleEffects effects;
        // 两个面板都挂在原战斗舞台上，规则高亮和验版单依次消费同一批结果。
        public BattleRulesView ruleView;
        public FloorSettlement settlement;
        // 两条实际生命变化之间的播放等待秒数，使用真实时间，不影响核心结算顺序。
        [Min(0)] public float effectInterval=.18f;
        // 每场终局最多发出一次的通知。发出时核心已确定战果，界面可能仍在播放。
        public BattleResolvedEvent onBattleResolved=new BattleResolvedEvent();
        // 当前战斗实例。重新开战时整体替换，外部可查询其当前回合、单位和战果。
        public CombatSession Session { get; private set; }
        // 最近一次开场或成功行动的完整结果，跳过播放后仍可检查其中的事件。
        public CombatBatch LastBatch { get; private set; }
        // 本场已授予预告权限的来源集合。同一来源重复开启只保留一份，开新战斗时清空。
        readonly HashSet<IntentAccessSource> intentAccess=new HashSet<IntentAccessSource>();
        // presenting 表示播放期间锁住行动输入，notified 表示本场已向外发送过终局通知。
        bool presenting, notified;
        // 当前播放协程的引用，供跳过表现或重新开战时停止旧播放。
        Coroutine playback;

        // 在界面 Awake 完成后订阅技能请求，并取走铸字间留给本场的配方。
        void Start()
        {
            hud.onSkillRequested.AddListener(Submit);
            var battle = RunFlow.TakeBattle();
            BeginBattle(battle.recipe, battle.stock);
        }
        // 控制器销毁时解除技能订阅，避免仍存活的界面继续向旧实例派发请求。
        void OnDestroy() { if(hud) hud.onSkillRequested.RemoveListener(Submit); }
        // 停止上一场播放并重置权限和通知标志。recipe 有值时装入一条确认规则，直接运行战斗场景时可留空。
        public void BeginBattle(Recipe? recipe=null,FourTypeInventory stock=null)
        {
            if(playback!=null) StopCoroutine(playback);
            playback=null; presenting=false; notified=false; intentAccess.Clear();
            hud.BeginBattle();
            // 同一行决定出场角色、命中时机和战斗参数。
            var floor = TowerFloors.Get(RunFlow.Run.Floor);
            if (enemyMotion)
            {
                enemyMotion.GetComponent<Animator>().runtimeAnimatorController = floor.animator;
                enemyMotion.contactSeconds = floor.contactSeconds;
            }
            ResetActors();
            RunFlow.Run.BeginFloor(recipe, stock);
            settlement.ResetForBattle(RunFlow.ExitFloor);
            var originals=new List<string>();
            var config = TowerFloors.Balance.CreateConfig(floor);
            var rules = new List<RuleSpec>();
            foreach(var name in new[]{hud.playerName,hud.enemyName})
            {
                name.resizeTextForBestFit=true;
                name.resizeTextMaxSize=name.fontSize;
                name.resizeTextMinSize=12;
            }
            var equipped=new List<Recipe>(RunFlow.Run.History);
            if(recipe.HasValue) equipped.Add(recipe.Value);
            foreach(var r in equipped)
            {
                originals.Add(r.Sentence().Replace("\n",""));
                rules.Add(RuleCompiler.Compile(r));
            }
            Session = RunFlow.Run.CreateBattle(config, rules);
            ruleView.Bind(originals.ToArray());
            // 先显示初始血量并关闭差值飘字，再播放开场规则造成的实际生命变化。
            hud.SetHP(Session.Player.HP,Session.Player.MaxHP,Session.Enemy.HP,Session.Enemy.MaxHP,false);
            // 先替换场景里的预览文案，避免开场效果播放期间显示首层信息。
            hud.enemyName.text = TowerFloors.NameAt(RunFlow.Run.Floor);
            hud.SetRound(RunFlow.Run.Floor + "F · 铸字间", 1);
            LastBatch=Session.Begin();
            UpdateIntent();
            NotifyResult();
            if(LastBatch.Frames.Count>1)
            {
                presenting=true;
                RefreshActions();
                playback=StartCoroutine(Play(LastBatch));
            }
            else CompletePresentation();
        }
        // 替换从 0 开始的行动槽绑定，并立即刷新按钮标题、技能 ID 和可用状态。
        public void BindAction(int slot,string skillId)
        {
            Session.BindSlot(slot,skillId);
            RefreshActions();
        }
        // 按技能 ID 修改本场可用性，所有绑定同一技能的按钮同步更新。未知 ID 会抛出异常。
        public void SetSkillAvailable(string skillId,bool available)
        {
            var skill=Session.Skill(skillId);
            if(skill==null) throw new ArgumentException("Unknown skill ID");
            skill.available=available; RefreshActions();
        }
        // 逐槽读取当前绑定。下标只定位按钮，名称、可用性和实际执行都依据技能 ID。
        void RefreshActions()
        {
            for(int i=0;i<hud.actions.Length;i++)
            {
                var id=Session.SlotId(i); var skill=Session.Skill(id);
                string title=skill.title;
                var recovery=skill.effects.Find(e=>e.id=="prepare.recover");
                if(recovery!=null) title+=" "+Session.RecoveryPercent(recovery.amount)+"%";
                hud.BindAction(i,id,title,Session.CanUse(id));
            }
            // 核心可能已经进入下一回合，界面仍须等上一批播放结束才允许操作。
            bool ready=!presenting&&Session.Outcome==CombatOutcome.Playing;
            ruleView.SetReady(ready);
            hud.SetBusy(!ready||IsModalOpen);
        }
        // 接收按钮派发的稳定技能 ID。播放期间直接忽略，核心拒绝时也不启动播放。
        public void Submit(string skillId)
        {
            if(presenting||Session==null||IsModalOpen) return;
            CombatBatch result;
            if(!Session.TryAct(skillId,Session.ChoiceToken,out result)) return;
            LastBatch=result;
            // 一次提交已同步算完双方行动。立即锁住按钮，避免连点提前消耗下一回合。
            presenting=true; hud.SetBusy(true); ruleView.SetReady(false);
            NotifyResult(); // Outcome already committed by the core, independently of playback.
            playback=StartCoroutine(Play(result));
        }
        // 按批次顺序播放快照。返回协程枚举器，只负责等待和展示，绝不再次执行效果。
        IEnumerator Play(CombatBatch result)
        {
            // Always hold through at least one frame, including an empty/zero-HP-change batch.
            // 即使没有生命变化也至少等待一帧，防止同帧重复点击连续进入下一次选择。
            yield return null;
            // 规则的多条事实共享根编号和来源槽，同一次执行只点亮一次。
            var seen=new HashSet<(long,int)>();
            BattleActorMotion active=null;
            foreach(var frame in result.Frames)
            {
                var e=frame.Event;
                // 上一招收势后才允许下一位起手。整备和规则伤害均不冒充攻击。
                if(e.Type=="attack.used")
                {
                    while(active&&active.Attacking) yield return null;
                    active=e.Causer==UnitId.Player?playerMotion:enemyMotion;
                    if(active) active.Strike();
                    while(active&&active.BeforeContact) yield return null;
                }
                bool flash=e.SourceRule>=0&&seen.Add((e.RootActionId,e.SourceRule));
                if(flash) ruleView.Light(e.SourceRule);
                if(effects) effects.Present(e,flash,ruleView);
                ApplyFrame(frame,true);
                float wait=e.Type=="life.lost"||e.Type=="life.restored"?effectInterval:0;
                if(flash) wait=Mathf.Max(wait,ruleView.flashSeconds);
                if(wait>0) yield return new WaitForSecondsRealtime(wait);
                if(flash) ruleView.Light(-1);
            }
            while(active&&active.Attacking) yield return null;
            // 最后一击的飘字由自身生命周期结束，不能靠固定等待时间猜测。
            if(result.Outcome!=CombatOutcome.Playing)
                while((effects&&effects.Playing)||hud.GetComponentInChildren<BattleHpFloat>()!=null) yield return null;
            CompletePresentation();
        }
        // 用 frame 更新双方血条。showFloat 控制是否为本帧的真实生命变化生成带符号飘字。
        void ApplyFrame(CombatFrame frame,bool showFloat)
        {
            // 同一击可能产生伤害、破盾和失血三条事实。关闭血条自动飘字，只让失血或回复事件显示一次。
            hud.SetHP(frame.PlayerHP,Session.Player.MaxHP,frame.EnemyHP,Session.Enemy.MaxHP,false);
            var e=frame.Event;
            if(showFloat&&(e.Type=="life.lost"||e.Type=="life.restored"))
                hud.ShowLifeChange(e.Affected==UnitId.Player,e.Type=="life.lost"?-e.Amount:e.Amount);
        }
        // 中断动作只复位画面，已结算的生命与战果原样保留。
        void ResetActors()
        {
            if(effects) effects.Clear();
            if(playerMotion) playerMotion.ResetPose();
            if(enemyMotion) enemyMotion.ResetPose();
        }

        // 停止剩余播放并直接显示核心最终状态。已完成的行动、规则及战果不会重复执行。
        public void SkipPresentation()
        {
            if(!presenting) { settlement.Skip(); return; }
            ResetActors();
            foreach(var item in hud.GetComponentsInChildren<BattleHpFloat>())
                if(item!=hud.floatingTemplate) Destroy(item.gameObject);
            if(playback!=null) StopCoroutine(playback);
            CompletePresentation();
        }
        // 正常播放结束和跳过播放共用的收尾步骤。更新血量、状态、回合、预告及行动键。
        void CompletePresentation()
        {
            playback=null; presenting=false;
            ruleView.Light(-1);
            hud.SetHP(Session.Player.HP,Session.Player.MaxHP,Session.Enemy.HP,Session.Enemy.MaxHP,false);
            hud.SetStatuses(BuildStatusViews(Session.Player),BuildStatusViews(Session.Enemy));
            hud.enemyName.text=TowerFloors.NameAt(RunFlow.Run.Floor)+Summary(Session.Enemy);
            hud.playerName.text="校字工"+Summary(Session.Player);
            hud.SetRound(RunFlow.Run.Floor+"F · 铸字间",Session.Round);
            UpdateIntent(); RefreshActions();
            if(Session.Outcome!=CombatOutcome.Playing)
            {
                ruleView.Bind(Array.Empty<string>());
                var run = RunFlow.Run;
                settlement.Open(run.Outcome, run.Floor, run.IsFinalFloor, run.Rewards);
            }
        }
        // 将指定单位的状态逐项复制为界面数据，保留状态 ID、来源、层数和剩余回合。
        static string Summary(CombatUnit unit)
        {
            string result="";
            foreach(var s in unit.Statuses)
                switch(s.statusId)
                {
                    case "stun": result+=" 晕"; break;
                    case "resist": result+=" 抗晕"+s.remainingTurns; break;
                    case "boost": result+=" 攻+"+s.amount; break;
                    case "poison": result+=" 毒"+s.remainingTurns; break;
                }
            return result;
        }
        static UnitStatus[] BuildStatusViews(CombatUnit unit)
        {
            return unit.Statuses.ConvertAll(status =>
            {
                //根据状态编号查找配置
                StatusDefinition definition = StatusCatalog.Current.Get(status.statusId);
                return new UnitStatus
                {
                    instanceId = status.instanceId, //实例编号
                    statusId = status.statusId, //配置编号
                    sourceId = status.sourceId, //来源编号
                    displayName = definition.displayName, //显示名称
                    description = definition.description.Replace("{n}", status.amount.ToString()), //显示描述
                    statusType = definition.statusType, //状态类型
                    canDispel = definition.canDispel, //可驱散
                    amount = status.amount, //数值
                    remainingTurns = status.remainingTurns, //剩余回合
                    isPermanent = status.IsPermanent, //是否永久
                };
            }).ToArray();
        }
        // 对 source 单独授予或撤销预告权限。撤销一个来源时，其他有效来源仍可维持显示。
        public void SetIntentAccess(IntentAccessSource source,bool granted)
        {
            if(granted) intentAccess.Add(source); else intentAccess.Remove(source);
            UpdateIntent();
        }
        // 仅在战斗进行中显示已排程招式名，否则清空预告框。(todo:广告待定)
        void UpdateIntent()
        {
            bool visible = Session != null && Session.Outcome == CombatOutcome.Playing;

            string intentName = Session?.ScheduledEnemy?.title ?? "";

            hud.SetIntent(visible, intentName);
        }
        // 进行中或已经通知过时直接返回。先标记已通知并锁定输入，再调用外部监听器，防止重复通知。
        void NotifyResult()
        {
            if(notified||Session.Outcome==CombatOutcome.Playing) return;
            RunFlow.Run.Resolve(Session.Outcome, settlement.rewardCount);
            notified=true; hud.SetBusy(true); UpdateIntent();
            onBattleResolved.Invoke(Session.Outcome);
        }

        private bool IsModalOpen => ruleView.Modal || hud.IsStatusOpen;
    }
}
