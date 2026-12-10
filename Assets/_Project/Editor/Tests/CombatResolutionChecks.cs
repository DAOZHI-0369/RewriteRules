using System;
using System.Collections.Generic;
using System.Linq;
using RewriteRules.Battle;
using UnityEditor;
using UnityEngine;

namespace RewriteRules.Tests
{
    public static class CombatResolutionChecks
    {
        static int checks;
        static void Require(bool value,string name) { if(!value) throw new Exception("Combat check failed: "+name); checks++; }
        static SkillSpec Skill(string id,params EffectSpec[] effects)
        { return new SkillSpec{id=id,title=id,effects=new List<EffectSpec>(effects)}; }
        static EffectSpec Effect(string id,string target,int amount) { return new EffectSpec(id,target,amount); }
        static CombatConfig Config()
        {
            return new CombatConfig {
                playerHP=10,enemyHP=100,turnLimit=15,
                skills=new List<SkillSpec> {
                    Skill("prepare",Effect("life.restore","player",2)),
                    Skill("wound",Effect("life.lose","player",3)),
                    Skill("strike",Effect("damage","enemy",5)),
                    Skill("shield",Effect("shield.add","player",3)),
                    Skill("lethal",Effect("damage","enemy",100),Effect("life.lose","player",10)),
                    Skill("double",Effect("damage","enemy",5),Effect("damage","enemy",5)),
                    Skill("suicide",Effect("life.lose","player",10),Effect("life.restore","player",10))
                },
                actionSlots=new List<string>{"prepare","wound","strike","shield","lethal","double","suicide"},
                enemyPattern=new List<SkillSpec>{Skill("enemy.idle")}
            };
        }
        static RuleSpec Rule(string who,string condition,string effect,string target,int amount,string skill=null)
        { return new RuleSpec {triggerObject=who,condition=condition,skillId=skill,effect=Effect(effect,target,amount)}; }
        static CombatSession Begin(CombatConfig c=null,params RuleSpec[] rules)
        { var s=new CombatSession(c??Config(),rules); s.Begin(); return s; }
        static CombatBatch Act(CombatSession s,string id)
        { CombatBatch b; if(!s.TryAct(id,s.ChoiceToken,out b)) throw new Exception("Rejected test action "+id); return b; }
        static RuleSpec[] Chain()
        {
            return new[] {
                Rule("player","skill.used","shield.add","player",5,"prepare"),
                Rule("player","shield.gained","life.lose","enemy",4),
                Rule("enemy","life.lost","life.restore","opponent",2)
            };
        }
        [MenuItem("RewriteRules/Tests/Run Combat Resolution Checks")]
        public static void RunMenu() { Debug.Log(Run()); }
        public static string Run()
        {
            checks=0;
            var s=Begin(null,Chain()); Act(s,"wound"); var b=Act(s,"prepare");
            Require(s.Enemy.HP==96&&s.Player.HP==10,"ordered chain and actual trigger opposite");
            var r3=b.Frames.Select(f=>f.Event).Single(e=>e.SourceRule==2);
            Require(r3.Affected==UnitId.Player&&r3.Amount==1,"clamped actual heal");
            Require(b.Frames.Any(f=>f.Event.SourceRule==0)&&b.Frames.Any(f=>f.Event.SourceRule==1),"chain provenance");
            var swapped=Chain(); var tmp=swapped[0];swapped[0]=swapped[1];swapped[1]=tmp;
            s=Begin(null,swapped);Act(s,"prepare");
            Require(s.Enemy.HP==100,"swapped upstream order cannot flow upward");
            s=Begin(null,
                Rule("player","skill.used","shield.add","player",5,"prepare"),
                Rule("enemy","shield.gained","life.lose","player",1),
                Rule("player","shield.gained","life.lose","enemy",4));
            b=Act(s,"prepare");
            Require(s.Enemy.HP==96&&b.Frames.Any(f=>f.Event.SourceRule==2),"slot 1 skips mismatched slot 2 to slot 3");
            s=Begin(null,
                Rule("player","skill.used","life.lose","enemy",1,"prepare"),
                Rule("player","skill.used","life.lose","enemy",1,"prepare"),
                Rule("enemy","life.lost","shield.add","player",2));
            b=Act(s,"prepare");
            Require(b.Frames.Count(f=>f.Event.SourceRule==2)==1,"two upstream life losses fire downstream once per root");
            b=Act(s,"prepare"); Require(b.Frames.Count(f=>f.Event.SourceRule==2)==1,"limit resets next root");
            s=Begin(null,Rule("enemy","life.lost","shield.add","player",2));
            b=Act(s,"double"); Require(b.Frames.Count(f=>f.Event.SourceRule==0)==1,"multi-hit root shares rule limit");
            var events=b.Frames.Select(f=>f.Event).Where(e=>e.Type=="life.lost").ToArray();
            Require(events.Length==2&&events[0].RootActionId==events[1].RootActionId&&events.All(e=>e.SourceRule==-1),"base events carry common root and no source");
            s=Begin(null,
                Rule("player","shield.gained","shield.add","player",2),
                Rule("player","shield.gained","shield.add","player",2));
            b=Act(s,"shield");
            Require(b.Frames.Count(f=>f.Event.SourceRule==0)==1&&b.Frames.Count(f=>f.Event.SourceRule==1)==1,"no self trigger or upward rescan");
            s=Begin(); b=Act(s,"prepare");
            Require(!b.Frames.Any(f=>f.Event.Type=="life.restored"),"full health prepare emits no actual heal");
            var c=Config(); c.enemyPattern[0]=Skill("enemy.hit",Effect("damage","player",5));
            s=Begin(c); b=Act(s,"shield");
            var damage=b.Frames.Select(f=>f.Event).Single(e=>e.Type=="damage.resolved");
            Require(damage.Requested==5&&damage.Absorbed==3&&damage.Amount==2,"5 damage into 3 shield records 2 real loss");
            var lost=b.Frames.Select(f=>f.Event).Single(e=>e.Type=="life.lost");
            Require(lost.Causer==UnitId.Enemy&&lost.Affected==UnitId.Player&&lost.Amount==2,"causer differs from actual affected unit");
            Require(b.Frames.Count(f=>f.Event.Type=="shield.depleted")==1,"shield depletion emitted once");
            c=Config();c.enemyPattern[0]=Skill("enemy.hit",Effect("damage","player",3));
            s=Begin(c,Rule("player","life.lost","life.lose","enemy",4)); b=Act(s,"shield");
            Require(!b.Frames.Any(f=>f.Event.Type=="life.lost")&&s.Enemy.HP==100,"zero loss does not match life loss");
            s=Begin(); var token=s.ChoiceToken; b=Act(s,"strike"); CombatBatch rejected;
            Require(!s.TryAct("strike",token,out rejected)&&s.Enemy.HP==95,"stale token rejects rapid repeated input");
            Require(!s.TryAct("missing",s.ChoiceToken,out rejected),"unknown ID rejected");
            s.Skill("strike").available=false; Require(!s.TryAct("strike",s.ChoiceToken,out rejected),"unavailable skill rejected");
            s=Begin(); s.BindSlot(1,"strike"); b=Act(s,s.SlotId(1));
            Require(s.Enemy.HP==95&&s.Player.HP==10,"rebound second slot executes new ID not previous callback");
            s=Begin(null,Rule("enemy","life.lost","life.restore","enemy",100));b=Act(s,"lethal");
            Require(s.Outcome==CombatOutcome.Won&&s.Player.HP==10&&s.Enemy.HP==0,"lethal atomic stops later effects, rules, enemy action");
            Require(s.OutcomeCommits==1&&!s.TryAct("prepare",s.ChoiceToken,out rejected),"outcome only committed once");
            s=Begin();b=Act(s,"suicide");
            Require(s.Outcome==CombatOutcome.Lost&&s.Player.HP==0,"no revival after atomic defeat");
            s=Begin(null,Rule("player","turn.started","life.lose","enemy",100));
            Require(s.Outcome==CombatOutcome.Won&&s.Turn==1&&!s.CanUse("strike"),"turn start rules resolve before choice");
            c=Config();c.enemyPattern.Add(Skill("enemy.second"));
            s=Begin(c);Require(s.ScheduledEnemy.id=="enemy.idle","intent scheduled at first turn start");
            Act(s,"prepare"); Require(s.ScheduledEnemy.id=="enemy.second","next scheduled action determined before choice");
            c=Config();c.turnLimit=1;s=Begin(c);Act(s,"prepare");
            Require(s.Outcome==CombatOutcome.Lost&&s.Turn==1,"configured turn limit preserved");
            bool invalid=false;
            try { Begin(null,Rule("opponent","life.lost","life.restore","player",2)); } catch(ArgumentException) { invalid=true; }
            Require(invalid,"relative first object rejected");
            var handlers=new CombatHandlers();
            handlers.TriggerObjects.Add("any",u=>true);
            handlers.Objects.Add("same",u=>u);
            handlers.Conditions.Add("custom",(e,r)=>e.Type=="skill.used"&&e.SkillId=="prepare");
            handlers.Effects.Add("custom.shield",(context,u,n)=>context.Session.AddShield(context,u,n));
            s=new CombatSession(Config(),new[]{Rule("any","custom","custom.shield","same",2)},handlers);s.Begin();b=Act(s,"prepare");
            Require(b.Frames.Any(f=>f.Event.Type=="shield.gained"&&f.Event.Amount==2),"condition object and effect handlers extend independently");
            c=Config();c.enemyPattern[0]=Skill("enemy.hit",Effect("damage","player",1));
            s=Begin(c,Rule("player","life.lost","shield.add","enemy",1));b=Act(s,"wound");
            var perRoot=b.Frames.Where(f=>f.Event.SourceRule==0).Select(f=>f.Event).ToArray();
            Require(perRoot.Length==2&&perRoot[0].RootActionId!=perRoot[1].RootActionId,"rule resets between player and enemy actions in same turn");
            c=Config();c.skills.Add(Skill("both",Effect("life.lose","player",1),Effect("life.lose","enemy",1)));c.actionSlots.Add("both");
            handlers=new CombatHandlers();handlers.TriggerObjects.Add("any",u=>true);
            s=new CombatSession(c,new[]{Rule("any","life.lost","shield.add","opponent",1)},handlers);s.Begin();b=Act(s,"both");
            Require(b.Frames.Single(f=>f.Event.SourceRule==0).Event.Affected==UnitId.Enemy,"earliest matching event binds trigger context");
            c=Config();c.enemyPattern[0]=Skill("enemy.self",Effect("life.lose","enemy",1));
            s=Begin(c,Rule("enemy","life.lost","life.restore","opponent",2));b=Act(s,"wound");
            Require(s.Player.HP==9&&b.Frames.Any(f=>f.Event.SourceRule==0&&f.Event.Affected==UnitId.Player),"enemy self damage still heals actual trigger opponent");
            var many=new List<RuleSpec>();
            for(int i=0;i<6;i++)many.Add(Rule("enemy","shield.gained","life.lose","player",1));
            many.Add(Rule("player","skill.used","life.lose","enemy",1,"prepare"));
            s=Begin(null,many.ToArray());b=Act(s,"prepare");
            Require(s.Enemy.HP==99&&b.Frames.Any(f=>f.Event.SourceRule==6),"ordered list is not capped at four test slots");
            return "[RewriteRules] "+checks+" combat resolution checks passed (no UI dependencies in CombatSession).";
        }
    }
}
