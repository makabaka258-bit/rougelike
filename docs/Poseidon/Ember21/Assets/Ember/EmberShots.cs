using UnityEngine;
using System.Collections;
using System.IO;
using Apollo.KiteCombat;

public sealed partial class KiteWalk
{
    RenderTexture proofSurface;
    int repaints;
    // Explicit target for headless UI checks. The real camera and the same
    // repaint path as the interactive player draw to one offscreen surface.
    IEnumerator InterfaceShots()
    {
        string target=Path.Combine(Path.GetDirectoryName(Application.dataPath),"Stills");
        Directory.CreateDirectory(target);
        Application.runInBackground=true;
        int count=0;
        var saved=RenderTexture.active;
        proofSurface=RenderTexture.GetTemporary(Screen.width,Screen.height,24,RenderTextureFormat.ARGB32,RenderTextureReadWrite.Default,4);
        cam.targetTexture=proofSurface;
        IEnumerator Shot(string name)
        {
            if(portrait)FramePortrait();else Follow();
            yield return null;
            yield return new WaitForEndOfFrame();
            cam.Render();
            RenderTexture.active=proofSurface;
            var frame=new Texture2D(Screen.width,Screen.height,TextureFormat.RGB24,false);
            frame.ReadPixels(new Rect(0,0,Screen.width,Screen.height),0,0);
            frame.Apply();
            RenderTexture.active=saved;
            if(count<2)Debug.Log("QA interface "+name+" paints "+repaints+" sample "+frame.GetPixel(32,Screen.height-36));
            File.WriteAllBytes(Path.Combine(target,name+".png"),frame.EncodeToPNG());
            count++;Destroy(frame);
        }
        Mark(false);Visit(false);
        yield return Shot("01-Start");
        var before=here;var equipped=room.Player.Equipped;
        OpenPortrait();
        for(int i=0;i<5;i++)
        {
            studyWeapon=i%4;studyYaw=i==4?24:157;
            yield return Shot("Portrait"+i);
        }
        ClosePortrait();
        Require(here==before&&room.Player.Equipped==equipped&&passage==0,"portrait mutated player");
        map=true;yield return Shot("02-Atlas");map=false;
        guide=LampGuide;selectedLamp=1;map=true;yield return Shot("13-Detour");map=false;
        yield return Shot("14-Trail");PickGuide(StoryGuide);
        SimulateInput(1f/60,new CombatInput{morph=true,aim=Vector3.right},false);
        for(int i=0;i<64;i++)SimulateInput(1f/60,new CombatInput{aim=Vector3.right},false);
        for(int i=0;i<106;i++)
        {
            SimulateInput(1f/60,new CombatInput{specialDown=i==0,special=true,aim=Vector3.right},false);
            cast.Tick(1f/60);
        }
        if(room.Player.Form.Model!=1||room.Player.Charge<.91f){Debug.LogError("FAIL bow draw");Application.Quit(1);yield break;}
        OpenPortrait();ClosePortrait();
        yield return Shot("Bow-draw");
        for(int i=0;i<9;i++)SimulateInput(1f/60,new CombatInput{specialUp=i==0,aim=Vector3.right},false);
        if(room.Player.Phase==AttackPhase.Charging){Debug.LogError("FAIL bow release");Application.Quit(1);yield break;}
        Begin();
        help=true;until=0;yield return Shot("03-Keys");help=false;
        Place(traces[Flour]);Visit(false);Mark(false);yield return Shot("04-Hearth");
        Mark(true);Place(traces[Ledger]);Mark(false);yield return Shot("05-Ledger");
        Mark(true);Place(traces[Seed]);Mark(true);yield return Shot("06-Vault");
        Place(P(-55,10.3f));until=0;yield return Shot("07-Stairs");
        Place(P(-17,28,6.12f));
        for(int i=0;i<94;i++)Step(1f/60,new CombatInput{aim=Vector3.right});
        yield return Shot("08-Contact");
        paused=true;yield return Shot("09-Pause");paused=false;
        Begin();Place(traces[Bell]);
        kept=1<<Flour|1<<Ledger|1<<Seed;
        room.Enemies[Tollkeeper].gameObject.SetActive(true);
        room.Enemies[Tollkeeper].Damage(9999,Vector3.zero);
        Mark(true);
        yield return Shot("10-Passage");
        boats=5;yield return Shot("16-Rescue");
        Begin();Place(Mooring(0));PickGuide(LampGuide);Signal(false);until=0;
        yield return Shot("11-Signal");
        room.Enemies[lampKeepers[0]].gameObject.SetActive(true);
        room.Enemies[lampKeepers[0]].Damage(9999,Vector3.zero);Signal(true);
        yield return Shot("12-Return");
        for(int i=1;i<5;i++)
        {
            Place(Mooring(i)+A(4.6f,0,-4.6f));guide=LampGuide;selectedLamp=i;itinerary=null;until=0;
            yield return Shot("Harbour"+i);
        }
        Place(Mooring(3));PickGuide(StoryGuide);map=true;yield return Shot("15-Homeward");map=false;
        cam.targetTexture=null;
        RenderTexture.ReleaseTemporary(proofSurface);
        proofSurface=null;
        if(repaints<16){Debug.LogError("FAIL hud missing repaint");Application.Quit(1);yield break;}
        Debug.Log($"PASS B21 hud {count} screens {Screen.width} x {Screen.height}");
        Application.Quit(0);
    }
}
