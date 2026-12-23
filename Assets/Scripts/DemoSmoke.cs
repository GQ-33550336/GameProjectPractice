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
    void CheckScreen(View expected){
        if(view!=expected||modal!=Modal.None)throw new Exception(expected+" got "+view+" "+modal+" "+error);
    }
    IEnumerator Snap(View expected){
        CheckScreen(expected);
        yield return new WaitForEndOfFrame();
        var t=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Application.dataPath,"..",expected+(expected==View.Side?run.route:"")+".png"),t.EncodeToPNG());
        Destroy(t);
    }
    void BattleTest(){
        CheckScreen(View.Fight);
        var field=typeof(Combat).GetField("hidden",System.Reflection.BindingFlags.NonPublic|System.Reflection.BindingFlags.Instance);
        while(!fight.Done&&fight.Turn<25){
            int i=Array.IndexOf((int[])field.GetValue(fight),Combat.Black);
            fight.Sign(Math.Max(0,i),i<0);
            foreach(int id in new[]{5,1,2,4}){
                while(!fight.Done&&fight.Hand.Contains(id)&&fight.Play(fight.Hand.IndexOf(id))){}
            }
            if(!fight.Done&&!fight.EndTurn())throw new Exception(fight.Message);
        }
        if(!fight.Won)throw new Exception("battle "+fight.Enemy);
        FinishCombat();
    }
    IEnumerator Exercise(){
        yield return new WaitForSecondsRealtime(4);
        Debug.Log("GUI frames "+paints);
        if(paints==0){Debug.LogError("No repaint");Application.Quit(1);yield break;}
        CombatTests.Run();
        yield return Snap(View.Home);
        for(int branch=2;branch<=3;branch++){
            Fresh();yield return Snap(View.Intro);
            var r=run.Copy();r.seed=214;r.ev=1;ToMap(r);yield return Snap(View.Map);
            GoOut();Escape();Escape();Home();Resume(available);
            yield return Snap(View.Fight);
            BattleTest();yield return Snap(View.Choose);TakeChoice();
            GoOut();yield return Snap(View.Event);EventPick(true);
            preview=branch;GoOut();yield return Snap(View.SideRules);
            StartSide();side.Tick(4);yield return Snap(View.Side);
            side.Tick(31);if(!side.Finished)throw new Exception("timer");
            PaySide();yield return Snap(View.Receipt);ToMap(run.Copy());
            GoOut();BattleTest();choice=0;TakeChoice();yield return Snap(View.Relic);
            choice=0;TakeChoice();GoOut();BattleTest();yield return Snap(View.Letter);
            Finish(run.Copy(),true);yield return Snap(View.End);
            Home();if(available!=null)throw new Exception("save retained");
            ShowHistory();yield return Snap(View.History);
            if(history.Count!=branch-1)throw new Exception("history");
            Home();
        }
        Debug.Log("SMOKE_OK");Application.Quit();
    }
 }
}
#endif
