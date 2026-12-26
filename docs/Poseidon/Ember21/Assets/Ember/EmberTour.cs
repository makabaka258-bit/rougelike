using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Apollo.KiteCombat;

public sealed partial class KiteWalk
{
    bool filming;
    // Render each tick of the normal combat route to a fixed target. Capture
    // images outside the timed section, so PNG encoding cannot skew the tail.
    IEnumerator FilmJourney()
    {
        QualitySettings.vSyncCount=0;
        Application.targetFrameRate=-1;
        Time.captureFramerate=60;
        int width=Screen.width,height=Screen.height;
        var original=RenderTexture.active;
        var scene=RenderTexture.GetTemporary(width,height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        cam.targetTexture=scene;
        string dir=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Stills");
        Directory.CreateDirectory(dir);
        void Photograph(string name)
        {
            RenderTexture.active=scene;
            var frame=new Texture2D(width,height,TextureFormat.RGB24,false);
            frame.ReadPixels(new Rect(0,0,width,height),0,0);
            frame.Apply();File.WriteAllBytes(Path.Combine(dir,name+".png"),frame.EncodeToPNG());
            Destroy(frame);RenderTexture.active=original;
        }
        var input=JourneyInputs(true,60);
        var samples=new List<float>(5400);
        var timer=new System.Diagnostics.Stopwatch();
        float total=0,worst=0;int over=0;Vector3 slowest=Vector3.zero;
        bool strike=false,hit=false,guard=false;int index=0;
        string[] names={"Departure","Flour","Ledger","Grain","Bell"};
        int last=-1;
        yield return null;
        timer.Start();
        for(;;)
        {
            bool running=false;
            try{running=input.MoveNext();}
            catch(Exception err){Debug.LogException(err);Application.Quit(1);yield break;}
            if(!running)break;
            Follow();
            cam.Render();
            int beat=delivered?4:Chapter==4?3:Chapter==3?2:Chapter==1?1:0;
            string shot=beat!=last?names[beat]:null;
            last=beat;
            if(shot==null&&!strike&&room.Player.Phase==AttackPhase.Active){shot="Strike";strike=true;}
            if(shot==null&&!hit&&room.Player.Life<100){shot="Impact";hit=true;}
            if(shot==null&&!guard&&room.Enemies[Tollkeeper].Targetable){shot="Keeper";guard=true;}
            float ms=(float)timer.Elapsed.TotalMilliseconds;
            if(index>80&&shot==null)
            {
                samples.Add(ms);total+=ms;
                if(ms>worst){worst=ms;slowest=SurveyPoint;}
                if(ms>16.67f)over++;
            }
            if(shot!=null)Photograph("Tour-"+shot);
            index++;
            timer.Restart();
            yield return null;
        }
        cam.targetTexture=null;RenderTexture.active=original;RenderTexture.ReleaseTemporary(scene);
        samples.Sort();
        float Percent(float at)=>samples[Mathf.FloorToInt((samples.Count-1)*at)];
        Debug.Log($"SUMMARY tour {width}x{height} frames={index} sampled={samples.Count} avg={total/samples.Count:F2}ms p50={Percent(.50f):F2} p95={Percent(.95f):F2} p99={Percent(.99f):F2} longest={worst:F2} at {slowest} >16.67ms={over} gpu={SystemInfo.graphicsDeviceName}");
        Require(delivered&&strike&&guard&&repaints>=index,"tour coverage");
        Debug.Log("PASS B21 tour");Application.Quit(0);
    }
}
