using System;
using System.Collections.Generic;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost {
    public sealed class StoryPanel : BasePanel {
        readonly StoryManager flow=new StoryManager();
        readonly Dictionary<string,StoryScene> book=new Dictionary<string,StoryScene>();
        readonly List<StoryLine> lines=new List<StoryLine>();
        readonly List<string> log=new List<string>();
        static readonly string[] Places={"第零号邮局","雨夜便利店","十字路口","深夜花店","雨夜电话亭","无人站台","遗失物仓库","雨夜天桥","海边公路","雨幕剧场","清晨海岸","雨夜咖啡馆","倒影街区","海边公路","午夜分拣中心","病房"};
        string key,run;
        int index,history=-1;
        bool auto,hidden;
        float elapsed;
        public bool ShowControls=>!hidden;
        public bool Reading=>index<lines.Count;
        public StoryPanel(PostViews pages):base(pages){
            var script=JsonUtility.FromJson<StoryBook>(Resources.Load<TextAsset>("Letters").text);
            foreach(var scene in script.scenes)book.Add(scene.key,scene);
        }
        public void Enter(View screen){
            lines.Clear();index=0;elapsed=0;history=-1;hidden=false;
            var r=game.run;
            key=flow.Enter(r,screen);
            if(key==null)return;
            if(run!=r.id){run=r.id;log.Clear();auto=false;}
            lines.AddRange(book[key].lines);
            if(key=="start5" && r.trip.stop!=Stop.Game)lines.AddRange(book["mirror"].lines);
            if(screen==View.SideRules){
                if(r.route=="Van")lines.AddRange(book["van"].lines);
                else if(r.route=="Hoist"){
                    lines.Add(new StoryLine {name="夏弥",text="海边的装卸台快被水淹了。白栞，你来松钩，我在下面接应！",pose="standard",bg=8});
                    lines.Add(new StoryLine {name="白栞",text="吊钩往右走，箱子松开以后还会往右飞一段……我得早一点放手。",pose="standard",bg=8});
                }
                else if(r.route=="Depot"){
                    lines.Add(new StoryLine {name="夏弥",text="先别走。仓库里还有两箱信，地上的金色标记就是它们的收货位。",pose="standard",bg=6});
                    lines.Add(new StoryLine {name="白栞",text="地上全是水……轻轻一推就滑出去好远。得找个东西把箱子挡住。",pose="standard",bg=6});
                }else if(key=="start5")lines.Add(new StoryLine {name="夏弥",text="别看倒影。跟我进分拣室，把这批信送回它们该去的地方。",pose="standard",bg=14});
            }
        }
        void Finish(){
            index=lines.Count;
            if(key=="intro")game.Queue(()=>game.ExitIntro(false));
        }
        void Next(){
            var l=lines[index];
            log.Add(l.name+"    "+l.text);
            elapsed=0;
            if(++index==lines.Count)Finish();
        }
        void Answer(int pick,string text){
            bool early=key=="after1";
            string[] replies=early?new[]{"那就说定了。你负责把信送到，我负责把你送到。","怕的是一路走到最后，才知道丢了什么吧？"}:
                new[]{"那就让我看看，你准备带着怎样的明天离开。","我也怕。可我想和你一起看看，明天的天是什么颜色。"};
            log.Add("白栞    "+text);
            if(pick<2){
                int end=lines.FindIndex(index+1,l=>early?l.text.StartsWith("她从护栏"):l.text.Contains("我明白了"));
                if(end>index)lines.RemoveRange(index+1,end-index-1);
                lines.Insert(index+1,new StoryLine{bg=lines[index].bg,name=early||pick==1?"夏弥":"弥生",text=replies[pick],pose="expr_relieved"});
            }
            index++;elapsed=0;
        }
        static bool Tab(float x,string label){
            bool hot=Hover(x,23,109,50);
            Box(x,23,109,50,Fade(Black,hot?.88f:.6f),6);
            Txt(x,23,109,50,label,20,hot?Gold:Paper);
            return Click(x,23,109,50);
        }
        void Actor(int id,bool talking,StoryLine l,float center){
            if(id==0&&(!talking||l.pose=="standard"||string.IsNullOrEmpty(l.pose))){
                float light=ArtLight;
                if(!talking)ArtLight*=.65f;
                pages.portraits.Menu.Draw(game.Collection.Equipped(0),pages,center-400,62,800,1,story:true,listen:!talking);
                ArtLight=light;
                return;
            }
            var tex=id==3?Tex("NightRun/Keeper"):pages.Art(id,talking?l.pose:"standard");
            if(!tex)return;
            float h=1200,w=h*tex.width/tex.height;
            float y=62+4*Mathf.Sin(Time.unscaledTime*1.5f+id);
            if(talking)y+=12*(1-Mathf.Clamp01(elapsed*6));
            ImageUV(new Rect(center-w/2,y,w,h),tex,new Rect(0,0,1,1),talking?Color.white:Hex("9d9eb8"));
        }
        public override void Draw(){
            var l=lines[index];
            bool choose=l.name=="?";
            if(Active&&history<0&&!hidden)elapsed+=Time.unscaledDeltaTime;
            int who=Array.IndexOf(NightData.Partners,l.name);
            if(l.name=="店主")who=3;
            if(l.name=="倒影")who=0;
            // Hold the last speaker's pose across short narration in the same location.
            var visual=l;
            if(l.name==""&&index>0&&lines[index-1].bg==l.bg){
                visual=lines[index-1];who=Array.IndexOf(NightData.Partners,visual.name);
            }
            Scenery(l.bg,who>=0||choose);
            if(who>=0){
                bool duo=l.bg==2||l.bg==3||l.bg==5||l.bg==6||l.bg==7||l.bg==8||l.bg==9||l.bg==11||l.bg==14||l.bg==15;
                if(duo){
                    int other=who==3?3:l.bg==9&&who!=1||l.bg==15?2:1;
                    Actor(0,who==0,visual,451);Actor(other,who==other,visual,1149);
                }else Actor(who,true,visual,800);
            }
            if(hidden){if(ClickAnywhere||Active&&Input.GetKeyDown(KeyCode.H))hidden=false;return;}
            if(history>=0){
                Box(0,0,1600,900,Fade(Black,.94f));
                Brush(150,58,640,80,"投递手记",50,Gold,Left);
                for(int i=history;i<Math.Min(log.Count,history+9);i++)
                    Txt(154,150+(i-history)*68,1290,65,log[i],22,Paper,Left);
                if(Tab(1050,"上一页"))history=Math.Max(0,history-9);
                if(Tab(1170,"下一页"))history=Math.Min(Math.Max(0,log.Count-9),history+9);
                if(Tab(1410,"返回"))history=-1;
                return;
            }
            Shade(0,0,1600,165,Fade(Black,.68f),false,true);
            Txt(84,31,660,48,"汐见市     /     "+Places[l.bg],21,Paper,Left);
            Star(57,55,9,Gold);
            if(Tab(1050,"回顾")){history=Math.Max(0,log.Count-9);return;}
            if(Tab(1170,auto?"停止":"自动")){auto=!auto;return;}
            if(Tab(1290,"隐藏")||Active&&Input.GetKeyDown(KeyCode.H)){hidden=true;return;}
            if(Tab(1410,"跳过")){Finish();return;}
            if(choose){
                Box(0,118,1600,782,Fade(Black,.42f));
                var options=l.text.Split('|');
                for(int i=0;i<options.Length;i++){
                    float y=344+99*i;
                    bool hot=Hover(420,y,760,73);
                    Box(420,y,760,73,hot?Paper:Night,6);
                    Border(420,y,760,73,Gold,6,1);
                    Txt(420,y,760,73,options[i],26,hot?Night:Paper);
                    if(Click(420,y,760,73)){Answer(i,options[i]);return;}
                }
                return;
            }
            Shade(0,474,1600,426,Black,true,true);
            Box(0,641,1600,259,Fade(Black,.64f));
            Line(157,684,1443,684,1,Fade(Gold,.53f));
            Star(146,684,9,Gold);
            Brush(170,608,780,76,l.name,40,Gold,Left);
            int count=Mathf.Min(l.text.Length,(int)(elapsed*31));
            Txt(166,707,1270,105,l.text.Substring(0,count),30,Paper,Left);
            Star(1430,832,9+2*Mathf.Sin(Time.unscaledTime*4),Gold);
            if(!Active)return;
            if(ClickAnywhere||Input.GetKeyDown(KeyCode.Space)||Input.GetKeyDown(KeyCode.Return)){
                if(count<l.text.Length)elapsed=l.text.Length/31f+.01f;
                else Next();
            }else if(Input.GetKey(KeyCode.LeftControl)||auto&&elapsed>1.35f+l.text.Length*.085f)Next();
        }
    }
}
