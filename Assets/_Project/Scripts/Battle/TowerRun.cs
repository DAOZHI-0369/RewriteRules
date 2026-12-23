using System;
using System.Collections.Generic;
using RewriteRules.Workshop;

namespace RewriteRules.Battle
{
    public enum FloorAction { Claim, Retry, Menu }
    public enum RunDestination { None, Workshop, Menu }

    // 一局的进度。测试可独立创建，不会改动正在试玩的库存。
    public sealed class TowerRun
    {
        readonly int floorCount;
        public int Seed { get; private set; }
        int openingSeed, rewardSeed, combatSeed;

        // 三条序列互不消耗。楼层编号进一步隔离每场战斗和掉落。
        void SetSeed(int seed)
        {
            Seed = seed;
            var source = new Random(seed);
            openingSeed = source.Next();
            rewardSeed = source.Next();
            combatSeed = source.Next();
        }

        public CombatSession CreateBattle(CombatConfig config, IEnumerable<RuleSpec> rules)
        {
            var random = new Random(unchecked(combatSeed + Floor));
            return new CombatSession(config, StatusCatalog.Current.Get, rules) { StunRoll = random.NextDouble };
        }

        readonly List<Recipe> history = new List<Recipe>();
        FourTypeInventory stock;
        FourTypeInventory remaining;
        Func<PieceKind> draw;
        Func<PieceKind , PieceKind> drawBalanced;
        IReadOnlyList<PieceKind> rewards = Array.Empty<PieceKind>();

        public int Floor { get; private set; } = 1;
        public bool IsFinalFloor => Floor >= floorCount;
        public IReadOnlyList<Recipe> History => history;
        public FourTypeInventory Stock => stock ?? (stock = FourTypeInventory.Opening(new Random(openingSeed)));
        public Recipe? CurrentRule { get; private set; }
        public CombatOutcome Outcome { get; private set; } = CombatOutcome.Playing;
        public IReadOnlyList<PieceKind> Rewards => rewards;

        public TowerRun(int floorCount, int? seed = null)
        {
            if (floorCount < 1) throw new ArgumentOutOfRangeException(nameof(floorCount));
            this.floorCount = floorCount;
            SetSeed(seed ?? Guid.NewGuid().GetHashCode());
        }

        // remaining 是盖章或跳过后的库存。直接运行 BattleA 时沿用当前库存。
        public void BeginFloor(Recipe? recipe, FourTypeInventory inventory, Func<PieceKind> drawReward = null)
        {
            CurrentRule = recipe;
            remaining = inventory ?? Stock.Carry(false);
            var random = new Random(unchecked(rewardSeed + Floor));
            draw = drawReward ?? (() => FourTypeInventory.DrawReward(random));
            drawBalanced = firstReward =>
            {
                if(drawReward != null) return drawReward();
                var temporary = remaining.Carry(false);
                temporary.Add(firstReward);
                return temporary.DrawBalancedReward(random);
            };

            Outcome = CombatOutcome.Playing;
            rewards = Array.Empty<PieceKind>();
        }

        // 战果确定时抽一次。此时即使动画尚未播完，也已有唯一的奖励清单。
        public void Resolve(CombatOutcome outcome, int rewardCount)
        {
            if (remaining == null || Outcome != CombatOutcome.Playing || outcome == CombatOutcome.Playing) return;
            if (outcome == CombatOutcome.Won)
            {
                var items = new PieceKind[Math.Max(0, rewardCount)];
                for (int i = 0; i < items.Length; i++) 
                {
                    if(i == 1) items[i] = drawBalanced(items[0]);
                    else items[i] = draw();
                }
                rewards = Array.AsReadOnly(items);
            }
            Outcome = outcome;
        }

        // 成功处理后清空本层，重复输入无法再入库或多上一层。
        public RunDestination Exit(FloorAction action)
        {
            if (Outcome == CombatOutcome.Won && action == FloorAction.Claim)
            {
                foreach (var piece in rewards) remaining.Add(piece);
                if (IsFinalFloor) return EndRun(RunDestination.Menu);
                if (CurrentRule.HasValue) history.Add(CurrentRule.Value);
                stock = remaining;
                Floor++;
                ClearFloor();
                return RunDestination.Workshop;
            }
            if (Outcome == CombatOutcome.Lost)
            {
                if (action == FloorAction.Retry) return EndRun(RunDestination.Workshop);
                if (action == FloorAction.Menu) return EndRun(RunDestination.Menu);
            }
            return RunDestination.None;
        }

        RunDestination EndRun(RunDestination destination)
        {
            // 失败重试是新的一局。记录新种子即可单独复现这一次重试。
            SetSeed(Guid.NewGuid().GetHashCode());
            Floor = 1;
            history.Clear();
            stock = null;
            ClearFloor();
            return destination;
        }

        void ClearFloor()
        {
            CurrentRule = null;
            remaining = null;
            draw = null;
            drawBalanced = null;
            Outcome = CombatOutcome.Playing;
            rewards = Array.Empty<PieceKind>();
        }
    }
}