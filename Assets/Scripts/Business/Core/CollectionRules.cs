using System;
namespace RainPost {
    public readonly struct DrawAward {
        public readonly int item;
        public readonly bool duplicate;
        public DrawAward(int item,bool duplicate=false){this.item=item;this.duplicate=duplicate;}
    }
    public static class CollectionRules {
        public const int MaxLevel=5;
        public static int Cost(int level)=>level*5;
        public static int Checks(CollectionData c)=>1+((c?.levels[0]??1)-1)/2;
        public static int Guard(CollectionData c)=>2*((c?.levels[0]??1)-1);
        public static int Damage(CollectionData c)=>4+(c?.levels[1]??1)+(c?.OwnsWeapon(1)==true?6:0);
        public static int Changes(CollectionData c)=>2+((c?.levels[2]??1)-1)/2;
        public static int ChangeShield(CollectionData c)=>2*((c?.levels[2]??1)-1);
        public static string Power(CollectionData c,int i)=>i==0?$"清单与线索 · 免费查验 {Checks(c)} 次":
            i==1?$"转交黑信 +{Damage(c)} 伤害，抽 1 张":$"每战可改签 {Changes(c)} 次";
        public static (int pages,int stamps) Loot(Run r){
            if(r.version!=5)return (0,0);
            int cleared=r.step+(r.win?1:0);
            return (cleared+(r.win?5:0),cleared/2+(r.win?3:0));
        }
        // Draws are local and use earned stamps only. Duplicates have a fixed page value.
        public static DrawAward Draw(CollectionData c,Random rng,int who=0){
            if(c.stamps<1)throw new InvalidOperationException();
            c.stamps--;
            int roll=rng.Next(++c.pity>=10?20:100);
            if(roll>=20){c.pages+=3;return new DrawAward(0);}
            c.pity=0;
            int i=Math.Max(0,Math.Min(2,who));
            bool weapon=roll<12;
            if(!weapon)i+=3*rng.Next(NightData.WardrobeSize(i));
            int bit=1<<i;
            bool duplicate=weapon?c.OwnsWeapon(i):c.OwnsSkin(i);
            if(weapon)c.weapons|=bit;else c.skins|=bit;
            if(duplicate)c.pages+=10;
            return new DrawAward((weapon?2:5)+i,duplicate);
        }
    }
}
