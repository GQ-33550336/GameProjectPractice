using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEditor.Build.Reporting;

public static class DeliveryBuild {
    const string scenePath = "Assets/Midnight.unity";
    public static void Setup(){
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Single);
        var go = new GameObject("Midnight Post Office", typeof(Camera), typeof(AudioListener));
        go.tag="MainCamera";
        var cam=go.GetComponent<Camera>();cam.clearFlags=CameraClearFlags.SolidColor;cam.backgroundColor=new Color(0.015f,0.04f,0.07f);cam.orthographic=true;
        var t=Type.GetType("RainPost.RainGame, Assembly-CSharp");
        if(t!=null)go.AddComponent(t);
        EditorSceneManager.SaveScene(scene,scenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
        PlayerSettings.companyName="Shiomii";
        PlayerSettings.productName="雨停前";
        PlayerSettings.bundleVersion="0.52";
        PlayerSettings.fullScreenMode=FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth=1280;
        PlayerSettings.defaultScreenHeight=720;
        PlayerSettings.resizableWindow=true;
        PlayerSettings.allowFullscreenSwitch=true;
        PlayerSettings.runInBackground=false;
        PlayerSettings.SetScriptingBackend(BuildTargetGroup.Standalone, ScriptingImplementation.Mono2x);
        AssetDatabase.SaveAssets();
        Debug.Log("RAINPOST_SETUP_OK");
    }
    // NPOT dimensions can silently fall back to uncompressed RGBA on Windows.
    static void CheckStoryTextures(){
        var book=JsonUtility.FromJson<RainPost.StoryBook>(File.ReadAllText("Assets/Resources/Letters.json"));
        var actors=new[]{"baikan","xiami","yayoi"};
        foreach(var scene in book.scenes)foreach(var line in scene.lines){
            int who=Array.IndexOf(RainPost.NightData.Partners,line.name);
            if(who<0||string.IsNullOrEmpty(line.pose))continue;
            var actor=actors[who];
            var reserve="CharacterVariantsArt/Reserve/"+actor;
            if(Directory.Exists(reserve)&&Directory.GetFiles(reserve,actor+"_*_"+line.pose+".png").Length>0)
                throw new Exception($"Restore archived pose for {line.name}: {line.pose} ({scene.key})");
        }
        foreach(var folder in new[]{"ScenesRain","CharacterVariants"}){
            var paths=Directory.GetFiles("Assets/Resources/"+folder,"*.png",SearchOption.AllDirectories);
            foreach(var path in paths){
                var t=AssetDatabase.LoadAssetAtPath<Texture2D>(path.Replace('\\','/'));
                if(!t || t.format!=TextureFormat.BC7 || t.mipmapCount!=1 ||
                   (folder=="ScenesRain" ? t.width>1920 || t.height>1080 : t.width!=1024 || t.height!=1536))
                    throw new Exception($"Check texture import: {path} {t?.width}x{t?.height} {t?.format}");
            }
            Debug.Log($"RAIN_TEXTURE {folder} {paths.Length} BC7");
        }
    }
    // LocalArt is gitignored. Detect incomplete worktrees before shipping fallback art.
    [MenuItem("Rain Post/Validate V0.52 Art")]
    public static void CheckArt(){
        var seen=new System.Collections.Generic.HashSet<string>();
        using(var sha=System.Security.Cryptography.SHA256.Create()){
            foreach(string entry in File.ReadAllLines("Tools/art-v052.sha256")){
                string relative=entry.Substring(66);
                string path="Assets/Resources/"+relative;
                if(!File.Exists(path)||!seen.Add(relative))
                    throw new Exception("Missing or duplicate art: "+path+" (see README.md)");
                using(var input=File.OpenRead(path)){
                    string digest=BitConverter.ToString(sha.ComputeHash(input)).Replace("-","").ToLowerInvariant();
                    if(digest!=entry.Substring(0,64))throw new Exception("Unexpected V0.52 art: "+path);
                }
                var tex=Resources.Load<Texture2D>(relative.Substring(0,relative.Length-4));
                if(!tex || AssetDatabase.GetAssetPath(tex)!=path)throw new Exception("Cannot load "+path);
                if(relative.StartsWith("LocalArt/")){
                    var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                    if(importer.mipmapEnabled || importer.npotScale!=TextureImporterNPOTScale.None ||
                       importer.wrapMode!=TextureWrapMode.Clamp)throw new Exception("Check StarryTextures import: "+path);
                }
                Debug.Log($"RAIN_ART_OK {relative} {tex.width}x{tex.height}");
            }
        }
        if(seen.Count!=23)throw new Exception("Incomplete V0.52 art manifest");
    }
    public static void Smoke(){smoke=true;Build();}
    static bool smoke;
    public static void Rebuild(){Setup();Build();}
    [MenuItem("Rain Post/Build Windows x64")]
    public static void Build(){
        if(!File.Exists(scenePath)) Setup();
        var dir=Environment.GetEnvironmentVariable("RAINPOST_OUTPUT");
        if(string.IsNullOrEmpty(dir)) dir="Build/Windows";
        Directory.CreateDirectory(dir);
        CheckArt();
        foreach(string name in new[]{"Theme","Map","Battle","Elite","Florist","Cafe","Boss","Draw","Ending"}){
            var clip=Resources.Load<AudioClip>("Music/"+name);
            bool draw=name=="Draw";
            if(!clip || clip.channels!=2 || (draw ? Mathf.Abs(clip.length-6.7f)>.05f :
                clip.loadType!=AudioClipLoadType.Streaming || clip.length<40f))
                throw new Exception("Check soundtrack import: "+name);
            Debug.Log($"RAIN_MUSIC_OK {name} {clip.length:F2}s");
        }
        CheckStoryTextures();
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{scenePath},locationPathName=Path.Combine(dir,smoke?"RainPost.exe":"雨停前.exe"),target=BuildTarget.StandaloneWindows64,extraScriptingDefines=smoke?new[]{"RAINPOST_TESTS"}:new string[0]});
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        Directory.CreateDirectory(Path.Combine(dir,"Notices"));
        foreach(var file in Directory.GetFiles("Notices","*.txt"))
            File.Copy(file,Path.Combine(dir,"Notices",Path.GetFileName(file)),true);
        File.Copy("README.md",Path.Combine(dir,"README.md"),true);
        Debug.Log("RAINPOST_BUILD_OK");
    }
}
