using System;
using System.Collections.Generic;

namespace RewriteRules.Battle
{
    // 双方在本场战斗中的身份。Player 指我方，Enemy 指敌方，相对目标在执行效果时再解析。
    public enum UnitId { Player, Enemy }
    // 从玩家视角记录战果。Playing 表示继续，Won 表示胜利，Lost 包含生命耗尽和超时。
    public enum CombatOutcome { Playing, Won, Lost }
    // 输入阶段。Choosing 接受选择，Resolving 正在准备或结算，Finished 永久关闭本场输入。
    public enum CombatPhase { Choosing, Resolving, Finished }

    // 单个单位的一项状态。核心维护数值，控制器把它复制给界面。
    [Serializable] public sealed class StatusState
    {
        // id 标识状态种类，source 记录本次同步的来源，例如行动编号及规则位置。
        public string id, source;
        // stacks 是当前层数，护盾用它表示剩余点数。remainingTurns 是剩余回合数。
        public int stacks, remainingTurns;
    }
    // 保存一方的可变战斗数据。每场为敌我各创建一个实例，所有行动共享本场实例。
    public sealed class CombatUnit
    {
        // 单位身份，创建后固定。事件用它区分造成者和实际受影响者。
        public readonly UnitId Id;
        // 当前生命。效果结算时更新，实际损失和回复均受生命边界限制。
        public int HP { get; internal set; }
        // 生命上限，也是开战时的初始生命值和界面血条的分母。
        public int MaxHP { get; private set; }
        // 可抵消普通伤害的剩余护盾。直接失去生命的效果会跳过它。
        public int Shield { get; internal set; }
        // 本单位的状态列表。列表引用固定，条目随效果和回合清理而更新。
        public readonly List<StatusState> Statuses = new List<StatusState>();
        // 用 id 和正数 maxHP 建立满血单位。无效上限会抛出异常，避免带着错误配置开战。
        public CombatUnit(UnitId id, int maxHP) { if (maxHP <= 0) throw new ArgumentOutOfRangeException("maxHP"); Id=id; HP=MaxHP=maxHP; }
    }
    // 一个原子效果的配置。技能可按顺序包含多个效果，每条规则持有一个结果。
    [Serializable] public sealed class EffectSpec
    {
        // id 选择执行函数，target 选择受益或受损单位。两者分别在 Effects 和 Objects 中查找。
        public string id, target;
        // 非负效果量。增减方向由效果种类决定，最终变化量还会受护盾和生命上限影响。
        public int amount;
        // 允许先创建空配置，再逐项填写。会话初始化时统一校验效果。
        public EffectSpec() {}
        // 按效果 ID、目标选择器 ID、数值构造一项配置，供规则转换或测试使用。
        public EffectSpec(string id, string target, int amount) { this.id=id; this.target=target; this.amount=amount; }
    }
    // 描述一招的标识、界面信息及执行顺序。玩家技能和敌人排程使用同一结构。
    [Serializable] public sealed class SkillSpec
    {
        // id 用于行动绑定及规则筛选，title 是可替换的显示名称。
        public string id, title;
        // attack 决定是否额外记录发起攻击事件。available 决定玩家能否选用此技能。
        public bool attack, available=true;
        // 技能本体的有序效果列表。每段单独检查败退，各段共享同一个根行动。
        public List<EffectSpec> effects=new List<EffectSpec>();
    }
    // 一条四段规则。列表中的位置决定它能接收哪些上游事件。
    [Serializable] public sealed class RuleSpec
    {
        // First object is absolute. Relative selectors are legal only in effect.target.
        // triggerObject 筛选实际触发单位，condition 匹配事件，skillId 可限定具体技能，留空则不限。
        public string triggerObject, condition, skillId;
        // 关闭时跳过本槽并保留其位置，后续槽仍按原顺序检查。
        public bool enabled=true;
        // effect.target 对应第三格的效果对象，effect.id 和 amount 共同描述第四格的结果。
        public EffectSpec effect;
    }
    // 一场战斗的参数。控制器按场复制，避免运行中的换技影响下一场。
    [Serializable] public sealed class CombatConfig
    {
        // playerHP 和 enemyHP 分别为双方初始生命上限。turnLimit 是允许完成的最后一个回合。
        public int playerHP=42, enemyHP=18, turnLimit=15;
        // 玩家技能库，含可供换入的技能。每个技能 ID 必须唯一。
        public List<SkillSpec> skills=new List<SkillSpec>();
        // 敌方按回合循环使用的招式列表。首回合取第一项，至少需要一项。
        public List<SkillSpec> enemyPattern=new List<SkillSpec>();
        // 固定行动键按顺序绑定的技能 ID。多个键可共享同一技能，槽位数量与规则数量独立。
        public List<string> actionSlots=new List<string>();
    }
    // 一条已经发生的战斗事实。规则读取事件进行匹配，界面依据同一事件播放表现。
    public sealed class CombatEvent
    {
        // Type 表示事实类型。SkillId 在使用技能和发起攻击时记录技能 ID，其他事件默认留空。
        public readonly string Type, SkillId;
        // Causer 记录造成者，Affected 是匹配第一格的单位。用技能时取使用者，失血时取掉血者。
        public readonly UnitId Causer, Affected;
        // Amount 是事件对应的实际量，Requested 是抵挡前的伤害，Absorbed 是被盾抵消的部分。
        // SourceRule 为来源规则的零基位置，基础事件用 -1，因而所有规则槽均可检查。
        public readonly int Amount, Requested, Absorbed, SourceRule;
        // 本场内的根行动序号。一次技能的各段及其规则链共用此值，回合开始另取序号。
        public readonly long RootActionId;
        // 在生成事件时固定双方身份、数量和来源。非伤害事件通常省略 requested 与 absorbed。
        public CombatEvent(string type, UnitId causer, UnitId affected, int amount, long root, int source, string skillId="", int requested=0, int absorbed=0)
        { Type=type; Causer=causer; Affected=affected; Amount=amount; RootActionId=root; SourceRule=source; SkillId=skillId; Requested=requested; Absorbed=absorbed; }
    }
    // 事件发生时的数值快照。即使核心已推进到下一回合，界面仍可按原顺序回放。
    public sealed class CombatFrame
    {
        // 产生这帧的事实，决定飘字种类、数值和所属角色。
        public readonly CombatEvent Event;
        // PlayerHP、EnemyHP 保存当时双方生命，PlayerShield、EnemyShield 保存当时双方剩余护盾。
        public readonly int PlayerHP, EnemyHP, PlayerShield, EnemyShield;
        // 从 player 和 enemy 复制数值并关联事件 e，后续单位变化不会改动已记录的帧。
        public CombatFrame(CombatEvent e, CombatUnit player, CombatUnit enemy)
        { Event=e; PlayerHP=player.HP; EnemyHP=enemy.HP; PlayerShield=player.Shield; EnemyShield=enemy.Shield; }
    }
    // 一次 Begin 或成功 TryAct 的输出。一个批次可包含多个独立根行动。
    public sealed class CombatBatch
    {
        // 依记录先后追加的内部快照列表，顺序就是界面的播放顺序。
        readonly List<CombatFrame> frames=new List<CombatFrame>();
        // 对外提供只读帧序列，供播放逻辑和独立测试逐帧检查。
        public IReadOnlyList<CombatFrame> Frames { get { return frames; } }
        // 该批次全部结算完毕时的战果，可能仍为进行中。
        public CombatOutcome Outcome { get; internal set; }
        // 批次结束时所在的回合。若已完成下一回合的开场规则，这里就是新回合号。
        public int Turn { get; internal set; }
        // 将新生成的快照追加到批次末尾，保留同一效果发出的多条事实。
        internal void Add(CombatFrame frame) { frames.Add(frame); }
    }
    // 向效果处理器传递本次执行所需的战斗实例、身份和来源信息。
    public sealed class EffectContext
    {
        // 当前会话。处理器通过它修改实际单位并记录变化。
        public readonly CombatSession Session;
        // Causer 沿用命中事件的造成者，Trigger 取该事件的实际受影响者，后者用于解析相对目标。
        public readonly UnitId Causer, Trigger;
        // 当前根行动编号，连锁产生的所有事实沿用此编号。
        public readonly long Root;
        // 正在执行的规则位置，从 0 开始。直接执行技能本体时为 -1。
        public readonly int RulePosition;
        // 绑定本次效果的执行上下文。基础技能把使用者同时作为 causer 和 trigger。
        internal EffectContext(CombatSession session, UnitId causer, UnitId trigger, long root, int position)
        { Session=session; Causer=causer; Trigger=trigger; Root=root; RulePosition=position; }
    }
    // 按稳定 ID 注册条件、对象和结果。新行为在对应字典中扩展，已有行为通过配置复用。
    public sealed class CombatHandlers
    {
        // 条件 ID 对应一个判断函数，输入候选事件和规则，返回该事件是否符合条件。
        public readonly Dictionary<string,Func<CombatEvent,RuleSpec,bool>> Conditions=new Dictionary<string,Func<CombatEvent,RuleSpec,bool>>();
        // 第三格对象 ID 对应一个选择函数，输入实际触发单位，返回效果最终施加的单位。
        public readonly Dictionary<string,Func<UnitId,UnitId>> Objects=new Dictionary<string,Func<UnitId,UnitId>>();
        // 结果 ID 对应执行函数，依次接收上下文、解析后的目标和配置量。
        public readonly Dictionary<string,Action<EffectContext,UnitId,int>> Effects=new Dictionary<string,Action<EffectContext,UnitId,int>>();
        // A separate registry prevents relative target selectors in the first field.
        // 第一格独立使用单位判断函数，内置仅允许我方或敌方，避免误用第三格的相对选择器。
        public readonly Dictionary<string,Func<UnitId,bool>> TriggerObjects=new Dictionary<string,Func<UnitId,bool>>();
        // 注册内置选择器、事件条件和原子效果。可在构造会话前向此实例添加自定义处理器。
        public CombatHandlers()
        {
            TriggerObjects.Add("player",u=>u==UnitId.Player);
            TriggerObjects.Add("enemy",u=>u==UnitId.Enemy);
            Objects.Add("player",u=>UnitId.Player); Objects.Add("enemy",u=>UnitId.Enemy);
            // 例如敌方失血时，trigger 指敌方，opponent 指我方，无论伤害由谁造成。
            Objects.Add("trigger",u=>u); Objects.Add("opponent",u=>u==UnitId.Player?UnitId.Enemy:UnitId.Player);
            // 每种条件先核对事件类型，再按需检查技能 ID。空筛选允许该类型的所有技能。
            foreach(var type in new[]{"skill.used","attack.used","turn.started","life.lost","life.restored","shield.gained","shield.depleted","damage.resolved"})
            { var eventType=type; Conditions.Add(eventType,(e,r)=>e.Type==eventType&&(string.IsNullOrEmpty(r.skillId)||r.skillId==e.SkillId)); }
            Effects.Add("damage",(c,u,n)=>c.Session.Damage(c,u,n));
            Effects.Add("life.lose",(c,u,n)=>c.Session.LoseLife(c,u,n));
            Effects.Add("life.restore",(c,u,n)=>c.Session.RestoreLife(c,u,n));
            Effects.Add("shield.add",(c,u,n)=>c.Session.AddShield(c,u,n));
        }
    }
    // 单场战斗的纯 C# 结算入口。Begin 处理开场，TryAct 同步推进到下一次选择或终局。
    public sealed class CombatSession
    {
        // 当前会话持有的配置引用。换绑会修改其中的 actionSlots，调用方负责隔离不同场次。
        readonly CombatConfig config;
        // 按装备顺序复制的规则列表，索引既决定检查顺序，也作为事件的来源位置。
        readonly List<RuleSpec> rules;
        // 玩家技能 ID 到配置的索引，供换绑、可用性检查和实际执行共用。
        readonly Dictionary<string,SkillSpec> skills=new Dictionary<string,SkillSpec>();
        // 当前根行动内按产生时间排列的事实。换根时清空，旧事实仍保留在批次快照里。
        readonly List<CombatEvent> rootEvents=new List<CombatEvent>();
        // 正在写入的结算批次。FinishBatch 交出结果后清空这个引用。
        CombatBatch batch;
        // 本场最近分配的根行动编号，每次开始独立事件序列时递增。
        long nextRoot;
        // 本场使用的条件、对象和结果处理器集合，也用于开战前的配置校验。
        public readonly CombatHandlers Handlers;
        // Player 为我方实例，Enemy 为敌方实例，分别持有自己的生命、护盾及状态。
        public readonly CombatUnit Player, Enemy;
        // 当前战果。只有 Playing 可以继续推进，首次提交终局后保持不变。
        public CombatOutcome Outcome { get; private set; }
        // 核心当前所处的输入阶段。界面播放期间另有独立的输入锁。
        public CombatPhase Phase { get; private set; }
        // 当前回合号。Begin 前为 0，首次 StartTurn 后为 1。
        public int Turn { get; private set; }
        // Input is a (turn token, skill ID) pair, never a button index or a display name.
        // 每次开放新选择时递增。提交时带回原编号，可拒绝上一轮延迟到达的请求。
        public long ChoiceToken { get; private set; }
        // 实际提交终局的次数，供测试确认同一场胜负只记录一次。
        public int OutcomeCommits { get; private set; }
        // 回合开始时已选定的敌招，预告显示和敌方执行共用这一项。
        public SkillSpec ScheduledEnemy { get; private set; }
        // 按实际检查顺序暴露规则列表的只读视图，规则对象本身仍可启用或停用。
        public IReadOnlyList<RuleSpec> Rules { get { return rules.AsReadOnly(); } }
        // 用 config 初始化双方及技能索引，按传入顺序装入 rules。省略规则时为空，省略 handlers 时使用内置处理器。
        // 构造只准备数据，调用 Begin 后才结算首回合。非法 ID、缺失排程等配置错误会在初始化阶段抛出。
        public CombatSession(CombatConfig config, IEnumerable<RuleSpec> rules=null, CombatHandlers handlers=null)
        {
            if(config==null||config.turnLimit<1||config.enemyPattern.Count==0) throw new ArgumentException("Incomplete combat config");
            this.config=config; Handlers=handlers??new CombatHandlers();
            this.rules=rules==null?new List<RuleSpec>():new List<RuleSpec>(rules);
            Player=new CombatUnit(UnitId.Player,config.playerHP); Enemy=new CombatUnit(UnitId.Enemy,config.enemyHP);
            foreach(var s in config.skills) { ValidateSkill(s); skills.Add(s.id,s); }
            foreach(var s in config.enemyPattern) ValidateSkill(s);
            foreach(var id in config.actionSlots) if(!skills.ContainsKey(id)) throw new ArgumentException("Unknown action skill: "+id);
            foreach(var r in this.rules)
            {
                if(r==null||!Handlers.TriggerObjects.ContainsKey(r.triggerObject)||!Handlers.Conditions.ContainsKey(r.condition)) throw new ArgumentException("Invalid rule trigger");
                ValidateEffect(r.effect);
            }
            Phase=CombatPhase.Resolving;
        }
        // 检查技能是否存在、ID 是否为空，并逐项验证其效果。玩家技能 ID 的重复由字典添加时检测。
        void ValidateSkill(SkillSpec s)
        {
            if(s==null||string.IsNullOrEmpty(s.id)) throw new ArgumentException("Missing skill ID");
            foreach(var e in s.effects) ValidateEffect(e);
        }
        // 校验效果量非负且执行函数和目标选择器都已注册，避免在行动中途才发现配置缺失。
        void ValidateEffect(EffectSpec e)
        {
            if(e==null||e.amount<0||!Handlers.Effects.ContainsKey(e.id)||!Handlers.Objects.ContainsKey(e.target)) throw new ArgumentException("Invalid effect");
        }
        // 按单位身份取得本场对应实例，效果处理器在该实例上读取和修改数值。
        public CombatUnit Unit(UnitId id) { return id==UnitId.Player?Player:Enemy; }
        // 按稳定 ID 查询玩家技能。传入空引用或未知 ID 时返回 null。
        public SkillSpec Skill(string id) { SkillSpec skill; return id!=null&&skills.TryGetValue(id,out skill)?skill:null; }
        // 判断当前能否提交该技能。需处于选择阶段、战斗仍在进行、技能可用且至少绑定在一个键上。
        public bool CanUse(string id) { var s=Skill(id); return Phase==CombatPhase.Choosing&&Outcome==CombatOutcome.Playing&&s!=null&&s.available&&config.actionSlots.Contains(id); }
        // 把零基行动槽 slot 换绑到已注册技能 skillId。只允许在选择阶段换绑，界面由控制器刷新。
        public void BindSlot(int slot,string skillId)
        {
            if(Phase!=CombatPhase.Choosing) throw new InvalidOperationException("Cannot bind while resolving");
            if(!skills.ContainsKey(skillId)) throw new ArgumentException("Unknown skill");
            config.actionSlots[slot]=skillId;
        }
        // 返回指定行动槽此刻绑定的技能 ID，调用方须提供有效的零基下标。
        public string SlotId(int slot) { return config.actionSlots[slot]; }
        // 每场仅可调用一次。返回首回合开场批次，开场规则也可能直接决定胜负。
        public CombatBatch Begin()
        {
            if(Turn!=0) throw new InvalidOperationException("Already started");
            batch=new CombatBatch(); StartTurn(); return FinishBatch();
        }
        // 尝试用 choiceToken 提交 skillId。请求失效时返回 false，result 为空，回合不推进。
        // 成功时返回 true，result 包含玩家、仍能行动的敌方以及可能发生的下一回合开场事件。
        public bool TryAct(string skillId,long choiceToken,out CombatBatch result)
        {
            result=null;
            if(choiceToken!=ChoiceToken||!CanUse(skillId)) return false;
            Phase=CombatPhase.Resolving;
            batch=new CombatBatch();
            ResolveSkill(Skill(skillId),UnitId.Player);
            if(Outcome==CombatOutcome.Playing)
            {
                // 敌方行动前清掉其旧盾，再执行本回合已排程的招式，查看预告不会重新选招。
                Enemy.Shield=0; SyncShield(Enemy,"turn.cleanup");
                ResolveSkill(ScheduledEnemy,UnitId.Enemy);
            }
            if(Outcome==CombatOutcome.Playing)
            {
                // 最后一回合仍允许双方完成行动。双方都存活才检查超时，已产生的胜负优先。
                if(Turn>=config.turnLimit) Commit(CombatOutcome.Lost);
                else StartTurn();
            }
            result=FinishBatch(); return true;
        }
        // 写入批次最终战果与回合号，交出当前批次并解除会话对它的写入引用。
        CombatBatch FinishBatch()
        {
            batch.Outcome=Outcome; batch.Turn=Turn;
            var result=batch; batch=null; return result;
        }
        // 推进回合，按循环排程敌招，清理玩家旧盾，再单独结算回合开始规则。
        void StartTurn()
        {
            Turn++;
            ScheduledEnemy=config.enemyPattern[(Turn-1)%config.enemyPattern.Count];
            Player.Shield=0; SyncShield(Player,"turn.cleanup");
            long root=NewRoot();
            Record("turn.started",UnitId.Player,UnitId.Player,0,root,-1);
            Chain();
            // 开场规则未造成败退时才发放新的选择编号，防止终局后又开放输入。
            if(Outcome==CombatOutcome.Playing) { ChoiceToken++; Phase=CombatPhase.Choosing; }
        }
        // 清空上一根行动的匹配候选并返回新编号。批次仍保留此前各根行动的快照。
        long NewRoot() { rootEvents.Clear(); return ++nextRoot; }
        // 让 actor 使用 skill。先记录使用事实，按顺序结算技能本体，双方存活才进入规则链。
        void ResolveSkill(SkillSpec skill,UnitId actor)
        {
            long root=NewRoot();
            // 使用技能的受影响者取使用者，因此第一格可以直接按使用者身份匹配。
            Record("skill.used",actor,actor,0,root,-1,skill.id);
            if(skill.attack) Record("attack.used",actor,actor,0,root,-1,skill.id);
            var context=new EffectContext(this,actor,actor,root,-1);
            foreach(var effect in skill.effects)
            {
                Apply(context,effect);
                if(Outcome!=CombatOutcome.Playing) return;
            }
            Chain();
        }
        // 按装备顺序从上到下扫描，每个槽在本次根行动中最多执行一次。遇到败退立即停止。
        void Chain()
        {
            // Each position is visited once per root. Earliest eligible event binds its context.
            for(int i=0;i<rules.Count&&Outcome==CombatOutcome.Playing;i++)
            {
                var rule=rules[i]; if(!rule.enabled) continue;
                CombatEvent match=null;
                // 只接收基础事件或更靠前的槽产生的事件。按时间取首个命中项，允许跨过未匹配的中间槽。
                foreach(var e in rootEvents)
                    if(e.SourceRule<i&&Handlers.TriggerObjects[rule.triggerObject](e.Affected)&&Handlers.Conditions[rule.condition](e,rule)) { match=e; break; }
                if(match==null) continue;
                // 退出事件枚举后再执行结果。新事件追加到末尾，仅供尚未检查的下方槽使用。
                int before=rootEvents.Count;
                Apply(new EffectContext(this,match.Causer,match.Affected,match.RootActionId,i),rule.effect);
                // 只有执行完却没有数值事件时才补表现标记。它不参与匹配，也不会伪造零点回血。
                if(rootEvents.Count==before)
                    batch.Add(new CombatFrame(new CombatEvent("rule.executed",match.Causer,match.Affected,0,match.RootActionId,i),Player,Enemy));
            }
        }
        // 依据实际触发单位解析第三格，再执行一个结果。处理器返回时立即检查双方生命。
        void Apply(EffectContext context,EffectSpec effect)
        {
            if(Outcome!=CombatOutcome.Playing) return;
            var target=Handlers.Objects[effect.target](context.Trigger);
            Handlers.Effects[effect.id](context,target,effect.amount);
            CheckDefeat(); // Atomic boundary. No resurrection or later rule after defeat.
        }
        // 将一条事实同时写入当前根行动的匹配列表和界面批次，记录此刻双方生命与护盾。
        internal void Record(string type,UnitId causer,UnitId affected,int amount,long root,int source,string skillId="",int requested=0,int absorbed=0)
        {
            var e=new CombatEvent(type,causer,affected,amount,root,source,skillId,requested,absorbed);
            rootEvents.Add(e); batch.Add(new CombatFrame(e,Player,Enemy));
        }
        // 结算一次普通伤害。先扣护盾，再按剩余生命截断实伤。上下文 c 提供造成者和事件来源。
        public void Damage(EffectContext c,UnitId target,int amount)
        {
            var unit=Unit(target); int oldShield=unit.Shield;
            int absorbed=Math.Min(unit.Shield,amount); unit.Shield-=absorbed;
            int lost=Math.Min(unit.HP,amount-absorbed); unit.HP-=lost;
            SyncShield(unit,"action."+c.Root);
            // 例如 5 点伤害命中 3 点盾，伤害事件保留请求量 5 和吸收量 3，失血事件只记录实际掉血 2。
            Record("damage.resolved",c.Causer,target,lost,c.Root,c.RulePosition,"",amount,absorbed);
            // 仅当本次命中使正数护盾降至零时记录耗尽。完全抵挡时不会产生失血事件。
            if(oldShield>0&&unit.Shield==0) Record("shield.depleted",c.Causer,target,oldShield,c.Root,c.RulePosition);
            if(lost>0) Record("life.lost",c.Causer,target,lost,c.Root,c.RulePosition);
        }
        // 直接扣除目标生命，绕过护盾。实际损失至多为当前生命，零变化不发事件。
        public void LoseLife(EffectContext c,UnitId target,int amount)
        {
            var unit=Unit(target); int lost=Math.Min(unit.HP,amount); unit.HP-=lost;
            if(lost>0) Record("life.lost",c.Causer,target,lost,c.Root,c.RulePosition);
        }
        // 向目标回复至多 amount 点生命，以缺失生命为上限。满血时不产生回复事件。
        public void RestoreLife(EffectContext c,UnitId target,int amount)
        {
            var unit=Unit(target); int gained=Math.Min(unit.MaxHP-unit.HP,amount); unit.HP+=gained;
            if(gained>0) Record("life.restored",c.Causer,target,gained,c.Root,c.RulePosition);
        }
        // 将 amount 叠加到目标现有护盾并同步状态，正数增量才产生获得护盾事件。
        public void AddShield(EffectContext c,UnitId target,int amount)
        {
            var unit=Unit(target); unit.Shield+=amount; SyncShield(unit,"action."+c.Root+"/rule."+c.RulePosition);
            if(amount>0) Record("shield.gained",c.Causer,target,amount,c.Root,c.RulePosition);
        }
        // 用当前盾量重建该单位的护盾状态，保留其他状态。source 标记最近一次同步来源，盾归零时移除条目。
        static void SyncShield(CombatUnit unit,string source)
        {
            unit.Statuses.RemoveAll(s=>s.id=="shield");
            if(unit.Shield>0) unit.Statuses.Add(new StatusState{id="shield",source=source,stacks=unit.Shield,remainingTurns=1});
        }
        // 在原子效果结束后判定败退。按我方、敌方的顺序检测，任一方生命耗尽便提交战果。
        void CheckDefeat()
        {
            if(Player.HP<=0) Commit(CombatOutcome.Lost);
            else if(Enemy.HP<=0) Commit(CombatOutcome.Won);
        }
        // 只接受本场第一次终局提交，同时更新战果、提交计数和输入阶段。
        void Commit(CombatOutcome outcome)
        {
            if(Outcome!=CombatOutcome.Playing) return;
            Outcome=outcome; OutcomeCommits++; Phase=CombatPhase.Finished;
        }
    }
}
