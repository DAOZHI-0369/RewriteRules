using System;
using System.Collections.Generic;
using UnityEngine;
using RewriteRules.Battle;

namespace RewriteRules.Workshop
{
    // 四槽共用一张表。行序只决定抽取顺序，配方通过稳定的枚举身份查表。
    public sealed class PieceCatalog : ScriptableObject
    {
        [Serializable]
        public sealed class Piece
        {
            public PieceKind kind;
            [Tooltip("数值用 {n}，活字上的换行在完整句子中自动去掉")]
            [TextArea(1, 3)] public string label;
            [Tooltip("对象、条件或效果在 CombatHandlers 中的 ID")]
            public string handler;
            [Tooltip("仅用于筛选技能事件，例如 prepare")]
            public string skillId;
            [Min(0)] public int amount;

            public string Text => label.Replace("{n}", amount.ToString());
            public string Inline => Text.Replace("\n", "").Replace(" ", "");
        }

        public Piece[] pieces;
        static PieceCatalog current;
        public static PieceCatalog Current
        {
            get
            {
                if (!current)
                {
                    var asset = Resources.Load<PieceCatalog>("PieceCatalog");
                    if (!asset) throw new InvalidOperationException("缺少 Resources/PieceCatalog");
                    asset.Validate();
                    current = asset;
                }
                return current;
            }
        }

        // 这四组对应关系保留旧配方的枚举值。相对对象只能进第三槽。
        static readonly Dictionary<PieceKind, Actor> actors = new Dictionary<PieceKind, Actor>
        {
            { PieceKind.Player, Actor.Player }, { PieceKind.Enemy, Actor.Enemy }, { PieceKind.Any, Actor.Any }
        };
        static readonly Dictionary<PieceKind, Trigger> triggers = new Dictionary<PieceKind, Trigger>
        {
            { PieceKind.Prepare, Trigger.Prepare }, { PieceKind.Attack, Trigger.Attack },
            { PieceKind.Hurt, Trigger.Hurt }, { PieceKind.Changed, Trigger.Changed }, { PieceKind.Start, Trigger.Start }
        };
        static readonly Dictionary<PieceKind, Recipient> targets = new Dictionary<PieceKind, Recipient>
        {
            { PieceKind.Player, Recipient.Player }, { PieceKind.Enemy, Recipient.Enemy },
            { PieceKind.TriggerSelf, Recipient.TriggerSelf }, { PieceKind.TriggerOpposite, Recipient.TriggerOpposite }
        };
        static readonly Dictionary<PieceKind, Effect> effects = new Dictionary<PieceKind, Effect>
        {
            { PieceKind.LoseLife, Effect.LoseLife }, { PieceKind.RestoreLife, Effect.RestoreLife },
            { PieceKind.Stun, Effect.Stun }, { PieceKind.Cleanse, Effect.Cleanse }, { PieceKind.Boost, Effect.Boost },
            { PieceKind.AddShield, Effect.AddShield }
        };

        public static bool Accepts(int slot, PieceKind kind) => slot switch
        {
            0 => actors.ContainsKey(kind),
            1 => triggers.ContainsKey(kind),
            2 => targets.ContainsKey(kind),
            3 => effects.ContainsKey(kind),
            _ => false
        };

        public static Recipe Assemble(PieceKind actor, PieceKind trigger, PieceKind target, PieceKind effect)
        {
            return new Recipe
            {
                actor = actors[actor], trigger = triggers[trigger],
                target = targets[target], effect = effects[effect]
            };
        }

        public Piece Get(PieceKind kind)
        {
            foreach (var piece in pieces)
                if (piece.kind == kind) return piece;
            throw new ArgumentOutOfRangeException(nameof(kind), kind, "找不到活字");
        }

        Piece Find<T>(Dictionary<PieceKind, T> map, T value)
        {
            foreach (var pair in map)
                if (EqualityComparer<T>.Default.Equals(pair.Value, value)) return Get(pair.Key);
            throw new ArgumentOutOfRangeException(nameof(value), value, "找不到配方槽位");
        }

        public Piece Get(Actor value) => Find(actors, value);
        public Piece Get(Trigger value) => Find(triggers, value);
        public Piece Get(Recipient value) => Find(targets, value);
        public Piece Get(Effect value) => Find(effects, value);

        // 加载时先拒绝缺行和重复行，避免残缺的字池使开局一直重抽。
        public void Validate()
        {
            var handlers = new CombatHandlers();
            var seen = new HashSet<PieceKind>();
            if (pieces == null) throw new InvalidOperationException("活字表为空");
            foreach (var p in pieces)
            {
                if (p == null || !Enum.IsDefined(typeof(PieceKind), p.kind) || !seen.Add(p.kind)) throw new InvalidOperationException("活字行为空、未定义或重复");
                var k = p.kind;
                if (string.IsNullOrWhiteSpace(p.label) || string.IsNullOrWhiteSpace(p.handler) ||
                    p.amount < 0 || (!Accepts(3, k) && p.amount != 0) || (!Accepts(1, k) && !string.IsNullOrEmpty(p.skillId)) ||
                    (Accepts(0, k) && !handlers.TriggerObjects.ContainsKey(p.handler)) ||
                    (Accepts(1, k) && !handlers.Conditions.ContainsKey(p.handler)) ||
                    (Accepts(2, k) && !handlers.Objects.ContainsKey(p.handler)) ||
                    (Accepts(3, k) && !handlers.Effects.ContainsKey(p.handler)) ||
                    (p.handler == "stun" && p.amount != 1) || (p.handler == "cleanse" && p.amount != 0))
                    throw new InvalidOperationException($"请检查 PieceCatalog 的 {k} 文案、处理器和数值");
            }
            foreach (PieceKind kind in Enum.GetValues(typeof(PieceKind)))
                if (!seen.Contains(kind) || !(Accepts(0, kind) || Accepts(1, kind) || Accepts(2, kind) || Accepts(3, kind)))
                    throw new InvalidOperationException($"缺少活字或槽位映射 {kind}");
        }
    }
}
