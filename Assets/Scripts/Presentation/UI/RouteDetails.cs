using UnityEngine;
using static RainPost.Ink;
using static RainPost.NightData;
namespace RainPost {
    public sealed partial class NightPanel {
        string NodeIcon(int floor,int col){
            var stop=NightRoute.Kind(R,floor,col);
            return Icons[(int)stop];
        }
        string NodeName(int floor,int col){
            var stop=NightRoute.Kind(R,floor,col);
            return Stops[(int)stop];
        }
        string StopHint(int floor,int col){
            Stop stop=NightRoute.Kind(R,floor,col);
            if(J.Rebalanced){
                if(J.PatrolFork&&floor==5&&stop==Stop.Elite)return $"首轮护盾 +{NightRoute.PatrolShield} · 胜利回血 {NightRoute.PatrolHeal} 并选遗物";
                if(floor==12&&stop==Stop.Elite)return "胜利获得回声邮戳 · 每战第二轮多抽一张";
                if(floor==18&&stop==Stop.Phone)return "终战前可先加购补给，再选一项免费服务";
                if(floor>=10&&stop==Stop.Battle)return "加强巡逻 · 对手生命 +6，攻击 +1";
            }
            switch(stop){
                case Stop.Booth:return "接听来电博取遗物，或花 10 星邮币购买情报";
                case Stop.Fog:return "推理地址得 45 星邮币，走错将遭遇伏击";
                case Stop.Library:return "限时记忆三封信，全对可获得遗物";
                case Stop.Mailbox:return "投递一张旧牌，换取一张强化奖励牌";
                case Stop.BlackMarket:return "支付 8 点生命换取一件遗物";
                case Stop.Warehouse:return "每轮四选二 · 65 星邮币和仓库铜钥";
                case Stop.Tower:return "第三响后强化 · 第六响额外攻击 18 点";
                case Stop.Apartment:return "45 秒内投递四件 · 全对奖励 44 星邮币和查验券";
                case Stop.Shop:return "购买补给、卡牌和遗物，或移除一张牌";
                case Stop.Phone:return "可休息、强化卡牌或查阅报纸，限选一项";
                case Stop.Gift:return "打开无人邮包，选择一份奖励";
                case Stop.Event:return "根据现场情况决定是否接受委托";
                case Stop.Game:return "限时投递小游戏 · 按成绩结算奖励";
                default:
                    return stop==Stop.Boss?"最终投递 · 备好补给再出发":stop==Stop.Elite?"高风险 · 首次获胜可选择遗物":"战胜对手获得星邮币和选牌机会";
            }
        }
        void RouteChoice(){
            int level=R.step;
            Box(1096,309,448,192,Fade(Night,.90f),12);
            Border(1096,309,448,192,Fade(Gold,.48f),12,1);
            Icon(NodeIcon(level,selected),1122,333,42,Gold);
            Txt(1182,321,348,62,NodeName(level,selected),29,Paper,Left,true);
            Txt(1117,380,408,50,StopHint(level,selected),18,Jade,Left);
            Line(1119,437,1520,437,1,Fade(Muted,.5f));
            if(level+1==J.Length)Txt(1118,448,404,38,"最终投递    /    胜利后签收",19,Gold,Left);
            else{
                int next=level+1;
                string names="";
                for(int i=0;i<NightRoute.Width(R,next);i++){
                    if(!NightRoute.Edge(R,next,selected,i))continue;
                    if(names.Length>0)names+="  /  ";
                    names+=NodeName(next,i);
                }
                Txt(1118,445,404,49,"下一层    "+names,names.Length>19?16:18,Gold,Left);
            }
        }
    }
}
