namespace RainPost
{
    public sealed class MapPresenter
    {
        readonly GameManager game;
        Run Run => game.run;
        public MapPresenter(GameManager game) => this.game = game;
        int Active => Run.step >= 3 ? Run.step + 1 : Run.step;
        public int Focus => Run.step == 2 ? game.preview : Active;
        public bool Selectable(int index) => index == Active || Run.step == 2 && index == 3;
        public bool Visited(int index) => index < Active &&
            !(index == 2 && Run.route == "Van" || index == 3 && Run.route == "Sort");

        public bool Highlight(int from, int to)
        {
            int skipped = Run.route == "Van" || Run.step == 2 && Focus == 3 ? 2 : 3;
            return (to <= Active || Run.step == 2 && to == 3) && from != skipped && to != skipped;
        }

        public void Select(int index)
        {
            if (!Selectable(index)) return;
            game.PreviewRoute(index);
            game.Sfx("select");
        }
    }
}
