using System;
using System.Collections.Generic;
using UnityEngine;
using static RainPost.Ink;

namespace RainPost
{
    public sealed class UIManager
    {
        readonly GameManager game;
        readonly PostViews pages;
        readonly OverlayPanel overlayPanel;
        readonly StoryPanel story;
        readonly NightPanel night;
        public bool Reading=>story.Reading;
        readonly Dictionary<View,Action> screens = new Dictionary<View,Action>();
        readonly Dictionary<Type, Func<IMiniGame,Action<bool>>> panels = new Dictionary<Type, Func<IMiniGame,Action<bool>>>();
        Action<bool> mini;
        Action drawScreen;
        float paidAt=-10;
        int gain,previous;
        string runID;

        public void RegisterMini<T>(Func<T,Action<bool>> create) where T : IMiniGame
            => panels.Add(typeof(T), model => create((T)model));

        public UIManager(GameManager game, Texture2D[] cast)
        {
            this.game = game;
            pages = new PostViews(game,cast);
            overlayPanel = new OverlayPanel(pages);
            story=new StoryPanel(pages);
            var fight = new FightView(game,pages);
            var menu=new MainMenuPanel(pages);
            Register(View.Title,menu.Title);
            Register(View.Home,menu.Draw);
            Register(View.Intro, new DialoguePanel(pages).Draw);
            night=new NightPanel(pages);
            var oldMap=new MapPanel(pages);
            Register(View.Map,()=>{if(game.run.trip==null)oldMap.Draw();else night.DrawMap();});
            Register(View.Station,night.Draw);
            Register(View.Fight, fight.DrawFight);
            Register(View.Event, new EventPanel(pages).Draw);
            Register(View.Choose, new RewardPanel(pages).Draw);
            Register(View.Relic, new RewardPanel(pages).Draw);
            Register(View.SideRules, new SideRulesPanel(pages).Draw);
            Register(View.Side, () => mini(Active));
            Register(View.Receipt, new ReceiptPanel(pages).Draw);
            Register(View.Letter, new LetterPanel(pages).Draw);
            Register(View.End, new ResultPanel(pages).Draw);
            Register(View.History, new HistoryPanel(pages).Draw);
            RegisterMini<SortingGame>(model => new SortingPanel(model).Draw);
            RegisterMini<PostalVanGame>(model => new PostalVanPanel(model).Draw);
            game.UI.ScreenChanged += Activate;
            Activate(game.view);
        }

        void Activate(View screen)
        {
            var trip=game.run?.trip;
            if(trip!=null){
                gain=screen!=View.Station&&runID==game.run.id?trip.money-previous:0;
                previous=trip.money;runID=game.run.id;
                if(gain>0)paidAt=game.now;
            }else {runID=null;gain=0;}
            mini = screen == View.Side ? panels[game.side.GetType()](game.side) : null;
            drawScreen = screens[screen];
            story.Enter(screen);
        }
        public void Register(View screen, Action draw) => screens.Add(screen, draw);

        public void Render()
        {
            Begin();
            var overlay = game.modal;
            if(overlay==Modal.Characters||overlay==Modal.Draw||overlay==Modal.Bag){
                Active=!game.Busy;
                overlayPanel.Draw();
                End();
                return;
            }
            Active = overlay == Modal.None && !game.finishing && !game.Busy;
            if(overlay==Modal.RouteMap){
                Active=!game.Busy;
                night.DrawMap(true);
                End();return;
            }
            bool route=game.Running&&game.run.trip!=null&&(Reading||game.view!=View.Map);
            if(Reading){
                if(route&&Active&&(story.ShowControls&&Click(950,14,74,75)||Input.GetKeyDown(KeyCode.Tab))){
                    game.Open(Modal.RouteMap);Active=false;
                }
                story.Draw();
                if(route&&overlay==Modal.None&&story.ShowControls)Shortcut(950,14,"map","Tab");
                if(overlay!=Modal.None){Active=!game.Busy;overlayPanel.Draw();}
                End();return;
            }
            if(game.view!=View.Title)pages.Background();
            drawScreen();
            if(gain>0&&game.now-paidAt<1.3f&&overlay==Modal.None){
                float age=game.now-paidAt;
                for(int i=0;i<9;i++){
                    float p=Mathf.SmoothStep(0,1,Mathf.Clamp01((age-.04f*i)*1.65f));
                    if(p<=0||p>=1)continue;
                    float x=Mathf.Lerp(783+i*12,515,p),y=Mathf.Lerp(414,50,p)-Mathf.Sin(p*Mathf.PI)*(90+i*9);
                    Box(x-12,y-12,24,24,Gold,12);Star(x,y,9,Night);
                }
                Box(450,24,196,54,Night,8);Txt(393,25,305,56,"星邮币  +"+gain,22,Gold);
            }
            int mapX=game.view==View.Fight?1226:game.view==View.Station?1315:1405;
            if(route&&overlay==Modal.None&&Shortcut(mapX,14,"map","Tab",KeyCode.Tab))game.Open(Modal.RouteMap);
            if(game.Running&&Shortcut(1496,14,"pause","Esc"))game.Open(Modal.Pause);
            if(game.toastEnd>game.now&&game.modal==Modal.None){
                float w=Mathf.Min(1100,60+game.toast.Length*24);
                Box(800-w/2,97,w,52,Fade(Black,.98f),12);
                Txt(800-w/2,97,w,52,game.toast,21,Gold);
            }
            if(overlay!=Modal.None){Active=!game.Busy;overlayPanel.Draw();}
            End();
        }
    }
}
