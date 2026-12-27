using System;
using System.Collections.Generic;
namespace RainPost
{
    public sealed partial class GameManager
    {
        // 0..2 cards, 3 hot poultice, 4 charm, 5 removal.
        public static int Price(int slot) => slot==3?1:slot==4?3:2;
        public static int[] Stock(int seed)
        {
            var random=new Random(seed^0x464C);
            // Keep v0.4 stock indices stable across a save/reload.
            var pool=new List<int>(Catalog.Rewards);
            pool.RemoveAll(id=>id>=26);
            int[] stock=new int[3];
            for(int i=0;i<3;i++){
                int index=random.Next(pool.Count);
                stock[i]=pool[index];
                pool.RemoveAt(index);
            }
            return stock;
        }
        public bool CanBuy(int slot) => view==View.Flower && slot>=0 && slot<6 &&
            (run.sold&(1<<slot))==0 && run.stamps>=Price(slot) && (slot!=3||run.hp<50);
        public void Buy(int slot,int card=0)
        {
            if(!CanBuy(slot)||modal!=Modal.None)return;
            var r=run.Copy();
            if(slot<3)r.deck.Add(Stock(r.seed)[slot]);
            if(slot==3)r.hp=Math.Min(50,r.hp+10);
            if(slot==5){
                if(!r.deck.Remove(card))return;
                r.removed=card;
            }
            r.stamps-=Price(slot);
            r.sold|=1<<slot;
            Commit(r);Sfx("stamp");
        }
        public void LeaveShop(){
            if(view!=View.Flower||modal!=Modal.None)return;
            var r=run.Copy();r.flowerDone=true;ToMap(r);
        }
        public void Rest(int service,int id=0)
        {
            if(view!=View.Cafe||modal!=Modal.None||service<1||service>4)return;
            var r=run.Copy();
            if(service==1&&r.hp==50)return;
            if(service==2){
                if(!r.deck.Contains(id))return;
                r.upgrade=id;
            }
            if(service==1||service==4)r.hp=Math.Min(50,r.hp+(service==1?15:5));
            r.cafe=service;
            ToMap(r);Sfx("stamp");
        }
    }
}
