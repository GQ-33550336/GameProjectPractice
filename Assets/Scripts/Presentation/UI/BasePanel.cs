namespace RainPost
{
    public abstract class BasePanel
    {
        protected readonly PostViews pages;
        protected readonly GameManager game;
        protected readonly PagePresenter actions;

        protected BasePanel(PostViews pages)
        {
            this.pages = pages;
            game = pages.Game;
            actions = pages.Actions;
        }

        public abstract void Draw();
    }
}
