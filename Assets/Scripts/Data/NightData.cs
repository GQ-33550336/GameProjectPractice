using System;
using System.Collections.Generic;
using System.Linq;

namespace RainPost {
    public enum RunMode { Legacy, Story, Challenge }
    public enum Stop { Battle, Elite, Friend, Game, Shop, Phone, Gift, Event, Boss, Apartment, Warehouse, Tower, Booth, Fog, Library, Mailbox, BlackMarket }
    // One entry per floor. Each column binds its icon and its combat encounter together.
    public static class StoryRoute {
        public const int XiaMi=0, Inspector=1, MiSheng=2, Bin=3, Plane=4, Mirror=9;
        static readonly (Stop stop,int enemy)[][] Floors={
            new[]{(Stop.Battle,Bin)},
            new[]{(Stop.Friend,XiaMi)},
            new[]{(Stop.Game,0),(Stop.Gift,0)},
            new[]{(Stop.Shop,0)},
            new[]{(Stop.Elite,Inspector)},
            new[]{(Stop.Game,0),(Stop.Elite,Mirror)},
            new[]{(Stop.Phone,0)},
            new[]{(Stop.Boss,MiSheng)}
        };
        public static int Length=>Floors.Length;
        public static int Width(int floor)=>Floors[floor].Length;
        public static (Stop stop,int enemy) Node(int floor,int column)=>Floors[floor][column];
    }
    [Serializable]
    public class Journey {
        public const int Floors=16, ChallengeFloors=17, ExtendedFloors=20;
        public int mapRevision,letters;
        public const int Postmaster=12;
        public bool LostRoute=>Planned&&mapRevision>=4;
        public bool Rebalanced=>Planned&&mapRevision>=5;
        public bool Sealed=>LostRoute&&letters==31;
        public int LetterCount {get{int n=0;for(int i=0;i<5;i++)if(HasLetter(i))n++;return n;}}
        public bool HasLetter(int i)=>(letters&(1<<i))!=0;
        public const int LatestMapRevision=7;
        public bool PatrolFork=>Planned&&mapRevision>=7;
        public bool Branching=>Planned&&mapRevision>=6;
        public bool Planned=>Extended&&mapRevision>=1&&mapRevision<=LatestMapRevision;
        public bool HasDetours=>Planned&&mapRevision>=2;
        public bool Extended=>mode==RunMode.Challenge&&path?.Length==ExtendedFloors;
        public RunMode mode;
        [NonSerialized] public CollectionData collection;
        public int Length=>mode==RunMode.Story?StoryRoute.Length:path.Length;
        public int money=30,max=50,team=1,partner,enemy,revisionShop,sold,bonus,earned,variant;
        public int ownedAtRestock;
        public Stop stop;
        public bool latePatrol,mirrorStamp,warehouseKey,flowerCharm,herbsSold,oldLetter,newspaper;
        // Positions distinguish copies of the same card in the permanent deck.
        public List<int> upgraded=new List<int>();
        public int[] path=new int[Floors];
        public List<int> items=new List<int>(), charms=new List<int>();
        public Journey Copy(){
            var j=(Journey)MemberwiseClone();
            j.path=(int[])path.Clone();
            j.upgraded=new List<int>(upgraded);
            j.items=new List<int>(items);
            j.charms=new List<int>(charms);
            return j;
        }
        public bool Valid()=>Enum.IsDefined(typeof(RunMode),mode) && money>=0 && max>=50 && team>=1 && team<=7 && partner>=0 && partner<3 &&
            (team&(1<<partner))!=0 && enemy>=0 && letters>=0&&letters<=31&&(letters==0||LostRoute)&&enemy<=(Sealed&&stop==Stop.Boss?Postmaster:Extended?11:StoryRoute.Mirror) && (path?.Length==Floors || mode==RunMode.Challenge && (path?.Length==ChallengeFloors||path?.Length==ExtendedFloors)) &&
            path.All(x=>x>=0&&x<5) && items!=null && items.Count<=3 && items.All(x=>x>=0&&x<8) &&
            charms!=null && charms.All(x=>x>=8&&x<15) && Enum.IsDefined(typeof(Stop),stop);
    }
    public static class NightData {
        public static readonly string[] Partners={"白栞","夏弥","弥生"};
        public static readonly string[] Skills={"洞察邮戳","恶作剧快递","命运改签"};
        public static readonly string[] Weapons={"月光放大镜","晴空信号弹","终幕假面"};
        public static readonly string[] Outfits={"月下归信","晴雨之间","剧场余晖","雨夜邮差","街角店员","雨夜咖啡馆","冬日来信","圣诞惊喜","圣夜舞曲","午夜分拣员"};
        public static readonly string[] Costumes={"gala","rider","rehearsal","rain","clerk","cafe","xmas","xmas","xmas","sort"};
        public static int WardrobeSize(int who)=>(Outfits.Length-1-who)/3+1;
        public static readonly string[] Names={"温热罐装咖啡","应急雨衣","能量汽水","特制放大镜","加急邮票","修正液","晴天玻璃瓶","备用急救箱",
            "停摆的怀表","幸运邮戳","防水邮包","旧式收音机","星光吊坠","黑猫挂件","泛黄的车票"};
        public static readonly string[] Effects={"恢复 10 生命","获得 15 护盾","行动力 +2","公开首件未知包裹","抽取 2 张牌","本战移除手中首张异常牌","造成 18 点伤害","恢复 20 生命",
            "首轮行动力 +1","胜利额外获得 5 星邮币","开战护盾 +8","每轮首次受伤减少 2","胜利恢复 3 生命","商品价格八五折","休息额外恢复 10 生命"};
        public static readonly string[] Art={"sunny","umbrella","star","glass","post","letter","rain","box","station","postbox","coat","van","star","city","ticket"};
        public static readonly int[] Prices={25,25,35,20,30,20,40,45,75,65,70,90,85,80,60};
        public static readonly string[] Stops={"普通战斗","精英战斗","伙伴挑战","小游戏","深夜花店","雨夜咖啡馆","奖励关","随机事件","最终首领","无人公寓","遗失物仓库","午夜钟楼","废弃电话亭","迷雾十字路口","沉没的图书馆","废旧邮筒","黑市邮局"};
        public static readonly string[] Icons={"sword","broken","heart","truck","route_flower","route_cup","route_gift","route_question","route_crown","route_apartment","route_warehouse","clock","telephone","route_junction","book","route_postbox","route_scales"};
        // The route reveals encounter categories only.
        public static readonly int[] ChallengeLegend={
            (int)Stop.Battle,(int)Stop.Elite,(int)Stop.Warehouse,(int)Stop.Tower,
            (int)Stop.Shop,(int)Stop.Phone,(int)Stop.Gift,(int)Stop.Game,(int)Stop.Event,(int)Stop.Apartment,
            (int)Stop.Booth,(int)Stop.Fog,(int)Stop.Library,(int)Stop.Mailbox,(int)Stop.BlackMarket,(int)Stop.Boss
        };
        static readonly int[] PreviousLegend=ChallengeLegend.Where(i=>i<(int)Stop.Booth).ToArray();
        static readonly int[] ShortLegend=PreviousLegend.Where(i=>i<(int)Stop.Apartment).ToArray();
        public static int[] MapLegend(Journey j)=>j.HasDetours?ChallengeLegend:j.Extended?PreviousLegend:ShortLegend;

        public static string LegendIcon(int entry)=>Icons[entry];
        public static string LegendTitle(int entry)=>Stops[entry];
        public static IEnumerable<CardData> Mail(){
            string[] names={"淋湿的信件","错误地址","破损包裹","催收通知","墨水污染","无法寄出的信","厄运明信片","欠费通知单","午夜诅咒","沉重的包裹"};
            string[] effects={"打出后消耗","无法打出","留手受 3 伤害，打出消耗","留手失去 4 盾，打出消耗","抽到失去 1 行动力，每轮一次","无法打出","抽到失去 2 生命","抽到失去 3 星邮币，每战一次","留手失去 4 生命","本轮首次攻击伤害 -3"};
            for(int i=0;i<10;i++)yield return new CardData{id=16+i,title=names[i],description=effects[i],
                cost=i==0||i==2||i==3?1:0,exhaust=true,effects=new[]{new EffectData{kind="Clear"}}};
        }
        public static IEnumerable<EnemyData> Monsters(){
            EnemyData Make(string title,int hp,int a,int b,int shield,int c,int threshold=0)=>
                new EnemyData{title=title,hp=hp,turns=new[]{new Intent{attack=a},new Intent{attack=b,guard=shield},new Intent{attack=c}},
                manifests=new[]{0,1,2,3,4,5},threshold=threshold,extraAttack=5,secondPhase=new[]{5,3,0}};
            yield return Make("暴走垃圾桶",32,5,5,7,8);
            yield return Make("血色纸飞机",26,8,8,0,10);
            yield return Make("迷途信使",35,5,6,2,8);
            yield return Make("禁忌之书",60,8,9,5,11);
            yield return Make("无头骑士",75,8,3,8,18);
            yield return Make("雨幕处刑者",120,10,8,10,15,60);
            yield return Make("倒影街区",48,6,6,0,6);
            yield return Make("仓库管理员",56,7,8,5,10);
            yield return Make("守钟人",62,6,7,4,8);
            yield return Make("零号局长",144,10,8,5,12,72);
        }
    }
}
