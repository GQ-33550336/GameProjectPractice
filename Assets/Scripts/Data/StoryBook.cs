using System;
namespace RainPost {
    [Serializable] public class StoryBook { public StoryScene[] scenes; }
    [Serializable] public class StoryScene { public string key; public StoryLine[] lines; }
    [Serializable] public class StoryLine { public string name,text,pose; public int bg; }
}
