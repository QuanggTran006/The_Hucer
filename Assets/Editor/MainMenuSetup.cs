using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

[InitializeOnLoad]
public static class MainMenuSetup
{
    static MainMenuSetup() { EditorApplication.delayCall+=Configure; }
    static void Configure()
    {
        if(!File.Exists("Temp/MainMenuSetup.request")) return;
        if(EditorApplication.isPlayingOrWillChangePlaymode||EditorApplication.isCompiling||EditorApplication.isUpdating)
        { EditorApplication.delayCall+=Configure;return; }
        try
        {
            foreach(var guid in AssetDatabase.FindAssets("t:Texture2D",new[]{"Assets/TheHucer/Resources/MainMenu"}))
            {
                var path=AssetDatabase.GUIDToAssetPath(guid);
                var importer=(TextureImporter)AssetImporter.GetAtPath(path);
                importer.mipmapEnabled=false;importer.npotScale=TextureImporterNPOTScale.None;
                importer.wrapMode=TextureWrapMode.Clamp;importer.alphaIsTransparency=true;
                importer.textureCompression=TextureImporterCompression.Uncompressed;importer.SaveAndReimport();
            }
            var audio=(AudioImporter)AssetImporter.GetAtPath("Assets/TheHucer/Resources/MainMenu/A_Turn_for_the_Worse.mp3");
            var settings=audio.defaultSampleSettings;settings.loadType=AudioClipLoadType.Streaming;
            audio.defaultSampleSettings=settings;audio.SaveAndReimport();
            var previous=SceneManager.GetActiveScene();
            var scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
            var camera=new GameObject("Menu Camera").AddComponent<Camera>();
            SceneManager.MoveGameObjectToScene(camera.gameObject,scene);
            camera.clearFlags=CameraClearFlags.SolidColor;camera.backgroundColor=Color.black;
            camera.gameObject.AddComponent<AudioListener>();
            EditorSceneManager.SaveScene(scene,"Assets/Scenes/MainMenu.unity");
            EditorSceneManager.CloseScene(scene,true);SceneManager.SetActiveScene(previous);
            EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity",true),new EditorBuildSettingsScene("Assets/Scenes/Scene01_H1_506.unity",true),new EditorBuildSettingsScene(Scene02Setup.ScenePath,true)};
            AssetDatabase.SaveAssets();
            File.Delete("Temp/MainMenuSetup.request");
            File.WriteAllText("Temp/MainMenuSetup.complete.txt","Menu scene first; Scene01 second. Original scene untouched. UI textures and streamed menu music configured.");
            Debug.Log("MAIN_MENU_SETUP_OK");
        }
        catch(System.Exception e) { File.WriteAllText("Temp/MainMenuSetup.error.txt",e.ToString());Debug.LogException(e); }
    }
}
