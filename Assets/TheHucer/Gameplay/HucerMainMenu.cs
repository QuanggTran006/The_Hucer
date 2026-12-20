using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

public sealed class HucerMainMenu : MonoBehaviour
{
    public enum Page { Hidden,Root,Load,Endings,Settings,Guide,Credits,Save,Overwrite }
    public enum AfterSave { MainMenu,Quit }
    public static HucerMainMenu Instance { get; private set; }
    public static bool Visible => Instance && Instance.CurrentPage!=Page.Hidden;
    public static bool BlocksInput => Visible || (Instance && Instance.closedFrame==Time.frameCount);
    public Page CurrentPage { get; private set; }=Page.Root;
    public bool HasContinue => Array.Exists(slots,slot=>slot.available);
    public string Error { get; private set; }
    public const string GameplayScene="Scene01_H1_506";
    Texture2D[] slides;
    Texture2D logo,grain;
    Font regular,bold;
    AudioSource music;
    GUIStyle itemStyle,captionStyle,headingStyle,bodyStyle,smallStyle;
    MinhSaveGame.SlotInfo[] slots=new MinhSaveGame.SlotInfo[3];
    MinhPlayerController savingPlayer;
    AfterSave afterSave;
    int overwriteSlot;
    string pendingPath;
    bool starting,loading;
    int closedFrame=-1;
    float slideshowStart;
    public int SlideIndex => (int)((Time.unscaledTime-slideshowStart)/7)%slides.Length;
    static string T(string vi,string en)=>HucerSettings.Text(vi,en);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { Instance=null; }
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Boot()
    {
        if(Instance) return;
        new GameObject("THE HUCER · Front End").AddComponent<HucerMainMenu>();
    }
    void Awake()
    {
        if(Instance && Instance!=this) { Destroy(gameObject);return; }
        Instance=this;DontDestroyOnLoad(gameObject);
        HucerSettings.Load();
        regular=Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular");
        bold=Resources.Load<Font>("BackpackHUD/BeVietnamPro-SemiBold");
        logo=Resources.Load<Texture2D>("MainMenu/title");grain=Resources.Load<Texture2D>("MainMenu/grain");
        slides=new Texture2D[4];
        string[] names={"01_facade","02_corridor","03_classroom","04_lobby"};
        for(int i=0;i<4;i++) slides[i]=Resources.Load<Texture2D>("MainMenu/"+names[i]);
        music=gameObject.AddComponent<AudioSource>();music.playOnAwake=false;music.loop=true;
        music.ignoreListenerPause=true;music.volume=.42f;music.spatialBlend=0;
        music.clip=Resources.Load<AudioClip>("MainMenu/A_Turn_for_the_Worse");
        var channel=gameObject.AddComponent<HucerAudioChannel>();channel.music=true;channel.Apply();
        RefreshSlots();ShowRoot();
    }
    void OnDestroy() { if(Instance==this) Instance=null; }
    public void RefreshSlots()
    {
        for(int i=0;i<3;i++) slots[i]=MinhSaveGame.GetSlotInfo(i);
    }
    public void PlayerReady(MinhPlayerController player)
    {
        if(starting)
        {
            bool newGame=pendingPath==null;
            starting=false;loading=false;
            if(pendingPath!=null && !MinhSaveGame.TryLoadAt(player,pendingPath,out var error))
            {
                Error=error;ShowRoot();return;
            }
            pendingPath=null;CurrentPage=Page.Hidden;Time.timeScale=1;AudioListener.pause=false;
            player.GameplayInputEnabled=true;
            Cursor.lockState=CursorLockMode.Locked;Cursor.visible=false;
            HucerSettings.Apply();
            player.BeginStory(newGame);
            return;
        }
        if (player.NightStory || player.RoomStory || player.Finale)
        {
            CurrentPage = Page.Hidden; Time.timeScale = 1; AudioListener.pause = false; music.Stop();
            player.BeginStory(true); HucerSettings.Apply(); return;
        }
        player.GameplayInputEnabled=false;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    public void ShowRoot()
    {
        CurrentPage=Page.Root;RefreshSlots();slideshowStart=Time.unscaledTime;
        Time.timeScale=0;AudioListener.pause=false;
        foreach(var p in FindObjectsByType<MinhPlayerController>(FindObjectsInactive.Include))
        {
            if(p.Backpack) p.Backpack.SetOpen(false);
            p.GameplayInputEnabled=false;
        }
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
        if(music.clip&&!music.isPlaying) music.Play();
    }
    public void Open(Page page)
    {
        if(page==Page.Load) RefreshSlots();
        CurrentPage=page;Error=null;
    }
    public void NewGame() => Begin(null);
    public bool Continue(int slot)
    {
        var info=MinhSaveGame.GetSlotInfo(slot);
        if(!info.available) { Error=T("Ô này chưa có bản lưu hợp lệ.","This slot has no valid save.");return false; }
        Begin(MinhSaveGame.SlotPath(slot));return true;
    }
    public bool ReplayEnding(int index)
    {
        if(HucerEndingArchive.Get(index)==null) return false;
        Begin(HucerEndingArchive.CheckpointPath(index));return true;
    }
    void Begin(string path)
    {
        if(loading) return;
        string destination = GameplayScene;
        if (path != null)
        {
            if (!MinhSaveGame.TryReadAt(path, out var data, out var error)) { Error = error; return; }
            destination = data.scene;
        }
        loading=true;starting=true;pendingPath=path;Error=null;
        if(savingPlayer&&savingPlayer.IsPaused) savingPlayer.SetPaused(false);
        savingPlayer=null;
        CurrentPage=Page.Hidden;Time.timeScale=1;AudioListener.pause=false;music.Stop();
        SceneManager.LoadSceneAsync(destination,LoadSceneMode.Single);
    }
    public void OpenSave(MinhPlayerController player,AfterSave destination)
    {
        savingPlayer=player;afterSave=destination;
        if(!player.IsPaused) player.SetPaused(true);
        RefreshSlots();CurrentPage=Page.Save;Error=null;
        Cursor.lockState=CursorLockMode.None;Cursor.visible=true;
    }
    public bool ChooseSave(int slot)
    {
        if(slot<0||slot>=3||!savingPlayer) return false;
        if(MinhSaveGame.SlotOccupied(slot)) { overwriteSlot=slot;CurrentPage=Page.Overwrite;return false; }
        return Save(slot);
    }
    public bool ConfirmOverwrite() => Save(overwriteSlot);
    bool Save(int slot)
    {
        if(!savingPlayer) return false;
        if(!MinhSaveGame.TrySaveAt(savingPlayer,MinhSaveGame.SlotPath(slot),out var error))
        { Error=error;CurrentPage=Page.Save;return false; }
        var player=savingPlayer;savingPlayer=null;
        CurrentPage=Page.Hidden;player.SetPaused(false);
        if(afterSave==AfterSave.Quit) Quit(); else ShowRoot();
        return true;
    }
    public void Back()
    {
        Error=null;
        if(CurrentPage==Page.Overwrite) { CurrentPage=Page.Save;return; }
        if(CurrentPage==Page.Save) { CurrentPage=Page.Hidden;closedFrame=Time.frameCount;savingPlayer=null;return; }
        CurrentPage=Page.Root;
    }
    public static void Quit()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying=false;
#else
        Application.Quit();
#endif
    }
    void Update()
    {
        if(CurrentPage==Page.Hidden) return;
        if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame&&CurrentPage!=Page.Root) Back();
    }
    void Styles()
    {
        GUIStyle Style(int size,Font font,Color color)=>new GUIStyle(GUI.skin.label)
        {font=font,fontSize=size,wordWrap=true,alignment=TextAnchor.MiddleLeft,normal={textColor=color},padding=new RectOffset(0,0,0,0)};
        itemStyle=Style(24,regular,new Color32(220,217,204,255));
        captionStyle=Style(16,regular,new Color32(170,170,153,255));
        headingStyle=Style(28,bold,new Color32(231,225,210,255));
        bodyStyle=Style(19,regular,new Color32(205,203,187,255));
        smallStyle=Style(15,regular,new Color32(155,155,140,255));
    }
    void Fill(Rect r,Color color)
    {
        var old=GUI.color;GUI.color=color;GUI.DrawTexture(r,Texture2D.whiteTexture);GUI.color=old;
    }
    bool Row(Rect r,string text,bool enabled=true,bool selected=false)
    {
        bool hover=enabled&&r.Contains(Event.current.mousePosition);
        if(hover||selected) Fill(r,new Color(1,.9f,.8f,hover?.085f:.045f));
        var old=GUI.color;if(!enabled) GUI.color=new Color(1,1,1,.28f);
        var textRect=new Rect(r.x+22,r.y,r.width-44,r.height);
        GUI.Label(textRect,text,itemStyle);GUI.color=old;
        bool prior=GUI.enabled;GUI.enabled=enabled;
        bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);GUI.enabled=prior;
        return hit;
    }
    void Header(string vi,string en)
    {
        GUI.Label(new Rect(107,363,530,50),T(vi,en),headingStyle);
        if(Row(new Rect(90,945,520,52),T("Quay lại","Back"))) Back();
    }
    void OnGUI()
    {
        if(CurrentPage==Page.Hidden) return;
        if(itemStyle==null) Styles();
        var matrix=GUI.matrix;var color=GUI.color;
        float scale=Mathf.Min(Screen.width/1920f,Screen.height/1080f);
        Fill(new Rect(0,0,Screen.width,Screen.height),Color.black);
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*scale)/2,(Screen.height-1080*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
        DrawBackdrop();
        GUI.DrawTexture(new Rect(89,133,545,118),logo,ScaleMode.ScaleToFit);
        GUI.Label(new Rect(111,277,520,26),T("MỘT ĐÊM Ở H1","A NIGHT AT H1"),captionStyle);
        if(CurrentPage==Page.Root) DrawRoot();
        else if(CurrentPage==Page.Load||CurrentPage==Page.Save) DrawSlots();
        else if(CurrentPage==Page.Overwrite) DrawOverwrite();
        else if(CurrentPage==Page.Settings) DrawSettings();
        else if(CurrentPage==Page.Guide) DrawGuide();
        else if(CurrentPage==Page.Endings) DrawEndings();
        else if(CurrentPage==Page.Credits) DrawCredits();
        if(!string.IsNullOrEmpty(Error)) GUI.Label(new Rect(112,855,510,84),Error,bodyStyle);
        GUI.Label(new Rect(111,1028,500,25),"THE HUCER  /  0.1",smallStyle);
        GUI.matrix=matrix;GUI.color=color;
    }
    void DrawBackdrop()
    {
        Fill(new Rect(0,0,1920,1080),new Color32(10,12,12,255));
        Rect image=new Rect(695,0,1225,1080);
        int i=SlideIndex;float phase=(Time.unscaledTime-slideshowStart)%7;
        if(slides[i]) GUI.DrawTexture(image,slides[i],ScaleMode.ScaleAndCrop);
        if(phase>5.8f)
        {
            GUI.color=new Color(1,1,1,(phase-5.8f)/1.2f);
            if(slides[(i+1)%4]) GUI.DrawTexture(image,slides[(i+1)%4],ScaleMode.ScaleAndCrop);
            GUI.color=Color.white;
        }
        Fill(image,new Color(.015f,.025f,.035f,.23f));
        for(int x=0;x<180;x++) Fill(new Rect(695+x,0,1,1080),new Color(10/255f,12/255f,12/255f,1-x/180f));
        for(int y=0;y<150;y++) Fill(new Rect(695,930+y,1225,1),new Color(0,0,0,y/180f));
        if(grain) { GUI.color=new Color(1,1,1,.32f);GUI.DrawTexture(new Rect(0,0,1920,1080),grain,ScaleMode.StretchToFill);GUI.color=Color.white; }
        string[] vi={"MẶT TRƯỚC TÒA H1","HÀNH LANG TẦNG 5","GIẢNG ĐƯỜNG H1","SẢNH CHÍNH TẦNG 1"};
        string[] en={"H1 · FRONT FACADE","FIFTH-FLOOR CORRIDOR","H1 · CLASSROOM","GROUND-FLOOR LOBBY"};
        GUI.Label(new Rect(950,958,810,40),HucerSettings.English?en[i]:vi[i],captionStyle);
        GUI.Label(new Rect(950,999,810,32),T("ĐẠI HỌC XÂY DỰNG HÀ NỘI","HANOI UNIVERSITY OF CIVIL ENGINEERING"),smallStyle);
        for(int dot=0;dot<4;dot++) Fill(new Rect(1770+dot*24,980,14,2),new Color(1,1,1,dot==i?.65f:.2f));
    }
    void DrawRoot()
    {
        string[] vi={"Chơi mới","Tiếp tục","Các ending","Cài đặt","Hướng dẫn","Credit","Thoát game"};
        string[] en={"New game","Continue","Endings","Settings","How to play","Credits","Quit game"};
        for(int i=0;i<7;i++)
        {
            if(!Row(new Rect(90,390+i*68,530,58),HucerSettings.English?en[i]:vi[i],i!=1||HasContinue)) continue;
            if(i==0) NewGame();
            else if(i==1) Open(Page.Load);
            else if(i==2) Open(Page.Endings);
            else if(i==3) Open(Page.Settings);
            else if(i==4) Open(Page.Guide);
            else if(i==5) Open(Page.Credits);
            else Quit();
        }
    }
    void DrawSlots()
    {
        bool save=CurrentPage==Page.Save;
        Header(save?"LƯU TIẾN ĐỘ":"TIẾP TỤC",save?"SAVE PROGRESS":"CONTINUE");
        for(int i=0;i<3;i++)
        {
            Rect r=new Rect(90,444+i*128,530,112);
            bool enabled=save||slots[i].available;
            bool hover=enabled&&r.Contains(Event.current.mousePosition);
            if(hover) Fill(r,new Color(1,.9f,.8f,.085f));
            GUI.Label(new Rect(112,r.y+8,480,36),T("Ô LƯU ","SLOT ")+(i+1).ToString("00"),itemStyle);
            string label=slots[i].available ? slots[i].savedTime+"  ·  "+T("Phòng 506 · H1","Room 506 · H1") :
                slots[i].occupied?T("Bản lưu lỗi — có thể ghi đè","Unreadable save — can overwrite"):T("Chưa có bản lưu","Empty slot");
            GUI.Label(new Rect(112,r.y+51,470,44),label,captionStyle);
            bool prior=GUI.enabled;GUI.enabled=enabled;
            bool hit=GUI.Button(r,GUIContent.none,GUIStyle.none);GUI.enabled=prior;
            if(hit) { if(save) ChooseSave(i);else Continue(i); }
        }
    }
    void DrawOverwrite()
    {
        Header("GHI ĐÈ BẢN LƯU?","OVERWRITE SAVE?");
        GUI.Label(new Rect(112,444,490,100),T("Tiến độ trong ô này sẽ được thay bằng tiến độ hiện tại.","This slot will be replaced with your current progress."),bodyStyle);
        if(Row(new Rect(90,583,530,60),T("Ghi đè ô ","Overwrite slot ")+(overwriteSlot+1))) ConfirmOverwrite();
        if(Row(new Rect(90,658,530,60),T("Hủy","Cancel"))) Back();
    }
    void DrawSettings()
    {
        Header("CÀI ĐẶT","SETTINGS");
        GUI.Label(new Rect(112,438,500,35),T("Giới hạn khung hình","Frame rate limit"),bodyStyle);
        if(Row(new Rect(90,481,255,53),"30 FPS",true,HucerSettings.FrameRate==30)) HucerSettings.SetFrameRate(30);
        if(Row(new Rect(355,481,255,53),"60 FPS",true,HucerSettings.FrameRate==60)) HucerSettings.SetFrameRate(60);
        float master=Volume(554,T("Tổng","Master"),HucerSettings.Master);
        float musicVolume=Volume(628,T("Nhạc","Music"),HucerSettings.Music);
        float effects=Volume(702,T("Hiệu ứng","Effects"),HucerSettings.Effects);
        if(master!=HucerSettings.Master||musicVolume!=HucerSettings.Music||effects!=HucerSettings.Effects) HucerSettings.SetVolumes(master,musicVolume,effects);
        GUI.Label(new Rect(112,790,500,32),T("Ngôn ngữ","Language"),bodyStyle);
        if(Row(new Rect(90,832,255,55),"Tiếng Việt",true,!HucerSettings.English)) HucerSettings.SetLanguage(false);
        if(Row(new Rect(355,832,255,55),"English",true,HucerSettings.English)) HucerSettings.SetLanguage(true);
    }
    float Volume(float y,string label,float value)
    {
        GUI.Label(new Rect(112,y,360,30),label,bodyStyle);
        GUI.Label(new Rect(540,y,80,30),Mathf.RoundToInt(value*100)+"%",captionStyle);
        var track=new Rect(112,y+42,490,4);Fill(track,new Color(1,1,1,.12f));
        Fill(new Rect(track.x,track.y,track.width*value,4),new Color32(162,129,115,255));
        Fill(new Rect(track.x+track.width*value-3,track.y-5,6,14),new Color32(223,209,185,255));
        var evt=Event.current;var hit=new Rect(track.x-8,track.y-13,track.width+16,30);
        int id=GUIUtility.GetControlID(label.GetHashCode(),FocusType.Passive,hit);
        if(evt.type==EventType.MouseDown&&evt.button==0&&hit.Contains(evt.mousePosition))
        { GUIUtility.hotControl=id;value=Mathf.Clamp01((evt.mousePosition.x-track.x)/track.width);evt.Use(); }
        if(GUIUtility.hotControl==id)
        {
            if(evt.type==EventType.MouseDrag||evt.type==EventType.MouseDown) { value=Mathf.Clamp01((evt.mousePosition.x-track.x)/track.width);evt.Use(); }
            if(evt.type==EventType.MouseUp) { GUIUtility.hotControl=0;evt.Use(); }
        }
        return value;
    }
    void DrawEndings()
    {
        Header("CÁC ENDING","ENDINGS");
        for(int i=0;i<6;i++)
        {
            var entry=HucerEndingArchive.Get(i);
            string label=entry==null?"???":HucerSettings.English?entry.titleEn:entry.titleVi;
            if(Row(new Rect(90,432+i*66,530,56),(i+1).ToString("00")+"     "+label,entry!=null)) ReplayEnding(i);
        }
    }
    void DrawGuide()
    {
        Header("HƯỚNG DẪN","HOW TO PLAY");
        string[] keys={"W A S D","CHUỘT / MOUSE","E","TAB","SHIFT","CTRL","ESC"};
        string[] vi={"Di chuyển.","Di chuột: nhìn xung quanh. Chuột trái: bật/tắt đèn pin sau khi nhặt.","Đứng lên, nhặt hoặc tương tác với đồ vật trong tầm nhìn.","Mở/đóng ba lô. Nhấp để cầm hoặc cất đồ. Cầm đúng chìa rồi nhấn E để mở cửa.","Giữ để chạy nhanh. Chạy tiêu hao stamina; thả chạy để hồi lại. Thanh tự ẩn khi đầy.","Giữ để cúi thấp; không thể chạy nhanh khi cúi.","Tạm dừng. Nếu đang mở ba lô, Esc sẽ đóng ba lô trước."};
        string[] en={"Move.","Mouse: look around. Left click: toggle the flashlight after collecting it.","Stand up, pick up or interact with an object within reach.","Toggle the backpack. Click to equip or put away. Hold the matching key and press E to unlock.","Hold to sprint. Sprinting drains stamina; stop sprinting to recover. The bar hides when full.","Hold to crouch; sprinting is unavailable while crouched.","Pause. While browsing the backpack, Escape closes it first."};
        float y=434;
        var guideStyle=new GUIStyle(bodyStyle){fontSize=17};
        for(int i=0;i<keys.Length;i++)
        {
            GUI.Label(new Rect(112,y,480,24),i==1?T("CHUỘT","MOUSE"):keys[i],captionStyle);
            GUI.Label(new Rect(112,y+24,500,55),HucerSettings.English?en[i]:vi[i],guideStyle);
            y+=70;
        }
    }
    void DrawCredits()
    {
        Header("CREDIT","CREDITS");
        GUI.Label(new Rect(112,444,490,80),T("Thông tin đội ngũ sẽ được cập nhật.","Team credits will be added later."),bodyStyle);
        GUI.Label(new Rect(112,590,490,35),T("NHẠC NỀN MENU","MENU MUSIC"),captionStyle);
        GUI.Label(new Rect(112,637,490,100),"A Turn for the Worse\nKevin MacLeod (incompetech.com)",bodyStyle);
        GUI.Label(new Rect(112,752,490,80),"Creative Commons Attribution 4.0\ncreativecommons.org/licenses/by/4.0/",smallStyle);
    }
}
