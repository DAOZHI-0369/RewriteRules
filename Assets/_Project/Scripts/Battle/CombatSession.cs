using System;
using System.Collections.Generic;

namespace RewriteRules.Battle
{
    public enum UnitId { Player, Enemy }
    public enum CombatOutcome { Playing, Won, Lost }
    public enum CombatPhase { Choosing, Resolving, Finished }

    [Serializable] public sealed class StatusState
    {
        public string id, source;
        public int stacks, remainingTurns;
    }
    public sealed class CombatUnit
    {
        public readonly UnitId Id;
        public int HP { get; internal set; }
        public int MaxHP { get; private set; }
        public int Shield { get; internal set; }
        public readonly List<StatusState> Statuses = new List<StatusState>();
        public CombatUnit(UnitId id, int maxHP) { if (maxHP <= 0) throw new ArgumentOutOfRangeException("maxHP"); Id=id; HP=MaxHP=maxHP; }
    }
    [Serializable] public sealed class EffectSpec
    {
        public string id, target;
        public int amount;
        public EffectSpec() {}
        public EffectSpec(string id, string target, int amount) { this.id=id; this.target=target; this.amount=amount; }
    }
    [Serializable] public sealed class SkillSpec
    {
        public string id, title;
        public bool attack, available=true;
        public List<EffectSpec> effects=new List<EffectSpec>();
    }
    [Serializable] public sealed class RuleSpec
    {
        // First object is absolute. Relative selectors are legal only in effect.target.
        public string triggerObject, condition, skillId;
        public bool enabled=true;
        public EffectSpec effect;
    }
    [Serializable] public sealed class CombatConfig
    {
        public int playerHP=42, enemyHP=18, turnLimit=15;
        public List<SkillSpec> skills=new List<SkillSpec>();
        public List<SkillSpec> enemyPattern=new List<SkillSpec>();
        public List<string> actionSlots=new List<string>();
    }
    public sealed class CombatEvent
    {
        public readonly string Type, SkillId;
        public readonly UnitId Causer, Affected;
        public readonly int Amount, Requested, Absorbed, SourceRule;
        public readonly long RootActionId;
        public CombatEvent(string type, UnitId causer, UnitId affected, int amount, long root, int source, string skillId="", int requested=0, int absorbed=0)
        { Type=type; Causer=causer; Affected=affected; Amount=amount; RootActionId=root; SourceRule=source; SkillId=skillId; Requested=requested; Absorbed=absorbed; }
    }
    public sealed class CombatFrame
    {
        public readonly CombatEvent Event;
        public readonly int PlayerHP, EnemyHP, PlayerShield, EnemyShield;
        public CombatFrame(CombatEvent e, CombatUnit player, CombatUnit enemy)
        { Event=e; PlayerHP=player.HP; EnemyHP=enemy.HP; PlayerShield=player.Shield; EnemyShield=enemy.Shield; }
    }
    public sealed class CombatBatch
    {
        readonly List<CombatFrame> frames=new List<CombatFrame>();
        public IReadOnlyList<CombatFrame> Frames { get { return frames; } }
        public CombatOutcome Outcome { get; internal set; }
        public int Turn { get; internal set; }
        internal void Add(CombatFrame frame) { frames.Add(frame); }
    }
    public sealed class EffectContext
    {
        public readonly CombatSession Session;
        public readonly UnitId Causer, Trigger;
        public readonly long Root;
        public readonly int RulePosition;
        internal EffectContext(CombatSession session, UnitId causer, UnitId trigger, long root, int position)
        { Session=session; Causer=causer; Trigger=trigger; Root=root; RulePosition=position; }
    }
    public sealed class CombatHandlers
    {
        public readonly Dictionary<string,Func<CombatEvent,RuleSpec,bool>> Conditions=new Dictionary<string,Func<CombatEvent,RuleSpec,bool>>();
        public readonly Dictionary<string,Func<UnitId,UnitId>> Objects=new Dictionary<string,Func<UnitId,UnitId>>();
        public readonly Dictionary<string,Action<EffectContext,UnitId,int>> Effects=new Dictionary<string,Action<EffectContext,UnitId,int>>();
        // A separate registry prevents relative target selectors in the first field.
        public readonly Dictionary<string,Func<UnitId,bool>> TriggerObjects=new Dictionary<string,Func<UnitId,bool>>();
        public CombatHandlers()
        {
            TriggerObjects.Add("player",u=>u==UnitId.Player);
            TriggerObjects.Add("enemy",u=>u==UnitId.Enemy);
            Objects.Add("player",u=>UnitId.Player); Objects.Add("enemy",u=>UnitId.Enemy);
            Objects.Add("trigger",u=>u); Objects.Add("opponent",u=>u==UnitId.Player?UnitId.Enemy:UnitId.Player);
            foreach(var type in new[]{"skill.used","attack.used","turn.started","life.lost","life.restored","shield.gained","shield.depleted","damage.resolved"})
            { var eventType=type; Conditions.Add(eventType,(e,r)=>e.Type==eventType&&(string.IsNullOrEmpty(r.skillId)||r.skillId==e.SkillId)); }
            Effects.Add("damage",(c,u,n)=>c.Session.Damage(c,u,n));
            Effects.Add("life.lose",(c,u,n)=>c.Session.LoseLife(c,u,n));
            Effects.Add("life.restore",(c,u,n)=>c.Session.RestoreLife(c,u,n));
            Effects.Add("shield.add",(c,u,n)=>c.Session.AddShield(c,u,n));
        }
    }
    public sealed class CombatSession
    {
        readonly CombatConfig config;
        readonly List<RuleSpec> rules;
        readonly Dictionary<string,SkillSpec> skills=new Dictionary<string,SkillSpec>();
        readonly List<CombatEvent> rootEvents=new List<CombatEvent>();
        CombatBatch batch;
        long nextRoot;
        public readonly CombatHandlers Handlers;
        public readonly CombatUnit Player, Enemy;
        public CombatOutcome Outcome { get; private set; }
        public CombatPhase Phase { get; private set; }
        public int Turn { get; private set; }
        // Input is a (turn token, skill ID) pair, never a button index or a display name.
        public long ChoiceToken { get; private set; }
        public int OutcomeCommits { get; private set; }
        public SkillSpec ScheduledEnemy { get; private set; }
        public IReadOnlyList<RuleSpec> Rules { get { return rules.AsReadOnly(); } }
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
        void ValidateSkill(SkillSpec s)
        {
            if(s==null||string.IsNullOrEmpty(s.id)) throw new ArgumentException("Missing skill ID");
            foreach(var e in s.effects) ValidateEffect(e);
        }
        void ValidateEffect(EffectSpec e)
        {
            if(e==null||e.amount<0||!Handlers.Effects.ContainsKey(e.id)||!Handlers.Objects.ContainsKey(e.target)) throw new ArgumentException("Invalid effect");
        }
        public CombatUnit Unit(UnitId id) { return id==UnitId.Player?Player:Enemy; }
        public SkillSpec Skill(string id) { SkillSpec skill; return id!=null&&skills.TryGetValue(id,out skill)?skill:null; }
        public bool CanUse(string id) { var s=Skill(id); return Phase==CombatPhase.Choosing&&Outcome==CombatOutcome.Playing&&s!=null&&s.available&&config.actionSlots.Contains(id); }
        public void BindSlot(int slot,string skillId)
        {
            if(Phase!=CombatPhase.Choosing) throw new InvalidOperationException("Cannot bind while resolving");
            if(!skills.ContainsKey(skillId)) throw new ArgumentException("Unknown skill");
            config.actionSlots[slot]=skillId;
        }
        public string SlotId(int slot) { return config.actionSlots[slot]; }
        public CombatBatch Begin()
        {
            if(Turn!=0) throw new InvalidOperationException("Already started");
            batch=new CombatBatch(); StartTurn(); return FinishBatch();
        }
        public bool TryAct(string skillId,long choiceToken,out CombatBatch result)
        {
            result=null;
            if(choiceToken!=ChoiceToken||!CanUse(skillId)) return false;
            Phase=CombatPhase.Resolving;
            batch=new CombatBatch();
            ResolveSkill(Skill(skillId),UnitId.Player);
            if(Outcome==CombatOutcome.Playing)
            {
                Enemy.Shield=0; SyncShield(Enemy,"turn.cleanup");
                ResolveSkill(ScheduledEnemy,UnitId.Enemy);
            }
            if(Outcome==CombatOutcome.Playing)
            {
                if(Turn>=config.turnLimit) Commit(CombatOutcome.Lost);
                else StartTurn();
            }
            result=FinishBatch(); return true;
        }
        CombatBatch FinishBatch()
        {
            batch.Outcome=Outcome; batch.Turn=Turn;
            var result=batch; batch=null; return result;
        }
        void StartTurn()
        {
            Turn++;
            ScheduledEnemy=config.enemyPattern[(Turn-1)%config.enemyPattern.Count];
            Player.Shield=0; SyncShield(Player,"turn.cleanup");
            long root=NewRoot();
            Record("turn.started",UnitId.Player,UnitId.Player,0,root,-1);
            Chain();
            if(Outcome==CombatOutcome.Playing) { ChoiceToken++; Phase=CombatPhase.Choosing; }
        }
        long NewRoot() { rootEvents.Clear(); return ++nextRoot; }
        void ResolveSkill(SkillSpec skill,UnitId actor)
        {
            long root=NewRoot();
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
        void Chain()
        {
            // Each position is visited once per root. Earliest eligible event binds its context.
            for(int i=0;i<rules.Count&&Outcome==CombatOutcome.Playing;i++)
            {
                var rule=rules[i]; if(!rule.enabled) continue;
                CombatEvent match=null;
                foreach(var e in rootEvents)
                    if(e.SourceRule<i&&Handlers.TriggerObjects[rule.triggerObject](e.Affected)&&Handlers.Conditions[rule.condition](e,rule)) { match=e; break; }
                if(match==null) continue;
                Apply(new EffectContext(this,match.Causer,match.Affected,match.RootActionId,i),rule.effect);
            }
        }
        void Apply(EffectContext context,EffectSpec effect)
        {
            if(Outcome!=CombatOutcome.Playing) return;
            var target=Handlers.Objects[effect.target](context.Trigger);
            Handlers.Effects[effect.id](context,target,effect.amount);
            CheckDefeat(); // Atomic boundary. No resurrection or later rule after defeat.
        }
        internal void Record(string type,UnitId causer,UnitId affected,int amount,long root,int source,string skillId="",int requested=0,int absorbed=0)
        {
            var e=new CombatEvent(type,causer,affected,amount,root,source,skillId,requested,absorbed);
            rootEvents.Add(e); batch.Add(new CombatFrame(e,Player,Enemy));
        }
        public void Damage(EffectContext c,UnitId target,int amount)
        {
            var unit=Unit(target); int oldShield=unit.Shield;
            int absorbed=Math.Min(unit.Shield,amount); unit.Shield-=absorbed;
            int lost=Math.Min(unit.HP,amount-absorbed); unit.HP-=lost;
            SyncShield(unit,"action."+c.Root);
            Record("damage.resolved",c.Causer,target,lost,c.Root,c.RulePosition,"",amount,absorbed);
            if(oldShield>0&&unit.Shield==0) Record("shield.depleted",c.Causer,target,oldShield,c.Root,c.RulePosition);
            if(lost>0) Record("life.lost",c.Causer,target,lost,c.Root,c.RulePosition);
        }
        public void LoseLife(EffectContext c,UnitId target,int amount)
        {
            var unit=Unit(target); int lost=Math.Min(unit.HP,amount); unit.HP-=lost;
            if(lost>0) Record("life.lost",c.Causer,target,lost,c.Root,c.RulePosition);
        }
        public void RestoreLife(EffectContext c,UnitId target,int amount)
        {
            var unit=Unit(target); int gained=Math.Min(unit.MaxHP-unit.HP,amount); unit.HP+=gained;
            if(gained>0) Record("life.restored",c.Causer,target,gained,c.Root,c.RulePosition);
        }
        public void AddShield(EffectContext c,UnitId target,int amount)
        {
            var unit=Unit(target); unit.Shield+=amount; SyncShield(unit,"action."+c.Root+"/rule."+c.RulePosition);
            if(amount>0) Record("shield.gained",c.Causer,target,amount,c.Root,c.RulePosition);
        }
        static void SyncShield(CombatUnit unit,string source)
        {
            unit.Statuses.RemoveAll(s=>s.id=="shield");
            if(unit.Shield>0) unit.Statuses.Add(new StatusState{id="shield",source=source,stacks=unit.Shield,remainingTurns=1});
        }
        void CheckDefeat()
        {
            if(Player.HP<=0) Commit(CombatOutcome.Lost);
            else if(Enemy.HP<=0) Commit(CombatOutcome.Won);
        }
        void Commit(CombatOutcome outcome)
        {
            if(Outcome!=CombatOutcome.Playing) return;
            Outcome=outcome; OutcomeCommits++; Phase=CombatPhase.Finished;
        }
    }
}
