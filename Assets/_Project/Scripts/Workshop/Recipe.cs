using System;
namespace RewriteRules.Workshop
{
    public enum Trigger { Prepare, Attack, Hurt, Changed, Start }
    public enum Actor { Player, Enemy, Any }
    public enum Recipient { Player, Enemy, TriggerSelf, TriggerOpposite }
    public enum Effect { LoseLife, RestoreLife, Stun, Cleanse, Boost, AddShield}

    [Serializable]
    public struct Recipe
    {
        public Actor actor;
        public Trigger trigger;
        public Recipient target;
        public Effect effect;
        public string Sentence()
        {
            var table = PieceCatalog.Current;
            return table.Get(actor).Inline + table.Get(trigger).Inline + "，\n" +
                   table.Get(target).Inline + table.Get(effect).Inline + "。";
        }

        public static Recipe Default
        {
            get { return new Recipe { actor=Actor.Player,trigger=Trigger.Prepare,
                target=Recipient.TriggerOpposite,effect=Effect.LoseLife }; }
        }
    }

}
