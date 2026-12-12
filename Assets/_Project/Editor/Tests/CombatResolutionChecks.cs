using System;
using System.Collections.Generic;
using System.Linq;
using RewriteRules.Battle;
using UnityEditor;
using UnityEngine;

namespace RewriteRules.Tests
{
    // 编辑器中的独立战斗回归检查。使用内存配置运行纯结算核心，无需加载场景或操作界面。
    public static class CombatResolutionChecks
    {
        // 本次运行已经通过的断言数。每次 Run 开头归零，全部通过后写入结果摘要。
        static int checks;
        // 检查 value，失败时以 name 标明错误并中止，成功时累计通过数。
        static void Require(bool value,string name) { if(!value) throw new Exception("Combat check failed: "+name); checks++; }
        // 以 id 同时作为测试技能标识和名称，把 effects 按传入顺序装成技能本体。
        static SkillSpec Skill(string id,params EffectSpec[] effects)
        { return new SkillSpec{id=id,title=id,effects=new List<EffectSpec>(effects)}; }
        // 依据结果 ID、目标选择器和数量构造测试用原子效果。
        static EffectSpec Effect(string id,string target,int amount) { return new EffectSpec(id,target,amount); }
        // 每次创建独立测试配置。默认敌招没有效果，便于隔离玩家行动和规则产生的变化。
        static CombatConfig Config()
        {
            return new CombatConfig {
                playerHP=10,enemyHP=100,turnLimit=15,
                skills=new List<SkillSpec> {
                    // 测试整备只回复生命，护盾由首条测试规则提供。若技能自带护盾，交换规则后仍可能命中基础事件。
                    Skill("prepare",Effect("life.restore","player",2)),
                    Skill("wound",Effect("life.lose","player",3)),
                    Skill("strike",Effect("damage","enemy",5)),
                    Skill("shield",Effect("shield.add","player",3)),
                    // 故意在致死效果后追加自伤，检查核心能否在第一段结束后立即停止。
                    Skill("lethal",Effect("damage","enemy",100),Effect("life.lose","player",10)),
                    Skill("double",Effect("damage","enemy",5),Effect("damage","enemy",5)),
                    Skill("suicide",Effect("life.lose","player",10),Effect("life.restore","player",10))
                },
                actionSlots=new List<string>{"prepare","wound","strike","shield","lethal","double","suicide"},
                enemyPattern=new List<SkillSpec>{Skill("enemy.idle")}
            };
        }
        // 用 who 和 condition 定义触发条件，target、effect、amount 定义结果，skill 可限定具体技能。
        static RuleSpec Rule(string who,string condition,string effect,string target,int amount,string skill=null)
        { return new RuleSpec {triggerObject=who,condition=condition,skillId=skill,effect=Effect(effect,target,amount)}; }
        // 用可选配置 c 和有序规则 rules 建立会话并执行开场，返回可供断言的实例。
        static CombatSession Begin(CombatConfig c=null,params RuleSpec[] rules)
        { var s=new CombatSession(c??Config(),rules); s.Begin(); return s; }
        // 用会话 s 的当前选择编号提交 id，返回完整批次。预期合法的行动若遭拒绝，立即报告错误。
        static CombatBatch Act(CombatSession s,string id)
        { CombatBatch b; if(!s.TryAct(id,s.ChoiceToken,out b)) throw new Exception("Rejected test action "+id); return b; }
        // 每次创建全新的三条测试规则，便于交换顺序验证整备、加盾、失血、回血之间的依赖。
        static RuleSpec[] Chain()
        {
            return new[] {
                Rule("player","skill.used","shield.add","player",5,"prepare"),
                Rule("player","shield.gained","life.lose","enemy",4),
                Rule("enemy","life.lost","life.restore","opponent",2)
            };
        }
        // Unity 菜单入口。运行全部检查并将成功摘要输出到控制台。
        [MenuItem("RewriteRules/Tests/Run Combat Resolution Checks")]
        public static void RunMenu() { Debug.Log(Run()); }
        // 依次验证规则顺序、事件归属、行动合法性和终局。全部通过时返回计数摘要，失败时抛出异常。
        public static string Run()
        {
            checks=0;
            // 先自伤 3 点，再由整备回复 2 点，最后一条规则最多只能再回 1 点，借此检查实际回复量。
            var s=Begin(null,Chain()); Act(s,"wound"); var b=Act(s,"prepare");
            Require(s.Enemy.HP==96&&s.Player.HP==10,"ordered chain and actual trigger opposite");
            var r3=b.Frames.Select(f=>f.Event).Single(e=>e.SourceRule==2);
            Require(r3.Affected==UnitId.Player&&r3.Amount==1,"clamped actual heal");
            Require(b.Frames.Any(f=>f.Event.SourceRule==0)&&b.Frames.Any(f=>f.Event.SourceRule==1),"chain provenance");
            // 交换前两槽后，先检查的护盾条件尚未满足。后续加盾不能回头触发已检查的槽。
            var swapped=Chain(); var tmp=swapped[0];swapped[0]=swapped[1];swapped[1]=tmp;
            s=Begin(null,swapped);Act(s,"prepare");
            Require(s.Enemy.HP==100,"swapped upstream order cannot flow upward");
            // 中间槽要求敌方获得护盾，故意不匹配。第三槽仍应读到第一槽产生的我方护盾事件。
            s=Begin(null,
                Rule("player","skill.used","shield.add","player",5,"prepare"),
                Rule("enemy","shield.gained","life.lose","player",1),
                Rule("player","shield.gained","life.lose","enemy",4));
            b=Act(s,"prepare");
            Require(s.Enemy.HP==96&&b.Frames.Any(f=>f.Event.SourceRule==2),"slot 1 skips mismatched slot 2 to slot 3");
            // 两个上游槽分别造成失血。末槽本次只能加盾一次，下次行动又能触发。
            s=Begin(null,
                Rule("player","skill.used","life.lose","enemy",1,"prepare"),
                Rule("player","skill.used","life.lose","enemy",1,"prepare"),
                Rule("enemy","life.lost","shield.add","player",2));
            b=Act(s,"prepare");
            Require(b.Frames.Count(f=>f.Event.SourceRule==2)==1,"two upstream life losses fire downstream once per root");
            b=Act(s,"prepare"); Require(b.Frames.Count(f=>f.Event.SourceRule==2)==1,"limit resets next root");
            // 同一技能的两段伤害应共用根编号，既保留两次实际失血，也只触发一次下游规则。
            s=Begin(null,Rule("enemy","life.lost","shield.add","player",2));
            b=Act(s,"double"); Require(b.Frames.Count(f=>f.Event.SourceRule==0)==1,"multi-hit root shares rule limit");
            var events=b.Frames.Select(f=>f.Event).Where(e=>e.Type=="life.lost").ToArray();
            Require(events.Length==2&&events[0].RootActionId==events[1].RootActionId&&events.All(e=>e.SourceRule==-1),"base events carry common root and no source");
            // 两个槽都能继续产生同类事件，检查是否出现自触发或向上重扫。
            s=Begin(null,
                Rule("player","shield.gained","shield.add","player",2),
                Rule("player","shield.gained","shield.add","player",2));
            b=Act(s,"shield");
            Require(b.Frames.Count(f=>f.Event.SourceRule==0)==1&&b.Frames.Count(f=>f.Event.SourceRule==1)==1,"no self trigger or upward rescan");
            // 满血回复时，技能使用事实仍存在，但不能凭空产生实际回血事实。
            s=Begin(); b=Act(s,"prepare");
            Require(!b.Frames.Any(f=>f.Event.Type=="life.restored"),"full health prepare emits no actual heal");
            // 分别检查原始伤害、护盾吸收和实际失血，并核对造成者与受影响单位。
            var c=Config(); c.enemyPattern[0]=Skill("enemy.hit",Effect("damage","player",5));
            s=Begin(c); b=Act(s,"shield");
            var damage=b.Frames.Select(f=>f.Event).Single(e=>e.Type=="damage.resolved");
            Require(damage.Requested==5&&damage.Absorbed==3&&damage.Amount==2,"5 damage into 3 shield records 2 real loss");
            var lost=b.Frames.Select(f=>f.Event).Single(e=>e.Type=="life.lost");
            Require(lost.Causer==UnitId.Enemy&&lost.Affected==UnitId.Player&&lost.Amount==2,"causer differs from actual affected unit");
            Require(b.Frames.Count(f=>f.Event.Type=="shield.depleted")==1,"shield depletion emitted once");
            // 让盾量恰好等于伤害，确认破盾本身不会满足失去生命条件。
            c=Config();c.enemyPattern[0]=Skill("enemy.hit",Effect("damage","player",3));
            s=Begin(c,Rule("player","life.lost","life.lose","enemy",4)); b=Act(s,"shield");
            Require(!b.Frames.Any(f=>f.Event.Type=="life.lost")&&s.Enemy.HP==100,"zero loss does not match life loss");
            // 复用已消费的选择编号模拟迟到输入，再分别尝试未知技能和已禁用技能。
            s=Begin(); var token=s.ChoiceToken; b=Act(s,"strike"); CombatBatch rejected;
            Require(!s.TryAct("strike",token,out rejected)&&s.Enemy.HP==95,"stale token rejects rapid repeated input");
            Require(!s.TryAct("missing",s.ChoiceToken,out rejected),"unknown ID rejected");
            s.Skill("strike").available=false; Require(!s.TryAct("strike",s.ChoiceToken,out rejected),"unavailable skill rejected");
            // 将第二槽从自伤换成攻击，检查目标生命变化可区分新旧技能。
            s=Begin(); s.BindSlot(1,"strike"); b=Act(s,s.SlotId(1));
            Require(s.Enemy.HP==95&&s.Player.HP==10,"rebound second slot executes new ID not previous callback");
            // 致死后不应发生后续自伤、规则回血或敌方还击，终局也不能再次接收输入。
            s=Begin(null,Rule("enemy","life.lost","life.restore","enemy",100));b=Act(s,"lethal");
            Require(s.Outcome==CombatOutcome.Won&&s.Player.HP==10&&s.Enemy.HP==0,"lethal atomic stops later effects, rules, enemy action");
            Require(s.OutcomeCommits==1&&!s.TryAct("prepare",s.ChoiceToken,out rejected),"outcome only committed once");
            // 将回复排在致死自伤之后，检查同一技能内也无法复活。
            s=Begin();b=Act(s,"suicide");
            Require(s.Outcome==CombatOutcome.Lost&&s.Player.HP==0,"no revival after atomic defeat");
            // 回合开始规则可以直接获胜，此时不得开放第一次玩家选择。
            s=Begin(null,Rule("player","turn.started","life.lose","enemy",100));
            Require(s.Outcome==CombatOutcome.Won&&s.Turn==1&&!s.CanUse("strike"),"turn start rules resolve before choice");
            // 用两招循环检查首回合及下一回合的排程时点。
            c=Config();c.enemyPattern.Add(Skill("enemy.second"));
            s=Begin(c);Require(s.ScheduledEnemy.id=="enemy.idle","intent scheduled at first turn start");
            Act(s,"prepare"); Require(s.ScheduledEnemy.id=="enemy.second","next scheduled action determined before choice");
            // 将回合上限缩短为 1，验证双方存活时按配置判定超时。
            c=Config();c.turnLimit=1;s=Begin(c);Act(s,"prepare");
            Require(s.Outcome==CombatOutcome.Lost&&s.Turn==1,"configured turn limit preserved");
            // 尝试将相对对象放入第一格，预期初始化时即被拒绝。
            bool invalid=false;
            try { Begin(null,Rule("opponent","life.lost","life.restore","player",2)); } catch(ArgumentException) { invalid=true; }
            Require(invalid,"relative first object rejected");
            // 单独注册触发对象、效果对象、条件和结果，检查扩展行为能通过配置组合使用。
            var handlers=new CombatHandlers();
            handlers.TriggerObjects.Add("any",u=>true);
            handlers.Objects.Add("same",u=>u);
            handlers.Conditions.Add("custom",(e,r)=>e.Type=="skill.used"&&e.SkillId=="prepare");
            handlers.Effects.Add("custom.shield",(context,u,n)=>context.Session.AddShield(context,u,n));
            s=new CombatSession(Config(),new[]{Rule("any","custom","custom.shield","same",2)},handlers);s.Begin();b=Act(s,"prepare");
            Require(b.Frames.Any(f=>f.Event.Type=="shield.gained"&&f.Event.Amount==2),"condition object and effect handlers extend independently");
            // 玩家自伤和敌方攻击在同一回合内分别造成失血。两次根行动应各触发一次同一规则。
            c=Config();c.enemyPattern[0]=Skill("enemy.hit",Effect("damage","player",1));
            s=Begin(c,Rule("player","life.lost","shield.add","enemy",1));b=Act(s,"wound");
            var perRoot=b.Frames.Where(f=>f.Event.SourceRule==0).Select(f=>f.Event).ToArray();
            Require(perRoot.Length==2&&perRoot[0].RootActionId!=perRoot[1].RootActionId,"rule resets between player and enemy actions in same turn");
            // 同一根行动先让我方失血再让敌方失血。按最早事件解析对方时应给敌方加盾。
            c=Config();c.skills.Add(Skill("both",Effect("life.lose","player",1),Effect("life.lose","enemy",1)));c.actionSlots.Add("both");
            handlers=new CombatHandlers();handlers.TriggerObjects.Add("any",u=>true);
            s=new CombatSession(c,new[]{Rule("any","life.lost","shield.add","opponent",1)},handlers);s.Begin();b=Act(s,"both");
            Require(b.Frames.Single(f=>f.Event.SourceRule==0).Event.Affected==UnitId.Enemy,"earliest matching event binds trigger context");
            // 敌人自己造成自身失血时，其对方仍是玩家，验证相对目标不依赖伤害来源。
            c=Config();c.enemyPattern[0]=Skill("enemy.self",Effect("life.lose","enemy",1));
            s=Begin(c,Rule("enemy","life.lost","life.restore","opponent",2));b=Act(s,"wound");
            Require(s.Player.HP==9&&b.Frames.Any(f=>f.Event.SourceRule==0&&f.Event.Affected==UnitId.Player),"enemy self damage still heals actual trigger opponent");
            // 将唯一匹配的规则放在第七槽，验证遍历不受四个行动键或常用测试槽数限制。
            var many=new List<RuleSpec>();
            for(int i=0;i<6;i++)many.Add(Rule("enemy","shield.gained","life.lose","player",1));
            many.Add(Rule("player","skill.used","life.lose","enemy",1,"prepare"));
            s=Begin(null,many.ToArray());b=Act(s,"prepare");
            Require(s.Enemy.HP==99&&b.Frames.Any(f=>f.Event.SourceRule==6),"ordered list is not capped at four test slots");
            return "[RewriteRules] "+checks+" combat resolution checks passed (no UI dependencies in CombatSession).";
        }
    }
}
