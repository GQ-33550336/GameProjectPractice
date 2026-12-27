using System;
using System.Collections.Generic;

namespace RainPost
{
    // Routes logical screens within Midnight.unity. Save phase names remain stable.
    public sealed class SceneManager
    {
        readonly Dictionary<string, View> phases = new Dictionary<string, View> {
            ["Intro"]=View.Intro, ["Map"]=View.Map, ["Choose"]=View.Choose,
            ["Relic"]=View.Relic, ["Receipt"]=View.Receipt, ["Letter"]=View.Letter
        };
        readonly Dictionary<int, View> stations = new Dictionary<int, View> {
            [1]=View.Event, [2]=View.SideRules
        };

        public void RegisterStation(int step, View screen) => stations.Add(step, screen);

        public View Resolve(Run snapshot)
        {
            if(snapshot.phase=="Inside" && snapshot.Flower)return View.Flower;
            if(snapshot.phase=="Inside" && snapshot.Cafe)return View.Cafe;
            if(snapshot.trip!=null&&snapshot.phase=="Inside")return snapshot.trip.stop==Stop.Event&&snapshot.trip.variant==3?View.Event:NightRoute.Screen(snapshot.trip.stop);
            if (snapshot.phase == "Inside")
                return stations.TryGetValue(snapshot.step, out var station) ? station : View.Fight;
            return phases.TryGetValue(snapshot.phase, out var screen) ? screen : View.Map;
        }
    }
}
