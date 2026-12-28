using System.IO;
using UnityEngine;

namespace RainPost
{
    // Scene composition root. Keep the original script GUID and cast references.
    public partial class RainGame : MonoBehaviour
    {
        public Texture2D[] cast;
        GameManager game;
        UIManager ui;
        PostAudio sound;
        string dbPath;

        // Windows uses the product name for the save directory. Keep the original
        // SQLite database (and its journal) in place for returning players.
        static string SavePath(string directory){
            const string file="delivery-v3.sqlite";
            string current=Path.Combine(directory,file);
            string previous=Path.Combine(directory,"..","雨停前请签收",file);
            return !File.Exists(current)&&File.Exists(previous)?Path.GetFullPath(previous):current;
        }

        void Awake()
        {
            Application.targetFrameRate = 60;
            QualitySettings.vSyncCount = 0;
            var config = Resources.Load<GameConfig>("GameConfig");
            GameRules.Install(config.cards,config.enemies,config.relics,config.events);
            bool verify=System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-rainpost-verify")>=0;
            dbPath = verify ? Path.Combine(Path.GetTempPath(),System.Guid.NewGuid()+".sqlite") : SavePath(Application.persistentDataPath);
            ConfigureTesting();
            sound = new PostAudio(gameObject);
            game = new GameManager(new DataManager(new PostStore(dbPath)), sound, PlayerPrefs.GetInt("Mute", 0) == 1,showTitle:true);
            game.MuteChanged += muted => { PlayerPrefs.SetInt("Mute", muted ? 1 : 0); PlayerPrefs.Save(); };
            AudioListener.volume=PlayerPrefs.GetInt("PostVolume",100)/100f;
#if !RAINPOST_TESTS && !UNITY_EDITOR
            if(PlayerPrefs.HasKey("PostWidth")){
                int width=PlayerPrefs.GetInt("PostWidth");
                Screen.SetResolution(width,width*9/16,PlayerPrefs.GetInt("PostFull")==1);
            }
#endif
            Ink.Setup(transform);
            Ink.Cue = sound.Play;
            ui = new UIManager(game,cast);
            if(!Application.isEditor)Application.wantsToQuit+=ConfirmClose;
            StartTests();
            if(verify)StartCoroutine(VerifyLaunch());
        }

        System.Collections.IEnumerator VerifyLaunch(){
            Application.runInBackground=true;
            yield return new WaitForEndOfFrame();
            yield return new WaitForSecondsRealtime(2);
            if(game.view!=View.Title||game.modal!=Modal.None){Application.Quit(1);yield break;}
            Debug.Log("RAINPOST_TITLE_OK "+Application.version);
            if(System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"-capture-opening")>=0){
                string folder=Path.Combine(Path.GetTempPath(),"RainPostOpening-"+System.Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(folder);
                foreach(var screen in new[]{View.Title,View.Home}){
                    if(screen==View.Home)game.Home();
                    yield return null;
                    yield return new WaitForEndOfFrame();
                    if(game.view!=screen){Application.Quit(1);yield break;}
                    var shot=ScreenCapture.CaptureScreenshotAsTexture();
                    File.WriteAllBytes(Path.Combine(folder,screen+".png"),shot.EncodeToPNG());
                    Destroy(shot);
                }
                Debug.Log("RAINPOST_OPENING_OK "+folder);
            }
            Application.Quit();
        }
        partial void ConfigureTesting();
        partial void StartTests();
        bool closing;
        bool ConfirmClose()
        {
            if(!game.Running||!game.PendingSave)return true;
            if(game.Busy||game.finishing||game.modal==Modal.Problem||game.modal==Modal.Redirect)return false;
            closing=true;
            game.Open(Modal.QuitRun);
            return false;
        }
        void OnDestroy() { Application.wantsToQuit-=ConfirmClose; sound?.Dispose(); Ink.Dispose(); }
        void OnApplicationFocus(bool focused) => game?.OnApplicationFocus(focused);

        void Update()
        {
            bool driving = game.side is PostalVanGame;
            bool left = Input.GetKeyDown(KeyCode.A) || driving && Input.GetKeyDown(KeyCode.LeftArrow);
            bool right = Input.GetKeyDown(KeyCode.D) || driving && Input.GetKeyDown(KeyCode.RightArrow);
            int button = left ? 0 : Input.GetKeyDown(KeyCode.S) ? 1 : right ? 2 : -1;
            float delta=Time.unscaledDeltaTime;
#if RAINPOST_TESTS
            if (captureStrike) delta=1f/30;
#endif
            if(!ui.Reading||game.modal!=Modal.None||game.Busy||Input.GetKeyDown(KeyCode.Escape))
                game.Tick(delta, Input.GetKeyDown(KeyCode.Escape), Input.GetKeyDown(KeyCode.M),
                (right ? 1 : 0) - (left ? 1 : 0), button, Input.GetMouseButtonDown(1), Input.GetKeyDown(KeyCode.Space));
            if(closing && game.modal!=Modal.QuitRun && game.modal!=Modal.Problem){
                closing=false;
                if(game.view==View.Home)Application.Quit();
            }
        }

        void LateUpdate()
        {
            ui.Render();
            // Dialogue can suspend gameplay ticks. Audio still follows the visible scene.
            sound.Tick(Time.unscaledDeltaTime, MusicScene.Resolve(game), game.modal != Modal.None, ui.DeliveryMusic);
#if RAINPOST_TESTS
            paints++;
#endif
        }
    }
}
