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
        readonly Dictionary<View,Action> screens = new Dictionary<View,Action>();
        readonly Dictionary<Type, Func<IMiniGame,Action<bool>>> panels = new Dictionary<Type, Func<IMiniGame,Action<bool>>>();
        Action<bool> mini;
        Action drawScreen;

        public void RegisterMini<T>(Func<T,Action<bool>> create) where T : IMiniGame
            => panels.Add(typeof(T), model => create((T)model));

        public UIManager(GameManager game, Texture2D[] cast)
        {
            this.game = game;
            pages = new PostViews(game,cast);
            overlayPanel = new OverlayPanel(pages);
            var fight = new FightView(game,pages);
            Register(View.Home, new MainMenuPanel(pages).Draw);
            Register(View.Intro, new DialoguePanel(pages).Draw);
            Register(View.Map, new MapPanel(pages).Draw);
            Register(View.Fight, fight.DrawFight);
            var stops=new NightPanel(pages);
            Register(View.Flower, stops.Draw);
            Register(View.Cafe, stops.Draw);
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
            mini = screen == View.Side ? panels[game.side.GetType()](game.side) : null;
            drawScreen = screens[screen];
        }
        public void Register(View screen, Action draw) => screens.Add(screen, draw);

        public void Render()
        {
            Begin();
            var overlay = game.modal;
            Active = overlay == Modal.None && !game.finishing && !game.Busy;
            pages.Background();
            drawScreen();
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
