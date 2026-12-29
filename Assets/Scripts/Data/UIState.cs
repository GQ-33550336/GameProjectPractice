using System;

namespace RainPost
{
    public enum View {Home,Intro,Map,Fight,Choose,Relic,Event,SideRules,Side,Receipt,Letter,End,History,Station,Title,Flower,Cafe}
    public enum Modal {None,Pause,Rules,QuitRun,Modes,Problem,Deck,Credits,Characters,Bag,Draw,Settings,Redirect,RouteMap,Inventory}

    public sealed class UIState
    {
        public View Screen { get; private set; }
        public Modal Overlay { get; private set; }
        public Modal Previous { get; private set; }
        public int Preview { get; internal set; }
        public int Choice { get; internal set; } = -1;
        public int Dialog { get; internal set; }
        public int HistoryPage { get; internal set; }
        public int Aim { get; internal set; } = -1;
        public int Parcel { get; internal set; } = -1;
        public event Action<View> ScreenChanged;
        public event Action<Modal> OverlayChanged;

        internal void Show(View screen, int preview)
        {
            Screen = screen;
            Previous = Modal.None;
            Preview = preview;
            Choice = Aim = Parcel = -1;
            Dialog = HistoryPage = 0;
            SetOverlay(Modal.None);
            ScreenChanged?.Invoke(screen);
        }

        internal void SetOverlay(Modal value, bool remember = false)
        {
            if (Overlay == value) return;
            if (remember) Previous = Overlay;
            Overlay = value;
            OverlayChanged?.Invoke(value);
        }
    }
}
