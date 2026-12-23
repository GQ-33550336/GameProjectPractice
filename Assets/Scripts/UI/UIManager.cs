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
        readonly Dictionary<View,Action> screens = new Dictionary<View,Action>();
        readonly Dictionary<Type, Func<IMiniGame,Action<bool>>> panels = new Dictionary<Type, Func<IMiniGame,Action<bool>>>();
        Action<bool> mini;

        public void RegisterMini<T>(Func<T,Action<bool>> create) where T : IMiniGame
            => panels.Add(typeof(T), model => create((T)model));

        public UIManager(GameManager game, Texture2D[] cast)
        {
            this.game = game;
            pages = new PostViews(game,cast);
            var fight = new FightView(game,pages);
            Register(View.Home, pages.Menu);
            Register(View.Intro, pages.Story);
            Register(View.Map, pages.Map);
            Register(View.Fight, fight.DrawFight);
            Register(View.Event, pages.EventPage);
            Register(View.Choose, pages.Reward);
            Register(View.Relic, pages.Reward);
            Register(View.SideRules, pages.SideRules);
            Register(View.Side, () => mini(Active));
            Register(View.Receipt, pages.Receipt);
            Register(View.Letter, pages.Letter);
            Register(View.End, pages.Result);
            Register(View.History, pages.History);
            RegisterMini<SortingGame>(model => new SortingPanel(model).Draw);
            RegisterMini<PostalVanGame>(model => new PostalVanPanel(model).Draw);
            game.ScreenChanged += screen => mini = screen == View.Side ? panels[game.side.GetType()](game.side) : null;
        }
        public void Register(View screen, Action draw) => screens.Add(screen, draw);

        public void Render()
        {
            Begin();
            var overlay = game.modal;
            Active = overlay == Modal.None && !game.finishing && !game.Busy;
            pages.Background();
            screens[game.view]();
            if(game.Running&&Btn(1502,24,66,56,"","pause",0,true,27))game.Open(Modal.Pause);
            if(game.toastEnd>game.now&&game.modal==Modal.None){
                float w=Mathf.Min(1100,60+game.toast.Length*24);
                Box(800-w/2,97,w,52,Fade(Black,.98f),12);
                Txt(800-w/2,97,w,52,game.toast,21,Gold);
            }
            if(overlay!=Modal.None){Active=!game.Busy;pages.Overlay();}
            End();
        }
    }
}
