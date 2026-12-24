using System;
using System.Collections.Generic;
using System.Linq;
using RewriteRules.Battle;
using UnityEditor;
using UnityEngine;

namespace RewriteRules.Tests
{
    // 编辑器中的独立战斗回归检查。使用内存配置运行纯结算核心，无需加载场景或操作界面。
    public sealed class CombatResolutionChecks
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
                playerHP=10,enemyHP=100,roundLimit=15,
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
        { var s=new CombatSession(c??Config(), StatusCatalog.Current.Get, rules); s.Begin(); return s; }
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
        static void CheckMultiHit()
        {
            var config=Config();
            config.skills.Find(skill=>skill.id=="double").attack=true;
            var s=Begin(config,
                Rule("enemy","hurt","life.lose","player",1),
                Rule("player","changed","life.restore","player",1));
            var events=Act(s,"double").Frames.Select(f=>f.Event).ToArray();
            var hits=events.Where(e=>e.Type=="damage.resolved").ToArray();
            Require(hits.Length==2&&hits[0].RootActionId!=hits[1].RootActionId,"independent hit roots");
            Require(events.Count(e=>e.Type=="attack.used")==1&&
                events.Count(e=>e.Type=="skill.used"&&e.SkillId=="double")==1,"one skill and attack event");
            Require(events.Where(e=>e.SourceRule>=0).Select(e=>e.SourceRule).SequenceEqual(new[]{0,1,0,1}),
                "both hits run the chain in order");
            foreach(var hit in hits)
                Require(events.Count(e=>e.SourceRule>=0&&e.RootActionId==hit.RootActionId)==2,
                    "each reaction belongs to its own hit");

            // 第一击加盾挡掉第二击。先扣完两段再补发两次规则会在这里失败。
            s=Begin(config,Rule("enemy","hurt","shield.add","enemy",5));
            var batch=Act(s,"double");
            Require(s.Enemy.HP==95&&s.Enemy.Shield==0&&batch.Frames.Count(f=>f.Event.SourceRule==0)==1,
                "fully absorbed second hit does not trigger hurt");

            s=Begin(config,Rule("enemy","hurt","life.lose","player",10));
            batch=Act(s,"double");
            Require(s.Outcome==CombatOutcome.Lost&&s.Enemy.HP==95&&
                batch.Frames.Count(f=>f.Event.Type=="damage.resolved")==1,"lethal recoil cancels later hits");
        }

        static void CheckPrepare()
        {
            var c=Config();
            c.playerHP=42;
            c.skills[0]=Skill("prepare",Effect("prepare.recover","player",50),Effect("prepare.guard","player",50));
            TowerFloors.Configure(c,1);
            var s=Begin(c);
            for(int i=0;i<4;i++) Act(s,"strike");
            Require(s.Player.HP==2,"critical health before prepare");
            Act(s,"prepare");
            Require(s.Player.HP==17&&s.Player.Shield==0,"recover 20 then take 5");
            Act(s,"strike");
            Require(s.Player.HP==7&&s.PrepareUses==1,"normal damage resumes, decay persists");
            Act(s,"prepare");
            Require(s.Player.HP==16,"second prepare heals 40 percent");
            s=Begin(c);
            foreach(int rate in new[]{50,40,30,20,10,10,10})
            {
                Require(s.RecoveryPercent(50)==rate,"prepare decay");
                Act(s,"prepare");
            }
            Require(s.Player.HP==17,"continuous prepare loses ground");
            TowerFloors.Configure(c,4);
            s=Begin(c);
            Act(s,"strike");
            Require(s.Player.HP==32 && s.ScheduledEnemy.id=="enemy.double","double ready on turn 2");
            var hits=Act(s,"prepare").Frames.Where(f=>f.Event.Type=="damage.resolved").ToArray();
            Require(hits.Length==2 && hits.All(f=>f.Event.Amount==3) && s.Player.HP==31,"both hits halved");
            TowerFloors.Configure(c,3);
            s=Begin(c); Act(s,"strike"); Act(s,"strike");
            Require(s.Player.HP==22 && s.ScheduledEnemy.id=="enemy.heavy","heavy ready on turn 3");
            Act(s,"prepare");
            Require(s.Player.HP==24,"odd damage rounds up");
        }

        // 配置资源跨场景共享，单场的修改必须留在副本里。
        static void CheckBalance()
        {
            var table = TowerFloors.Balance;
            for (int i = 1; i <= TowerFloors.Count; i++)
            {
                var row = TowerFloors.Get(i);
                var first = table.CreateConfig(row);
                var next = table.CreateConfig(row);
                Require(first.enemyPattern.Count == row.interval && first.enemyHP == row.hp &&
                    first.enemyAttack == row.attack && row.animator != null, "floor binding " + i);
                Require(!ReferenceEquals(first.actionSlots, next.actionSlots) &&
                    !ReferenceEquals(first.skills[0], next.skills[0]) &&
                    !ReferenceEquals(first.skills[0].effects[0], next.skills[0].effects[0]) &&
                    !ReferenceEquals(first.enemyPattern[0].effects[0], next.enemyPattern[0].effects[0]),
                    "independent battle copies " + i);
            }
        }

        static void CheckCatalog()
        {
            var table = Workshop.PieceCatalog.Current;
            table.Validate();
            int count = 0;
            foreach (var a in table.pieces.Where(p => Workshop.PieceCatalog.Accepts(0, p.kind)))
            foreach (var c in table.pieces.Where(p => Workshop.PieceCatalog.Accepts(1, p.kind)))
            foreach (var t in table.pieces.Where(p => Workshop.PieceCatalog.Accepts(2, p.kind)))
            foreach (var e in table.pieces.Where(p => Workshop.PieceCatalog.Accepts(3, p.kind)))
            {
                // 即使两格都是我方，也必须占用两枚不同的实体。
                var hand = new Workshop.FourTypeInventory(a.kind, c.kind, t.kind, e.kind);
                for (int i = 0; i < 4; i++) hand.TryPlace(i, i);
                if (!hand.TryRecipe(out var recipe)) throw new Exception("无法装配合法配方");
                var rule = RuleCompiler.Compile(recipe);
                if (rule.triggerObject != a.handler || rule.condition != c.handler ||
                    (rule.skillId ?? "") != (c.skillId ?? "") || rule.effect.target != t.handler ||
                    rule.effect.id != e.handler || rule.effect.amount != e.amount ||
                    recipe.Sentence() != a.Inline + c.Inline + "，\n" + t.Inline + e.Inline + "。")
                    throw new Exception("活字和结算不一致 " + recipe.Sentence());
                count++;
            }
            Require(count == Enum.GetValues(typeof(Workshop.Actor)).Length *
                Enum.GetValues(typeof(Workshop.Trigger)).Length * Enum.GetValues(typeof(Workshop.Recipient)).Length *
                Enum.GetValues(typeof(Workshop.Effect)).Length, "all recipe combinations");
        }

        // 不加载场景，独立模拟两层。固定抽到同名活字以验证数量和抽取时机。
        static void CheckRun()
        {
            var run = new TowerRun(2);
            int draws = 0;
            Func<Workshop.PieceKind> draw = () => { draws++; return Workshop.PieceKind.Hurt; };
            var stock = new Workshop.FourTypeInventory(Workshop.PieceKind.Player);
            run.BeginFloor(Workshop.Recipe.Default, stock, draw);
            Require(run.Exit(FloorAction.Claim) == RunDestination.None, "no early claim");
            run.Resolve(CombatOutcome.Won, 2);
            run.Resolve(CombatOutcome.Won, 3);
            Require(draws == 2 && run.Rewards.Count == 2 && stock.Count == 1, "draw once before claim");
            Require(run.Exit(FloorAction.Menu) == RunDestination.None, "cannot bypass claim");
            Require(run.Exit(FloorAction.Claim) == RunDestination.Workshop && run.Floor == 2 &&
                run.Stock.Count == 3 && run.History.Count == 1, "advance with recipe and duplicate rewards");
            Require(run.Exit(FloorAction.Claim) == RunDestination.None && stock.Count == 3, "no double claim");
            run.BeginFloor(null, stock, draw);
            run.Resolve(CombatOutcome.Lost, 2);
            Require(draws == 2 && run.Rewards.Count == 0 && run.Exit(FloorAction.Claim) == RunDestination.None,
                "no rewards on defeat");
            Require(run.Exit(FloorAction.Retry) == RunDestination.Workshop && run.Floor == 1 &&
                run.History.Count == 0 && run.Stock.Count == 5, "restart from first floor");
            run.BeginFloor(null, run.Stock.Carry(false), draw);
            run.Resolve(CombatOutcome.Won, 3);
            Require(run.Exit(FloorAction.Claim) == RunDestination.Workshop && run.History.Count == 0 &&
                run.Stock.Count == 8 && run.IsFinalFloor, "skip preserves stock and adds no rule");
            run.BeginFloor(null, run.Stock.Carry(false), draw);
            run.Resolve(CombatOutcome.Won, 2);
            Require(run.Exit(FloorAction.Claim) == RunDestination.Menu && run.Floor == 1 &&
                run.Rewards.Count == 0, "final claim ends run");
            run.BeginFloor(null, stock, draw);
            run.Resolve(CombatOutcome.Lost, 2);
            Require(run.Exit(FloorAction.Menu) == RunDestination.Menu && run.Stock.Count == 5, "leave after loss");
        }

        static void CheckTower()
        {

            var rng=new System.Random(21729);
            for(int trial=0;trial<500;trial++)
            {
                var hand=Workshop.FourTypeInventory.Opening(rng);
                bool placed=false;
                for(int a=0;a<5&&!placed;a++)
                for(int b=0;b<5&&!placed;b++)
                {
                    hand.Remove(0); hand.Remove(2);
                    if(!hand.TryPlace(0,a)||!hand.TryPlace(2,b)) continue;
                    for(int j=0;j<5;j++) { hand.TryPlace(1,j); hand.TryPlace(3,j); }
                    placed=hand.TryRecipe(out _);
                }
                if(!placed||hand.Carry(true).Count!=1||hand.Carry(false).Count!=5||
                    Enumerable.Range(0,5).Select(hand.Kind).Distinct().Count()!=5)
                    throw new Exception("Opening inventory "+trial);
            }
            Require(!new Workshop.FourTypeInventory(Workshop.PieceKind.Player,Workshop.PieceKind.Any,
                Workshop.PieceKind.Attack,Workshop.PieceKind.Hurt).CanAssemble(),"missing result");
            var stock=Workshop.FourTypeInventory.Sample();
            int kindCount=Enum.GetValues(typeof(Workshop.PieceKind)).Length;
            Require(stock.Count==kindCount && Enumerable.Range(0,stock.Count).Select(stock.Kind).Distinct().Count()==kindCount,
                "sample contains every piece kind once");
            Require(!Workshop.FourTypeInventory.Accepts(0,Workshop.PieceKind.TriggerOpposite)
                &&!Workshop.FourTypeInventory.Accepts(2,Workshop.PieceKind.Any),"target restrictions");

            var c=Config(); c.playerHP=100;
            var stun=Rule("enemy","turn.started","stun","enemy",1);
            TowerFloors.Configure(c,1);
            var s=Begin(c,stun);
            int rolls=0;
            s.StunRoll=()=>{rolls++;return .49;};
            Act(s,"prepare");
            Require(s.Player.HP==100 && rolls==0 && s.Enemy.Statuses.Any(x=>x.statusId=="resist" && x.remainingTurns==2),
                "first enemy stun grants two turns before any resistance roll");
            Act(s,"prepare");
            Require(s.Player.HP==90 && rolls==1 && s.Enemy.Statuses.Any(x=>x.statusId=="resist" && x.remainingTurns==1),
                "first resisted attempt on second enemy turn");
            Act(s,"prepare");
            Require(s.Player.HP==82 && rolls==2 && !s.Enemy.Statuses.Any(x=>x.statusId=="resist"),
                "resistance expires after two enemy starts");
            Act(s,"prepare");
            Require(s.Player.HP==84 && rolls==2 && s.Enemy.Statuses.Any(x=>x.statusId=="resist" && x.remainingTurns==2),
                "fourth turn stun skips again without another roll");
            s=Begin(c,stun); s.StunRoll=()=>.5;
            Act(s,"prepare"); Act(s,"prepare");
            Require(s.Player.HP==100,"50 percent boundary allows stun during resistance");
            TowerFloors.Configure(c,2);
            s=Begin(c);
            Require(s.ScheduledEnemy.id=="enemy.basic","drain starts on cooldown");
            Act(s,"strike"); Act(s,"strike");
            Require(s.Enemy.HP==24 && s.Player.HP==84 && s.ScheduledEnemy.id=="enemy.drain","drain ready on turn 3");
            Act(s,"strike");
            Require(s.Enemy.HP==23 && s.Player.HP==76 && s.ScheduledEnemy.id=="enemy.basic","drain and cooldown");
            TowerFloors.Configure(c,3);
            s=Begin(c); Act(s,"strike"); Act(s,"strike"); Act(s,"strike");
            Require(s.Player.HP==65,"two basic hits then heavy hit");
            TowerFloors.Configure(c,4);
            s=Begin(c,Rule("player","hurt","life.lose","enemy",3)); Act(s,"strike");
            Require(s.Player.HP==90 && s.Enemy.HP==22,"one basic hit triggers one recoil");
            Act(s,"strike");
            Require(s.Player.HP==78 && s.Enemy.HP==11,"two 6-point hits each trigger 3 recoil");
            TowerFloors.Configure(c,5);
            s=Begin(c);
            for(int i=0;i<3;i++) Act(s,"strike");
            Require(s.Player.HP==55 && s.ScheduledEnemy.id=="enemy.mist","mist ready on turn 4");
            Act(s,"prepare");
            Require(s.Player.HP==42 && s.Player.Statuses.Any(x=>x.statusId=="poison" && x.remainingTurns==1),"first poison tick");
            Act(s,"prepare");
            Require(s.Player.HP==13&&!s.Player.Statuses.Any(x=>x.statusId=="poison"),"two poison ticks and reduced healing");
            s=Begin(c,Rule("player","changed","cleanse","player",0));
            for(int i=0;i<3;i++) Act(s,"strike");
            Act(s,"prepare"); Act(s,"prepare");
            Require(s.Player.HP==29 && !s.Player.Statuses.Any(x=>x.statusId=="poison"),"cleanse stops remaining tick");
            c=Config(); c.enemyPattern[0].effects.Add(Effect("damage","player",3));
            s=Begin(c,Rule("player","hurt","life.lose","enemy",3)); Act(s,"shield");
            Require(s.Enemy.HP==100,"shield-only hit ignored");
            s=Begin(null,Rule("player","hurt","life.lose","enemy",3),Rule("player","changed","life.lose","enemy",1));
            Act(s,"wound"); Require(s.Enemy.HP==99,"life loss only triggers change");
            c=Config(); c.skills[2].attack=true;
            s=Begin(c,Rule("player","basic","life.lose","enemy",3)); Act(s,"strike");
            Require(s.Enemy.HP==95,"special attack is not basic");
        }

        // Unity 菜单入口。运行全部检查并将成功摘要输出到控制台。
        [MenuItem("RewriteRules/Tests/Run Combat Resolution Checks")]
        public static void RunMenu() { Debug.Log(Run()); }
        // 依次验证规则顺序、事件归属、行动合法性和终局。全部通过时返回计数摘要，失败时抛出异常。
        public static string Run()
        {
            checks = 0;
            CheckCombat();
            CheckTower();
            CheckRun();
            CheckBalance();
            CheckCatalog();
            return "[RewriteRules] " + checks + " checks passed.";
        }

        [NUnit.Framework.Test]
        public void CombatRules() => CheckCombat();

        [NUnit.Framework.Test]
        public void TowerAndInventory() => CheckTower();

        [NUnit.Framework.Test]
        public void RunProgress() => CheckRun();

        [NUnit.Framework.Test]
        public void Configuration()
        {
            CheckBalance();
            CheckCatalog();
        }

        // 用临时定义隔离各叠加模式。第2回合达到上限，第二次施毒后不会再进入下一次毒伤结算。
        static void CheckStackModes()
        {
            foreach (StackMode mode in Enum.GetValues(typeof(StackMode)))
            {
                var config = Config();
                config.playerHP = 100;
                config.enemyAttack = 10;
                config.roundLimit = 2;
                config.enemyPattern[0] = Skill("first", Effect("poison", "player", 50));
                config.enemyPattern.Add(Skill("second", Effect("poison", "player", 80)));
                var definition = new StatusDefinition { id = "poison", stackMode = mode };
                var session = new CombatSession(config, id => id == "poison" ? definition : StatusCatalog.Current.Get(id));
                session.Begin();
                Act(session, "strike");
                var list = session.Player.Statuses;
                var first = list.Single(x => x.statusId == "poison");
                Require(first.amount == 5 && first.remainingTurns == 1 && first.instanceId > 0,
                    "first poison before " + mode);
                Act(session, "strike");
                var poisons = list.Where(x => x.statusId == "poison").ToArray();
                if (mode == StackMode.Independent)
                {
                    Require(poisons.Length == 2 && ReferenceEquals(first, poisons[0]) &&
                        first.amount == 5 && first.remainingTurns == 1 &&
                        poisons[1].amount == 8 && poisons[1].remainingTurns == 2 &&
                        poisons[1].instanceId != first.instanceId, "independent instances in application order");
                    continue;
                }
                var current = poisons.Single();
                bool replace = mode == StackMode.Replace;
                Require(replace ? current.instanceId != first.instanceId : ReferenceEquals(first, current),
                    "instance identity " + mode);
                int expectedAmount = replace ? 8 : mode == StackMode.AddValue ? 13 : 5;
                int expectedTurns = replace || mode == StackMode.Refresh ? 2 : mode == StackMode.AddDuration ? 3 : 1;
                Require(current.amount == expectedAmount && current.remainingTurns == expectedTurns,
                    "amount and duration " + mode);
            }
        }

        // 每个用例都通过公开的战斗入口推进，检查真实事件顺序与输入资格。
        static void CheckUnitTurns()
        {
            var config = Config();
            config.enemyAttack = 10;
            config.playerHP = 42;
            var first = Rule("player", "turn.started", "poison", "player", 50);
            var second = Rule("player", "turn.started", "poison", "player", 80);
            var recoil = Rule("player", "life.lost", "life.lose", "enemy", 3);
            var session = new CombatSession(config, StatusCatalog.Current.Get, new[] { first, second, recoil });
            var opening = session.Begin();
            var events = opening.Frames.Select(frame => frame.Event).ToArray();
            Require(events.Count(e => e.Type == "turn.started") == 1 &&
                events.First().Affected == UnitId.Player, "opening only starts player turn");
            var hits = events.Where(e => e.Type == "damage.resolved").ToArray();
            Require(hits.Length == 2 && hits[0].Amount == 5 && hits[1].Amount == 8 &&
                hits[0].RootActionId != hits[1].RootActionId, "two ordered poison roots at turn start");
            Require(session.Player.HP == 29 && session.Enemy.HP == 94 &&
                hits.All(hit => events.Count(e => e.SourceRule == 2 && e.RootActionId == hit.RootActionId) == 1),
                "each poison triggers its own recoil");
            Require(session.Player.Statuses.Count(x => x.statusId == "poison" && x.remainingTurns == 1) == 2,
                "both new poisons tick immediately");
            var starts = Act(session, "strike").Frames.Where(f => f.Event.Type == "turn.started")
                .Select(f => f.Event.Affected);
            Require(starts.SequenceEqual(new[] { UnitId.Enemy, UnitId.Player }), "enemy starts after input, then player");

            session = Begin(config, first, second, Rule("player", "turn.started", "cleanse", "player", 0));
            Require(session.Player.HP == 42 && session.Player.Statuses.Count == 0, "turn cleanse precedes status snapshot");
            session = Begin(config, first, second, Rule("player", "life.lost", "cleanse", "player", 0));
            Require(session.Player.HP == 37 && session.Player.Statuses.Count == 0, "cleanse cancels later snapshot entries");
            session = Begin(config, first, Rule("player", "life.lost", "poison", "player", 80));
            Require(session.Player.HP == 37 && session.Player.Statuses.Any(x => x.amount == 8 && x.remainingTurns == 2),
                "new poison added during tick waits for next turn");

            config = Config();
            config.playerHP = 42;
            config.enemyAttack = 10;
            config.enemyPattern[0] = Skill("stun.poison", Effect("stun","player",1), Effect("poison","player",50));
            config.enemyPattern.Add(Skill("enemy.idle"));
            session = Begin(config);
            long oldToken = session.ChoiceToken;
            var skipped = Act(session, "strike");
            Require(session.Round == 3 && session.ChoiceToken == oldToken + 1 && session.CanUse("strike"),
                "stunned player auto-skips without issuing a choice token");
            Require(session.Player.HP == 32 && skipped.Frames.Count(f => f.Event.Type == "action.skipped") == 1 &&
                session.Player.Statuses.Any(x => x.statusId == "resist" && x.remainingTurns == 1),
                "stun allows both poison ticks and resistance starts after snapshot");
            Require(!session.TryAct("strike", oldToken, out _), "stale input rejected after skip");

            config = Config();
            config.enemyAttack = 10;
            config.playerHP = 42;
            config.skills[0] = Skill("prepare", Effect("prepare.guard", "player", 50));
            config.enemyPattern[0] = Skill("mist", Effect("poison", "player", 100));
            config.enemyPattern.Add(Skill("enemy.idle"));
            session = Begin(config);
            Act(session, "prepare");
            Require(session.Player.HP == 37 && !session.Player.Statuses.Any(x => x.statusId == "prepare.guard"),
                "guard covers next poison then expires");
            Act(session, "strike");
            Require(session.Player.HP == 27, "second poison no longer guarded");

            config = Config();
            config.enemyAttack = 10;
            config.playerHP = 5;
            session = new CombatSession(config, StatusCatalog.Current.Get, new[] { first, second });
            opening = session.Begin();
            Require(session.Outcome == CombatOutcome.Lost && session.ChoiceToken == 0 &&
                opening.Frames.Count(f => f.Event.Type == "damage.resolved") == 1, "lethal first poison stops remaining ticks");
        }

        // 将施加与移除放在同一技能内，避免回合推进先消耗状态。
        static void CheckStatusRemoval()
        {
            // 中毒参数为敌方攻击力百分比，100 攻时 1% 恰好造成 1 点伤害。
            var config = Config();
            config.enemyAttack = 100;
            config.skills[0] = Skill("prepare",
                Effect("poison","player",2), Effect("poison","player",3), Effect("stun","player",1),
                Effect("shield.add","player",5), Effect("boost","player",2),
                Effect("poison","enemy",1), Effect("shield.add","enemy",7), Effect("boost","enemy",3),
                Effect("cleanse","player",0), Effect("cleanse","player",0), Effect("dispel","enemy",0));
            var session = Begin(config);
            var frames = Act(session,"prepare").Frames;
            var cleanses = frames.Where(f => f.Event.Type == "cleanse").ToArray();
            Require(cleanses.Length == 2 && cleanses[0].Event.Amount == 3 && cleanses[1].Event.Amount == 0,
                "cleanse counts both poisons and stun, repeated cleanse clears zero");
            Require(cleanses[0].PlayerShield == 5 && cleanses[0].EnemyShield == 7 &&
                session.Player.Statuses.Select(x => x.statusId).SequenceEqual(new[]{"shield","boost"}),
                "cleanse preserves buffs and other unit");
            var dispel = frames.Single(f => f.Event.Type == "dispel");
            Require(dispel.Event.Affected == UnitId.Enemy && dispel.Event.Amount == 2 &&
                dispel.EnemyShield == 0 && dispel.PlayerShield == 5, "dispel removes only target shield and boost");
            Require(session.Enemy.Statuses.Single().statusId == "poison" && session.Enemy.HP == 99,
                "dispel leaves poison active");

            // 使用独立定义，避免修改项目中的状态配置。
            var protectedPoison = new StatusDefinition { id="poison", statusType=StatusType.Debuff, canDispel=false };
            var neutral = new StatusDefinition { id="boost", statusType=StatusType.Neutral, canDispel=true };
            config = Config();
            config.skills[0] = Skill("prepare", Effect("poison","player",1), Effect("boost","player",2),
                Effect("cleanse","player",0), Effect("dispel","player",0));
            session = new CombatSession(config, id => id == "poison" ? protectedPoison :
                id == "boost" ? neutral : StatusCatalog.Current.Get(id));
            session.Begin();
            frames = Act(session,"prepare").Frames;
            Require(frames.Single(f => f.Event.Type == "cleanse").Event.Amount == 0 &&
                frames.Single(f => f.Event.Type == "dispel").Event.Amount == 0 &&
                session.Player.Statuses.Select(x => x.statusId).SequenceEqual(new[]{"poison","boost"}),
                "protected debuff and neutral survive both removal effects");
        }

        static void CheckCombat()
        {
            CheckStatusRemoval();
            CheckUnitTurns();
            CheckStackModes();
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
            CheckMultiHit();
            var shieldConfig=Config();
            shieldConfig.enemyPattern[0]=Skill("enemy.hit",Effect("damage","player",1));
            var shieldSession=Begin(shieldConfig);
            Act(shieldSession,"shield");
            var initialShield=shieldSession.Player.Statuses.Single(x=>x.statusId=="shield");
            Require(initialShield.IsPermanent && initialShield.instanceId>0 && shieldSession.Player.Shield==2,
                "shield survives next turn with remaining amount");
            Act(shieldSession,"shield");
            var updatedShield=shieldSession.Player.Statuses.Single(x=>x.statusId=="shield");
            Require(ReferenceEquals(initialShield,updatedShield) && shieldSession.Player.Shield==4,
                "adding and absorbing preserve the shield instance");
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
            Require(s.Outcome==CombatOutcome.Won&&s.Round==1&&!s.CanUse("strike"),"turn start rules resolve before choice");
            // 用两招循环检查首回合及下一回合的排程时点。
            c=Config();c.enemyPattern.Add(Skill("enemy.second"));
            s=Begin(c);Require(s.ScheduledEnemy.id=="enemy.idle","intent scheduled at first turn start");
            Act(s,"prepare"); Require(s.ScheduledEnemy.id=="enemy.second","next scheduled action determined before choice");
            // 将回合上限缩短为 1，验证双方存活时按配置判定超时。
            c=Config();c.roundLimit=1;s=Begin(c);Act(s,"prepare");
            Require(s.Outcome==CombatOutcome.Lost&&s.Round==1,"configured turn limit preserved");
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
            s=new CombatSession(Config(), StatusCatalog.Current.Get, new[]{Rule("any","custom","custom.shield","same",2)},handlers);s.Begin();b=Act(s,"prepare");
            Require(b.Frames.Any(f=>f.Event.Type=="shield.gained"&&f.Event.Amount==2),"condition object and effect handlers extend independently");
            // 玩家自伤和敌方攻击在同一回合内分别造成失血。两次根行动应各触发一次同一规则。
            c=Config();c.enemyPattern[0]=Skill("enemy.hit",Effect("damage","player",1));
            s=Begin(c,Rule("player","life.lost","shield.add","enemy",1));b=Act(s,"wound");
            var perRoot=b.Frames.Where(f=>f.Event.SourceRule==0).Select(f=>f.Event).ToArray();
            Require(perRoot.Length==2&&perRoot[0].RootActionId!=perRoot[1].RootActionId,"rule resets between player and enemy actions in same turn");
            // 同一根行动先让我方失血再让敌方失血。按最早事件解析对方时应给敌方加盾。
            c=Config();c.skills.Add(Skill("both",Effect("life.lose","player",1),Effect("life.lose","enemy",1)));c.actionSlots.Add("both");
            handlers=new CombatHandlers();handlers.TriggerObjects.Add("any",u=>true);
            s=new CombatSession(c, StatusCatalog.Current.Get, new[]{Rule("any","life.lost","shield.add","opponent",1)},handlers);s.Begin();b=Act(s,"both");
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
            CheckPrepare();

        }
    }
}
