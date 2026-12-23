using System;
using System.Collections.Generic;

namespace RewriteRules.Battle
{
    // 单场战斗的纯 C# 结算入口。Begin 处理开场，TryAct 同步推进到下一次选择或终局。
    public sealed class CombatSession
    {
        // 当前会话持有的配置引用。换绑会修改其中的 actionSlots，调用方负责隔离不同场次。
        readonly CombatConfig config;
        // 按装备顺序复制的规则列表，索引既决定检查顺序，也作为事件的来源位置。
        readonly List<RuleSpec> rules;
        // 玩家技能 ID 到配置的索引，供换绑、可用性检查和实际执行共用。
        readonly Dictionary<string, SkillSpec> skills = new Dictionary<string, SkillSpec>();
        // 当前根行动内按产生时间排列的事实。换根时清空，旧事实仍保留在批次快照里。
        readonly List<CombatEvent> rootEvents = new List<CombatEvent>();
        // 正在写入的结算批次。FinishBatch 交出结果后清空这个引用。
        CombatBatch batch;
        // 本场最近分配的根行动编号，每次开始独立事件序列时递增。
        long nextRoot;
        internal readonly DamageResolver Health;
        internal readonly StatusResolver Statuses;
        public Func<double> StunRoll
        {
            get => Statuses.StunRoll;
            set => Statuses.StunRoll = value;
        }

        internal int EnemyPower(int percent)
        {
            int attack = config.enemyAttack + StatusResolver.Bonus(Enemy);
            return attack * percent / 100;
        }

        public int PrepareUses { get; private set; }
        public int RecoveryPercent(int initial) => Math.Max(10, Math.Min(100, initial) - 10 * PrepareUses);

        internal void RecoverMissing(EffectContext c, UnitId target, int initial)
        {
            var unit = Unit(target);
            int heal = (unit.MaxHP - unit.HP) * RecoveryPercent(initial) / 100;
            PrepareUses++;
            RestoreLife(c, target, heal);
        }

        internal void Guard(EffectContext c, UnitId target, int percent)
        {
            Statuses.SetStatus(Unit(target), "prepare.guard", Math.Min(100, percent), 1, c.Causer, $"action.{c.Root}/rule.{c.RulePosition}");
            Record("guard.gained", c.Causer, target, percent, c.Root, c.RulePosition);
        }

        // 本场使用的条件、对象和结果处理器集合，也用于开战前的配置校验。
        public readonly CombatHandlers Handlers;
        // Player 为我方实例，Enemy 为敌方实例，分别持有自己的生命、护盾及状态。
        public readonly CombatUnit Player, Enemy;
        // 当前战果。只有 Playing 可以继续推进，首次提交终局后保持不变。
        public CombatOutcome Outcome { get; private set; }
        // 核心当前所处的输入阶段。界面播放期间另有独立的输入锁。
        public CombatPhase Phase { get; private set; }
        // 当前回合号。Begin 前为 0，首次 StartTurn 后为 1。
        public int Round { get; private set; }
        // Input is a (turn token, skill ID) pair, never a button index or a display name.
        // 每次开放新选择时递增。提交时带回原编号，可拒绝上一轮延迟到达的请求。
        public long ChoiceToken { get; private set; }
        // 实际提交终局的次数，供测试确认同一场胜负只记录一次。
        public int OutcomeCommits { get; private set; }
        // 回合开始时已选定的敌招，预告显示和敌方执行共用这一项。
        public SkillSpec ScheduledEnemy { get; private set; }
        // 按实际检查顺序暴露规则列表的只读视图，规则对象本身仍可启用或停用。
        public IReadOnlyList<RuleSpec> Rules
        {
            get {
                return rules.AsReadOnly();
            }
        }

        // 用 config 初始化双方及技能索引，按传入顺序装入 rules。省略规则时为空，省略 handlers 时使用内置处理器。
        // 构造只准备数据，调用 Begin 后才结算首回合。非法 ID、缺失排程等配置错误会在初始化阶段抛出。
        public CombatSession(CombatConfig config, Func<string, StatusDefinition> getStatusDefinition, IEnumerable<RuleSpec> rules = null,
                             CombatHandlers handlers = null)
        {
            if (config == null || config.roundLimit < 1 || config.enemyPattern.Count == 0)
                throw new ArgumentException("Incomplete combat config");
            this.config = config;
            Health = new DamageResolver(this);
            Statuses = new StatusResolver(this, getStatusDefinition);
            Handlers = handlers ?? new CombatHandlers();
            this.rules = rules == null ? new List<RuleSpec>() : new List<RuleSpec>(rules);
            Player = new CombatUnit(UnitId.Player, config.playerHP);
            Enemy = new CombatUnit(UnitId.Enemy, config.enemyHP);
            foreach (var s in config.skills)
            {
                ValidateSkill(s);
                skills.Add(s.id, s);
            }
            foreach (var s in config.enemyPattern)
                ValidateSkill(s);
            foreach (var id in config.actionSlots)
                if (!skills.ContainsKey(id))
                    throw new ArgumentException("Unknown action skill: " + id);
            foreach (var r in this.rules)
            {
                if (r == null || !Handlers.TriggerObjects.ContainsKey(r.triggerObject) ||
                    !Handlers.Conditions.ContainsKey(r.condition))
                    throw new ArgumentException("Invalid rule trigger");
                ValidateEffect(r.effect);
            }
            Phase = CombatPhase.Resolving;
        }

        // 检查技能是否存在、ID 是否为空，并逐项验证其效果。玩家技能 ID 的重复由字典添加时检测。
        void ValidateSkill(SkillSpec s)
        {
            if (s == null || string.IsNullOrEmpty(s.id))
                throw new ArgumentException("Missing skill ID");
            foreach (var e in s.effects)
                ValidateEffect(e);
        }

        // 校验效果量非负且执行函数和目标选择器都已注册，避免在行动中途才发现配置缺失。
        void ValidateEffect(EffectSpec e)
        {
            if (e == null || e.amount < 0 || !Handlers.Effects.ContainsKey(e.id) ||
                !Handlers.Objects.ContainsKey(e.target))
                throw new ArgumentException("Invalid effect");
        }

        // 按单位身份取得本场对应实例，效果处理器在该实例上读取和修改数值。
        public CombatUnit Unit(UnitId id)
        {
            return id == UnitId.Player ? Player : Enemy;
        }

        // 按稳定 ID 查询玩家技能。传入空引用或未知 ID 时返回 null。
        public SkillSpec Skill(string id)
        {
            SkillSpec skill;
            return id != null && skills.TryGetValue(id, out skill) ? skill : null;
        }

        // 判断当前能否提交该技能。需处于选择阶段、战斗仍在进行、技能可用且至少绑定在一个键上。
        public bool CanUse(string id)
        {
            var s = Skill(id);
            return Phase == CombatPhase.Choosing && Outcome == CombatOutcome.Playing && s != null &&
                   s.available && config.actionSlots.Contains(id);
        }

        // 把零基行动槽 slot 换绑到已注册技能 skillId。只允许在选择阶段换绑，界面由控制器刷新。
        public void BindSlot(int slot, string skillId)
        {
            if (Phase != CombatPhase.Choosing)
                throw new InvalidOperationException("Cannot bind while resolving");
            if (!skills.ContainsKey(skillId))
                throw new ArgumentException("Unknown skill");
            config.actionSlots[slot] = skillId;
        }

        // 返回指定行动槽此刻绑定的技能 ID，调用方须提供有效的零基下标。
        public string SlotId(int slot)
        {
            return config.actionSlots[slot];
        }

        // 每场仅可调用一次。返回首回合开场批次，开场规则也可能直接决定胜负。
        public CombatBatch Begin()
        {
            if(Round != 0) throw new InvalidOperationException("Already started"); //防止重复初始化

            Phase = CombatPhase.Resolving; //进入战斗结算
            batch = new CombatBatch(); //创建开场战斗记录
            AdvanceToPlayerChoice();//推进到玩家第一次能操作时
            return FinishBatch(); //将开场结算交给表现层
        }

        //尝试执行玩家提交的操作
        public bool TryAct(string skillId, long choiceToken, out CombatBatch result)
        {
            result = null;
            //拒绝过期请求或无法使用的技能
            if(choiceToken != ChoiceToken || !CanUse(skillId)) return false;

            Phase = CombatPhase.Resolving; //进入结算状态
            batch = new CombatBatch(); //创建结算记录

            SkillResolver.Resolve(this, Skill(skillId), UnitId.Player);//执行技能

            ResolveEnemyTurn(); //执行敌人回合

            EndRound(); //结算回合
            AdvanceToPlayerChoice(); //推进到玩家下一次能操作时

            result = FinishBatch(); //保存结算结果
            return true;

        }

        // 写入批次最终战果与回合号，交出当前批次并解除会话对它的写入引用。
        CombatBatch FinishBatch()
        {
            batch.Outcome = Outcome;
            batch.Round = Round;
            var result = batch;
            batch = null;
            return result;
        }

        // 自动推进战斗，直到玩家可以操作或战斗结束
        void AdvanceToPlayerChoice()
        {
            while(Outcome == CombatOutcome.Playing)
            {
                Round++;
                //计算并确认敌人意图
                int skillIndex = (Round - 1) % config.enemyPattern.Count;
                ScheduledEnemy = config.enemyPattern[skillIndex];

                bool canAct = BeginUnitTurn(Player);
                if (canAct)
                {
                    ChoiceToken++; //生成新的操作编号
                    Phase = CombatPhase.Choosing; //进入选择阶段
                    return;
                }
                if(Outcome != CombatOutcome.Playing) return;

                ResolveEnemyTurn(); 

                EndRound();

            }
        }

        // 清空上一根行动的匹配候选并返回新编号。批次仍保留此前各根行动的快照。
        internal long NewRoot()
        {
            rootEvents.Clear();
            return ++nextRoot;
        }

        internal void Chain() => RuleResolver.Resolve(this, rules, rootEvents, batch);

        // 依据实际触发单位解析第三格，再执行一个结果。处理器返回时立即检查双方生命。
        internal void Apply(EffectContext context, EffectSpec effect)
        {
            if (Outcome != CombatOutcome.Playing)
                return;
            var target = Handlers.Objects[effect.target](context.Trigger);
            Handlers.Effects[effect.id](context, target, effect.amount);
            CheckDefeat(); // Atomic boundary. No resurrection or later rule after defeat.
        }

        // 将一条事实同时写入当前根行动的匹配列表和界面批次，记录此刻双方生命与护盾。
        internal void Record(string type, UnitId causer, UnitId affected, int amount, long root, int source,
                             string skillId = "", int requested = 0, int absorbed = 0)
        {
            var e =
                new CombatEvent(type, causer, affected, amount, root, source, skillId, requested, absorbed);
            rootEvents.Add(e);
            batch.Add(new CombatFrame(e, Player, Enemy));
        }

        // 保留原有处理器扩展入口，数值计算由 DamageResolver 负责。
        public void Damage(EffectContext context, UnitId target, int amount)
        {
            Health.Damage(context, target, amount);
        }

        public void LoseLife(EffectContext context, UnitId target, int amount)
        {
            Health.LoseLife(context, target, amount);
        }

        public void RestoreLife(EffectContext context, UnitId target, int amount)
        {
            Health.RestoreLife(context, target, amount);
        }

        public void AddShield(EffectContext context, UnitId target, int amount)
        {
            Health.AddShield(context, target, amount);
        }

        // 在原子效果结束后判定败退。按我方、敌方的顺序检测，任一方生命耗尽便提交战果。
        internal void CheckDefeat()
        {
            if (Player.HP <= 0)
                Commit(CombatOutcome.Lost);
            else if (Enemy.HP <= 0)
                Commit(CombatOutcome.Won);
        }

        // 只接受本场第一次终局提交，同时更新战果、提交计数和输入阶段。
        void Commit(CombatOutcome outcome)
        {
            if (Outcome != CombatOutcome.Playing)
                return;
            Outcome = outcome;
            OutcomeCommits++;
            Phase = CombatPhase.Finished;
        }

        private bool BeginUnitTurn(CombatUnit unit)
        {
            long root = NewRoot(); //创建独立结算根
            Record("turn.started", unit.Id, unit.Id, 0, root, -1); //记录回合开始
            Chain(); //执行回合开始类活字规则
            if(Outcome != CombatOutcome.Playing) return false;

            bool skipAction = Statuses.ResolveTurnStartStatuses(unit); //执行状态，返回跳过标记
            unit.Statuses.RemoveAll(x => x.statusId == "prepare.guard"); //移除整备防护

            return !skipAction && Outcome == CombatOutcome.Playing; //战斗继续且未被眩晕
        }

        private void ResolveEnemyTurn()
        {
            if(Outcome != CombatOutcome.Playing) return;

            bool canAct = BeginUnitTurn(Enemy);

            if(!canAct) return;
            SkillResolver.Resolve(this, ScheduledEnemy, UnitId.Enemy); //执行敌方技能
        }

        private void EndRound()
        {
            if (Outcome != CombatOutcome.Playing) return;
            if(Round >= config.roundLimit)
            {
                Commit(CombatOutcome.Lost);
            }
        }
    }
}
