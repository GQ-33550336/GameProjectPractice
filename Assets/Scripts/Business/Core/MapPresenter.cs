namespace RainPost
{
    public sealed class MapPresenter
    {
        readonly GameManager game;
        Run Run => game.run;
        public MapPresenter(GameManager game) => this.game = game;
        int Active => Run.Flower?6:Run.Mirror?7:Run.Cafe?8:Run.step>=3?Run.step+1:Run.step;
        public bool Branch => Active==2;
        static int Rank(int i) => i==6?2:i==2||i==3?3:i==4?4:i==7?5:i==8?6:i==5?7:i;
        public int Focus => Branch ? game.preview : Active;
        public bool Selectable(int index) => index == Active || Branch && index == 3;
        public bool Visited(int index) => Rank(index) < Rank(Active) &&
            !(index == 2 && Run.route == "Van" || index == 3 && Run.route == "Sort");

        public bool Highlight(int from, int to)
        {
            int skipped = Run.route == "Van" || Branch && Focus == 3 ? 2 : 3;
            return Rank(to)<=Rank(Active) && from != skipped && to != skipped;
        }

        public void Select(int index)
        {
            if (!Selectable(index)) return;
            game.PreviewRoute(index);
            game.Sfx("select");
        }
    }
}
