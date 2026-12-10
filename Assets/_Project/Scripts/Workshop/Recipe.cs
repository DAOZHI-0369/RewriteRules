using System;
namespace RewriteRules.Workshop
{
    public enum Trigger { Prepare, Attack }
    public enum Actor { Player, Enemy }
    public enum Recipient { Player, Enemy, TriggerSelf, TriggerOpposite }
    public enum Effect { LoseLife, RestoreLife }

    [Serializable]
    public sealed class TrialConfig
    {
        public int ruleDamage=4, ruleHeal=2;
    }

    [Serializable]
    public struct Recipe
    {
        public Actor actor;
        public Trigger trigger;
        public Recipient target;
        public Effect effect;
        public string ActorText { get { return actor==Actor.Player?"我方":"敌方"; } }
        public string TriggerText { get { return trigger==Trigger.Prepare?"使用整备":"发起攻击"; } }
        public string TargetText
        {
            get
            {
                switch(target)
                {
                    case Recipient.Player: return "我方";
                    case Recipient.Enemy: return "敌方";
                    case Recipient.TriggerSelf: return "触发者自己";
                    default: return "触发者的对方";
                }
            }
        }
        public string Sentence(TrialConfig c)
        {
            return ActorText+TriggerText+"时，\n"+TargetText+
                (effect==Effect.LoseLife?"失去 "+c.ruleDamage+" 点生命。":"回复 "+c.ruleHeal+" 点生命。");
        }
        public static Recipe Default
        {
            get { return new Recipe { actor=Actor.Player,trigger=Trigger.Prepare,
                target=Recipient.TriggerOpposite,effect=Effect.LoseLife }; }
        }
    }

}
