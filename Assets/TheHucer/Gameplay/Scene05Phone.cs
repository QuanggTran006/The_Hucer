using UnityEngine;
using static HucerSettings;

public sealed partial class Scene05Story
{
    public Texture2D wallpaper,apps,status,tools,contact,tabs,compose,padlock,group,trang;
    GUIStyle regular,bold,answer;
    static readonly Color ink=new Color32(21,31,42,255), gray=new Color32(105,118,132,255),
        gold=new Color32(253,213,149,255);
    static float Hud => Mathf.Min(Screen.width/1600f,Screen.height/900f);
    static Rect CloseRect => new Rect(27*Hud,27*Hud,222*Hud,57*Hud);

    void Styles()
    {
        if(regular!=null) return;
        regular=new GUIStyle { font=Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular"),richText=false };
        bold=new GUIStyle(regular) { font=Resources.Load<Font>("BackpackHUD/BeVietnamPro-SemiBold") };
        answer=new GUIStyle(GUI.skin.button) { font=regular.font,fontSize=25,wordWrap=true,alignment=TextAnchor.MiddleLeft,padding=new RectOffset(24,24,16,16) };
    }
    static void Fill(Rect r,Color c,float radius=0) =>
        GUI.DrawTexture(r,Texture2D.whiteTexture,ScaleMode.StretchToFill,true,0,c,0,radius);
    void Label(Rect r,string value,int size,Color c,bool strong=false,TextAnchor align=TextAnchor.MiddleCenter,bool wrap=false)
    {
        var style=strong ? bold : regular;
        style.normal.textColor=c;style.alignment=align;style.fontSize=size;style.wordWrap=wrap;
        GUI.Label(r,value,style);
    }
    void HomeScreen()
    {
        Art(0,0,420,906,wallpaper);
        if(Current!=Phase.Lock)
        {
            Art(0,0,420,46,status);
            Art(0,70,420,130,apps);
        }
        if(Current==Phase.Home)
        {
            Tile(new Rect(140,875,140,5),Color.white,3);
            return;
        }
        float y=Current==Phase.Unlock ? Mathf.Lerp(-drag,-930,Mathf.SmoothStep(0,1,elapsed/.36f)) : -drag;
        Art(0,y,420,906,wallpaper);
        Art(192,y+66,36,41,padlock);
        Caption(new Rect(0,y+115,420,120),"11:11",91,Color.white,true);
        float pulse=5*Mathf.Sin(Time.time*4);
        Tile(new Rect(204,y+788+pulse,12,12),Color.white,6);
        Caption(new Rect(0,y+804+pulse,420,53),Text("Vuốt lên để mở khóa","Swipe up to unlock"),19,Color.white,true);
        Tile(new Rect(140,y+875,140,5),Color.white,3);
    }
    void Inbox()
    {
        Tile(new Rect(0,0,420,906),Color.white);
        Tile(new Rect(0,0,420,104),new Color32(4,149,244,255));
        Art(10,54,36,36,Picture("back"));
        Caption(new Rect(55,46,304,50),"Halo",22,Color.white,true,TextAnchor.MiddleLeft);
        for(int i=0;i<3;i++)
        {
            int y=104+88*i;
            if(i==0) Tile(new Rect(0,y,420,88),new Color(.953f,.971f,1));
            if(i==0) Art(16,y+13,62,62,trang,31);
            else if(i==1) Art(16,y+13,62,62,group);
            else
            {
                Tile(new Rect(16,y+13,62,62),new Color(.21f,.67f,.59f),31);
                Caption(new Rect(16,y+13,62,62),"N",29,Color.white,true);
            }
            Caption(new Rect(93,y+11,206,32),i==0 ? "Mẹ Trang" : i==1 ? Text("Nhóm lớp","Class group") : "Nam",20,ink,i==0,TextAnchor.MiddleLeft);
            Caption(new Rect(93,y+42,273,32),i==0 ? (Count==0 ? Text("Tin nhắn mới","New message") : ConversationOver?Last:Text("Tiếp tục trò chuyện","Continue chat")) : i==1 ? Text("[Tài liệu]","[File]") : Text("Bạn: [Hình ảnh]","You: [Photo]"),16,i==0 ? ink : gray,false,TextAnchor.MiddleLeft);
            Caption(new Rect(287,y+11,115,29),i==0 ? Text("Vừa xong","Just now") : i==1 ? "22:03" : "21:14",14,gray,false,TextAnchor.MiddleRight);
            if(i==0 && Count==0) { Tile(new Rect(380,y+46,22,22),new Color(1,.27f,.32f),11);Caption(new Rect(380,y+46,22,22),"1",14,Color.white,true); }
            Tile(new Rect(93,y+87,327,1),new Color(.9f,.91f,.92f));
        }
        Art(0,821,420,85,tabs);
    }
    readonly float[] heights=new float[24], widths=new float[24];
    void Conversation()
    {
        Tile(new Rect(0,0,420,906),new Color32(226,233,242,255));
        Art(0,0,420,104,contact);
        Caption(new Rect(56,50,200,31),"Mẹ Trang",20,Color.white,true,TextAnchor.MiddleLeft);
        Caption(new Rect(56,78,200,21),Text("Vừa mới truy cập","Active now"),13,new Color(.83f,.93f,1),false,TextAnchor.MiddleLeft);
        Art(0,836,420,70,compose);
        Caption(new Rect(54,836,180,48),Text("Tin nhắn","Message"),18,gray,false,TextAnchor.MiddleLeft);
        transcript.SetAsLastSibling();
        container=transcript;
        measure.font=normalFont;measure.fontSize=18;
        float total=54;
        for(int i=0;i<Count;i++)
        {
            measure.text=messages[i].words;
            widths[i]=Mathf.Min(316,Mathf.Ceil(measure.preferredWidth)+29);
            measure.rectTransform.sizeDelta=new Vector2(widths[i]-24,0);
            heights[i]=Mathf.Ceil(measure.preferredHeight)+20;
            total+=heights[i]+8;
        }
        float overflow=Mathf.Max(0,total+14-732);
        scrollBack=Mathf.Min(scrollBack,overflow);
        float y=scrollBack-overflow;
        Tile(new Rect(163,y+14,94,27),new Color(.46f,.51f,.57f,.53f),14);
        Caption(new Rect(163,y+14,94,27),"11:11",14,Color.white);
        y+=54;
        for(int i=0;i<Count;i++)
        {
            bool mine=messages[i].sent;
            float w=widths[i],h=heights[i],x=mine ? 406-w : 46;
            if(y+h>0 && y<732)
            {
                if(!mine && (i==0 || messages[i-1].sent)) Art(7,y,32,32,trang,16);
                Tile(new Rect(x,y+1,w,h+1),new Color(.34f,.42f,.53f,.17f),13);
                Tile(new Rect(x,y,w,h),mine ? new Color32(205,241,255,255) : Color.white,13);
                Caption(new Rect(x+12,y,w-24,h),messages[i].words,18,ink,false,TextAnchor.MiddleLeft,true);
            }
            y+=h+8;
        }
        container=canvas;
    }
    void Choices()
    {
        Fill(new Rect(0,0,Screen.width,Screen.height),new Color(0,0,0,.87f));
        float s=Hud/1.2f;
        GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1920*s)/2,(Screen.height-1080*s)/2),Quaternion.identity,Vector3.one*s);
        Label(new Rect(210,200,1500,50),"HALO   /   MẸ TRANG",24,gold,true);
        Label(new Rect(250,285,1420,180),Last,34,Color.white,true);
        var options=state.first<0 ? amounts : reasons;
        for(int i=0;i<options.Length;i++)
            if(GUI.Button(new Rect(250+(i%2)*730,515+(i/2)*155,690,125),((char)('A'+i))+"  ·  "+options[i],answer)) { Choose(i); break; }
        Label(new Rect(250,875,1420,55),Text("Chọn một câu trả lời","Choose a reply"),20,Color.white);
    }
    void OnGUI()
    {
        if(!started || player.IsPaused || HucerMainMenu.Visible || player.InventoryOpen) return;
        Styles();
        var old=GUI.matrix;
        var full=new Rect(0,0,Screen.width,Screen.height);
        float s=Hud;
        if(Current==Phase.Line)
        {
            string line=Text("Aizzzz, cuối cùng cũng sửa xong, tắt máy đi ngủ thôi","Ahhh, finally fixed it. Time to turn off the computer and go to bed.");
            Fill(new Rect(0,Screen.height-178*s,Screen.width,178*s),new Color(0,0,0,.66f));
            Label(new Rect(90*s,Screen.height-159*s,330*s,44*s),"Minh",Mathf.RoundToInt(22*s),gold,true,TextAnchor.MiddleLeft);
            Label(new Rect(90*s,Screen.height-117*s,Screen.width-180*s,72*s),line,Mathf.RoundToInt(26*s),Color.white,false,TextAnchor.MiddleLeft,true);
        }
        if(Current==Phase.Choice) Choices();
        GUI.matrix=old;
        if(Current==Phase.Done || (Current==Phase.Home || Current==Phase.Inbox) && Reading==Reader.None && ConversationOver)
        {
            bool hover=CloseRect.Contains(Event.current.mousePosition);
            Fill(CloseRect,hover ? new Color(.08f,.22f,.31f) : new Color(.025f,.035f,.055f,.93f),5*s);
            Label(CloseRect,Text("Tắt điện thoại","Turn off phone"),Mathf.RoundToInt(20*s),gold,true);
        }
        if(Balance>0 || Current==Phase.Explore || Current==Phase.Sleep)
        {
            var bar=new Rect(Screen.width-289*s,26*s,263*s,58*s);
            Fill(bar,new Color(.018f,.025f,.035f,.9f));
            Fill(new Rect(bar.xMax-4*s,bar.y,4*s,bar.height),gold);
            Label(bar,Currency(Balance),Mathf.RoundToInt(23*s),Time.time-creditTime<1.25f ? new Color(.5f,1,.68f) : gold,true);
        }
        if(fade>0) Fill(full,new Color(0,0,0,fade));
        if(Current==Phase.Ending)
        {
            GUI.matrix=Matrix4x4.TRS(new Vector3(Screen.width/2f,Screen.height/2f),Quaternion.identity,Vector3.one*s);
            Label(new Rect(-400,-208,800,70),"ENDING 3",26,gold,true);
            Label(new Rect(-450,-153,900,140),Text("ĂN ĐÒN","IN TROUBLE"),74,Color.white,true);
            if(!string.IsNullOrEmpty(archiveError)) Label(new Rect(-640,-7,1280,52),archiveError,18,Color.white);
            answer.alignment=TextAnchor.MiddleCenter;
            if(GUI.Button(new Rect(-285,69,570,72),Text("Quay lại lựa chọn","Return to the decision"),answer))
            {
                if(!HucerMainMenu.Instance.ReplayEnding(2)) Restore(new State{phase=Phase.Choice,first=3,count=11});
            }
            if(GUI.Button(new Rect(-285,158,570,72),Text("Về menu chính","Main menu"),answer)) HucerMainMenu.Instance.ShowRoot();
            answer.alignment=TextAnchor.MiddleLeft;
        }
        GUI.matrix=old;
    }
}
