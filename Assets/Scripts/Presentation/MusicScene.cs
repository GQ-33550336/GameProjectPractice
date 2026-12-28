namespace RainPost
{
    public static class MusicScene
    {
        // Story dialogue and temporary overlays keep the underlying scene's cue.
        public static string Resolve(GameManager game)
        {
            var trip = game.run?.trip;
            switch (game.view)
            {
                case View.Map:
                case View.Event:
                case View.Choose:
                case View.Relic:
                case View.Receipt:
                case View.SideRules:
                    return "Map";
                case View.Side:
                    return "Battle";
                case View.Flower:
                    return "Florist";
                case View.Cafe:
                    return "Cafe";
                case View.Station:
                    if (trip?.stop == Stop.Shop) return "Florist";
                    if (trip?.stop == Stop.Phone) return "Cafe";
                    return "Map";
                case View.Fight:
                    // Route type wins over enemy identity. A challenge battle
                    // can reuse the inspector outside of an elite encounter.
                    if (trip != null)
                    {
                        if (trip.stop == Stop.Boss) return "Boss";
                        if (trip.stop == Stop.Elite) return "Elite";
                        return "Battle";
                    }
                    switch (game.fight?.Enemy)
                    {
                        case StoryRoute.MiSheng: return "Boss";
                        case StoryRoute.Inspector:
                        case StoryRoute.ClassicMirror: return "Elite";
                        default: return "Battle";
                    }
                case View.Letter:
                    return "Ending";
                case View.End:
                    return game.run?.win == true ? "Ending" : "Theme";
                default:
                    return "Theme";
            }
        }
    }
}
