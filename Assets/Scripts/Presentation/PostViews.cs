using static RainPost.DisplayText;
using UnityEngine;
using static RainPost.Ink;
namespace RainPost {
 public sealed class PostViews {
    bool IllustratedStop=>game.view==View.Station&&game.run?.trip!=null&&
        game.run.trip.stop>=Stop.Booth&&game.run.trip.stop<=Stop.BlackMarket;
    internal GameManager Game => game;
    internal PagePresenter Actions { get; }
    readonly GameManager game;
    readonly Texture2D[] cast=new Texture2D[3];
    static readonly string[] Names={"baikan","xiami","yayoi"};
    internal Texture2D Variant(int who,int id,string pose="standard"){
        string name=Names[who],style=id<0?"original":NightData.Costumes[id];
        string root="CharacterVariants/"+name+"/"+name+"_"+style+"_";
        return Tex(root+pose)??(pose=="expr_relieved"?Tex(root+"expr_gentle"):null)??Tex(root+"standard")??(cast[who]=Tex("PortraitFallback/"+NightData.Partners[who]));
    }
    internal Texture2D Skin(int id)=>Variant(id%3,id);
    internal Texture2D Art(int who,string pose="standard")=>Variant(who,game.Collection.Equipped(who),pose);
    internal readonly PortraitDirector portraits;
    public PostViews(GameManager game){
        this.game=game;
        Actions=new PagePresenter(game);
        portraits=new PortraitDirector(game);

    }
    internal Texture2D EnemyArt(int enemy) => enemy==StoryRoute.Mirror?Art(game.run.trip.partner):enemy>=3?Tex("NightRun/E"+enemy+(enemy==Journey.Postmaster&&game.fight?.Phase==true?"Phase":"")):enemy==1 ? Tex("Inspector") : Art(enemy==0?1:2);
    public void Actor(int who,float x,float y,float w,float fraction=1,float alpha=1){
        if(who<0||who>=cast.Length)return;
        if(who==0&&fraction==1){
            portraits.Menu.Draw(game.Collection.Equipped(0),this,x,y,w,alpha);
            return;
        }
        var art=Art(who);
        if(!art)return;
        var rect=new Rect(x,y,w,w*art.height/art.width*fraction);
        if(art==cast[who]){
            // Only the original has the facial landmarks used by PortraitPose.
            portraits.Draw(who,art,rect,0,Color.clear,alpha,fraction,game.Collection.Equipped(who)<0);
            return;
        }
        rect.y+=4*Mathf.Sin(Time.unscaledTime*1.8f);
        ImageUV(rect,art,new Rect(0,1-fraction,1,fraction),Fade(Color.white,alpha));
    }
    public void Background(){

        bool illustrated=IllustratedStop;
        bool main=game.view==View.Home && game.Practice==null || game.view==View.Intro;
        bool map=game.view==View.Map;
        bool fight=game.view==View.Fight&&game.fight!=null;
        bool hoist=game.Practice is HoistGame || game.side is HoistGame || game.view==View.SideRules && game.run.route=="Hoist";
        if(illustrated){
            Photo("LocalArt/Detours/"+game.run.trip.stop,0,0,1600,900,Color.white);
        }else if(hoist){
            Scenery(8,false);
        }else if(game.Practice!=null || game.side is DepotGame || game.view==View.SideRules && game.run.route=="Depot"){
            Scenery(6,true);
        }else if(game.view==View.Side || game.view==View.SideRules){
            Scenery(game.run.route=="Sort"?14:2,true);
        }else if(game.run?.trip!=null&&(fight||game.view==View.Station||game.view==View.Letter)){
            Scenery(game.view==View.Letter?(game.run.HiddenEnding?10:0):StoryManager.Location(game.run),true);
        }else{
            string scene=main?"Shop":game.view==View.Event?"Bus":game.view==View.Letter?"Stage":
                fight?(game.fight.Enemy==0?"Shop":game.fight.Enemy==1?"Rail":"Stage"):
                map&&game.run.step>=3?"Rail":"City";
            var local=Tex("LocalArt/"+scene);
            if(scene=="Shop"&&local)
                ImageUV(new Rect(0,0,1600,900),local,new Rect(0,.134f,1,.844f),Color.white);
            else Photo((local?"LocalArt/":"Art/")+scene,0,0,1600,900,Color.white);
            Photo("LocalArt/main_menu",0,0,1600,900,Fade(Color.white,map?.69f:main?.15f:.31f));
        }
        Box(0,0,1600,900,Fade(Night,illustrated?.09f:hoist?.08f:main?.08f:map?.15f:fight?.29f:.51f));
        Shade(0,0,1600,230,Fade(Black,.86f),false,true);
        if(main)Shade(0,0,970,900,Fade(Black,game.view==View.Home?.65f:1f));
        if(main||map){
            for(int i=0;i<44;i++){
                float x=Mathf.Repeat(i*611.72f+85,1590),y=Mathf.Repeat(i*i*277.12f+46,690);
                Star(x,y,i%6==0?7:2,Fade(i%2==0?Gold:Paper,.52f+.35f*Mathf.Sin(game.now+i)));
            }
        }
        if(game.view==View.Home||game.view==View.Intro||game.view==View.Event||game.view==View.Map||game.view==View.SideRules||game.view==View.History){
            for(int i=0;i<185;i++){
                float f=Mathf.Repeat(i*.46171f,1);
                float y=Mathf.Repeat(i*137.7f+game.now*(325+f*534),1000)-50;
                float x=Mathf.Repeat(i*217.5f-y*.143f,1640)-15;
                float len=5+f*18;
                Line(x,y,x-len*.143f,y+len,.6f+f,Fade(Hex("a7e5f5"),.04f+.14f*f));
            }
        }
        Shade(0,520,1600,380,Fade(Black,.78f),true,true);
        if(game.view==View.Home && game.Practice==null)Actor(0,678,104,887);
    }

    public void Heading(string main,string sub){
        Brush(80,48,1100,91,main,66,Paper,Left);
        Txt(87,142,1300,45,sub,23,Muted,Left);
    }
    public void RunBar(){
        Shade(0,0,1320,96,Fade(Black,.78f));
        Icon("heart",73,39,26,Red);Txt(112,24,120,56,game.run.hp+" / "+(game.run.trip?.max??50),21,Paper,Left,true);
        Icon("ticket",257,39,26,Gold);Txt(294,24,168,56,"查验券  "+game.run.tickets+" / 3",20,Paper,Left);
        Txt(490,24,210,56,game.run.trip==null?"道具  ·  "+Catalog.Relics[game.run.relic].title:"星邮币   "+game.run.trip.money,20,Muted,Left);
        string bonus=game.run.draw>0?"首轮抽牌 +1":game.run.ap>0?"首轮行动力 +1":game.run.shield>0?"首轮护盾 +5":"";
        Txt(688,24,210,56,bonus,19,Jade,Left);
        Txt(916,24,300,56,"已投递  "+game.run.Progress+" / "+(game.run.trip?.Length??game.run.Total),20,Paper);
        Txt(1150,24,148,56,"牌组  "+game.run.deck.Count,19,Paper,Right);
        if(Shortcut(1405,14,"book","B",KeyCode.B))game.Open(Modal.Deck);
    }

 }
}
