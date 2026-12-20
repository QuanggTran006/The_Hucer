using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using UIText=UnityEngine.UI.Text;

public sealed partial class Scene05Story
{
    const int PageWidth=420, PageHeight=906;
    MeshRenderer glass;
    Material offScreen,display;
    Camera panelCamera;
    RenderTexture pixels;
    RectTransform canvas, transcript, container;
    Vector3 panelCenter;
    Vector2 panelSize;
    Font normalFont,strongFont;
    readonly List<PhoneGraphic> shapes=new List<PhoneGraphic>();
    readonly List<UIText> strings=new List<UIText>();
    int usedShapes,usedStrings,previousCount=-1;
    float previousScroll;
    Phase previousPage;
    bool previousLanguage;
    UIText measure;

    void FindPanel()
    {
        glass=phone.GetComponentsInChildren<MeshRenderer>(true).Single(r=>r.name=="Screen_UI");
        offScreen=glass.sharedMaterial;
        // The holder is mirrored for the right hand. Preserve the original handset orientation.
        var handset=glass.transform.parent;
        var scale=handset.localScale;
        scale.x=-Mathf.Abs(scale.x);
        handset.localScale=scale;
        var bounds=glass.GetComponent<MeshFilter>().sharedMesh.bounds;
        var basis=phone.worldToLocalMatrix*glass.transform.localToWorldMatrix;
        panelCenter=basis.MultiplyPoint3x4(bounds.center);
        var diagonal=basis.MultiplyVector(bounds.size);
        panelSize=new Vector2(Mathf.Abs(diagonal.x),Mathf.Abs(diagonal.y));
    }

    // Map a pointer to the front plane, including the mirrored phone holder.
    internal Vector2 OnPanel(Vector2 mouse)
    {
        var ray=view.ScreenPointToRay(mouse);
        var local=phone.InverseTransformPoint(ray.origin)-panelCenter;
        var dir=phone.InverseTransformVector(ray.direction);
        if(Mathf.Abs(dir.z)<.0001f) return Vector2.negativeInfinity;
        var p=local-dir*(local.z/dir.z);
        return new Vector2((.5f-p.x/panelSize.x)*PageWidth,(.5f-p.y/panelSize.y)*PageHeight);
    }

    static RectTransform Layer(string id,Transform parent)
    {
        var t=(RectTransform)new GameObject(id,typeof(RectTransform)).transform;
        t.SetParent(parent,false);t.gameObject.layer=5;
        t.pivot=t.anchorMin=t.anchorMax=Vector2.up;
        return t;
    }
    static void Place(RectTransform t,Rect rect)
    {
        t.anchoredPosition=new Vector2(rect.x,-rect.y);
        t.sizeDelta=rect.size;
    }
    void OpenDisplay()
    {
        pixels=new RenderTexture(PageWidth*2,PageHeight*2,24,RenderTextureFormat.ARGB32)
            {name="Minh · OLED",filterMode=FilterMode.Bilinear,wrapMode=TextureWrapMode.Clamp};
        display=new Material(drawing) {name="Minh · Display"};
        display.SetTexture("_BaseMap",pixels);
        display.SetTextureScale("_BaseMap",Vector2.one);
        display.SetTextureOffset("_BaseMap",Vector2.zero);
        panelCamera=new GameObject("Minh · Phone UI").AddComponent<Camera>();
        panelCamera.enabled=false;
        panelCamera.transform.position=new Vector3(0,-1000,0);
        panelCamera.targetTexture=pixels;
        panelCamera.clearFlags=CameraClearFlags.SolidColor;
        panelCamera.backgroundColor=Color.black;
        panelCamera.orthographic=true;panelCamera.orthographicSize=1;
        panelCamera.nearClipPlane=.1f;panelCamera.farClipPlane=2;
        panelCamera.depth=view.depth-1;
        panelCamera.cullingMask=1<<5;
        panelCamera.allowHDR=panelCamera.allowMSAA=false;
        canvas=Layer("420 x 906",panelCamera.transform);
        var ui=canvas.gameObject.AddComponent<Canvas>();
        ui.renderMode=RenderMode.ScreenSpaceCamera;
        ui.worldCamera=panelCamera;ui.planeDistance=1;ui.scaleFactor=2;
        readerViewport=Layer("Reader viewport",canvas);
        Place(readerViewport,new Rect(0,104,420,743));
        readerViewport.gameObject.AddComponent<RectMask2D>();
        readerBody=Layer("Reader content",readerViewport);
        transcript=Layer("History",canvas);
        Place(transcript,new Rect(0,104,420,732));
        transcript.gameObject.AddComponent<RectMask2D>();
        normalFont=Resources.Load<Font>("BackpackHUD/BeVietnamPro-Regular");
        strongFont=Resources.Load<Font>("BackpackHUD/BeVietnamPro-SemiBold");
        measure=Layer("Layout",canvas).gameObject.AddComponent<UIText>();
        measure.font=normalFont;measure.fontSize=18;measure.supportRichText=false;
        measure.enabled=false;
    }
    void DisposeDisplay()
    {
        if(panelCamera) {panelCamera.targetTexture=null;Destroy(panelCamera.gameObject);}
        if(pixels) {pixels.Release();Destroy(pixels);}
        if(display) Destroy(display);
    }
    T Take<T>(List<T> list,ref int index,Rect rect) where T:Graphic
    {
        if(index==list.Count)
        {
            var item=Layer(typeof(T).Name,container).gameObject.AddComponent<T>();
            item.raycastTarget=false;list.Add(item);
        }
        var graphic=list[index++];
        var t=graphic.rectTransform;
        if(t.parent!=container)t.SetParent(container,false);
        t.SetAsLastSibling();
        Place(t,rect);
        graphic.gameObject.SetActive(true);
        return graphic;
    }
    void Tile(Rect r,Color c,float radius=0) =>
        Take(shapes,ref usedShapes,r).Show(null,c,radius);
    void Art(float x,float y,float w,float h,Texture2D tex,float radius=0) =>
        Take(shapes,ref usedShapes,new Rect(x,y,w,h)).Show(tex,Color.white,radius);
    void Caption(Rect rect,string value,int size,Color c,bool strong=false,TextAnchor align=TextAnchor.MiddleCenter,bool wrap=false)
    {
        var label=Take(strings,ref usedStrings,rect);
        label.font=strong?strongFont:normalFont;
        label.fontSize=size;label.color=c;label.alignment=align;
        label.supportRichText=false;
        label.horizontalOverflow=wrap?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow;
        label.verticalOverflow=VerticalWrapMode.Overflow;
        label.text=value;
    }

    void LateUpdate()
    {
        bool visible=started && Current>=Phase.Lock && Current<=Phase.Done;
        if(!visible)
        {
            if(panelCamera && panelCamera.enabled) panelCamera.enabled=false;
            if(display && glass.sharedMaterial==display) glass.sharedMaterial=offScreen;
            previousCount=-1;
            return;
        }
        if(!panelCamera) OpenDisplay();
        bool draw=readerDirty || Current!=previousPage || Count!=previousCount || previousScroll!=scrollBack ||
            !pixels.IsCreated() || previousLanguage!=HucerSettings.English || Current==Phase.Lock || Current==Phase.Unlock;
        bool moved=Reading!=Reader.None && ReaderOffset!=previousOffset;
        panelCamera.enabled=draw || moved;
        if(!draw && moved)PositionReader();
        if(!draw)return;
        glass.sharedMaterial=display;
        usedShapes=usedStrings=0;
        container=canvas;
        transcript.gameObject.SetActive(Current>=Phase.Chat);
        readerViewport.gameObject.SetActive(Reading!=Reader.None);
        readerDirty=false;
        if(Reading!=Reader.None) RenderReader();
        else if(Current<=Phase.Home) HomeScreen();
        else
        {
            if(Current==Phase.Inbox) Inbox(); else Conversation();
            Art(0,0,420,46,status);
            // The Halo tab and compose textures include their own home indicator.
        }
        for(int i=usedShapes;i<shapes.Count;i++)shapes[i].gameObject.SetActive(false);
        for(int i=usedStrings;i<strings.Count;i++)strings[i].gameObject.SetActive(false);
        previousScroll=scrollBack;previousCount=Count;previousPage=Current;
        previousLanguage=HucerSettings.English;
    }
}
