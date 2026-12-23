namespace RainPost
{
    public sealed class PagePresenter
    {
        readonly GameManager game;
        public PagePresenter(GameManager game) => this.game = game;

        public void NextLine(int lineCount)
        {
            if (game.UI.Dialog + 1 < lineCount) game.UI.Dialog++;
            else game.Queue(() => game.ExitIntro(false));
        }

        public void SkipIntro() => game.Queue(() => game.ExitIntro(true));
        public void ChooseReward(int index)
        {
            game.Select(index);
            game.Sfx("select");
        }

        public void SkipReward()
        {
            game.Select(-1);
            game.Queue(game.TakeChoice);
        }

        public const int PageSize = 6;
        public bool CanTurn(int delta)
        {
            int page = game.UI.HistoryPage + delta;
            return page >= 0 && page * PageSize < game.history.Count;
        }
        public void Turn(int delta)
        {
            if (CanTurn(delta)) game.UI.HistoryPage += delta;
        }
    }
}
