using System.Collections.Generic;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed partial class OverlayPanel
    {
        readonly List<(string name,string effect,int stock,string art)> inventory=new List<(string,string,int,string)>();
        int picked, relicCount;
        internal static int RelicCount(Run run) => run.trip.charms.Count+(run.relic>0?1:0)
            +(run.trip.flowerCharm?1:0)+(run.trip.newspaper?1:0);

        void LoadInventory(){
            var run=game.run;
            var trip=run.trip;
            inventory.Clear();
            void AddStock(int id)=>inventory.Add((NightData.Names[id],NightData.Effects[id],id,null));
            foreach(int id in trip.charms)AddStock(id);
            if(run.relic>0){
                var relic=Catalog.Relics[run.relic];
                inventory.Add((relic.title,relic.description,-1,relic.art));
            }
            if(trip.flowerCharm)inventory.Add(("勿忘我花符","每场战斗的前两轮各获得 2 点护盾。",StockArt.FlowerCharm,null));
            if(trip.newspaper)inventory.Add(("旧报纸","下一场战斗首轮额外查验一件包裹。",StockArt.Newspaper,null));
            relicCount=inventory.Count;
            foreach(int id in trip.items)AddStock(id);
            picked=inventory.Count==0?-1:0;
        }

        void InventoryArt(int index,float x,float y){
            var entry=inventory[index];
            if(entry.stock>=0)StockArt.Draw(entry.stock,x,y);
            else Obj(entry.art,x,y,96);
        }

        void DrawInventory(){
            Box(0,0,1600,900,Fade(Black,.78f));
            Sheet(180,80,1240,740);
            Brush(228,103,345,78,"我的背包",50,Paper,Left);
            Txt(482,119,700,51,"点击物品查看效果",21,Muted,Left);
            if(Shortcut(1319,106,"close","Esc")){game.Escape();return;}
            Line(230,193,1370,193,1,Fade(Gold,.5f));
            Txt(230,205,720,46,"遗物   "+relicCount,24,Gold,Left,true);
            Txt(230,565,720,46,$"补给   {inventory.Count-relicCount} / 3",24,Jade,Left,true);
            if(relicCount==0)Txt(230,324,714,84,"尚未获得遗物",22,Muted);
            if(inventory.Count==relicCount)Txt(230,633,714,84,"暂无补给",22,Muted);
            for(int i=0;i<inventory.Count;i++){
                bool relic=i<relicCount;
                int slot=relic?i:i-relicCount;
                float x=230+146*(slot%5),y=(relic?257:618)+151*(slot/5);
                bool hot=Hover(x,y,136,140);
                if(Click(x,y,136,140)){picked=i;game.Sfx("select");}
                bool chosen=picked==i;
                var accent=relic?Gold:Jade;
                Box(x,y,136,140,chosen?Fade(accent,.14f):hot?Hex("344770"):Fade(Night,.75f),10);
                Border(x,y,136,140,chosen?accent:hot?Paper:Fade(Muted,.4f),10,chosen?3:1);
                InventoryArt(i,x+20,y+4);
                Txt(x,y+99,136,36,inventory[i].name,18,chosen?accent:Paper);
            }
            Box(986,231,384,437,Fade(Night,.72f),14);
            if(picked>=0){
                bool relic=picked<relicCount;
                var item=inventory[picked];
                var accent=relic?Gold:Jade;
                Txt(1000,258,356,43,relic?"遗物  ·  自动生效":"补给  ·  战斗中使用",20,accent);
                InventoryArt(picked,1130,322);
                Txt(1000,432,356,55,item.name,28,Paper,TextAnchor.MiddleCenter,true);
                Line(1050,505,1306,505,1,Fade(accent,.55f));
                Star(1178,505,7,accent);
                Txt(1021,519,314,117,item.effect,23,accent);
            }else{
                Icon("package",1130,337,96,Muted);
                Txt(1000,454,356,65,"背包还是空的",24,Paper);
            }
            if(Btn(1007,696,342,62,"返回伙伴","back"))game.Escape();
        }
    }
}
