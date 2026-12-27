using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class EventPanel : BasePanel
    {
        public EventPanel(PostViews pages) : base(pages) { }

        static string Describe(EventOutcome result){
            var option=result.Option;
            string text=option.label;
            if(option.hp!=0)text+=$"  {result.Hp:+0;-0;0} 生命";
            if(option.tickets!=0)text+=$"  +{result.Tickets} 券";
            if(option.shield>0)text+=$"  首轮 +{option.shield} 盾";
            if(option.draw>0)text+=$"  首轮多抽 {option.draw} 张";
            if(option.ap>0)text+=$"  首轮行动力 +{option.ap}";
            return text;
        }
        public override void Draw(){
            pages.RunBar();var entry=Catalog.Events[game.run.ev];
            Photo("LocalArt/main_menu",230,155,1140,605,Fade(Color.white,.93f));
            if(!Tex("LocalArt/main_menu"))Sheet(230,155,1140,605);
            Ornament("line_divider",627,322,346,8);
            Icon("rain",740,200,120,Gold);
            Brush(250,330,1100,85,entry.title,62,Paper);
            Txt(330,430,940,90,entry.description,25,Muted);
            var a=EventManager.Preview(game.run,true);
            var b=EventManager.Preview(game.run,false);
            bool l=a.Allowed, h=b.Allowed;
            if(Btn(305,564,475,82,Describe(a),"",1,l))game.Queue(()=>game.EventPick(true));
            if(Btn(820,564,475,82,Describe(b),"",1,h))game.Queue(()=>game.EventPick(false));
            if(!l&&!h){
                if(Btn(650,663,300,55,"继续赶路"))game.Queue(()=>game.EventPick(null));
            }
            else Txt(300,672,1000,40,"收益不超过上限    /    首轮加成保留至下一场战斗",18,Muted);
        }
    }
}
