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
        if(t!=null){
            var game=go.AddComponent(t);
            var names=new[]{"白栞","夏弥","弥生"};
            var cast=Array.ConvertAll(names,n=>AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/Art/Characters/Portraits/"+n+".png"));
            if(Array.Exists(cast,p=>p==null)) throw new Exception("Missing character portrait.");
            t.GetField("cast").SetValue(game,cast);
        }
        EditorSceneManager.SaveScene(scene,scenePath);
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene(scenePath,true)};
        PlayerSettings.companyName="Shiomii";
        PlayerSettings.productName="雨停前";
        PlayerSettings.bundleVersion="0.3.0";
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
    public static void Smoke(){smoke=true;Build();}
    static bool smoke;
    public static void Rebuild(){Setup();Build();}
    [MenuItem("Rain Post/Build Windows x64")]
    public static void Build(){
        if(!File.Exists(scenePath)) Setup();
        var dir=Environment.GetEnvironmentVariable("RAINPOST_OUTPUT");
        if(string.IsNullOrEmpty(dir)) dir="Build/Windows";
        Directory.CreateDirectory(dir);
        var report=BuildPipeline.BuildPlayer(new BuildPlayerOptions{scenes=new[]{scenePath},locationPathName=Path.Combine(dir,smoke?"RainPost.exe":"雨停前.exe"),target=BuildTarget.StandaloneWindows64,extraScriptingDefines=smoke?new[]{"RAINPOST_TESTS"}:new string[0]});
        if(report.summary.result!=BuildResult.Succeeded) throw new Exception(report.summary.result.ToString());
        Directory.CreateDirectory(Path.Combine(dir,"Notices"));
        foreach(var file in Directory.GetFiles("Notices","*.txt"))
            File.Copy(file,Path.Combine(dir,"Notices",Path.GetFileName(file)),true);
        File.Copy("README.md",Path.Combine(dir,"README.md"),true);
        Debug.Log("RAINPOST_BUILD_OK");
    }
}
