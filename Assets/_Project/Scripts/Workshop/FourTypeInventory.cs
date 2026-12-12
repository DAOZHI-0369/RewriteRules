using System;

namespace RewriteRules.Workshop
{
    public enum PieceKind { Player, Enemy, TriggerSelf, TriggerOpposite, Prepare, Attack, LoseLife, RestoreLife }

    // Slots store instance IDs, not kind IDs. Two copies of a kind may coexist.
    public sealed class FourTypeInventory
    {
        private PieceKind[] inventory;
        private readonly int[] slots={-1,-1,-1,-1};
        public int Count { get { return inventory.Length; } }
        public FourTypeInventory(params PieceKind[] pieces)
        { inventory=(PieceKind[])pieces.Clone(); }
        public static FourTypeInventory Sample()
        {
            return new FourTypeInventory(PieceKind.Player, PieceKind.Enemy, PieceKind.TriggerOpposite,
                PieceKind.TriggerSelf, PieceKind.Prepare, PieceKind.Attack, PieceKind.LoseLife, PieceKind.RestoreLife, PieceKind.Player);
        }
        // 追加一枚未装配的实例，保留原有活字编号及四格装配关系。
        public void Add(PieceKind kind)
        {
            Array.Resize(ref inventory,Count+1);
            inventory[Count-1]=kind;
        }

        // 从本局已启用的活字种类中先等概率选类别，再在类内抽取。重复实例不增加权重。
        public PieceKind? DrawReward()
        {
            var groups=new System.Collections.Generic.List<System.Collections.Generic.List<PieceKind>>();
            foreach(int slot in new[]{1,2,3})
            {
                var kinds=new System.Collections.Generic.List<PieceKind>();
                foreach(var kind in inventory)
                    if(Accepts(slot,kind)&&!kinds.Contains(kind)) kinds.Add(kind);
                if(kinds.Count>0) groups.Add(kinds);
            }
            if(groups.Count==0) return null;
            var pool=groups[UnityEngine.Random.Range(0,groups.Count)];
            return pool[UnityEngine.Random.Range(0,pool.Count)];
        }

        public PieceKind Kind(int id) { return inventory[id]; }
        public int Slot(int index) { return slots[index]; }
        public bool InTray(int id) { return id>=0 && id<Count && Array.IndexOf(slots,id)<0; }
        public static bool Accepts(int slot,PieceKind kind)
        {
            switch(slot)
            {
                case 0: return kind==PieceKind.Player || kind==PieceKind.Enemy;
                case 1: return kind==PieceKind.Prepare || kind==PieceKind.Attack;
                case 2: return kind==PieceKind.Player || kind==PieceKind.Enemy ||
                    kind==PieceKind.TriggerSelf || kind==PieceKind.TriggerOpposite;
                case 3: return kind==PieceKind.LoseLife || kind==PieceKind.RestoreLife;
                default: return false;
            }
        }
        public bool CanPlace(int slot,int id) { return InTray(id) && Accepts(slot,inventory[id]); }
        public bool TryPlace(int slot,int id)
        {
            if(!CanPlace(slot,id)) return false;
            slots[slot]=id; // Previous piece is now available in the tray again.
            return true;
        }
        public void Remove(int slot) { if(slot>=0 && slot<4) slots[slot]=-1; }
        public bool TryRecipe(out Recipe r)
        {
            r=default;
            for(int i=0;i<4;i++)
                if(slots[i]<0 || !Accepts(i,inventory[slots[i]])) return false;
            r.actor=inventory[slots[0]]==PieceKind.Player?Actor.Player:Actor.Enemy;
            r.trigger=inventory[slots[1]]==PieceKind.Prepare?Trigger.Prepare:Trigger.Attack;
            var t=inventory[slots[2]];
            r.target=t==PieceKind.Player?Recipient.Player:t==PieceKind.Enemy?Recipient.Enemy:
                t==PieceKind.TriggerSelf?Recipient.TriggerSelf:Recipient.TriggerOpposite;
            r.effect=inventory[slots[3]]==PieceKind.LoseLife?Effect.LoseLife:Effect.RestoreLife;
            return true;
        }
    }
}
