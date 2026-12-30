using UnityEngine;
using static RainPost.Ink;
using static RainPost.NightData;

namespace RainPost {
    public sealed partial class OverlayPanel {
        static readonly Color Ivory=Hex("f6f0df"),InkBlue=Hex("1e293e");
        static readonly Color[] Light={Hex("83c8f9"),Hex("f7ae78"),Hex("e58fa7")};
        static readonly string[] Categories={"全部","材料","专武","时装"};
        static readonly string[] Symbols={"package","book","sword","coat"};
        int hero,bagPage;
        int[] previewSuit={-1,-1,-1};
        CollectionData C=>game.Collection;
        static readonly string[] Stories={
            "第零号邮局的夜班邮递员。再模糊的邮戳，她也认得。",
            "在十字路口等你的快递员。比起按时送达，她更喜欢给收件人一点惊喜。",
            "雨幕剧场的主人。只要帷幕还没落下，她就能改写信封上的名字。"
        };
        static readonly string[] Traits={"每轮行动力 +1","转交黑信额外 +6 伤害","每轮开始获得 6 护盾"};
        static readonly string[] Places={"LocalArt/Rail","LocalArt/Shop","Art/Stage"};
        int category,selected,banner;
        bool details;
        DrawAward[] shown;
        float revealStart;

        void Sky(int h){
            Box(-2,-2,1604,904,Night);
            Photo("LocalArt/main_menu",0,0,1600,900,Fade(Color.white,.64f));
            Shade(0,180,1600,720,Fade(Light[h],.61f),true,true);
            Shade(0,0,1600,280,Fade(Black,.8f),false,true);
            for(int i=0;i<56;i++){
                float x=i*691%1597,y=120+i*i*71%768;
                Star(x,y,i%8==0?6:2,Fade(Paper,.39f+.27f*Mathf.Sin(Time.unscaledTime*1.6f+i)));
            }
        }
        void Header(string icon,string title){
            Icon(icon,55,41,37,Gold);
            Txt(112,29,545,60,title,28,Paper,Left,true);
            Icon("book",1023,44,30,Jade);
            Txt(1065,36,158,45,"书页  "+C.pages,21,Paper,Left);
            Icon("ticket",1240,44,30,Gold);
            Txt(1283,36,160,45,"邮票  "+C.stamps,21,Paper,Left);
            bool hot=Hover(1472,22,85,77);
            Box(1488,33,52,52,hot?Gold:Ivory,26);
            Icon("close",1499,44,30,InkBlue);
            Line(53,109,1545,109,1,Fade(Paper,.32f));
            if(Click(1472,22,85,77))game.Escape();
        }
        bool ActionButton(float x,float y,float w,string text,bool enabled=true,bool bright=true){
            bool hot=enabled&&Hover(x,y,w,64);
            Color bg=hot?Gold:bright?Ivory:InkBlue;
            Box(x,y+4,w,64,Fade(Black,.27f),32);
            Box(x,y,w,64,enabled?bg:Hex("414961"),32);
            Border(x+4,y+4,w-8,56,Fade(bright?InkBlue:Paper,.28f),28,1);
            Txt(x,y,w,64,text,22,!enabled?Muted:bright||hot?InkBlue:Paper,Center,true);
            if(!enabled||!Click(x,y,w,64))return false;
            game.Sfx("click");return true;
        }
        void Portrait(int h,float x,float y,float w,float height,int suit,float alpha=1){
            var art=pages.Variant(h,suit);
            float v=height/w*art.width/art.height;
            ImageUV(new Rect(x,y,w,height),art,new Rect(0,1-v,1,v),Fade(Color.white,alpha));
        }
        void Face(int h,float x,float y,float w,float height,int suit=-1){
            var art=suit<0?pages.Art(h):pages.Skin(suit);
            float u=.41f,v=u*height/w*art.width/art.height;
            ImageUV(new Rect(x,y,w,height),art,new Rect(.5f-u/2,.865f-v/2,u,v),Color.white);
        }
        void Characters(){
            int h=hero;
            Sky(h);
            Shade(0,0,1010,900,Fade(Black,.98f));
            for(int j=0;j<36;j++){
                float a=j*Mathf.PI/18+Time.unscaledTime*.025f;
                Star(1010+337*Mathf.Cos(a),484+337*Mathf.Sin(a),j%6==0?9:2,Fade(Gold,.56f));
            }
            if(h==0)pages.portraits.Menu.Draw(previewSuit[h],pages,644,116,730,1,preview:true);
            else Portrait(h,644,116+3*Mathf.Sin(Time.unscaledTime*1.4f),730,808,previewSuit[h]);
            Shade(0,754,1600,146,Fade(Night,.57f),true,true);
            Header("drama","同行伙伴");
            int level=C.levels[h],cost=CollectionRules.Cost(level);
            bool unlocked=game.Unlocked(h);
            Brush(94,146,360,125,Partners[h],91,Paper,Left);
            Txt(107,268,505,44,unlocked?$"等级   {level}  /  5":"通关剧情后永久加入",23,Gold,Left,true);
            for(int i=0;i<5;i++)Star(121+i*36,340,10,i<level?Gold:Fade(Paper,.26f));
            Line(107,379,604,379,1,Fade(Paper,.38f));
            Txt(107,392,500,78,Stories[h],21,Paper,Left);
            Icon("star",106,495,31,Light[h]);
            Txt(151,482,420,54,Skills[h],26,Light[h],Left,true);
            string skill=h==0?$"每轮可读清单与线索。每战免费查验 {CollectionRules.Checks(C)} 次。"+(level==1?"升至 2 级后，免费查验获得 2 护盾。":$"每次免费查验获得 {CollectionRules.Guard(C)} 护盾。"):
                h==1?$"转交黑信时额外造成 {CollectionRules.Damage(C)} 点伤害，并抽 1 张牌。":
                $"未知包裹揭晓后可改签，每战 {CollectionRules.Changes(C)} 次。"+(level==1?"升至 2 级后，改签获得 2 护盾。":$"改签获得 {CollectionRules.ChangeShield(C)} 护盾。");
            Txt(108,533,510,95,skill,21,Paper,Left);
            Icon("sword",107,648,30,Gold);
            Txt(151,638,490,51,Weapons[h]+(C.OwnsWeapon(h)?"   ·   已装备":"   ·   未获得"),24,Gold,Left,true);
            Txt(108,693,510,40,Traits[h],21,Paper,Left);
            if(ActionButton(100,780,244,level==5?"等级已满":"升级  ·  "+cost+" 书页",unlocked&&level<5&&C.pages>=cost))
                game.Queue(()=>game.Improve(h,false));
            int suit=previewSuit[h];
            bool owned=suit<0||C.OwnsSkin(suit),equipped=C.Equipped(h)==suit;
            if(ActionButton(367,780,234,equipped?"已装备":owned?"装备时装":"未获得",owned&&!equipped,false))
                game.Queue(()=>game.Dress(h,suit));
            Txt(106,735,540,36,suit<0?"初始服装":Outfits[suit],20,Gold,Left);
            int total=WardrobeSize(h)+1;
            for(int j=0;j<total;j++){
                int id=j==0?-1:h+3*(j-1);
                float x=1010-total*69+j*138;
                Box(x,787,133,54,Night,6);
                if(suit==id)Border(x,787,133,54,Gold,6,2);
                Txt(x,787,133,54,id<0?"原装":Outfits[id],19,suit==id?Gold:Paper);
                if(C.Equipped(h)==id)Line(x+14,847,x+119,847,3,Jade);
                if(Click(x,787,133,54)){previewSuit[h]=id;game.Sfx("select");}
            }
            for(int i=0;i<3;i++){
                float y=234+i*144;
                bool on=i==h;
                Box(1418,y,109,109,Fade(Light[i],on?.85f:.32f),9);
                Face(i,1422,y+4,101,101);
                Border(1416,y-2,113,113,on?Gold:Hover(1416,y,113,113)?Paper:Muted,10,on?4:1);
                if(on)Star(1402,y+54,9,Gold);
                if(!game.Unlocked(i)){Box(1497,y+79,31,31,Night,5);Icon("lock",1501,y+83,22,Gold);}
                if(Click(1416,y,113,113)){hero=i;game.Sfx("select");}
            }
        }

        static int Category(int id)=>id<2?1:id<5?2:3;
        static string NameOf(int id)=>id==0?"成长书页":id==1?"招募邮票":id<5?Weapons[id-2]:Outfits[id-5];
        int Count(int id)=>id==0?C.pages:id==1?C.stamps:(id<5?C.OwnsWeapon(id-2):C.OwnsSkin(id-5))?1:0;
        static Color Tone(int id)=>id<2?Hex("6d9dc3"):id<5?Hex("9974bc"):Hex("c88c51");
        void ItemArt(int id,float x,float y,float size){
            if(id>=5){Face((id-5)%3,x,y,size,size,id-5);return;}
            // All measurements below use a 100-unit square, shared by grid and reward cards.
            float u=size*.01f;
            void Stroke(float a,float b,float c,float d,float width,Color tint)=>
                Line(x+a*u,y+b*u,x+c*u,y+d*u,width*u,tint);
            void Disc(float a,float b,float r,Color tint)=>
                Box(x+(a-r)*u,y+(b-r)*u,r*2*u,r*2*u,tint,r*u);
            void Spark(float a,float b,float r,Color tint)=>Star(x+a*u,y+b*u,r*u,tint);
            void Plate(float a,float b,float w,float height,float angle,Color tint)=>
                ImageUV(new Rect(x+(a-w/2)*u,y+(b-height/2)*u,w*u,height*u),Texture2D.whiteTexture,new Rect(0,0,1,1),tint,angle);
            Color rim=Hex("c59159"),sun=Hex("fff3ba"),navy=Hex("253258");
            if(id==0){
                Plate(48,54,53,66,-18,navy);
                Plate(48,51,50,64,-18,Hex("dfbf91"));
                Plate(52,50,50,66,10,navy);
                Plate(52,50,47,63,10,Ivory);
                Plate(52,50,41,57,10,rim);
                Plate(52,50,39,55,10,Hex("ffedc5"));
                Plate(54,39,31,24,10,Hex("4973a4"));
                Spark(54,39,9,sun);
                Plate(51,59,27,1.8f,10,rim);
                Plate(48,64,22,1.8f,10,rim);
                Disc(67,71,10,Hex("953c45"));Disc(67,70,8,Hex("e76459"));Spark(67,70,5,sun);
            }else if(id==1){
                Plate(51,53,77,45,-24,navy);
                Plate(50,50,77,44,-24,Gold);
                Plate(50,50,72,39,-24,rim);
                Plate(50,50,69,36,-24,Hex("ffda8f"));
                Plate(42,54,47,32,-24,Hex("734c80"));
                Icon("mail",x+31*u,y+43*u,22*u,sun);
                for(int i=0;i<7;i++)Disc(59+i*2,29+i*4.5f,1.15f,navy);
                Spark(74,39,7,navy);
            }else if(id==2){
                Stroke(52,50,85,83,15,navy);Stroke(51,49,84,82,10,rim);
                Stroke(56,55,80,79,6,Hex("603a57"));Stroke(57,54,63,60,11,Gold);
                Disc(40,40,30,navy);Disc(40,39,28,rim);Disc(40,38,26,Gold);
                Disc(40,38,23,Hex("274279"));Disc(40,38,20,Hex("508ab2"));
                Disc(38,38,14,sun);Disc(44,33,14,Hex("508ab2"));
                Spark(49,34,7,Paper);Spark(20,19,8,Paper);
            }else if(id==3){
                Stroke(14,84,59,42,5,Hex("ef613a"));
                Stroke(18,78,55,43,2,sun);
                Stroke(30,70,70,30,22,navy);
                Stroke(32,68,72,28,18,rim);
                Stroke(37,63,72,28,14,Hex("ff7133"));
                Stroke(34,66,40,60,23,Gold);
                Stroke(43,57,47,53,18,navy);
                Stroke(54,46,70,30,4,sun);
                Disc(74,26,11,Hex("fe903b"));Disc(74,26,7,sun);Spark(74,26,20,Paper);
                Spark(37,26,7,Gold);Spark(74,60,5,Paper);
            }else{
                Disc(50,50,37,navy);Disc(50,50,35,rim);Disc(50,50,33,Hex("74364e"));
                Icon("drama",x+18*u,y+18*u,64*u,sun);
                Spark(22,24,8,Gold);Spark(77,71,7,Gold);
            }
        }
        void Bag(){
            Sky(0);
            Shade(0,0,1600,900,Fade(Black,.86f));
            Header("package","背包    /    "+Categories[category]);
            for(int i=0;i<4;i++){
                float y=180+117*i;
                bool on=i==category;
                if(on||Hover(34,y,111,100))Box(34,y,111,100,on?Ivory:Panel,10);
                Icon(Symbols[i],68,y+13,43,on?InkBlue:Paper);
                Txt(34,y+56,111,39,Categories[i],18,on?InkBlue:Paper);
                if(Click(34,y,111,100)){category=i;bagPage=0;selected=i<2?0:i==2?2:5;game.Sfx("select");}
            }
            int n=0;
            for(int id=0;id<5+Outfits.Length;id++){
                if(category!=0&&Category(id)!=category)continue;
                int index=n++-bagPage*8;
                if(index<0||index>=8)continue;
                float x=201+index%4*199,y=179+index/4*245;
                bool on=selected==id,hot=Hover(x,y,177,217);
                Box(x,y,177,217,InkBlue,9);
                Shade(x,y,177,175,Fade(Tone(id),.94f),true,true);
                ItemArt(id,x+24,y+15,129);
                Box(x,y+174,177,43,Ivory,3);
                Txt(x,y+174,177,43,NameOf(id),20,InkBlue,Center,true);
                if(Count(id)==0&&id>=2){
                    Box(x,y,177,174,Fade(Black,.48f),6);Icon("lock",x+137,y+10,26,Paper);
                }
                Txt(x+10,y+135,157,37,"× "+Count(id),19,Paper,Right,true);
                if(on||hot)Border(x-4,y-4,185,225,on?Gold:Paper,11,on?4:2);
                if(Click(x,y,177,217)){selected=id;game.Sfx("select");}
            }
            if(n>8&&ActionButton(460,706,235,bagPage==0?"下一页":"上一页",true,false)){
                bagPage=1-bagPage;selected=(category==3?5:0)+8*bagPage;
            }
            int k=selected,h=k<2?0:(k-2)%3;
            Box(1032,176,493,580,Ivory,8);
            Box(1032,176,493,291,InkBlue,7);
            Shade(1032,176,493,291,Fade(Tone(k),.92f),false,true);
            Txt(1067,203,420,65,NameOf(k),33,Paper,Left,true);
            Txt(1068,272,200,40,Categories[Category(k)],22,Paper,Left);
            Txt(1068,386,190,42,"持有   "+Count(k),22,Paper,Left);
            ItemArt(k,1288,247,205);
            string info=k==0?"用于提升伙伴等级，强化同行技能。每完成一层获得 1 页，通关额外获得 5 页。":
                k==1?"在星夜邮递中使用，每抽消耗 1 张。每通过两层获得 1 张，通关额外获得 3 张。":
                k<5?Partners[h]+"的专属武器。获得后自动装备，同行时"+Traits[h]+"。":
                Partners[h]+"的专属时装。可在角色页切换。";
            Txt(1068,478,420,147,info,22,InkBlue,Left);
            Line(1068,642,1489,642,1,Fade(InkBlue,.27f));
            Txt(1068,651,410,88,k<2?"胜负结算时带回邮局，放弃新局不结算。":"通过星夜邮递获得，重复时转为 10 书页。",19,InkBlue,Left);
            bool draw=k==1||k>=2&&Count(k)==0;
            if(ActionButton(1118,788,325,draw?"前往抽卡":"查看角色")){
                hero=h;game.Open(draw?Modal.Draw:Modal.Characters);
                if(!draw&&k>=5)previewSuit[h]=k-5;
            }
        }

        void Recruit(){
            var results=game.DrawResults;
            if(results!=shown){
                shown=results;
                skippedFlight=false;
                revealStart=DeliveryTime;
                rewardIndex=-1;
                lead=0;
                for(int i=1;i<results.Length;i++)
                    if(results[i].item>results[lead].item)lead=i;
            }
            if(game.PresentingDraw){
                if(Delivery(results))return;
            }
            Sky(banner);
            Header("star","星夜邮递");
            bool enabled=Active;
            if(details)Active=false;
            if(results.Length==0){
                int h=banner;
                Photo(Places[h],209,158,1318,536,Color.white);
                Box(209,158,1318,536,Fade(Night,.24f));
                Shade(209,158,914,536,Fade(Night,.99f));
                Shade(209,158,742,536,Fade(Night,.85f));
                for(int i=0;i<3;i++){
                    float y=158+185*i;
                    Box(55,y,122,161,Fade(Light[i],.4f),5);
                    Face(i,55,y+12,122,110);
                    Txt(55,y+118,122,42,Partners[i],20,Paper);
                    Border(55,y,122,161,i==h?Gold:Hover(55,y,122,161)?Paper:Muted,6,i==h?4:1);
                    if(i==h)Star(188,y+80,9,Gold);
                    if(Click(55,y,122,161)){banner=i;game.Sfx("select");}
                }
                for(int i=0;i<42;i++){
                    float x=762+i*397%732,y=179+i*101%480;
                    Star(x,y,i%4==0?7:3,Fade(Paper,.6f+.35f*Mathf.Sin(i+Time.unscaledTime)));
                }
                Portrait(h,695,165,808,529,h);
                Shade(209,548,1318,146,Fade(Black,.82f),true,true);
                Border(209,158,1318,536,Fade(Ivory,.72f),5,2);
                Txt(282,220,440,41,"常 驻 招 募      /      时 装 预 览",21,Gold,Left,true);
                Brush(264,260,562,152,Outfits[h],108,Paper,Left);
                Line(287,428,680,428,1,Gold);Star(688,428,7,Gold);
                Txt(286,456,540,58,Partners[h]+"   ·   专武「"+Weapons[h]+"」",28,Paper,Left,true);
                Txt(286,514,540,53,Traits[h],24,Light[h],Left);
                Txt(286,606,640,53,"仅招募当前角色的专武与时装，切换角色共用保底。",18,Paper,Left);
            }else{
                if(ActionButton(651,137,298,"返回奖池",true,false))game.Open(Modal.Draw);
                for(int i=0;i<results.Length;i++){
                    int id=results[i].item;
                    float x=results.Length==1?680:164+i%5*258,y=results.Length==1?319:230+i/5*228;
                    Box(x,y,240,211,InkBlue,7);
                    Shade(x,y,240,211,Fade(Rarity(id),.67f),true,true);
                    Border(x,y,240,211,Rarity(id),7,id==0?1:3);
                    Star(x+21,y+21,id==0?4:8,Rarity(id));
                    ItemArt(id,x+64,y+8,112);
                    Txt(x,y+121,240,40,NameOf(id),22,Paper,Center,true);
                    Txt(x,y+162,240,35,id==0?"× 3":results[i].duplicate?"重复  ·  转为 10 书页":Categories[Category(id)]+"  ·  已获得",18,Gold);
                }
            }
            Active=enabled;
            if(details){
                Box(191,150,1355,553,Fade(Black,.97f),8);
                Brush(270,196,1187,84,"招募详情",54,Gold);
                Txt(363,290,1060,273,"每抽消耗 1 张招募邮票，单抽和十连共用保底进度。\n\n成长书页 ×3     80%          专武     12%          时装     8%\n\n连续 9 抽均为书页，第 10 抽必出专武或时装，概率分别为 60% 和 40%。\n仅出当前角色专武或等概率时装。重复专武或时装转为 10 书页。\n抽取物品不会提前解锁角色。",22,Paper,Left);
                if(ActionButton(703,586,292,"收起详情"))details=false;
            }
            Shade(0,715,1600,185,Fade(Night,.8f),true,true);
            if(ActionButton(53,777,213,"招募详情",!details,false))details=true;
            Txt(295,759,545,42,"最多再抽 "+(10-C.pity)+" 次获得专武或时装",22,Gold,Left,true);
            Txt(295,803,545,39,"成长书页 80%    /    专武 12%    /    时装 8%",18,Paper,Left);
            if(ActionButton(893,775,304,"单抽    /    1 邮票",!details&&C.stamps>=1))game.Queue(()=>game.Draw(1,banner));
            if(ActionButton(1223,775,304,"十连    /    10 邮票",!details&&C.stamps>=10))game.Queue(()=>game.Draw(10,banner));
        }
    }
}
