using UnityEngine;
using static RainPost.Ink;
namespace RainPost {
    public sealed partial class NightPanel {
        ApartmentDelivery apartment;
        float lastApartmentTime;
        static readonly string[] DoorIcons={"umbrella","mail","star"};
        void DrawApartment(){
            if(apartment==null){
                apartment=new ApartmentDelivery(NightRoute.Seed(R,R.step));
                lastApartmentTime=game.now;
            }
            var a=apartment;
            if(Active)a.Tick(game.now-lastApartmentTime);
            lastApartmentTime=game.now;
            Sheet(76,137,838,681);
            Sheet(942,137,574,681);
            Brush(122,158,414,78,"无人公寓",53,Gold,Left);
            Txt(552,173,310,50,"投递进度   "+a.Correct+" / 4",23,Paper,Right,true);
            for(int i=0;i<12;i++){
                float x=122+i%3*253,y=255+(3-i/3)*131;
                bool live=Active&&a.Started&&!a.Finished;
                bool hot=live&&Hover(x,y,230,109);
                Color edge=a.LastMiss==i?Red:hot?Gold:Fade(Jade,.6f);
                Box(x,y,230,109,hot?Hex("364672"):Night,9);
                Border(x,y,230,109,edge,9,hot?3:1);
                int sign=a.Sign(i);
                Icon(DoorIcons[sign],x+29,y+33,43,sign==0?Red:sign==1?Jade:Gold);
                bool missing=a.Correct>=2&&(i+1)%2==0;
                Txt(x+82,y+19,127,70,missing?"—":ApartmentDelivery.Number(i).ToString(),30,Paper,Center,true);
                if(live&&Click(x,y,230,109))game.Sfx(a.Deliver(i)?"good":"miss");
            }
            Icon("clock",997,184,44,Gold);
            Txt(1051,170,409,67,"剩余   "+Mathf.CeilToInt(a.Seconds)+" 秒",31,a.Seconds<=10?Red:Paper,Left,true);
            Box(997,260,463,8,Muted,4);
            if(a.Seconds>0)Box(997,260,463*a.Seconds/45,8,Jade,4);
            if(!a.Started){
                Txt(991,310,481,76,"没有住户的楼，谁在等信？",27,Gold);
                Txt(1004,387,455,220,"根据楼层和门口标记，点击正确房间。\n\n每件送对获得 8 星邮币，送错扣 5 秒。全对额外获得 12 星邮币和 1 张查验券（上限 3 张）。",23,Paper,Left);
                if(Btn(1039,672,380,70,"开始投递","mail",1))a.Start();
            }else if(a.Finished){
                Txt(981,310,494,81,a.Correct==4?"四扇门都亮起了灯":"投递时间结束",30,Gold);
                Txt(982,402,495,170,$"送达 {a.Correct} 件    误投 {a.Wrong} 次\n\n星邮币 +{a.Reward}"+(a.Correct==4&&R.tickets<3?"    查验券 +1":""),23,Jade);
                if(Btn(1039,672,380,70,"领取并返回路线","check",1))game.Queue(()=>game.FinishApartment(a));
            }else{
                Txt(995,302,470,61,"第 "+(a.Correct+1)+" 件   /   收件人留言",25,Gold,Left,true);
                Txt(995,376,470,162,a.FloorClue+"\n\n"+a.DoorClue,25,Paper,Left);
                Line(996,575,1460,575,1,Muted);
                Txt(995,601,472,94,a.LastMiss>=0?"投递错误，扣除 5 秒":"从下往上数楼层，房号从左向右递增",20,a.LastMiss>=0?Red:Jade);
                Txt(995,712,472,44,"已获得 "+a.Reward+" 星邮币",21,Gold);
            }
        }
    }
}
