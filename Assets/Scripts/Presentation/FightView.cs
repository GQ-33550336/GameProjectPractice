using UnityEngine;
using static RainPost.Ink;
namespace RainPost {
 public sealed partial class FightView {
    readonly GameManager game;
    readonly PostViews pages;
    BattlePresenter battle => game.battle;
    static readonly string[] packageArt={"box","envelope","sunny","umbrella","star"};
    public FightView(GameManager game, PostViews pages) { this.game=game; this.pages=pages;
        game.UI.ScreenChanged+=ResetDisplay;
        battle.CardPlayed+=LaunchCard;
        battle.EnemyHit+=reaction.Queue;
    }
    // Resolve a single slot against the resting fan, before lifting any card.
    // Draw right over left, so the rightmost hit wins even on a shared edge.
    static void Slot(int i,int count,out Vector2 center,out float angle){
        float half=(count-1)*.5f;
        float t=(i-half)/Mathf.Max(2,half);
        // Leave both sides free for the 380 px effect panel, even on extra draws.
        center=new Vector2(800+(i-half)*Mathf.Min(116,500f/Mathf.Max(1,count-1)),801+36*t*t);
        angle=13*t;
    }
    public static int HandSlot(int count,Vector2 point){
        if(point.y<606||point.y>=900)return -1;
        for(int i=count-1;i>=0;i--){
            Slot(i,count,out var center,out float angle);
            var d=point-center;
            float a=angle*Mathf.Deg2Rad;
            float x=d.x*Mathf.Cos(a)+d.y*Mathf.Sin(a);
            float y=d.y*Mathf.Cos(a)-d.x*Mathf.Sin(a);
            if(Mathf.Abs(x)<=90&&Mathf.Abs(y)<=150)return i;
        }
        return -1;
    }
    int raised=-1;
    void DrawHand(Combat f){
        int n=f.Hand.Count;
        int hot=Active?HandSlot(n,Mouse):-1;
        // The raised top extends beyond the original silhouette.
        if(Active&&(hot<0||n<=6)&&raised>=0&&raised<n){
            Slot(raised,n,out var c,out _);
            if(Hover(c.x-86,610,172,286))hot=raised;
        }
        raised=hot;
        for(int i=0;i<n;i++){
            if(i==hot)continue;
            Slot(i,n,out var center,out float angle);
            bool chosen=battle.aim==i;
            if(chosen)center.y-=32;
            Ink.PostalCard(f.Hand[i],center,180,angle,f.CardBlock(i)=="",chosen||f.EnhancedIndex==i);
            if(f.EnhancedIndex==i)Txt(center.x-70,center.y-145,42,41,"＋",32,Gold,Center,true);
        }
        if(hot<0)return;
        Slot(hot,n,out var pos,out _);
        int id=f.Hand[hot];
        string reason=f.CardBlock(hot);
        Ink.PostalCard(id,new Vector2(pos.x,753),172,0,true,true);
        float x=pos.x>800?46:1174;
        Sheet(x,657,380,194);
        Border(x,657,380,194,Gold,12,2);
        Txt(x+21,666,223,48,Combat.Name(id)+(hot==f.EnhancedIndex?"＋":""),27,Gold,Left,true);
        Txt(x+238,666,120,48,Combat.Cost(id)+" 行动力",20,Jade,Right);
        Line(x+20,717,x+360,717,1,Gold);
        bool enhanced=hot==f.EnhancedIndex;
        Txt(x+21,721,338,81,Combat.Desc(id)+(enhanced?"\n＋"+Combat.Bonus(id):""),enhanced?17:21,Paper,Left);
        string prompt=battle.aim==hot?"已选中 · 点击包裹查验":Combat.Targeted(id)?"点击后选择包裹":"点击出牌";
        Txt(x+21,801,338,40,reason==""?prompt:reason,18,reason==""?Jade:Red,Left);
        if(Click(0,606,1600,294))game.Queue(()=>battle.PickCard(hot));
    }
 }
}
