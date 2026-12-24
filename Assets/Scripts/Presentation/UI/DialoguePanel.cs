using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class DialoguePanel : BasePanel
    {
        public DialoguePanel(PostViews pages) : base(pages) { }

        public override void Draw(){
            pages.Actor(0,645,26+4*Mathf.Sin(1.5f*game.now),827);
            Brush(105,165,700,120,"午夜邮局",89,Paper,Left);
            Txt(113,296,690,88,"汐见市的第一班夜班。\n雨停前，把这封没有地址的信送到雨幕剧场。",26,Paper,Left);
            if(!Ornament("textbox",76,565,1448,308))Sheet(99,578,1402,251);
            if(!Ornament("namebox",166,542,356,70))Sheet(166,542,356,70);
            Txt(166,542,356,70,"白栞  /  夜班局长",22,Gold,Center,true);
            string[] lines={"清单写着两封坏消息，一封好消息。你想让谁先拆？","邮戳上的线索一定是真的。每轮三件，只选一件签收。","先去便利店找夏弥。别忘了，你也可以把有用的包裹留给自己。"};
            if(game.run.trip?.mode==RunMode.Story)lines[2]="先清理街口的路障，再去便利店找夏弥。弥生在雨幕剧场等你。";
            Txt(186,643,1200,65,lines[game.UI.Dialog],29,Paper,Left);
            if(Btn(1095,725,297,58,game.UI.Dialog==lines.Length-1?"打开路线图":"下一句","arrow",1)){
                actions.NextLine(lines.Length);
            }
            if(Btn(193,730,222,48,"跳过对白和教学","skip",0,true,18))actions.SkipIntro();
        }
    }
}
