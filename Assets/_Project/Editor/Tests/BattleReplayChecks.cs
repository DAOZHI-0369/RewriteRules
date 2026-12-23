using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using NUnit.Framework;
using RewriteRules.Battle;
using RewriteRules.Workshop;
using UnityEditor;
using UnityEngine;

namespace RewriteRules.Tests
{
    // 只创建内存中的战斗，使用项目实际的楼层表和活字表，不触碰当前试玩进度。
    public sealed class BattleReplayChecks
    {
        const int Seed = 21729;

        [MenuItem("RewriteRules/Tests/Start Seed 21729 From Menu", true)]
        static bool CanStart() => EditorApplication.isPlaying &&
            UnityEngine.SceneManagement.SceneManager.GetActiveScene().name == "StartMenu";

        [MenuItem("RewriteRules/Tests/Start Seed 21729 From Menu")]
        static void StartSeeded() => RunFlow.StartGame(Seed);

        [MenuItem("RewriteRules/Tests/Simulate Battles")]
        static void SimulateMenu() => Debug.Log(Simulate());

        [Test]
        public void RandomStreams()
        {
            var a = new TowerRun(2, Seed);
            var b = new TowerRun(2, Seed);
            var c = new TowerRun(2, Seed + 1);
            CollectionAssert.AreEqual(Hand(a), Hand(b));
            a.BeginFloor(null, null);
            b.BeginFloor(null, null);
            c.BeginFloor(null, null);
            var roll = Session(a, 0).StunRoll;
            var replay = Session(b, 0).StunRoll;
            var other = Session(c, 0).StunRoll;
            double first = roll();
            Assert.AreEqual(first, replay());
            Assert.AreNotEqual(first, other());
            // 多一次抵抗判定不能把下一枚奖励吃掉。
            roll();
            a.Resolve(CombatOutcome.Won, 12);
            b.Resolve(CombatOutcome.Won, 12);
            CollectionAssert.AreEqual(a.Rewards, b.Rewards);
            a.Exit(FloorAction.Claim);
            b.Exit(FloorAction.Claim);
            CollectionAssert.AreEqual(Hand(a), Hand(b));
            Assert.AreNotEqual(first, Session(a, 0).StunRoll());
        }

        static PieceKind[] Hand(TowerRun run) =>
            Enumerable.Range(0, run.Stock.Count).Select(run.Stock.Kind).ToArray();

        [Test]
        public void ReplayAllFloors() => Simulate();

        public static string Simulate()
        {
            int cases = 0, frames = 0, wins = 0;
            var run = new TowerRun(TowerFloors.Count, Seed);
            for (int floor = 1; floor <= TowerFloors.Count; floor++)
            {
                for (int group = 0; group < 4; group++)
                for (int mask = 0; mask < 8; mask++)
                {
                    string context = $"seed={Seed}, floor={floor}, group={group}, mask={mask}";
                    try
                    {
                        var trace = Play(run, group, mask, out int count, out bool won);
                        var replay = Play(run, group, mask, out _, out _);
                        if (trace != replay) throw new Exception("同种子逐帧结果不一致");
                        frames += count;
                        if (won) wins++;
                        cases++;
                    }
                    catch (Exception ex)
                    {
                        throw new Exception(context + " " + ex.Message, ex);
                    }
                }
                // 各层是独立样例。仅推进测试楼层，不把某一场的胜负当作爬塔路线。
                if (run.IsFinalFloor) break;
                run.BeginFloor(null, new FourTypeInventory(), () => PieceKind.Player);
                run.Resolve(CombatOutcome.Won, 1);
                run.Exit(FloorAction.Claim);
            }
            return $"[RewriteRules] seed={Seed}, {cases} cases replayed twice, {frames} frames per pass, {wins} wins.";
        }

        static CombatSession Session(TowerRun run, int group)
        {
            var rules = new List<RuleSpec>();
            if (group != 0)
            {
                var recipe = new Recipe
                {
                    actor = Actor.Player,
                    target = Recipient.TriggerOpposite,
                    trigger = group == 1 ? Trigger.Attack : group == 2 ? Trigger.Hurt : Trigger.Start,
                    effect = group == 3 ? Effect.Stun : Effect.LoseLife
                };
                rules.Add(RuleCompiler.Compile(recipe));
            }
            var config = TowerFloors.Balance.CreateConfig(TowerFloors.Get(run.Floor));
            return run.CreateBattle(config, rules);
        }

        // 低位在前，循环读取三位。0 普攻，1 整备。000 全普攻，111 全整备。
        static string Play(TowerRun run, int group, int mask, out int frames, out bool won)
        {
            var session = Session(run, group);
            var log = new StringBuilder();
            var batch = session.Begin();
            frames = 0;
            for (int step = 0; ; step++)
            {
                log.AppendLine($"{batch.Round}|{batch.Outcome}");
                foreach (var f in batch.Frames)
                {
                    var e = f.Event;
                    log.AppendLine($"{e.Type}|{e.SkillId}|{e.RootActionId}|{e.SourceRule}|{e.Causer}|{e.Affected}|" +
                        $"{e.Amount}|{e.Requested}|{e.Absorbed}|{f.PlayerHP}|{f.EnemyHP}|{f.PlayerShield}|{f.EnemyShield}");
                    frames++;
                }
                if (session.Outcome != CombatOutcome.Playing) break;
                if (step >= TowerFloors.Balance.turnLimit) throw new Exception("超过回合上限");
                string skill = (mask & (1 << (step % 3))) == 0 ? "attack.basic" : "prepare";
                if (!session.TryAct(skill, session.ChoiceToken, out batch))
                    throw new Exception($"第 {step + 1} 次输入被拒绝 {skill}");
            }
            if (session.OutcomeCommits != 1) throw new Exception("终局次数异常");
            won = session.Outcome == CombatOutcome.Won;
            return log.ToString();
        }
    }
}
