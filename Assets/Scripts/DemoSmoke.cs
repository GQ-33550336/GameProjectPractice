#if RAINPOST_TESTS
using System;
using System.Collections;
using System.IO;
using UnityEngine;
namespace RainPost {
 public partial class RainGame {
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern bool SetWindowPos(IntPtr h,IntPtr after,int x,int y,int w,int height,uint flags);
    [System.Runtime.InteropServices.DllImport("user32.dll",CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
    static extern IntPtr FindWindow(string cls,string title);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    partial void ConfigureTesting(){
        var window=FindWindow("UnityWndClass",Application.productName);
        GetWindowThreadProcessId(window,out uint owner);
        if(owner==System.Diagnostics.Process.GetCurrentProcess().Id)
            SetWindowPos(window,IntPtr.Zero,-24000,-24000,0,0,0x55);
        Application.runInBackground=true;
        dbPath=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".sqlite");
    }
    partial void StartTests(){StartCoroutine(Exercise());}
    int paints;
    bool recording;
    int castCount;
    IEnumerator RecordPlay(){
        recording=true;
        game.battle.PickCard(0);
        for(int i=0;i<40;i++)yield return Snap(View.Fight,"Cast"+i.ToString("D2"));
        recording=false;
        if(game.fight.EnemyHp!=26||castCount!=1)throw new Exception("attack animation");
        game.Home();game.Resume(game.available);
    }
    void CheckScreen(View expected){
        if(game.view!=expected||game.modal!=Modal.None)throw new Exception(expected+" got "+game.view+" "+game.modal+" "+game.error);
    }
    IEnumerator Snap(View expected,string suffix=""){
        CheckScreen(expected);
        yield return new WaitForEndOfFrame();
        var t=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Application.dataPath,"..",expected+suffix+(expected==View.Side?game.run.route:"")+".png"),t.EncodeToPNG());
        Destroy(t);
    }
    IEnumerator Press(float x,float y){
        Ink.TestPointer=new Vector2(x,y);
        Ink.TestClick=true;
        yield return null;
        yield return null;
        Ink.TestPointer=null;
    }
    void BattleTest(){
        CheckScreen(View.Fight);
        var field=typeof(Combat).GetField("hidden",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        while(!game.fight.Done&&game.fight.Turn<25){
            int i=Array.IndexOf((int[])field.GetValue(game.fight),Combat.Black);
            game.fight.Sign(Math.Max(0,i),i<0);
            foreach(int id in new[]{5,1,2,4}){
                while(!game.fight.Done&&game.fight.Hand.Contains(id)&&game.fight.Play(game.fight.Hand.IndexOf(id))){}
            }
            if(!game.fight.Done&&!game.fight.EndTurn())throw new Exception(game.fight.Message);
        }
        if(!game.fight.Won)throw new Exception("battle "+game.fight.Enemy);
        game.FinishCombat();
    }
    IEnumerator Exercise(){
        yield return new WaitForSecondsRealtime(4);
        Debug.Log("GUI frames "+paints);
        if(paints==0){Debug.LogError("No repaint");Application.Quit(1);yield break;}
        Debug.Log(CombatTests.Run());
        RegressionTests.RunAll();
        LayerTests.RunAll();
        for(int n=1;n<=12;n++){
            for(int i=0;i<n;i++){
                float x=800+(i-(n-1)*.5f)*Mathf.Min(116,500f/Mathf.Max(1,n-1));
                if(FightView.HandSlot(n,new Vector2(x-60,801))!=i)throw new Exception("hand slot "+i+"/"+n);
            }
        }
        for(int i=1;i<=15;i++)if(!Ink.Tex("PostalCards/"+i))throw new Exception("missing card "+i);
        if(FightView.HandSlot(0,Vector2.zero)!=-1||FightView.HandSlot(5,new Vector2(800,580))!=-1)
            throw new Exception("outside fan");
        NightTests.Run();
        Debug.Log("REGRESSION_OK");
        yield return Snap(View.Home);
        game.battle.CardPlayed+=(id,index,count,offensive)=>castCount++;
        for(int branch=2;branch<=3;branch++){
            game.Fresh();yield return Snap(View.Intro);
            var r=game.run.Copy();r.seed=214;r.ev=1;game.ToMap(r);yield return Snap(View.Map);
            game.GoOut();game.Escape();game.Escape();game.Home();game.Resume(game.available);
            yield return Snap(View.Fight);
            if(branch==2)yield return RecordPlay();
            castCount=0;
            Ink.TestPointer=new Vector2(850,801);
            yield return Snap(View.Fight,"Hover");
            Ink.TestClick=true;
            yield return null;yield return null;
            if(game.battle.aim!=3||game.fight.Hand.Count!=5)throw new Exception("overlap target");
            if(castCount!=0)throw new Exception("inspection played before selection");
            yield return new WaitForSecondsRealtime(.26f);
            yield return Snap(View.Fight,"Drawer");
            Ink.TestPointer=new Vector2(798,801);Ink.TestClick=true;
            yield return null;yield return null;
            if(game.fight.Shield!=5||game.fight.Hand.Count!=4||game.battle.aim!=-1)
                throw new Exception("expected one defensive card");
            Ink.TestPointer=null;
            game.Home();game.Resume(game.available);
            if(castCount!=1)throw new Exception("shield animation");
            yield return Press(1480,310);
            yield return new WaitForSecondsRealtime(.27f);
            yield return Press(1340,315);
            yield return Press(1440,500);
            if(!game.fight.Signed||game.fight.EnemyHp!=24)throw new Exception("tutorial parcel");
            game.Home();game.Resume(game.available);
            Debug.Log("FAN_OK");
            BattleTest();yield return Snap(View.Choose);game.TakeChoice();
            game.GoOut();yield return Snap(View.Event);game.EventPick(true);
            game.GoOut();yield return Snap(View.Flower);
            if(game.run.stamps!=5)throw new Exception("stamp income");
            yield return Press(1048,680);
            game.Buy(4);
            if(branch==2){
                yield return Press(1385,686);
                yield return Snap(View.Flower,"Remove");
                yield return Press(1180,317);
                yield return Press(1260,802);
                if(game.run.removed!=4)throw new Exception("wrong removal");
            }else yield return Press(732,505);
            game.Home();game.Resume(game.available);
            if(game.run.stamps!=0||game.run.deck.Count!=(branch==2?9:11))throw new Exception("shop save");
            game.LeaveShop();
            game.PreviewRoute(branch);yield return Snap(View.Map,"Branch"+branch);game.GoOut();yield return Snap(View.SideRules);
            game.StartSide();
            var active = game.side;
            game.Escape();
            game.Tick(35,false,false,0,-1,false,false);
            if(active.Finished || game.modal!=Modal.Pause)throw new Exception("pause");
            game.Escape();
            game.side.Advance(4,0,-1);yield return Snap(View.Side);
            game.side.Advance(31,0,-1);if(!game.side.Finished)throw new Exception("timer");
            game.PaySide();game.Home();game.Resume(game.available);yield return Snap(View.Receipt);game.ToMap(game.run.Copy());
            game.GoOut();yield return Snap(View.Fight,"Station");BattleTest();game.Select(0);game.TakeChoice();yield return Snap(View.Relic);
            game.Select(0);game.TakeChoice();game.GoOut();
            yield return Snap(View.Fight,"Mirror");
            if(game.fight.Enemy!=3||game.fight.Shield!=4)throw new Exception("mirror entry");
            yield return Press(1480,310);
            yield return new WaitForSecondsRealtime(.27f);
            yield return Snap(View.Fight,"MirrorMail");
            if(game.fight.Tickets>0){
                yield return Press(1360,444);
                yield return Press(1350,245);
                if(game.fight.Known[0]==0)throw new Exception("drawer inspection");
            }
            yield return Press(1350,315);
            yield return Press(1450,500);
            if(!game.fight.Signed||game.fight.Self||game.fight.SignedIndex!=1)throw new Exception("drawer sign");
            yield return new WaitForSecondsRealtime(.27f);
            yield return Press(1390,580);
            if(game.fight.Turn!=2)throw new Exception("drawer turn");
            game.Home();game.Resume(game.available);
            int index=game.fight.Hand.IndexOf(1);
            if(index<0)index=game.fight.Hand.IndexOf(2);
            if(index>=0){
                game.battle.PickCard(index);
                yield return new WaitForSecondsRealtime(.11f);
                yield return Snap(View.Fight,"MirrorPlay");
                if(game.fight.LastCard==0)throw new Exception("forecast");
                game.Home();game.Resume(game.available);
            }
            Debug.Log("MIRROR_UI_OK");
            BattleTest();game.GoOut();yield return Snap(View.Cafe);
            yield return Press(1350,branch==2?420:715);
            yield return Snap(View.Cafe,branch==2?"Deck":"Story");
            if(branch==2){
                yield return Press(700,226);
                yield return Press(1260,802);
                if(game.run.upgrade!=1)throw new Exception("upgrade selection");
            }else yield return Press(1140,710);
            CheckScreen(View.Map);
            game.Home();game.Resume(game.available);
            if(game.run.Progress!=7||game.run.cafe==0)throw new Exception("cafe save");
            game.GoOut();yield return Snap(View.Fight,"Boss");BattleTest();game.Home();game.Resume(game.available);yield return Snap(View.Letter);
            game.SignLetter();yield return Snap(View.End);
            game.Home();if(game.available!=null)throw new Exception("save retained");
            game.ShowHistory();yield return Snap(View.History);
            if(game.history.Count!=branch-1)throw new Exception("history");
            game.Home();
        }
        Debug.Log("SMOKE_OK");Application.Quit();
    }
 }
}
#endif
