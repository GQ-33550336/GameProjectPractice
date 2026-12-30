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
        // Preserve the five original milestone IDs in SQLite. Stops inserted
        // between milestones use flags, so an existing battle never changes.
        public bool expanded,flowerDone,mirrorDone;
        public int stamps,sold,removed,mirrorRounds,cafe,upgrade;
        public bool Flower => expanded && step==2 && !flowerDone;
        public bool Mirror => expanded && step==4 && !mirrorDone;
        public bool Cafe => expanded && step==4 && mirrorDone && cafe==0;
        public int Progress => step+(expanded?((flowerDone?1:0)+(mirrorDone?1:0)+(cafe>0?1:0)):0);
        public int Total => expanded?8:5;
        public Journey trip;
        public bool StoryClear => win && phase=="Letter" && (
            (version==3 && step==5) ||
            (version==5 && trip?.mode==RunMode.Story && step==StoryRoute.Length-1 &&
             trip.stop==Stop.Boss && trip.enemy==StoryRoute.MiSheng));
        public bool HiddenEnding=>phase=="Letter"&&trip?.Sealed==true&&trip.stop==Stop.Boss&&trip.enemy==Journey.Postmaster;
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
            if(version==4||version==5){
                if(trip!=null&&trip.upgraded==null)trip.upgraded=new List<int>();
                if(expanded||trip==null||!trip.Valid()||id!=key||revision!=rev||step<0||step>=trip.Length||
                   (version==4)!=(trip.mode==RunMode.Legacy)||
                   trip.mode==RunMode.Challenge&&(trip.stop==Stop.Friend||trip.team!=7)||
                   phase=="Letter"&&(step!=trip.Length-1||trip.stop!=Stop.Boss)||
                   hp<1||hp>trip.max||tickets<0||tickets>3||relic<0||relic>=Catalog.Relics.Count||
                   rounds?.Length!=trip.path.Length||deck==null||deck.Count<5||trip.upgraded.Exists(i=>i<0||i>=deck.Count||!Catalog.CanBoost(deck[i]))||deck.Exists(i=>!Catalog.Cards.ContainsKey(i))||
                   !new HashSet<string>{"Intro","Map","Inside","Choose","Letter","Receipt","Relic"}.Contains(phase)||
                   phase=="Choose"&&(offers?.Length!=3||Array.Exists(offers,a=>!Catalog.Cards.TryGetValue(a,out var c)||!c.reward))||
                   phase=="Inside"&&trip.stop==Stop.Game&&!Catalog.SupportsRoute(route))
                    throw new InvalidDataException("夜邮存档异常");
                return;
            }
            if(trip!=null||version!=3||id!=key||revision!=rev||step<0||step>5||hp<1||hp>50||tickets<0||tickets>3
               ||deck==null||deck.Count<(removed>0?9:10)||deck.Count>(expanded?15:12)||deck.Exists(i=>!Catalog.Cards.ContainsKey(i))||ev<0||ev>=Catalog.Events.Count||relic<0||relic>=Catalog.Relics.Count
               ||rounds==null||rounds.Length!=3||!new HashSet<string>{"Intro","Map","Inside","Choose","Relic","Letter","Receipt"}.Contains(phase)
               ||phase=="Choose"&&(offers==null||offers.Length!=3||Array.Exists(offers,a=>!Catalog.Cards.TryGetValue(a,out var card)||!card.reward))
               ||step==5&&phase!="Letter"||step>=3&&!Catalog.SupportsRoute(route))
                throw new InvalidDataException("存档格式异常或版本不兼容。");
            if(stamps<0||stamps>5||sold<0||sold>63||cafe<0||cafe>4||
                removed!=0&&(!expanded||step<2||!Catalog.Cards.ContainsKey(removed))||
                upgrade!=0&&(!deck.Contains(upgrade)||cafe!=2)||cafe==2&&upgrade==0||
                expanded&&(step>2&&!flowerDone||step==5&&(!mirrorDone||cafe==0)||cafe>0&&!mirrorDone))
                throw new InvalidDataException("站点或牌组记录异常。");
            var test=new List<int>(deck);
            if(removed!=0)test.Add(removed);
            foreach(int card in Catalog.StarterDeck)if(!test.Remove(card))throw new InvalidDataException("存档的牌组不完整。");
        }
    }
}
