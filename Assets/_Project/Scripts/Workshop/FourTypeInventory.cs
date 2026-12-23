using System;
using System.Collections.Generic;
using System.Linq;

namespace RewriteRules.Workshop
{
    public enum PieceKind { Player, Enemy, TriggerSelf, TriggerOpposite, 
    Prepare, Attack, LoseLife, RestoreLife, 
    Any, Hurt, Changed, Start, 
    Stun, Cleanse, Boost, AddShield}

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
            return new FourTypeInventory(Array.ConvertAll(PieceCatalog.Current.pieces, p => p.kind));
        }
        // 追加一枚未装配的实例，保留原有活字编号及四格装配关系。
        public void Add(PieceKind kind)
        {
            Array.Resize(ref inventory,Count+1);
            inventory[Count-1]=kind;
        }

        public static FourTypeInventory Opening(System.Random rng)
        {
            var pool=new System.Collections.Generic.List<PieceKind>(Sample().inventory);
            do
            {
                for(int i=0;i<5;i++)
                {
                    int j=rng.Next(i,pool.Count);
                    var tmp=pool[i]; pool[i]=pool[j]; pool[j]=tmp;
                }
                var hand=new FourTypeInventory(pool.GetRange(0,5).ToArray());
                // 敌人不会整备，避免整手只有这一种触发组合。
                if(hand.CanAssemble()&&(Array.Exists(hand.inventory,k=>Accepts(1,k)&&k!=PieceKind.Prepare)
                    ||Array.Exists(hand.inventory,k=>k==PieceKind.Player||k==PieceKind.Any))) return hand;
            } while(true);
        }

        // 检查不同实体能否占满四槽，不能把同一枚我方同时算两遍。
        public bool CanAssemble() => Missing().Length==0;
        public string Missing()
        {
            bool condition=false,result=false,pair=false;
            for(int i=0;i<Count;i++)
            {
                condition|=Accepts(1,Kind(i));
                result|=Accepts(3,Kind(i));
                if(Accepts(0,Kind(i)))
                    for(int j=0;j<Count;j++)
                        if(i!=j&&Accepts(2,Kind(j))) pair=true;
            }
            var missing=new System.Collections.Generic.List<string>();
            if(!pair) missing.Add("对象");
            if(!condition) missing.Add("条件");
            if(!result) missing.Add("结果");
            return string.Join("、",missing);
        }
        public FourTypeInventory Carry(bool consume)
        {
            if(consume&&!TryRecipe(out _)) throw new InvalidOperationException("Incomplete recipe");
            var kept=new System.Collections.Generic.List<PieceKind>();
            for(int i=0;i<Count;i++) if(!consume||InTray(i)) kept.Add(Kind(i));
            return new FourTypeInventory(kept.ToArray());
        }
        public static PieceKind DrawReward(System.Random random)
        {
            var pool = PieceCatalog.Current.pieces;
            return pool[random.Next(pool.Length)].kind;
        }

        public int[] CountBySlot()
        {
            int[] counts=new int[4];
            int sharedCount = 0;

            foreach(PieceKind kind in inventory)
            {
                if(Accepts(0,kind) && Accepts(2, kind))
                {
                    sharedCount++;
                }
                else if (Accepts(0, kind))
                {
                    counts[0]++;
                }
                else if (Accepts(1, kind))
                {
                    counts[1]++;
                }
                else if (Accepts(2, kind))
                {
                    counts[2]++;
                }
                else if (Accepts(3, kind))
                {
                    counts[3]++;
                }

            }
            //通用活字分配给数量较少的
            for(int i=0;i<sharedCount;i++)
            {
                if(counts[0]<=counts[2]) counts[0]++;
                else counts[2]++;
            }
            return counts;
        }

        public int FindLeastSlot()
        {
            int[] counts = CountBySlot();
            int minCount = counts.Min();
            for(int i=0;i<counts.Length;i++)
            {
                if(counts[i]==minCount) return i;
            }
            return -1;
        }

        public PieceKind DrawBalancedReward(System.Random random)
        {
            int slot = FindLeastSlot();
            List<PieceKind> pool = new List<PieceKind>(); //存储所有可以放入指定槽位的活字
            foreach(var piece in PieceCatalog.Current.pieces)
            {
                if(Accepts(slot,piece.kind)) pool.Add(piece.kind);
            }
            return pool[random.Next(pool.Count)];

        }
        public PieceKind Kind(int id) { return inventory[id]; }
        public int Slot(int index) { return slots[index]; }
        public bool InTray(int id) { return id>=0 && id<Count && Array.IndexOf(slots,id)<0; }
        public static bool Accepts(int slot, PieceKind kind) => PieceCatalog.Accepts(slot, kind);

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
            r = PieceCatalog.Assemble(inventory[slots[0]], inventory[slots[1]],
                inventory[slots[2]], inventory[slots[3]]);
            return true;
        }
    }
}
