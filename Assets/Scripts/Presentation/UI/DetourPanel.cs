using UnityEngine;
using static RainPost.Ink;
using static RainPost.NightData;
namespace RainPost {
    public sealed partial class NightPanel {
        ArchiveQuiz archive;
        float lastArchive;
        void DrawDetour(){
            Sheet(590,143,930,674);
            Shade(0,425,590,475,Fade(Black,.97f),true,true);
            Brush(55,J.LostRoute?475:680,515,78,Stops[(int)J.stop],51,Gold,Left);
            if(J.LostRoute){
                int i=LostLetters.Index(J.stop);
                bool owned=J.HasLetter(i);
                Sheet(47,641,505,211);
                Txt(62,650,475,36,$"遗失信件  {J.LetterCount}/5    ·    {LostLetters.Titles[i]}",22,Gold,Center,true);
                Txt(64,688,471,36,LostLetters.Effects[i],20,Red);
                Txt(62,727,475,35,LostLetters.Missed(R)?"本局已错过信件，收下仍可换取星邮币":"集齐五封更换最终首领，收取后本局持续生效",18,Muted);
                if(Btn(91,772,415,53,owned?"已收下":"收下信件    /    +12 星邮币","mail",1,!owned,20))
                    game.Queue(game.KeepLetter);
            }
            if(J.stop==Stop.Mailbox){
                Txt(68,J.LostRoute?545:762,490,91,"投进一张旧牌，\n邮筒会寄回一张强化牌。",23,Paper,Left);
                MailExchange(Detours.Exchange(R));return;
            }
            string line=J.stop==Stop.Booth?"「别挂断。你身后的邮袋，\n还有一件东西没签收。」":
                J.stop==Stop.Fog?"雾吞没了路牌。\n只有一盏灯还在等你。":
                J.stop==Stop.Library?"水位还在上涨。\n趁字迹消失前记住收件人。":"「这里的邮资，\n得用心跳来付。」";
            Txt(68,J.LostRoute?545:762,490,91,line,23,Paper,Left);
            if(J.stop==Stop.Library){ReadArchive();return;}
            if(J.stop==Stop.Booth){
                Txt(630,207,852,65,"听筒里传来自己的声音",34,Paper,Center,true);
                Txt(627,288,854,58,"循声寻找有一半概率遭遇伏击，另一半获得"+(Detours.Relics(R).Length>0?"遗物":"奖励牌"),22,Gold);
                if(Btn(682,393,746,76,"相信来电，前去寻找","telephone"))Visit(0);
                bool buy=J.money>=10&&!J.newspaper;
                if(Btn(682,497,746,76,J.newspaper?"已有情报":J.money<10?"购买情报需 10 星邮币":"支付 10 星邮币    /    下场战斗首轮额外查验一件","mail",0,buy,21))Visit(1);
            }else if(J.stop==Stop.Fog){
                Txt(629,193,852,58,"对照残缺的地址，选择一条路",32,Paper,Center,true);
                Txt(629,259,852,57,Detours.Clue(R),28,Gold);
                Txt(629,314,852,47,"送达获得 45 星邮币    /    走错遭遇伏击",21,Jade);
                for(int i=0;i<3;i++){
                    bool off=J.sold!=0&&i==Detours.Excluded(R);
                    if(Btn(685,378+87*i,740,67,(off?"已排除     ":new[]{"左转     ","直行     ","右转     "}[i])+Detours.Address(R,i),"",0,!off))Visit(i);
                }
                if(Btn(663,697,392,60,J.sold!=0?"已排除一条路":R.tickets==0?"没有查验券":"用 1 张查验券排除错误路线","ticket",0,J.sold==0&&R.tickets>0,20))Visit(3);
            }else{
                var pool=Detours.Relics(R);
                Txt(629,195,852,62,"以 8 点生命交换一件遗物",32,Gold,Center,true);
                Txt(629,263,852,45,pool.Length==0?"所有遗物均已拥有":R.hp<=8?"生命不足，交易至少需保留 1 点生命":"交易后剩余 "+(R.hp-8)+" 点生命    /    限选一件",22,Paper);
                for(int i=0;i<pool.Length;i++){
                    int id=pool[i],y=344+i*106;
                    StockArt.Draw(id,647,y-7);
                    Txt(756,y,483,39,Names[id],25,Paper,Left,true);
                    Txt(756,y+40,483,38,Effects[id],21,Jade,Left);
                    if(Btn(1256,y+9,195,62,"支付 8","heart",0,R.hp>8))Visit(i);
                }
            }
            if(Btn(1092,697,352,60,J.stop==Stop.Booth?"挂断电话":J.stop==Stop.Fog?"绕开浓雾":"离开邮局","back"))Visit(-1);
        }
        void MailExchange(int card){
            Txt(625,178,526,54,"选择一张旧牌",29,Paper,Center,true);
            Line(1164,185,1164,638,1,Fade(Gold,.44f));
            PostalCard(card,new Vector2(1339,316),148,0,true,false);
            Txt(1181,454,312,42,Combat.Name(card)+"＋",24,Gold,Center,true);
            Txt(1181,496,312,90,Combat.Desc(card),19,Paper);
            Txt(1181,586,312,64,Combat.Bonus(card),19,Jade);
            for(int i=0;i<10;i++){
                int k=removePage*10+i;
                if(k>=R.deck.Count)break;
                bool plus=J.upgraded.Contains(k);
                if(Btn(629+i%2*264,263+i/2*78,249,60,Combat.Name(R.deck[k])+(plus?"＋":""),"",k==removeSlot?1:0,!plus||R.deck[k]!=card,21))removeSlot=k;
            }
            if(Btn(642,687,118,57,"上页","",0,removePage>0)){removePage--;removeSlot=-1;}
            if(Btn(770,687,118,57,"下页","",0,(removePage+1)*10<R.deck.Count)){removePage++;removeSlot=-1;}
            if(Btn(944,687,170,57,"离开","back"))Visit(-1);
            if(Btn(1138,687,318,57,"确认换牌","mail",1,removeSlot>=0))Visit(removeSlot);
        }
        void ReadArchive(){
            if(archive==null){archive=new ArchiveQuiz(NightRoute.Seed(R,R.step));lastArchive=game.now;}
            var a=archive;
            if(Active)a.Tick(game.now-lastArchive);
            lastArchive=game.now;
            if(!a.Started||a.Finished){
                Txt(632,219,846,64,a.Finished?"归档完成    "+a.Score+" / 3":"抢救三封信",34,Gold,Center,true);
                string prize=Detours.Relics(R).Length>0?"遗物":"奖励牌";
                int relic=Detours.RelicPrize(R);
                string reward=a.Score==3&&relic>=0?Names[relic]+"  ·  "+Effects[relic]:Combat.Name(Detours.Exchange(R));
                string result="星邮币 +"+10*a.Score+(a.Score>=2?"\n获得 "+reward:"");
                Txt(646,340,818,190,a.Finished?result:"用 12 秒记住三封信对应的收件人和地址。\n信件随后会打乱顺序，请逐一匹配。\n\n每封正确 +10 星邮币，两封另得奖励牌，全对另得"+prize+"。",23,Paper);
                if(Btn(836,622,438,75,a.Finished?"领取并返回路线":"开始记忆","book",1)){
                    if(a.Finished)game.Queue(()=>game.FileLetters(a));else a.Start();
                }
                return;
            }
            bool reading=a.Seconds>0;
            Txt(630,208,850,63,reading?"记住信件    /    "+Mathf.CeilToInt(a.Seconds)+" 秒":"第 "+(a.Round+1)+" 封    /    "+a.Letter(a.Target),31,Gold,Center,true);
            for(int i=0;i<3;i++){
                int y=325+i*109;
                if(reading){
                    Box(664,y,780,84,Night,9);
                    Txt(675,y,281,84,a.Letter(i),24,Jade);
                    Txt(969,y,457,84,a.Recipient(i),24,Paper);
                }else if(Btn(703,y,704,79,a.Recipient(i),"mail")){a.Match(i);break;}
            }
            if(reading&&Btn(874,693,362,59,"记好了，开始投递","arrow"))a.Tick(12);
        }
    }
}