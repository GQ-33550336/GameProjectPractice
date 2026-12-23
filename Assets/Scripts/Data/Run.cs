using System;
using System.IO;
using System.Collections.Generic;



namespace RainPost {
    [Serializable]
    public class Run {
        public int version=3,revision,seed,step,hp=50,tickets,relic,ev,shield,draw,ap,score,gainedHp,gainedTickets;
        public int[] offers=new int[0],rounds=new int[3];
        public List<int> deck=new List<int>(Catalog.StarterDeck);
        public string id=Guid.NewGuid().ToString("N"),phase="Intro",route="",grade="",stats="",when="";
        public bool skip,win;
        public float seconds;
        public Journey trip;
        public Run Copy()
        {
            var copy = (Run)MemberwiseClone();
            copy.trip=trip?.Copy();
            copy.deck = new List<int>(deck);
            copy.offers = (int[])offers.Clone();
            copy.rounds = (int[])rounds.Clone();
            return copy;
        }
        public void Validate(string key,int rev) {
            if(version==4){
                if(trip==null||!trip.Valid()||id!=key||revision!=rev||step<0||step>=Journey.Floors||
                   hp<1||hp>trip.max||tickets<0||tickets>3||relic<0||relic>=Catalog.Relics.Count||
                   rounds?.Length!=Journey.Floors||deck==null||deck.Count<5||deck.Exists(i=>!Catalog.Cards.ContainsKey(i))||
                   !new HashSet<string>{"Intro","Map","Inside","Choose","Letter","Receipt","Relic"}.Contains(phase)||
                   phase=="Choose"&&(offers?.Length!=3||Array.Exists(offers,a=>!Catalog.Cards.TryGetValue(a,out var c)||!c.reward))||
                   phase=="Inside"&&trip.stop==Stop.Game&&!Catalog.SupportsRoute(route))
                    throw new InvalidDataException("夜邮存档异常");
                return;
            }
            if(trip!=null||version!=3||id!=key||revision!=rev||step<0||step>5||hp<1||hp>50||tickets<0||tickets>3
               ||deck==null||deck.Count<10||deck.Count>12||deck.Exists(i=>!Catalog.Cards.ContainsKey(i))||ev<0||ev>=Catalog.Events.Count||relic<0||relic>=Catalog.Relics.Count
               ||rounds==null||rounds.Length!=3||!new HashSet<string>{"Intro","Map","Inside","Choose","Relic","Letter","Receipt"}.Contains(phase)
               ||phase=="Choose"&&(offers==null||offers.Length!=3||Array.Exists(offers,a=>!Catalog.Cards.TryGetValue(a,out var card)||!card.reward))
               ||step==5&&phase!="Letter"||step>=3&&!Catalog.SupportsRoute(route))
                throw new InvalidDataException("存档格式异常或版本不兼容。");
            var test=new List<int>(deck);
            foreach(int card in Catalog.StarterDeck)if(!test.Remove(card))throw new InvalidDataException("存档的牌组不完整。");
        }
    }
}
