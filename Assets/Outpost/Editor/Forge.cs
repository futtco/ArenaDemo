using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEditor.Build.Reporting;
using System.Linq;

public static class Forge
{
    static T Asset<T>(string name) where T : Object
    {
        var path = AssetDatabase.FindAssets(name + " t:" + typeof(T).Name, new[] { "Assets/Arts" })
            .Select(AssetDatabase.GUIDToAssetPath).First(p => System.IO.Path.GetFileNameWithoutExtension(p) == name);
        return AssetDatabase.LoadAssetAtPath<T>(path);
    }
    [MenuItem("Outpost/Build Windows")]
    public static void Build()
    {
        const string path = "Assets/Scenes/Outpost.unity";
        if (!System.IO.File.Exists(path))
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var cam = new GameObject("Main Camera", typeof(Camera), typeof(AudioListener)).GetComponent<Camera>();
            cam.tag = "MainCamera";
            cam.orthographic = true;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.transform.position = Vector3.back * 10;
            var game = new GameObject("Outpost 301").AddComponent<Outpost>();
            game.actors = new[] { "neo", "chushouguai", "outuzhe" }.Select(n => AssetDatabase.LoadAssetAtPath<GameObject>(AssetDatabase.FindAssets(n + " t:Prefab", new[] { "Assets/Arts" }).Select(AssetDatabase.GUIDToAssetPath).First(p => p.EndsWith("/" + n + ".prefab")))).ToArray();
            game.clips = new[] { "neo2", "chushouguai", "outuzhe" }.SelectMany(n => new[] { "idle", "run", n == "neo2" ? "attack_do" : "attack_pre", n == "neo2" ? "avoid" : "idle", "dead" }.Select(action => Asset<AnimationClip>(n + "_" + action))).ToArray();
            game.crate = Asset<Sprite>("zhawu_muxiang");
            game.pad = Asset<Sprite>("changjing_dibiao_tingjiping");
            game.grass = Asset<Sprite>("zhiwu_zacao_an");
            game.crack = Asset<Sprite>("changjing_dibiao_lieheng");
            EditorSceneManager.SaveScene(scene, path);
        }
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(path, true) };
        PlayerSettings.fullScreenMode = FullScreenMode.Windowed;
        PlayerSettings.defaultScreenWidth = 1280;
        PlayerSettings.defaultScreenHeight = 720;
        PlayerSettings.companyName = "FieldLab";
        PlayerSettings.productName = "Outpost301";
        AssetDatabase.SaveAssets();
        var report = BuildPipeline.BuildPlayer(new[] { path }, "Build/Outpost.exe", BuildTarget.StandaloneWindows64, BuildOptions.None);
        if (report.summary.result != BuildResult.Succeeded)
            throw new System.Exception("Build failed");
    }
}
