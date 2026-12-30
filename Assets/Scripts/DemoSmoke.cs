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
    static extern IntPtr FindWindowEx(IntPtr parent,IntPtr after,string cls,string title);
    [System.Runtime.InteropServices.DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    partial void ConfigureTesting(){
        var window=IntPtr.Zero;
        int pid=System.Diagnostics.Process.GetCurrentProcess().Id;
        while((window=FindWindowEx(IntPtr.Zero,window,"UnityWndClass",Application.productName))!=IntPtr.Zero){
            GetWindowThreadProcessId(window,out uint owner);
            if(owner!=pid)continue;
            SetWindowPos(window,IntPtr.Zero,-24000,-24000,0,0,0x55);
            break;
        }
        Application.runInBackground=true;
        dbPath=Path.Combine(Path.GetTempPath(),Guid.NewGuid()+".sqlite");
    }
    partial void StartTests(){StartCoroutine(Exercise());}
    int paints;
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
    bool captureStrike;
    int previewFrame;
    readonly float[] previewAudio = new float[320*800];
    void MixCue(AudioClip clip){
        // Match the 30 fps test timeline to the 24 kHz mono cue stream.
        int start=previewFrame*800;
        var samples=new float[clip.samples];
        clip.GetData(samples,0);
        for(int i=0;i<samples.Length && start+i<previewAudio.Length;i++)
            previewAudio[start+i]+=samples[i];
    }
    IEnumerator NightStrikeGallery(Run original){
        captureStrike=true;
        for(int id=0;id<=Journey.Postmaster;id++){
            var sample=original.Copy();sample.phase="Inside";sample.step=19;
            sample.trip.enemy=id;sample.trip.stop=Stop.Boss;
            if(id==Journey.Postmaster)sample.trip.letters=31;
            game.Resume(sample);yield return null;
            var fight=game.fight;
            if(id==Journey.Postmaster)yield return Snap(View.Fight,"Postmaster");
            for(int form=0;form<2;form++){
                if(form==1){
                    if(id!=Journey.Postmaster&&id!=8)break;
                    for(int n=0;n<8&&!fight.PhasePending;n++){
                        fight.Trip.items.Add(6);fight.UseItem(0);
                    }
                    fight.Sign(0,true);game.battle.EndTurn();
                    while(game.battle.Strike!=null)yield return null;
                    if(!fight.Phase||!game.battle.ChangingPhase)throw new Exception("form two");
                    while(game.battle.PhaseAge<.5f)yield return null;
                    yield return Snap(View.Fight,"Transition"+id);
                    while(game.battle.ChangingPhase)yield return null;
                    for(int frame=0;frame<50;frame++)yield return null;
                    yield return Snap(View.Fight,"FormTwo"+id);
                }
                fight.Sign(0,false);
                if(fight.Warehouse)fight.Sign(1,false);
                game.battle.EndTurn();
                int guard=0;
                while(game.battle.Strike!=null&&game.now-game.battle.Strike.Start<.50f&&guard++<150)yield return null;
                if(game.battle.Strike==null||guard>=150)throw new Exception("strike missing "+id);
                yield return Snap(View.Fight,"FX"+id+"_"+form);
                while(game.battle.Strike!=null&&guard++<250)yield return null;
                if(guard>=250)throw new Exception("strike hung");
            }
            if(id==Journey.Postmaster){
                for(int k=0;k<12&&!fight.Done;k++){fight.Trip.items.Add(6);fight.UseItem(0);}
                if(!fight.Won)throw new Exception("hidden loss");
                game.FinishCombat();
                yield return Snap(View.Letter,"Secret");
            }
        }
        var full=original.Copy();full.step=19;full.trip.letters=31;
        full.trip.charms.AddRange(new[]{8,9,10,11,12,13,14});
        full.trip.newspaper=full.trip.warehouseKey=full.trip.flowerCharm=true;
        game.Resume(full);game.Open(Modal.Inventory);
        yield return null;yield return Press(531,493);yield return CaptureModal(Modal.Inventory,"LostInventory");
        game.Escape();game.Resume(original);captureStrike=false;
        Debug.Log("NIGHT_FX_OK");
    }
    IEnumerator StrikePreview(int step,int shield,bool second=false){
        var snapshot=game.run;
        var r=snapshot.Copy();
        r.step=step;
        r.seed=214;
        r.hp=50;
        r.relic=r.ap=r.draw=0;
        r.shield=shield;
        if(step==3)r.deck=new System.Collections.Generic.List<int>{7,1,1,2,2};
        if(second)r.deck=new System.Collections.Generic.List<int>{6,13,1,1};
        game.Resume(r);
        var f=game.fight;
        if(second){
            f.Sign(0,false);
            foreach(int id in new[]{6,13,1,1}){
                if(id==1 && f.Turn==1)f.EndTurn();
                if(!f.Play(f.Hand.IndexOf(id)))throw new Exception("phase setup");
            }
            f.Sign(0,false);
            yield return Snap(View.Fight,"PhaseWarning");
            game.battle.EndTurn();
            while(game.battle.Strike!=null)yield return null;
            if(!f.Phase || !game.battle.ChangingPhase)throw new Exception("second phase");
            while(game.battle.PhaseAge<.45f)yield return null;
            yield return Snap(View.Fight,"PhaseChange");
            while(game.battle.ChangingPhase)yield return null;
            yield return Snap(View.Fight,"PhaseSkill");
            Debug.Log("BOSS_PHASE_OK");
        }
        if(second)f.Sign(0,false);
        string style=second?"Final":step==0?"Rain":step==3?"Rail":"Seal";
        bool record=Environment.GetEnvironmentVariable("RAINPOST_PREVIEW")=="1";
        string path=Path.Combine(Application.dataPath,"..","Preview");
        if(record){Directory.CreateDirectory(path);sound.PreviewCue=MixCue;}
        captureStrike=true;
        int lead=second?0:step==3?40:30;
        for(int frame=-lead;frame<55;frame++){
            if(frame==-lead && !second){
                if(step==4){
                    game.battle.PickParcel(0);
                    game.battle.Sign(false);
                }else game.battle.PickCard(f.Hand.IndexOf(step==3?7:1));
            }
            if(frame==0&&!f.Signed)f.Sign(step==0?1:0,false);
            if(frame==3)game.battle.EndTurn();
            yield return new WaitForEndOfFrame();
            string tag=frame==14?"Charge":frame==20?"Attack":frame==29?"Impact":null;
            if(!second && frame==-lead+(step==4?3:21))tag="Hurt";
            if(step==3 && frame==-lead+26)tag="Combo";
            if(!second&&frame==-lead+(step==4?6:24))tag="Recoil";
            if(tag!=null||record){
                var tex=ScreenCapture.CaptureScreenshotAsTexture();
                if(tag!=null)File.WriteAllBytes(Path.Combine(Application.dataPath,"..",style+tag+".png"),tex.EncodeToPNG());
                if(record)File.WriteAllBytes(Path.Combine(path,(previewFrame++).ToString("D4")+".jpg"),tex.EncodeToJPG(93));
                Destroy(tex);
            }
            yield return null;
        }
        sound.PreviewCue=null;
        if(record&&second){
            byte[] bytes=new byte[previewAudio.Length*sizeof(float)];
            Buffer.BlockCopy(previewAudio,0,bytes,0,bytes.Length);
            File.WriteAllBytes(Path.Combine(path,"effects.f32"),bytes);
        }
        captureStrike=false;
        game.Resume(snapshot);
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
    Texture2D previousHead;
    IEnumerator MenuRigPreview(int suit){
        int tab=suit<0?0:1+suit/3;
        string prefix=suit<0?"Original":NightData.Costumes[suit];
        yield return Press(731+tab*138,810);
        if(game.Collection.Equipped(0)!=suit)yield return Press(459,810);
        yield return CaptureModal(Modal.Characters,prefix+"Equipped");
        if(game.Collection.Equipped(0)!=suit)throw new Exception("failed to change outfit");
        game.Escape();CheckScreen(View.Home);
        captureStrike=true;
        string folder="PostalRig/Bai/"+(suit<0?"":prefix+"/");
        if(prefix=="sort"&&(!Ink.Tex(folder+"Reach")||!Ink.Tex(folder+"Parcel")))throw new Exception("Missing parcel arm");
        foreach(string layer in new[]{"Body","Head","Hair","Lock","Hem","Upper","Cuff","Palm","Letter","Thumb"})
            if(!Ink.Tex(folder+layer))throw new Exception("Missing Bai layer "+layer);
        bool record=Environment.GetEnvironmentVariable("POST_RIG_VIDEO")=="1";
        string dir=Path.Combine(Application.dataPath,"..","MenuVideo");
        if(record)Directory.CreateDirectory(dir);
        Vector2 resting=default;
        for(int i=0;i<116;i++){
            if(i==62){Ink.TestPointer=new Vector2(1080,245);Ink.TestClick=true;}
            if(i==35){
                float frozen=game.now;
                game.Open(Modal.Settings);
                yield return null;yield return null;
                if(game.now!=frozen)throw new Exception("menu pause");
                game.Escape();
            }
            yield return new WaitForEndOfFrame();
            if(i==35)yield return new WaitForEndOfFrame();
            if(i==4||i==31||i==84){
                // Sample the rendered letter, including skinning; first lift is automatic.
                var image=Array.Find(UnityEngine.Object.FindObjectsOfType<UnityEngine.UI.MaskableGraphic>(),
                    g=>g.isActiveAndEnabled&&g.mainTexture==Ink.Tex(folder+"Letter"));
                if(!image)throw new Exception("Letter mesh missing "+prefix);
                var mesh=image.canvasRenderer.GetMesh();
                Vector2 center=mesh.bounds.center;
                if(i==4)resting=center;
                else if(Vector2.Distance(resting,center)<7)throw new Exception($"No letter motion {prefix} frame {i}");
                else Debug.Log($"LETTER_MOTION_OK {prefix} {i} {Vector2.Distance(resting,center):F1}");
            }
            bool key=i==4||i==21||i==31||i==59||i==66||i==84;
            if(!key&&!record)continue;
            var pic=ScreenCapture.CaptureScreenshotAsTexture();
            if(key)File.WriteAllBytes(Path.Combine(Application.dataPath,"..",prefix+i+".png"),pic.EncodeToPNG());
            if(record)File.WriteAllBytes(Path.Combine(dir,prefix+i.ToString("D3")+".jpg"),pic.EncodeToJPG(95));
            Destroy(pic);
        }
        Ink.TestPointer=Vector2.zero;
        captureStrike=false;
        game.Open(Modal.Characters);
        if(previousHead)throw new Exception("Previous outfit retained after 116 frames");
        previousHead=Ink.Tex(folder+"Head");
        if(!previousHead)throw new Exception("Current outfit missing");
        Debug.Log("MENU_RIG_OK "+prefix+" "+Screen.width+"x"+Screen.height);
    }
    IEnumerator PosePreview(){
        bool record=Environment.GetEnvironmentVariable("POST_POSE_VIDEO")=="1";
        string dir=Path.Combine(Application.dataPath,"..","PortraitVideo");
        if(record)Directory.CreateDirectory(dir);
        captureStrike=true;
        game.Home();
        for(int i=0;i<156;i++){
            if(i==94){Ink.TestPointer=new Vector2(1080,245);Ink.TestClick=true;}
            yield return new WaitForEndOfFrame();
            string tag=i==6?"Calm":i==42?"Happy":i==66?"Blink":i==110?"Wink":i==102?"Half":null;
            if(!record&&tag==null)continue;
            var pic=ScreenCapture.CaptureScreenshotAsTexture();
            if(tag!=null)File.WriteAllBytes(Path.Combine(Application.dataPath,"..","Bai"+tag+".png"),pic.EncodeToPNG());
            if(record)File.WriteAllBytes(Path.Combine(dir,i.ToString("D4")+".jpg"),pic.EncodeToJPG(95));
            Destroy(pic);
        }
        captureStrike=false;
        Ink.TestPointer=Vector2.zero;
    }
    IEnumerator CaptureModal(Modal modal,string name){
        if(game.modal!=modal)throw new Exception("expected "+modal+" got "+game.modal);
        yield return new WaitForEndOfFrame();
        var t=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Application.dataPath,"..",name+".png"),t.EncodeToPNG());
        Destroy(t);
    }
    IEnumerator Press(float x,float y){
        Ink.TestPointer=new Vector2(x,y);Ink.TestClick=true;
        yield return null;yield return null;
        Ink.TestPointer=Vector2.zero;
    }
    IEnumerator RelicHoverTest(){
        var previous=Ink.TestPointer;
        int choice=game.choice;
        for(int i=0;i<5;i++){
            if(i==4)yield return Press(355,350);
            Ink.TestPointer=i==3?Vector2.zero:new Vector2(355+440*(i==4?1:i),350);
            yield return null;
            yield return Snap(View.Relic,"Hover"+i);
            if(game.choice!=(i==4?0:choice))throw new Exception("Relic hover changed selection");
            var labels=UnityEngine.Object.FindObjectsOfType<TMPro.TextMeshProUGUI>();
            for(int j=0;j<3;j++){
                bool visible=Array.Exists(labels,t=>t.isActiveAndEnabled&&t.text==Catalog.Relics[j+1].description);
                if(visible!=(i==j||i==4&&j<2))throw new Exception($"Relic tooltip {i}/{j}");
            }
        }
        Ink.TestPointer=previous;
        Debug.Log("RELIC_HOVER_OK");
    }
    IEnumerator CaptureDelivery(){
        bool record=Environment.GetEnvironmentVariable("MAIL_PREVIEW")=="1";
        string folder=Path.Combine(Application.dataPath,"..","Delivery");
        if(record)Directory.CreateDirectory(folder);
        int fps=record?24:12;
        int frames=0,tail=0;
        while(tail<fps*2&&frames<fps*32){
            OverlayPanel.CaptureClock=frames/(float)fps;
            yield return new WaitForEndOfFrame();
            if(!game.PresentingDraw)tail++;
            string label=frames==2*fps?"Flight":frames==4*fps?"Opening":frames==5*fps?"Award":frames==14*fps?"Rare":null;
            if(record||label!=null){
                var tex=ScreenCapture.CaptureScreenshotAsTexture();
                if(record)File.WriteAllBytes(Path.Combine(folder,frames.ToString("D4")+".jpg"),tex.EncodeToJPG(94));
                if(label!=null)File.WriteAllBytes(Path.Combine(Application.dataPath,"..",label+".png"),tex.EncodeToPNG());
                Destroy(tex);
            }
            frames++;
        }
        OverlayPanel.CaptureClock=-1;
        if(game.PresentingDraw||frames<fps*16)throw new Exception("delivery sequence");
        Debug.Log("DELIVERY_OK frames "+frames);
    }
    IEnumerator OfficeTests(){
        var store=new DataManager(new PostStore(dbPath));
        var c=store.Collection();
        if(c.pages!=13||c.stamps!=17)throw new Exception("story loot "+c.pages+" / "+c.stamps);
        yield return Press(1531,56);yield return CaptureModal(Modal.Settings,"Settings");game.Escape();
        yield return Press(1195,56);yield return CaptureModal(Modal.Bag,"Bag");
        yield return Press(80,455);yield return CaptureModal(Modal.Bag,"Weapons");
        yield return Press(80,559);yield return Press(476,244);
        yield return CaptureModal(Modal.Bag,"Outfits");
        yield return Press(80,216);yield return Press(295,229);yield return Press(1250,812);
        yield return CaptureModal(Modal.Characters,"FromBag");
        yield return Press(1466,425);yield return CaptureModal(Modal.Characters,"XiaProfile");
        yield return Press(1466,578);yield return CaptureModal(Modal.Characters,"FinalProfile");
        yield return Press(1466,275);yield return Press(1515,58);CheckScreen(View.Home);
        yield return Press(1279,56);yield return CaptureModal(Modal.Draw,"Recruit");
        yield return Press(112,408);yield return CaptureModal(Modal.Draw,"XiaBanner");
        yield return Press(109,614);yield return CaptureModal(Modal.Draw,"FinalBanner");
        yield return Press(154,799);yield return CaptureModal(Modal.Draw,"Rates");
        yield return Press(843,614);OverlayPanel.CaptureClock=0;
        yield return Press(1368,801);
        if(!DrawingMusic()||!game.PresentingDraw||store.Collection().stamps!=7)throw new Exception("delivery not committed");
        game.Draw(1);
        yield return CaptureDelivery();
        yield return CaptureModal(Modal.Draw,"TenDraw");
        c=store.Collection();
        foreach(var award in game.DrawResults){
            int id=award.item;
            if(id!=0&&id!=4&&(id<5||(id-5)%3!=2))throw new Exception("selected banner");
        }
        if(c.stamps!=7||game.DrawResults.Length!=10||(c.weapons|c.skins)==0)throw new Exception("ten draws");
        game.Draw(10);
        if(game.Collection.stamps!=7)throw new Exception("overspend");
        yield return Press(1055,808);
        if(store.Collection().stamps!=6||game.DrawResults.Length!=1)throw new Exception("single draw");
        yield return Press(1410,54);
        if(DrawingMusic()||game.PresentingDraw||game.modal!=Modal.Draw||store.Collection().stamps!=6)throw new Exception("skip");
        c=store.Collection();
        yield return Press(801,166);
        if(game.DrawResults.Length!=0||store.Collection().stamps!=6)throw new Exception("back to pool");
        game.Escape();yield return Press(1111,56);yield return CaptureModal(Modal.Characters,"Characters");
        yield return Press(230,810);
        if(store.Collection().levels[0]!=2||game.Collection.pages!=c.pages-5)throw new Exception("level up");
        game.Escape();
        var owned=store.Collection();owned.skins=7;owned.weapons=7;owned.revision++;
        store.SaveCollection(owned);game.Home();game.Open(Modal.Characters);
        yield return Press(876,810);yield return Press(459,810);
        if(!store.Collection().Dressed(0))throw new Exception("skin");
        owned=store.Collection();owned.skins=1023;owned.revision++;store.SaveCollection(owned);
        game.Home();game.Open(Modal.Characters);
        for(int suit=0;suit<10;suit++){
            if(!Ink.Tex("RainPostChibi/"+suit))throw new Exception("art "+suit);
            game.Dress(suit%3,suit);
            if(store.Collection().Equipped(suit%3)!=suit)throw new Exception("wardrobe "+suit);
        }
        foreach(int id in new[]{-1,0,3,6,9})yield return MenuRigPreview(id);
        game.Dress(0,-1);
        if(store.Collection().Dressed(0))throw new Exception("original");
        Debug.Log("WARDROBE_OK");
        game.Escape();game.StartMode(RunMode.Challenge);game.Travel(0);
        yield return Snap(View.Fight,"Original");
        if(game.fight.Ap!=4||game.fight.Manifest==""||!game.fight.UseTicket(0)||game.fight.Shield!=2)throw new Exception("bai skill");
        game.Home();game.StartMode(RunMode.Challenge);game.Equip(2);game.Travel(0);
        var f=game.fight;
        if(f.Shield!=6||f.Manifest!=""||f.Contents.Count!=0||f.Clue!=""||f.Marks[0]!="普通包装")throw new Exception("hidden mail");
        yield return Press(1480,311);yield return new WaitForSecondsRealtime(.3f);
        if(!Ink.Tex("RainPostChibi/8")||game.Collection.Equipped(2)!=8)throw new Exception("chibi");
        yield return Snap(View.Fight,"Sealed");
        game.battle.PickParcel(0);game.battle.Sign(true);
        yield return CaptureModal(Modal.Redirect,"Redirect");
        yield return Press(994,640);
        if(!f.Signed||f.Self||f.Redirects!=1)throw new Exception("redirect");
        game.Home();
        for(int seed=0;seed<60;seed++){
            var j=new Journey{partner=1,team=7,collection=owned};
            var x=new Combat(3,seed,Combat.StarterDeck,trip:j);
            x.Sign(0,false);
            if(x.Known[0]!=Combat.Black)continue;
            if(x.Hand.Count!=6||x.EnemyHp!=13)throw new Exception("xia bonus");
            Debug.Log("OFFICE_OK");yield break;
        }
        throw new Exception("no black");
    }
    IEnumerator ReadStory(){
        if(!ui.Reading)throw new Exception("missing story "+game.view);
        for(int i=0;i<230&&ui.Reading;i++){
            Ink.TestPointer=new Vector2(800,478);Ink.TestClick=true;
            yield return null;
        }
        Ink.TestPointer=null;
        if(ui.Reading)throw new Exception("story stalled");
        yield return null;
    }
    IEnumerator ModeTests(){
        var store=new DataManager(new PostStore(dbPath));
        yield return Press(320,584);
        yield return CaptureModal(Modal.Modes,"ModesLocked");
        yield return Press(1036,597);
        game.StartMode(RunMode.Challenge);
        if(game.Running||game.ChallengeUnlocked)throw new Exception("early challenge");
        yield return Press(560,597);
        CheckScreen(View.Intro);yield return ReadStory();
        yield return Snap(View.Map,"Story");
        game.ReturnHome();
        string old=game.available.id;
        yield return Snap(View.Home,"Continue");
        game.StartMode(RunMode.Story);game.ExitIntro(true);game.Travel(0);
        if(ConfirmClose())throw new Exception("close without prompt");
        yield return CaptureModal(Modal.QuitRun,"SavePrompt");
        game.Escape();game.Escape();yield return null;
        if(closing||game.view!=View.Fight||!game.PendingSave)throw new Exception("cancel exit");
        game.Escape();yield return Press(800,655);yield return Press(730,688);
        CheckScreen(View.Home);
        if(game.available.id!=old||game.available.phase!="Map")throw new Exception("discard");
        game.StartMode(RunMode.Story);game.ExitIntro(true);
        string replacement=game.run.id;
        game.Travel(0);game.Escape();yield return Press(800,655);yield return Press(1058,689);
        CheckScreen(View.Home);
        if(game.available.id!=replacement||game.available.phase!="Inside")throw new Exception("replace");
        yield return Press(320,666);
        BattleTest();game.TakeChoice();game.ReturnHome();
        if(game.available.step!=1||store.StoryCleared())throw new Exception("continue checkpoint");
        game.StartMode(RunMode.Story);
        game.ExitIntro(false);
        for(int level=0;level<8;level++){
            CheckScreen(View.Map);
            if(game.run.step!=level)throw new Exception("story step "+level);
            if(level==2){
                if(game.run.trip.team!=3||game.ChallengeUnlocked)throw new Exception("local recruitment");
                game.Equip(1);yield return Snap(View.Map,"Recruited");
            }
            if(ui.Reading)yield return ReadStory();
            game.Travel(level==2?1:0);
            if(level==1){
                yield return Press(984,43);
                if(game.modal!=Modal.None)throw new Exception("story map entry");
                if(!ui.Reading)throw new Exception("map interrupted dialogue");
            }
            if(level==1||level==7){
                yield return new WaitForSecondsRealtime(1.4f);
                yield return Snap(game.view,"Dialogue"+level);
            }
            yield return ReadStory();
            switch(game.view){
                case View.Fight:
                    if(level==1)yield return Snap(View.Fight,"StoryXia");
                    if(level==7)yield return Snap(View.Fight,"StoryFinal");
                    BattleTest();
                    if(game.view==View.Choose)game.TakeChoice();
                    if(game.view==View.Relic){game.Select(0);game.TakeChoice();}
                    break;
                case View.SideRules:
                    game.StartSide();
                    yield return Snap(View.Side,"MapButton");
                    yield return Press(1440,42);
                    yield return CaptureModal(Modal.RouteMap,"SideRoute");
                    float beforeMap=game.now;
                    yield return null;
                    if(game.now!=beforeMap)throw new Exception("map pause");
                    game.Escape();
                    game.side.Advance(35,0,-1);game.PaySide();game.BackToMap();break;
                case View.Station:game.Visit(level==3?-1:level==2?1:game.run.hp<game.run.trip.max?0:-1);break;
                default:throw new Exception("story node "+game.view);
            }
        }
        CheckScreen(View.Letter);
        yield return ReadStory();
        if(store.StoryCleared()||game.run.trip.enemy!=2)throw new Exception("before signature");
        game.SignLetter();yield return ReadStory();yield return Snap(View.End,"Story");Debug.Log("DIALOGUE_OK");
        game.Home();
        if(!store.StoryCleared()||!game.ChallengeUnlocked||game.available.id!=replacement||game.available.trip.team!=7)
            throw new Exception("permanent unlock or preserved slot");
        game.StartRequested();yield return CaptureModal(Modal.Modes,"ModesUnlocked");
        yield return Press(1036,597);game.Equip(2);yield return Snap(View.Map,"Challenge");
        game.ReturnHome();
        if(!game.ChallengeUnlocked||game.available.trip.mode!=RunMode.Challenge||game.available.trip.partner!=2)
            throw new Exception("persist challenge");
        game.Resume(game.available);game.Travel(0);CheckScreen(View.Fight);
        var fightBefore=game.fight;
        yield return Press(1263,42);
        yield return CaptureModal(Modal.RouteMap,"RoutePreview");
        float pausedAt=game.now;
        yield return Press(1040,163);
        yield return CaptureModal(Modal.RouteMap,"RouteTop");
        yield return Press(1310,565);
        if(game.now!=pausedAt||game.run.step!=0||game.modal!=Modal.RouteMap)throw new Exception("preview changed run");
        yield return Press(1310,785);
        CheckScreen(View.Fight);
        if(game.fight!=fightBefore||game.modal!=Modal.None)throw new Exception("preview return");
        Debug.Log("ROUTE_PREVIEW_OK");
        game.Home();game.StartMode(RunMode.Story);
        if(game.run.trip.team!=7)throw new Exception("replay roster");
        game.Home();
        Debug.Log("MODES_SAVE_OK");
    }
    static void CheckRenamedSave(){
        string root=Path.Combine(Path.GetTempPath(),Guid.NewGuid().ToString("N"));
        string fresh=Path.Combine(root,"雨停前");
        string previous=Path.Combine(root,"雨停前请签收","delivery-v3.sqlite");
        string current=Path.Combine(fresh,"delivery-v3.sqlite");
        Directory.CreateDirectory(fresh);
        if(SavePath(fresh)!=current)throw new Exception("new save path");
        var original=new DataManager(new PostStore(previous));
        var run=NightRoute.Start(88,RunMode.Story,false);
        run.deck.AddRange(new[]{26,27,28,29,30,31,32,33});
        run.trip.upgraded.Add(run.deck.Count-1);
        original.Start(run,false);
        var profile=original.Collection();
        profile.levels[0]=3;profile.stamps=6;profile.weapons=1;profile.skins=2;profile.revision++;
        original.SaveCollection(profile);
        var reopened=new DataManager(new PostStore(SavePath(fresh)));
        var result=reopened.Collection();
        var saved=reopened.Load();
        if(saved.deck[saved.trip.upgraded[0]]!=33||saved.deck.Count!=run.deck.Count)throw new Exception("052 save");
        if(reopened.Load()?.id!=run.id||result.levels[0]!=3||result.stamps!=6||result.weapons!=1||result.skins!=2)
            throw new Exception("old save compatibility");
        new DataManager(new PostStore(current)).Start(new Run(),false);
        if(SavePath(fresh)!=current)throw new Exception("prefer current save");
        File.Delete(previous);File.Delete(current);
        Directory.Delete(Path.GetDirectoryName(previous));Directory.Delete(fresh);Directory.Delete(root);
        Debug.Log("RENAME_OK");
    }

    IEnumerator RemovedRouteProof(){
        game.Home();
        game.StartRequested();
        yield return Press(600,730);
        if(game.Running||game.modal!=Modal.Modes)throw new Exception("removed route still active");
        yield return CaptureModal(Modal.Modes,"TwoModes");
        yield return Press(800,730);
        if(game.modal!=Modal.None||game.view!=View.Home)throw new Exception("centered back");
        var old=new Run{expanded=true,seed=214};
        new DataManager(new PostStore(dbPath)).Start(old,false);
        game.Home();
        if(game.available?.expanded!=true)throw new Exception("old save missing");
        yield return Press(320,667);
        CheckScreen(View.Home);
        if(game.available.id!=old.id)throw new Exception("old save modified");
        Debug.Log("REMOVED_ROUTE_OK");
    }
    AudioSource CheckMusic(string cue){
        if(MusicScene.Resolve(game)!=cue)throw new Exception("wrong track for "+game.view+" expected "+cue);
        foreach(var source in GetComponents<AudioSource>())
            if(source.clip && source.clip.name==cue && source.loop && source.isPlaying)return source;
        throw new Exception("missing playback "+cue);
    }
    bool DrawingMusic(){
        foreach(var source in GetComponents<AudioSource>())
            if(source.clip && source.clip.name=="Draw" && !source.loop)return source.isPlaying;
        throw new Exception("missing draw sound");
    }
    // Use only player-visible clues and the ordinary presenter commands.
    IEnumerator PublicRoute(){
        game.StartMode(RunMode.Story);
        game.ExitIntro(true);
        for(int floor=0;floor<StoryRoute.Length;floor++){
            if(game.view==View.End)break;
            CheckScreen(View.Map);
            game.Travel(floor==2||floor==5?1:0);
            yield return null;
            if(ui.Reading)yield return ReadStory();
            if(game.view==View.Station){
                if(floor==3){
                    if(game.run.trip.money>=Market.CharmPrice)game.Visit(Market.FlowerCharm);
                    game.Visit(-1);
                }else game.Visit(floor==2?1:game.run.hp<game.run.trip.max?0:3);
                continue;
            }
            CheckScreen(View.Fight);
            Combat f=game.fight;
            var b=game.battle;
            while(game.view==View.Fight&&!f.Done){
                if(f.Turn>40)throw new Exception("stalled route");
                int startHp=f.Hp;
                bool TryCard(int id,int target=-1){
                    int i=f.Hand.IndexOf(id);
                    if(i<0||f.CardBlock(i)!="")return false;
                    b.PickCard(i);
                    if(target>=0)b.PickParcel(target);
                    return true;
                }
                TryCard(5);
                int black=0;
                foreach(int item in f.Contents)if(item==Combat.Black)black++;
                int slot=f.Marks[0]=="医院邮戳"?1:0;
                if(!(black==2&&f.Clue.Contains("没有黑色信封"))){
                    if(f.TicketBlock()==""){b.Ticket();b.PickParcel(slot);}
                    else TryCard(3,slot);
                }
                if(f.Known[slot]==0)TryCard(4);
                bool keep=f.Known[slot]>1||f.Known[slot]==0&&f.Protected;
                b.PickParcel(slot);b.Sign(keep);
                yield return new WaitForSecondsRealtime(.26f);
                if(floor==0&&f.Turn==1){
                    yield return new WaitForSecondsRealtime(.68f);
                    yield return Snap(View.Fight,"Risk");
                }
                for(int n=0;n<18&&!f.Done;n++){
                    if(TryCard(5)||TryCard(13)||TryCard(26)||TryCard(27)||f.Bleed>=3&&TryCard(28))continue;
                    if(f.EnemyHp+f.EnemyShield<=6&&TryCard(1))continue;
                    if(f.EndTurnLoss>0&&(TryCard(29)||TryCard(8)||TryCard(30)||TryCard(2)))continue;
                    if(TryCard(6)||TryCard(7)||TryCard(1)||TryCard(28)||TryCard(30))continue;
                    break;
                }
                Debug.Log($"PUBLIC_PLAY {f.EnemyName} T{f.Turn} hp={startHp} parcel={slot+1} self={keep} enemy={f.EnemyHp} loss={f.EndTurnLoss}");
                if(!f.Done){
                    int expected=f.Hp-f.EndTurnLoss;
                    b.EndTurn();
                    if(f.Enemy==StoryRoute.Mirror&&f.Turn==1){
                        while(b.Strike!=null&&game.now-b.Strike.Start<.32f)yield return null;
                        yield return Snap(View.Fight,"MirrorCharge");
                    }
                    while(b.Strike!=null&&!b.Strike.Resolved)yield return null;
                    if(f.Hp!=expected)throw new Exception("turn loss mismatch");
                    while(b.Strike!=null)yield return null;
                }
            }
            while(game.view==View.Fight)yield return null;
            if(game.view==View.Choose){
                foreach(int id in new[]{29,26,27,8,30,6,7,28,13}){
                    int choice=Array.IndexOf(game.run.offers,id);
                    if(choice>=0){game.Select(choice);break;}
                }
                game.TakeChoice();
            }
            if(game.view==View.Relic){game.Select(0);game.TakeChoice();}
        }
        if(game.view!=View.End&&game.view!=View.Letter)throw new Exception("incomplete story route");
        Debug.Log("PUBLIC_ROUTE_OK "+game.view+" hp="+game.run.hp);
        game.Home();
        Application.Quit();
    }
    IEnumerator Exercise(){
        bool merged=Array.IndexOf(Environment.GetCommandLineArgs(),"-merge-preview")>=0;
        if(merged||Array.IndexOf(Environment.GetCommandLineArgs(),"-side-preview")>=0){
            yield return new WaitForSecondsRealtime(1);
            RegressionTests.RunAll();
            game.Home();
            yield return Press(940,50);
            if(!(game.Practice is HoistGame practiceHoist))throw new Exception("hoist practice");
            yield return Press(740,440);
            if(practiceHoist.Mode==HoistGame.Phase.Ready)throw new Exception("hoist release");
            game.Escape();
            yield return Press(1024,50);
            if(game.Practice==null)throw new Exception("practice entry");
            yield return null;
            yield return Snap(View.Home,"Depot");
            yield return Press(325,562);
            if(((DepotGame)game.Practice).Player!=38)throw new Exception("practice move");
            yield return Press(1150,643);
            if(((DepotGame)game.Practice).Player!=29)throw new Exception("practice undo");
            game.Escape();
            if(game.Practice!=null)throw new Exception("practice exit");
            game.StartMode(RunMode.Story);
            game.ExitIntro(true);
            var staging=game.run.Copy();
            staging.step=2;staging.trip.path[0]=staging.trip.path[1]=0;
            for(staging.seed=0;staging.seed<500;staging.seed++){
                if(NightRoute.Enter(staging,0).route=="Depot" &&
                   ((DepotGame)MiniGameManager.Start("Depot",NightRoute.Seed(staging,2))).Stage==1)break;
            }
            game.ToMap(staging);
            game.Travel(0);
            if(ui.Reading)yield return ReadStory();
            yield return Snap(View.SideRules,"Depot");
            yield return Press(800,739);
            yield return null;
            yield return Snap(View.Side,"Depot");
            var puzzle=(DepotGame)game.side;
            foreach(char key in "RDLUURRRDRD"){
                puzzle.Step(key=='R'?1:key=='L'?-1:key=='D'?9:-9);
                puzzle.Advance(.3,0,-1);
            }
            yield return null;
            yield return Snap(View.Side,"Done");
            yield return Press(800,529);
            yield return Snap(View.Receipt,"Depot");
            if(game.run.route!="Depot" || game.run.grade!="S" || game.run.step!=3)throw new Exception("depot payout");
            game.Home();game.StartRun(false);
            var hoistRun=game.run.Copy();hoistRun.route="Hoist";hoistRun.step=2;
            game.ToMap(hoistRun);game.StartSide();
            var lift=(HoistGame)game.side;
            game.Escape();
            game.Tick(1,false,false,0,-1,false,false);
            if(lift.Time!=0)throw new Exception("hoist pause");
            game.Escape();
            for(int n=0;n<HoistGame.Limit;n++){
                if(n==5)yield return Snap(View.Side,"Tower");
                int frames=0;
                while(Math.Abs(lift.Hook+lift.Velocity*HoistGame.Flight-lift.Center(lift.Landed,HoistGame.Flight))>3 && frames++<3000)
                    lift.Advance(.005,0,-1);
                lift.Drop();lift.Advance(1.4,0,-1);
            }
            game.Tick(.1f,false,false,0,-1,false,false);
            yield return Snap(View.Receipt,"Hoist");
            if(game.run.grade!="S")throw new Exception("hoist receipt");
            foreach(var route in new[]{"Sort","Van"}){
                var r=game.run.Copy();r.route=route;game.ToMap(r);game.StartSide();
                game.side.Advance(4,0,-1);
                yield return null;
                yield return Snap(View.Side);
                if(game.side is PostalVanGame van){
                    van.Advance(24,0,-1);
                    yield return null;
                    yield return Snap(View.Side,"Fast");
                }
                if(game.side is SortingGame sort){
                    while(!sort.returned && !sort.Finished) sort.Advance(.7,0,sort.Target);
                    yield return null;
                    yield return Snap(View.Side,"Return");
                }
            }
            Debug.Log("SIDE_PREVIEW_OK");
            if(merged){
                Debug.Log(CombatTests.Run());
                LayerTests.RunAll();NightTests.Run();
                game.Home();game.StartRun(false);game.ExitIntro(true);game.GoOut();
                yield return StrikePreview(4,0,true);
                game.Home();
                var db=new DataManager(new PostStore(dbPath));
                var cleared=NightRoute.Start(78,RunMode.Story,false);
                cleared.step=7;cleared.phase="Letter";cleared.trip.stop=Stop.Boss;
                cleared.trip.enemy=StoryRoute.MiSheng;cleared.win=true;
                db.Start(cleared,false);db.Finish(cleared);
                game.Home();game.StartMode(RunMode.Challenge);
                var map=NightRoute.Start(78,RunMode.Challenge,true);
                game.Resume(map);
                yield return Snap(View.Map,"Merged");
                yield return NightStrikeGallery(map);
                game.Home();
                Debug.Log("MERGE_PREVIEW_OK");
            }
            Application.Quit();yield break;
        }
        yield return new WaitForSecondsRealtime(4);
        Debug.Log("GUI frames "+paints);
        if(paints==0){Debug.LogError("No repaint");Application.Quit(1);yield break;}
        Debug.Log(CombatTests.Run());
        Debug.Log("V052_COMBAT_POOL_OK");

        LayerTests.RunAll();
        NightTests.Run();
        for(int n=1;n<=12;n++){
            for(int i=0;i<n;i++){
                float x=800+(i-(n-1)*.5f)*Mathf.Min(116,500f/Mathf.Max(1,n-1));
                if(FightView.HandSlot(n,new Vector2(x-60,801))!=i)throw new Exception("hand slot "+i+"/"+n);
            }
        }
        for(int i=1;i<=15;i++)if(!Ink.Tex("PostalCards/"+i))throw new Exception("missing card "+i);
        if(FightView.HandSlot(0,Vector2.zero)!=-1||FightView.HandSlot(5,new Vector2(800,580))!=-1)
            throw new Exception("outside fan");
        Debug.Log("REGRESSION_OK");
        if(Application.productName!="雨停前")throw new Exception("product title");
        CheckRenamedSave();
        yield return Snap(View.Title);
        var opening=CheckMusic("Theme");
        sound.SetMuted(true);
        yield return new WaitForSecondsRealtime(.25f);
        if(opening.volume!=0)throw new Exception("music mute");
        sound.SetMuted(false);
        yield return new WaitForSecondsRealtime(.25f);
        if(opening.volume<=0)throw new Exception("music unmute");
        sound.SetMuted(game.muted);
        int playhead=opening.timeSamples;
        // The opening click overlaps New Game, but must only dismiss the title.
        yield return Press(320,584);
        yield return Snap(View.Home);
        if(CheckMusic("Theme").timeSamples<playhead)throw new Exception("music restart on home");
        game.Escape();
        if(game.modal!=Modal.Settings)throw new Exception("settings shortcut");
        game.Escape();CheckScreen(View.Home);
        Debug.Log("TITLE_OK");
        if(Environment.GetEnvironmentVariable("POST_PUBLIC_ROUTE")=="1"){
            yield return PublicRoute();yield break;
        }
        yield return PosePreview();
        if(Environment.GetEnvironmentVariable("POST_RIG_ONLY")=="1"){
            var testStore=new DataManager(new PostStore(dbPath));
            var unlocked=testStore.Collection();
            unlocked.skins=1023;unlocked.revision++;testStore.SaveCollection(unlocked);
            game.Home();game.Open(Modal.Characters);
            foreach(int id in new[]{-1,0,3,6,9})yield return MenuRigPreview(id);
            Application.Quit();yield break;
        }
        if(!Ink.Tex("PostalCards/Abnormal"))throw new Exception("missing postal atlas");
        for(int i=16;i<=33;i++)if(!Ink.CardFace(i))throw new Exception("missing card "+i);
        game.StartRun(true);game.ExitIntro(true);yield return Snap(View.Map,"Night");CheckMusic("Map");
        var firstMap=game.run;
        Ink.TestPointer=new Vector2(1350,44);Ink.TestClick=true;
        yield return null;yield return null;
        if(game.modal!=Modal.Rules)throw new Exception("map handbook");
        yield return new WaitForEndOfFrame();
        var guide=ScreenCapture.CaptureScreenshotAsTexture();
        File.WriteAllBytes(Path.Combine(Application.dataPath,"..","MapGuide.png"),guide.EncodeToPNG());
        Destroy(guide);
        Ink.TestPointer=new Vector2(591,728);Ink.TestClick=true;
        yield return null;yield return null;
        if(game.modal!=Modal.Rules)throw new Exception("guide switch");
        game.Escape();Ink.TestPointer=Vector2.zero;
        CheckScreen(View.Map);
        game.Open(Modal.Deck);yield return CaptureModal(Modal.Deck,"Deck052");
        yield return Press(853,740);yield return CaptureModal(Modal.Rules,"Codex052");
        yield return Press(1240,430);yield return Press(1240,430);
        yield return Press(1081,442);yield return CaptureModal(Modal.Rules,"Cards052");
        game.Escape();CheckScreen(View.Map);
        Debug.Log("GUIDE_OK");
        foreach(int level in new[]{6,11,14,15}){
            var map=firstMap.Copy();map.step=level;
            game.Resume(map);yield return Snap(View.Map,"Level"+(level+1));
        }
        game.Resume(firstMap);
        Ink.TestPointer=new Vector2(1380,788);Ink.TestClick=true;
        yield return null;yield return null;Ink.TestPointer=Vector2.zero;
        yield return Snap(View.Map,"Team");
        yield return Press(1080,613);
        yield return CaptureModal(Modal.Inventory,"EmptyInventory");
        game.Escape();CheckScreen(View.Map);
        var packed=firstMap.Copy();
        packed.trip.charms.Clear();packed.trip.items.Clear();
        for(int i=8;i<15;i++)packed.trip.charms.Add(i);
        packed.trip.items.AddRange(new[]{0,3,7});
        packed.relic=2;packed.trip.flowerCharm=packed.trip.newspaper=true;
        game.Resume(packed);
        yield return Press(1380,788);
        yield return Press(1080,613);
        yield return Press(590,320);
        yield return CaptureModal(Modal.Inventory,"Inventory");
        void ExpectEffect(string text){
            if(!Array.Exists(UnityEngine.Object.FindObjectsOfType<TMPro.TextMeshProUGUI>(),t=>t.isActiveAndEnabled&&t.text==text))
                throw new Exception("Missing inventory effect "+text);
        }
        ExpectEffect(NightData.Effects[10]);
        yield return Press(590,470);
        ExpectEffect(Catalog.Relics[2].description);
        yield return Press(290,684);
        ExpectEffect(NightData.Effects[0]);
        if(game.run.trip.items.Count!=3||game.run.trip.charms.Count!=7||game.run.relic!=2)throw new Exception("inventory mutated");
        yield return Press(1150,725);
        CheckScreen(View.Map);
        yield return Press(1080,613);
        if(game.modal!=Modal.Inventory)throw new Exception("inventory reopen");
        yield return Press(1350,140);
        CheckScreen(View.Map);
        game.Resume(firstMap);
        Debug.Log("INVENTORY_OK");
        game.Travel(1);yield return Snap(View.Fight,"Night");CheckMusic("Battle");
        Ink.TestPointer=new Vector2(800,39);
        yield return null;yield return Snap(View.Fight,"Skill");
        ExpectEffect(game.fight.SkillName);
        ExpectEffect(game.fight.SkillEffect);
        Ink.TestPointer=Vector2.zero;
        yield return null;yield return new WaitForEndOfFrame();
        if(Array.Exists(UnityEngine.Object.FindObjectsOfType<TMPro.TextMeshProUGUI>(),t=>t.isActiveAndEnabled&&t.text==game.fight.SkillName))
            throw new Exception("enemy tooltip remained visible");
        Debug.Log("SKILL_HOVER_OK");
        var demo=game.run.Copy();demo.phase="Inside";demo.trip.stop=Stop.Shop;demo.trip.money=198;
        game.Resume(demo);yield return Snap(View.Station,"Shop");CheckMusic("Florist");
        yield return Press(1009,780);
        yield return Press(310,278);
        yield return Snap(View.Station,"Removal");
        if(game.run.deck.Count!=demo.deck.Count||game.run.trip.money!=198)throw new Exception("removal preview");
        yield return Press(1000,805);
        captureStrike=true;
        game.Resume(demo);
        for(int j=0;j<15;j++)yield return null;
        yield return Snap(View.Station,"Blink");
        captureStrike=false;
        game.Visit(0);game.Home();game.Resume(game.available);
        if(game.run.trip.items.Count!=1||game.run.trip.sold!=1)throw new Exception("shop load");
        int coins=game.run.trip.money;
        game.Visit(0);
        if(game.run.trip.money!=coins)throw new Exception("duplicate purchase");
        game.Visit(-1);game.Home();game.Resume(game.available);CheckScreen(View.Map);
        demo=game.run.Copy();demo.phase="Inside";demo.trip.stop=Stop.Boss;demo.trip.enemy=8;
        demo.trip.team=7;demo.trip.partner=2;demo.deck=new System.Collections.Generic.List<int>{1,2,3,21,25};
        game.Resume(demo);yield return Snap(View.Fight,"Umbrella");CheckMusic("Boss");
        for(int enemy=3;enemy<8;enemy++){
            var test=demo.Copy();test.trip.enemy=enemy;game.Resume(test);
            yield return Snap(View.Fight,"Mob"+enemy);
        }
        for(int row=0;row<2;row++){
            var mail=demo.Copy();
            mail.deck=new System.Collections.Generic.List<int>();
            for(int k=0;k<5;k++)mail.deck.Add(16+row*5+k);
            game.Resume(mail);yield return Snap(View.Fight,"Mail"+row);
        }
        var mirror=demo.Copy();
        mirror.trip.stop=Stop.Elite;mirror.trip.enemy=StoryRoute.Mirror;
        mirror.trip.upgraded.Add(0);game.Resume(mirror);yield return Snap(View.Fight,"Mirror");CheckMusic("Elite");
        var gift=demo.Copy();gift.trip.stop=Stop.Gift;gift.trip.variant=1;gift.tickets=3;
        game.Resume(gift);yield return Snap(View.Station,"FullTickets");
        yield return Press(1050,572);CheckScreen(View.Station);
        if(game.run.step!=gift.step||game.run.tickets!=3)throw new Exception("full ticket consumed");
        var cafe=demo.Copy();cafe.trip.stop=Stop.Phone;cafe.hp=cafe.trip.max-2;cafe.tickets=2;
        game.Resume(cafe);yield return Snap(View.Station,"CafeCaps");
        cafe=cafe.Copy();cafe.hp=35;
        game.Resume(cafe);yield return Snap(View.Station,"Cafe");CheckMusic("Cafe");
        yield return Press(1375,350);yield return Press(240,280);yield return Snap(View.Station,"Boost");
        yield return Press(1280,801);
        if(game.run.trip.upgraded.Count!=1)throw new Exception("cafe upgrade");
        Debug.Log("NIGHT_SHOP_OK");
        RegressionTests.RunAll();
        for(int branch=2;branch<=3;branch++){
            game.StartRun(false);yield return Snap(View.Intro);
            var r=game.run.Copy();r.seed=214;r.ev=1;game.ToMap(r);yield return Snap(View.Map);
            game.GoOut();game.Escape();game.Escape();game.Home();game.Resume(game.available);
            yield return Snap(View.Fight);
            Ink.TestPointer=new Vector2(850,801);
            yield return Snap(View.Fight,"Hover");
            Ink.TestClick=true;
            yield return null;yield return null;
            if(game.battle.aim!=3||game.fight.Hand.Count!=5)throw new Exception("overlap target");
            Ink.TestPointer=new Vector2(798,801);Ink.TestClick=true;
            yield return null;yield return null;
            if(game.fight.Shield!=5||game.fight.Hand.Count!=4||game.battle.aim!=-1)
                throw new Exception("expected one defensive card");
            Ink.TestPointer=Vector2.zero;
            yield return new WaitForSecondsRealtime(.38f);
            yield return Snap(View.Fight,"Burn");
            yield return new WaitForSecondsRealtime(.14f);
            yield return Snap(View.Fight,"Sparks");
            game.Home();game.Resume(game.available);

            int played=0;
            bool enemy=false;
            void Record(int id,int slot,int count,bool hit){played++;enemy=hit;}
            game.battle.CardPlayed+=Record;
            IEnumerator Tap(int x,int y){
                Ink.TestPointer=new Vector2(x,y);
                Ink.TestClick=true;
                yield return null;
                yield return null;
                Ink.TestPointer=Vector2.zero;
                yield return new WaitForSecondsRealtime(.24f);
            }
            yield return Tap(1480,311);
            yield return Snap(View.Fight,"Mail");
            yield return Tap(1490,133);
            yield return Tap(850,801);
            if(played!=0||game.battle.aim!=3)throw new Exception("inspection selection");
            yield return Tap(1350,239);
            if(played!=1||enemy||game.fight.Known[0]==0)throw new Exception("inspection cast");
            yield return Tap(1350,311);
            yield return Tap(1480,503);
            if(!game.fight.Signed||game.fight.Self)throw new Exception("forward parcel");
            yield return Tap(570,801);
            if(played!=2||!enemy)throw new Exception("attack destination");
            yield return Snap(View.Fight,"Center");
            yield return new WaitForSecondsRealtime(.32f);
            yield return Snap(View.Fight,"Hit");
            yield return Tap(630,801);
            if(played!=3||!enemy)throw new Exception("second attack");
            game.battle.PickCard(0);
            if(played!=3)throw new Exception("blocked play triggered effect");
            game.battle.CardPlayed-=Record;
            Ink.TestPointer=null;
            game.Home();game.Resume(game.available);
            if(branch==2){
                yield return StrikePreview(0,5);
                yield return StrikePreview(3,18);
                yield return StrikePreview(4,0);
                yield return StrikePreview(4,0,true);
            }
            Debug.Log("EMBER_OK");
            Debug.Log("FAN_OK");
            BattleTest();yield return Snap(View.Choose);game.TakeChoice();
            game.GoOut();yield return Snap(View.Event);game.EventPick(true);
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
            game.GoOut();yield return Snap(View.Fight,"Station");BattleTest();game.Select(0);game.TakeChoice();yield return Snap(View.Relic);yield return RelicHoverTest();
            game.Select(0);game.TakeChoice();game.GoOut();yield return Snap(View.Fight,"Boss");BattleTest();game.Home();game.Resume(game.available);yield return Snap(View.Letter);
            game.SignLetter();yield return Snap(View.End);
            yield return Press(525,665);CheckScreen(View.Map);
            if(game.run.trip.mode!=RunMode.Challenge)throw new Exception("legacy result challenge");
            if(branch==2){
                var before=game.run;
                yield return NightStrikeGallery(before);
                foreach(int index in new[]{1,6,8,9,15}){
                    var detour=before.Copy();detour.step=index;detour.tickets=1;
                    int lane=0;
                    while(NightRoute.Kind(detour,index,lane)<Stop.Booth)lane++;
                    while(!NightRoute.Edge(detour,index,detour.trip.path[index-1],lane))detour.trip.path[index-1]++;
                    game.Resume(NightRoute.Enter(detour,lane));yield return null;
                    yield return Snap(View.Station,game.run.trip.stop.ToString());
                    if(index==1){
                        yield return Press(301,798);
                        if(game.run.trip.LetterCount!=1)throw new Exception("letter choice");
                        yield return Press(920,528);
                    }
                    if(index==6){
                        yield return Press(990,651);yield return Snap(View.Station,"Read");
                        yield return Press(989,722);
                        var answers=new ArchiveQuiz(NightRoute.Seed(detour,index));answers.Start();answers.Tick(12);
                        for(int i=0;i<3;i++){
                            yield return Press(940,360+answers.Target*109);answers.Match(answers.Target);
                        }
                        yield return Snap(View.Station,"ArchiveScore");yield return Press(976,652);
                        if(game.run.trip.charms.Count!=1)throw new Exception("library reward");
                    }
                    if(index==8){
                        yield return Press(859,722);
                        if(game.run.tickets!=0)throw new Exception("fog clue");
                        yield return Press(880,411+87*Detours.Answer(game.run));
                    }
                    if(index==8){
                        CheckScreen(View.Map);
                        yield return Snap(View.Map,"AfterFog");
                        int box=0;
                        while(NightRoute.Kind(game.run,9,box)!=Stop.Mailbox)box++;
                        if(!NightRoute.Open(game.run,box))throw new Exception("missing mailbox exit");
                    }
                    if(index==9){yield return Press(830,294);yield return Press(1260,712);}
                    if(index==15)yield return Press(1367,387);
                    CheckScreen(View.Map);
                    if(game.run.step!=index+1)throw new Exception("detour "+index);
                }
                Debug.Log("DETOUR_UI_OK");
                var inspectRoute=before.Copy();inspectRoute.step=5;game.Resume(inspectRoute);
                Ink.TestPointer=new Vector2(560,652);
                yield return null;yield return Snap(View.Map,"RouteHover");
                if(game.run.step!=5||game.view!=View.Map)throw new Exception("hover moved player");
                Ink.TestPointer=Vector2.zero;
                yield return Press(560,652);yield return Snap(View.Map,"RouteChoice");
                yield return Press(1350,44);yield return CaptureModal(Modal.Rules,"RouteSymbols");
                game.Escape();yield return null;
                foreach(int level in new[]{4,12,16}){
                    var map=before.Copy();map.step=level;
                    var kind=level==4?Stop.Apartment:level==12?Stop.Warehouse:Stop.Tower;
                    int lane=0;
                    while(NightRoute.Kind(map,level,lane)!=kind)lane++;
                    while(!NightRoute.Open(map,lane))map.trip.path[level-1]++;
                    game.Resume(map);yield return Snap(View.Map,"New"+level);
                    if(level==12){
                        yield return Press(984,652);
                        yield return Snap(View.Map,"WarehouseRoute");
                    }
                    game.Resume(NightRoute.Enter(map,lane));
                    if(level==4){
                        yield return Press(1220,708);yield return Snap(View.Station,"Apartment");
                        var doors=new ApartmentDelivery(NightRoute.Seed(map,4));doors.Start();
                        for(int i=0;i<4;i++){
                            int room=doors.Target;doors.Deliver(room);
                            yield return Press(222+253*(room%3),300+131*(3-room/3));
                        }
                        yield return Snap(View.Station,"ApartmentClear");
                    }else{
                        if(level==16){game.fight.Sign(0,true);game.fight.EndTurn();}
                        yield return Press(1460,320);yield return new WaitForSecondsRealtime(.35f);
                        yield return Snap(View.Fight,level==12?"Warehouse":"Tower");
                        if(level==12){
                            yield return Press(1300,395);yield return Press(1460,498);
                            if(game.fight.FirstParcel!=3||game.fight.Signed)throw new Exception("warehouse first");
                            yield return Press(1300,240);yield return Press(1270,498);
                            if(!game.fight.Signed)throw new Exception("warehouse second");
                        }
                    }
                }
                game.Resume(before);Debug.Log("CHALLENGE_UI_OK");
            }
            game.Home();if(game.available!=null)throw new Exception("save retained");
            game.ShowHistory();yield return Snap(View.History);
            if(game.history.Count!=branch-1)throw new Exception("history");
            game.Home();
        }
        // Separate the completed legacy runs from the fresh-profile lock tests.
        if(!game.ChallengeUnlocked)throw new Exception("legacy signature");
        File.Move(dbPath,dbPath+".completed");
        var fixture=Environment.GetEnvironmentVariable("RAINPOST_LEGACY_FIXTURE");
        if(!string.IsNullOrEmpty(fixture)){
            File.Copy(fixture,dbPath);
            game.Home();
            if(!game.ChallengeUnlocked)throw new Exception("legacy migration "+game.loadError);
            game.Home();
            game.StartRequested();yield return CaptureModal(Modal.Modes,"LegacyUnlocked");
            yield return Press(1036,597);CheckScreen(View.Map);
            if(game.run.trip.mode!=RunMode.Challenge||game.run.trip.Length!=Journey.ExtendedFloors||game.run.trip.team!=7)
                throw new Exception("migrated challenge");
            File.Move(dbPath,dbPath+".migrated");
            Debug.Log("LEGACY_MIGRATION_OK");
        }
        game.Home();
        yield return ModeTests();
        yield return OfficeTests();
        yield return RemovedRouteProof();
        Debug.Log("MUSIC_OK");Debug.Log("SMOKE_OK");Application.Quit();
    }
 }
}
#endif
