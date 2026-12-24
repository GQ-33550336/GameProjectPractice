using UnityEngine;
using static RainPost.Ink;

namespace RainPost {
    public sealed partial class OverlayPanel {
        void Title(string name){
            Brush(340,120,920,81,name,53,Gold);
            Line(350,212,1250,212,1,Fade(Gold,.5f));
            Star(800,212,6,Gold);
        }
        void Redirect(){
            Title("命运改签");
            int item=game.fight.Preview(game.battle.parcel);
            bool self=game.battle.OriginalSelf;
            Photo("NightRun/P2",688,238,224,204,Color.white,ScaleMode.ScaleToFit);
            Txt(335,448,930,58,Combat.ItemName(item)+"    /    "+Combat.ItemDesc(item),24,Paper);
            Txt(335,518,930,46,"剩余 "+game.fight.Redirects+" 次   ·   维持原选择不消耗次数",20,Jade);
            if(Btn(422,621,354,66,self?"维持自己签收":"维持转交对手","stamp"))game.Queue(()=>game.battle.Confirm(false));
            if(Btn(824,621,354,66,self?"改签给对手":"改为自己签收","rotate",1))game.Queue(()=>game.battle.Confirm(true));
        }
        void Resolution(int width,bool full){
            PlayerPrefs.SetInt("PostWidth",width);PlayerPrefs.SetInt("PostFull",full?1:0);PlayerPrefs.Save();
            Screen.SetResolution(width,width*9/16,full);
        }
        void Settings(){
            Title("系统设置");
            int vol=Mathf.RoundToInt(AudioListener.volume*100);
            Txt(398,248,305,61,"主音量     "+vol+"%",24,Paper,Left);
            if(Btn(600,256,58,47,"0","",0,true,18)){
                AudioListener.volume=0;
                PlayerPrefs.SetInt("PostVolume",0);PlayerPrefs.Save();
            }
            for(int i=1;i<=10;i++){
                float x=672+(i-1)*41;
                Box(x,264,28,32,i*10<=vol&&!game.muted?Gold:Hex("3d4766"),4);
                if(Click(x,250,41,58)){
                    AudioListener.volume=i*.1f;
                    PlayerPrefs.SetInt("PostVolume",i*10);PlayerPrefs.Save();
                    if(game.muted&&i>0)game.ToggleMute();
                    game.Sfx("click");
                }
            }
            if(Btn(1100,252,110,52,game.muted?"开音":"静音","",0,true,19))game.ToggleMute();
            Txt(398,338,500,58,"分辨率     "+Screen.width+" × "+Screen.height,23,Paper,Left);
            if(Btn(972,337,242,54,Screen.fullScreen?"切换窗口":"切换全屏"))
                Resolution(PlayerPrefs.GetInt("PostWidth",1280),!Screen.fullScreen);
            for(int i=0;i<3;i++){
                int width=1280+i*320;
                if(Btn(389+i*284,421,255,56,width+" × "+width*9/16,"",Screen.width==width?2:0))
                    Resolution(width,Screen.fullScreen);
            }
            Line(390,526,1210,526,1,Fade(Gold,.42f));
            if(Btn(625,583,350,66,"退出游戏","exit",3))Application.Quit();
            if(Btn(660,708,280,56,"返回","back"))game.Escape();
        }
    }
}
