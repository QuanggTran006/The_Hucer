using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;

[InitializeOnLoad]
public static class MainMenuChecks
{
    const string Request="Temp/MainMenuChecks.request";
    static string sandbox,realSave;
    static byte[] originalSave;
    static readonly StringBuilder report=new StringBuilder();
    static bool running,language;
    static int fps,stage;
    static float master,music,effects;
    static double next;
    static HucerMainMenu menu;
    static Vector3 savedPosition;
    static string decision;
    static Action afterShot;
    static MainMenuChecks()
    {
        EditorApplication.update+=StartRequested;
        EditorApplication.playModeStateChanged+=state=>
        {
            if(state==PlayModeStateChange.EnteredPlayMode && File.Exists(Request))
            { File.Delete(Request);EditorApplication.delayCall+=Begin; }
            if(state==PlayModeStateChange.ExitingPlayMode&&running) Finish();
        };
    }
    static void StartRequested()
    {
        if(!File.Exists(Request)||running||EditorApplication.isCompiling||EditorApplication.isUpdating) return;
        if(!EditorApplication.isPlayingOrWillChangePlaymode) EditorApplication.isPlaying=true;
    }
    [MenuItem("The Hucer/Menu/Run menu and save checks")]
    public static void RequestChecks() { File.WriteAllText(Request,""); }
    public static void RunBatch()
    {
        EditorBuildSettings.scenes=new[]{new EditorBuildSettingsScene("Assets/Scenes/MainMenu.unity",true),new EditorBuildSettingsScene("Assets/Scenes/Scene01_H1_506.unity",true),new EditorBuildSettingsScene(Scene02Setup.ScenePath,true)};
        SetReviewResolution();
        UnityEditor.SceneManagement.EditorSceneManager.OpenScene("Assets/Scenes/MainMenu.unity");
        RequestChecks();
    }
    static void SetReviewResolution()
    {
        var assembly=typeof(EditorWindow).Assembly;
        var sizes=assembly.GetType("UnityEditor.GameViewSizes");
        var singleton=typeof(ScriptableSingleton<>).MakeGenericType(sizes);
        var instance=singleton.GetProperty("instance",BindingFlags.Public|BindingFlags.Static|BindingFlags.FlattenHierarchy).GetValue(null);
        var groupType=assembly.GetType("UnityEditor.GameViewSizeGroupType");
        var group=sizes.GetMethod("GetGroup").Invoke(instance,new[]{Enum.Parse(groupType,"Standalone")});
        var sizeType=assembly.GetType("UnityEditor.GameViewSize");
        var sizeEnum=assembly.GetType("UnityEditor.GameViewSizeType");
        var size=Activator.CreateInstance(sizeType,BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic,null,new[]{Enum.Parse(sizeEnum,"FixedResolution"),(object)1920,1080,"Menu Review 1080p"},null);
        group.GetType().GetMethod("AddCustomSize").Invoke(group,new[]{size});
        int index=(int)group.GetType().GetMethod("GetBuiltinCount").Invoke(group,null)+(int)group.GetType().GetMethod("GetCustomCount").Invoke(group,null)-1;
        var view=EditorWindow.GetWindow(assembly.GetType("UnityEditor.GameView"));
        view.GetType().GetProperty("selectedSizeIndex",BindingFlags.Instance|BindingFlags.Public|BindingFlags.NonPublic).SetValue(view,index);
    }
    static void Check(bool ok,string message) { if(!ok) throw new InvalidOperationException(message); }
    static MinhPlayerController Player=>UnityEngine.Object.FindAnyObjectByType<MinhPlayerController>();
    static void Begin()
    {
        running=true;stage=0;report.Clear();
        Directory.CreateDirectory("MenuChecks");
        sandbox=Path.GetFullPath("Temp/MenuCheck_"+Guid.NewGuid().ToString("N"));Directory.CreateDirectory(sandbox);
        realSave=MinhSaveGame.SavePath;originalSave=File.Exists(realSave)?File.ReadAllBytes(realSave):null;
        MinhSaveGame.TestDirectory=sandbox;
        menu=HucerMainMenu.Instance;
        language=HucerSettings.English;fps=HucerSettings.FrameRate;master=HucerSettings.Master;music=HucerSettings.Music;effects=HucerSettings.Effects;
        var type=typeof(EditorWindow).Assembly.GetType("UnityEditor.GameView");EditorWindow.GetWindow(type).Focus();
        next=EditorApplication.timeSinceStartup+.6;
        EditorApplication.update+=Poll;
    }
    static void Shot(string name)
    {
        Directory.CreateDirectory("Scene01_Review");ScreenCapture.CaptureScreenshot(Path.GetFullPath("Scene01_Review/"+name+".png"));
    }
    static void Poll()
    {
        if(EditorApplication.timeSinceStartup<next) return;
        next=EditorApplication.timeSinceStartup+.65;
        try
        {
            if(afterShot!=null) { var action=afterShot;afterShot=null;action();return; }
            File.WriteAllText("MenuChecks/stage.txt",stage.ToString());
            switch(stage++)
            {
                case 0:
                    Check(menu&&menu.CurrentPage==HucerMainMenu.Page.Root,"Menu must appear before gameplay");
                    menu.RefreshSlots();Check(!menu.HasContinue,"Empty profile enables Continue");
                    for(int i=0;i<6;i++) Check(HucerEndingArchive.Get(i)==null,"Unexpected unlocked ending");
                    HucerSettings.SetLanguage(false);
                    menu.ShowRoot();
                    report.AppendLine("PASS: main menu appears first; Continue disabled without a valid save; six endings locked.");
                    break;
                case 1: Shot("MainMenu_VI");afterShot=()=>menu.Open(HucerMainMenu.Page.Settings);break;
                case 2:
                    HucerSettings.SetFrameRate(30);Check(Application.targetFrameRate==30&&QualitySettings.vSyncCount==0,"30 FPS limit");
                    HucerSettings.SetFrameRate(60);Check(Application.targetFrameRate==60,"60 FPS limit");
                    HucerSettings.SetVolumes(.65f,.25f,.4f);HucerSettings.SetLanguage(true);HucerSettings.Load();
                    Check(HucerSettings.English&&Mathf.Abs(AudioListener.volume-.65f)<.001f,"Global language/master persistence");
                    var source=menu.GetComponent<AudioSource>();Check(source.clip&&source.loop&&(Application.isBatchMode||source.isPlaying),"Menu soundtrack not configured");
                    Check(Mathf.Abs(source.volume-.42f*.25f)<.001f,"Music channel gain");
                    report.AppendLine("PASS: persisted VI/EN, 30/60 FPS, Master/Music/Effects; licensed soundtrack configured to loop on Music channel.");break;
                case 3: Shot("MainMenu_Settings_EN");afterShot=()=>{HucerSettings.SetLanguage(false);menu.Open(HucerMainMenu.Page.Guide);};break;
                case 4: Shot("MainMenu_Guide_VI");afterShot=()=>menu.Open(HucerMainMenu.Page.Endings);break;
                case 5: Shot("MainMenu_Endings_Locked");afterShot=()=>menu.NewGame();break;
                case 6:
                    if(!Player||menu.CurrentPage!=HucerMainMenu.Page.Hidden||!Player.GameplayInputEnabled){AdvanceStory();stage--;break;}
                    Check(Player.Seated&&Player.Inventory.Count==0,"New game restored an old save");
                    Check(Time.timeScale==1&&!AudioListener.pause,"New game time/audio");
                    Check(Player.StandUp(),"Stand-up from new game");
                    var pickup=Player.Story.drawing;
                    Check(pickup.TryInteract(Player)&&Player.Inventory.Contains("drawing"),"Drawing pickup integration");
                    Player.UsePrimaryAction();Check(!Player.flashlight.gameObject.activeInHierarchy,"Scene 1 flashlight unexpectedly enabled");
                    HucerSettings.SetLanguage(true);Player.Backpack.SetOpen(true);
                    Player.Backpack.UpdatePointer(new Vector2(Screen.width/2,Screen.height));
                    Check(Player.Backpack.SelectedItemId=="drawing","Backpack integration");
                    Player.Backpack.SetOpen(false);
                    menu.OpenSave(Player,HucerMainMenu.AfterSave.MainMenu);break;
                case 7: Shot("MainMenu_SaveSlots");afterShot=()=>{
                    savedPosition=Player.transform.position;
                    Check(menu.ChooseSave(0)&&menu.CurrentPage==HucerMainMenu.Page.Root,"Save and return to menu");
                    Check(MinhSaveGame.GetSlotInfo(0).available&&menu.HasContinue,"New save not loadable");
                    report.AppendLine("PASS: New Game starts clean; drawing/backpack work; no scene 1 flashlight; save-to-menu writes slot 1 and enables Continue.");
                    menu.NewGame();};break;
                case 8:
                    if(!Player||!Player.GameplayInputEnabled){AdvanceStory();stage--;break;}
                    Check(Player.Seated&&Player.Inventory.Count==0&&MinhSaveGame.GetSlotInfo(0).available,"New Game erased saves or kept inventory");
                    menu.ShowRoot();Check(menu.Continue(0),"Continue slot 1 refused");break;
                case 9:
                    if(!Player||!Player.GameplayInputEnabled){stage--;break;}
                    Check(!Player.Seated&&Player.Inventory.Contains("drawing")&&(Player.transform.position-savedPosition).sqrMagnitude<.01f,"Continue state mismatch");
                    Check(!Player.flashlight.gameObject.activeInHierarchy,"Continue re-enabled scene 1 flashlight");
                    Check(MinhSaveGame.TrySaveAt(Player,MinhSaveGame.SlotPath(1),out _),"Slot 2 write");
                    Check(MinhSaveGame.SlotPath(0)!=MinhSaveGame.SlotPath(1)&&MinhSaveGame.GetSlotInfo(1).available,"Independent slots");
                    var old=File.ReadAllBytes(MinhSaveGame.SlotPath(0));
                    menu.OpenSave(Player,HucerMainMenu.AfterSave.MainMenu);
                    Check(!menu.ChooseSave(0)&&menu.CurrentPage==HucerMainMenu.Page.Overwrite,"No overwrite confirmation");
                    menu.Back();Check(old.SequenceEqual(File.ReadAllBytes(MinhSaveGame.SlotPath(0))),"Cancel overwrote save");
                    menu.Back();Check(Player.IsPaused&&!HucerMainMenu.Visible,"Cancel did not return to pause");
                    Player.SetPaused(false);
                    report.AppendLine("PASS: New Game preserves saves; Continue restores pose/inventory and keeps flashlight hidden; independent slots; cancel preserves data.");
                    menu.OpenSave(Player,HucerMainMenu.AfterSave.MainMenu);menu.ChooseSave(0);break;
                case 10:
                    Shot("MainMenu_Overwrite");
                    afterShot=()=>{
                    Check(menu.ConfirmOverwrite()&&File.Exists(MinhSaveGame.SlotPath(0)+".bak"),"Atomic overwrite/backup");
                    menu.Continue(0);};break;
                case 11:
                    if(!Player||!Player.GameplayInputEnabled){stage--;break;}
                    File.WriteAllText(MinhSaveGame.SlotPath(0),"{broken");
                    Check(MinhSaveGame.TryLoadAt(Player,MinhSaveGame.SlotPath(0),out _),"Backup recovery");
                    menu.OpenSave(Player,HucerMainMenu.AfterSave.MainMenu);
                    Directory.CreateDirectory(MinhSaveGame.SlotPath(1)+".tmp");
                    var intact=File.ReadAllBytes(MinhSaveGame.SlotPath(1));
                    menu.ChooseSave(1);Check(!menu.ConfirmOverwrite()&&Player.IsPaused&&menu.CurrentPage==HucerMainMenu.Page.Save,"Failed save quit or resumed");
                    Check(intact.SequenceEqual(File.ReadAllBytes(MinhSaveGame.SlotPath(1))),"Failed save altered old data");
                    Directory.Delete(MinhSaveGame.SlotPath(1)+".tmp");menu.Back();Player.SetPaused(false);
                    report.AppendLine("PASS: overwrite creates backup; corrupt-primary recovery; failed write preserves prior save and remains paused.");
                    Check(HucerEndingArchive.CaptureDecision(0,"TEST_DECISION",Player,out _),"Decision checkpoint");
                    Check(HucerEndingArchive.Unlock(0,"KIỂM TRA","TEST",out _),"Ending unlock");
                    HucerEndingArchive.DecisionRestored+=OnDecision;
                    menu.ShowRoot();Check(menu.ReplayEnding(0),"Ending replay refused");break;
                case 12:
                    if(!Player||!Player.GameplayInputEnabled){stage--;break;}
                    Check(decision=="TEST_DECISION"&&Player.Inventory.Contains("drawing"),"Decision replay state/event");
                    report.AppendLine("PASS: ending checkpoint + unlock + replay restores decision ID and game state, using separate files from the three saves.");
                    HucerEndingArchive.DecisionRestored-=OnDecision;
                    HucerSettings.SetLanguage(false);
                    menu.OpenSave(Player,HucerMainMenu.AfterSave.Quit);
                    Check(menu.ChooseSave(2),"Save and quit failed");
                    break;
                default: throw new InvalidOperationException("Save-and-quit did not stop Play Mode");
            }
        }
        catch(Exception e)
        {
            report.AppendLine("FAIL: "+e);File.WriteAllText("MenuChecks/MainMenuChecks.error.txt",report.ToString());Debug.LogError(report.ToString());
            EditorApplication.isPlaying=false;
        }
    }
    static void OnDecision(string id) { decision=id; }
    static void AdvanceStory()
    {
        if(Player && Player.Story && Player.Story.DialogueVisible) Player.Story.AdvanceDialogue();
    }
    static void Finish()
    {
        EditorApplication.update-=Poll;HucerEndingArchive.DecisionRestored-=OnDecision;
        try
        {
            Check(File.Exists(Path.Combine(sandbox,"TheHucer_Save03.json")),"Quit happened before slot 3 was written");
            Check(originalSave==null?!File.Exists(realSave):File.Exists(realSave)&&originalSave.SequenceEqual(File.ReadAllBytes(realSave)),"Real save changed");
            report.AppendLine("PASS: save-and-quit commits slot 3 before leaving Play Mode; real player save remains byte-for-byte unchanged.");
            if(!report.ToString().Contains("FAIL:"))
            { File.WriteAllText("MenuChecks/MainMenuChecks.complete.txt",report.ToString());Debug.Log("MAIN_MENU_CHECKS_OK\n"+report); }
        }
        catch(Exception e) { report.AppendLine("FAIL: "+e);File.WriteAllText("MenuChecks/MainMenuChecks.error.txt",report.ToString());Debug.LogError(report.ToString()); }
        MinhSaveGame.TestDirectory=null;
        HucerSettings.SetLanguage(language);HucerSettings.SetFrameRate(fps);HucerSettings.SetVolumes(master,music,effects);
        Time.timeScale=1;AudioListener.pause=false;running=false;
        if(Application.isBatchMode) EditorApplication.Exit(report.ToString().Contains("FAIL:")?1:0);
    }
}
