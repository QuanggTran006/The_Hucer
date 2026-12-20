using UnityEngine;
using UnityEngine.UI;

// A single textured or solid rounded rectangle within the phone's flat UI.
// The outline of the display itself is defined by the Blender mesh.
internal sealed class PhoneGraphic : RawImage
{
    float radius;
    public void Show(Texture tex, Color tint, float r)
    {
        texture=tex; color=tint; radius=r;
        SetVerticesDirty();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        if(radius<=0) { base.OnPopulateMesh(vh); return; }
        var rect=rectTransform.rect;
        float r=Mathf.Min(radius,Mathf.Min(rect.width,rect.height)*.5f);
        vh.Clear();
        vh.AddVert(rect.center,color,new Vector2(.5f,.5f));
        const int steps=10;
        for(int i=0;i<4;i++)
        {
            var center=new Vector2(i==0 || i==3 ? rect.xMax-r : rect.xMin+r,
                i<2 ? rect.yMax-r : rect.yMin+r);
            for(int j=0;j<=steps;j++)
            {
                float a=(i+j/(float)steps)*Mathf.PI*.5f;
                var point=center+r*new Vector2(Mathf.Cos(a),Mathf.Sin(a));
                vh.AddVert(point,color,Rect.PointToNormalized(rect,point));
            }
        }
        int count=4*(steps+1);
        for(int i=1;i<=count;i++) vh.AddTriangle(0,i%count+1,i);
    }
}
