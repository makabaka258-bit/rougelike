using UnityEngine;

// Render the chart, type and HUD after colour grading. The same screen-space
// drawing commands also work in the offscreen Windows test player.
public sealed partial class KiteWalk
{
    Material inkPass;
    TextGenerator typesetter;
    Matrix4x4 paper;
    bool wrapping,painting;
    void EndFill()
    {
        if(!painting)return;
        GL.End();painting=false;
    }
    void StartFill(Texture texture,bool glyph=false)
    {
        EndFill();
        inkPass.mainTexture=texture;
        inkPass.SetFloat("_Glyph",glyph?1:0);
        inkPass.SetPass(0);
        GL.Begin(GL.QUADS);
        painting=true;
    }
    void PaintChart(RenderTexture output)
    {
        if(!room||!room.Player||!font)return;
        if(!inkPass)
        {
            inkPass=new Material(Resources.Load<Shader>("Ember/Ink"));
            typesetter=new TextGenerator(256);
        }
        RenderTexture.active=output;
        GL.PushMatrix();
        GL.LoadPixelMatrix(0,Screen.width,Screen.height,0);
        try
        {
            paper=Matrix4x4.identity;
            DrawOverlay();
            repaints++;
        }
        finally
        {
            EndFill();
            GL.PopMatrix();
        }
    }
    void Rectangle(Rect r,Color c)
    {
        GL.Color(c);
        void Corner(float x,float y,float u,float v)
        {
            GL.TexCoord2(u,v);
            GL.Vertex(paper.MultiplyPoint3x4(new Vector3(x,y,0)));
        }
        Corner(r.xMin,r.yMin,0,1);
        Corner(r.xMax,r.yMin,1,1);
        Corner(r.xMax,r.yMax,1,0);
        Corner(r.xMin,r.yMax,0,0);
    }
    void AtlasFill(Rect r,Color c)
    {
        if(!painting)StartFill(Texture2D.whiteTexture);
        Rectangle(r,c);
    }
    void AtlasText(Rect r,string s,Color c,int size=16,bool centre=false)
    {
        if(string.IsNullOrEmpty(s))return;
        EndFill();
        var settings=new TextGenerationSettings
        {
            font=font,fontSize=Mathf.Max(10,Mathf.RoundToInt(size*AtlasUnit)),
            color=Color.white,lineSpacing=1,scaleFactor=1,
            fontStyle=FontStyle.Normal,textAnchor=centre?TextAnchor.MiddleCenter:TextAnchor.MiddleLeft,
            horizontalOverflow=wrapping?HorizontalWrapMode.Wrap:HorizontalWrapMode.Overflow,
            verticalOverflow=VerticalWrapMode.Overflow,generateOutOfBounds=true,
            generationExtents=r.size*AtlasUnit,pivot=Vector2.up,
            alignByGeometry=true,richText=false
        };
        if(!typesetter.Populate(s,settings))return;
        var typed=typesetter.verts;
        var origin=r.position*AtlasUnit;
        StartFill(font.material.mainTexture,true);
        GL.Color(c);
        for(int i=0;i<typed.Count;i++)
        {
            var v=typed[i];
            GL.TexCoord2(v.uv0.x,v.uv0.y);
            GL.Vertex3(Mathf.Round(origin.x+v.position.x),Mathf.Round(origin.y-v.position.y),0);
        }
        EndFill();
    }
}
