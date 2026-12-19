using System;
using System.Collections;
using System.IO;
using Guild.Simulation;
using UnityEngine;

// Runs only in the temporary copy, using the game's original scene and simulation.
public sealed partial class GuildBoard
{
    bool hud;
    IEnumerator Start()
    {
        if (!SmokeTest) { allowQuit = true; Application.Quit(1); yield break; }
        float until = Time.realtimeSinceStartup + 10;
        while (!UnityEngine.Rendering.SplashScreen.isFinished && Time.realtimeSinceStartup < until)
            yield return null;
        yield return new WaitForSecondsRealtime(.5f);
        var directory = Path.Combine(Application.dataPath,"Walkthrough");
        Directory.CreateDirectory(directory);
        const int fps = 24;
        Time.captureFramerate = fps;
        var end = new WaitForEndOfFrame();
        lens = Camera.main;
        lens.orthographic = true;
        var sun = RenderSettings.sun;
        bool sample = Array.IndexOf(Environment.GetCommandLineArgs(),"-sample")>=0;
        world.Tick(Game,0,0,0);
        Watch();
        for(int i=0; i<22*fps; i++)
        {
            float t=i/(float)fps;
            // Pause on the plan, work, then accelerate and settle the shift via NextBlock.
            if (i==108) { ChangeSpeed(0); ShowCourtyard(false); SelectHero(2); }
            if (i==162) { ShowCourtyard(true); Watch(); }
            if (i==276) { SelectHero(0); ChangeSpeed(0); }
            if (i==296) ChangeSpeed(1);
            if (i==312) NextBlock();
            if (i==360) Watch();
            if (i==462) ChangeSpeed(2);
            if (i==482) ChangeSpeed(5);
            if (i==504) ChangeSpeed(10);
            if (i==513) ChangeSpeed(0);
            if (Game.Speed>0) NormalPlayback();
            float step = Mathf.Min(stepPreview, 1.72f/fps);
            stepPreview-=step;
            world.Tick(Game,selected,MotionDelta+step,1f/fps);
            hud=(i>=108 && i<162) || (i>=276 && i<360) || (i>=462 && i<528);
            world.ShowSelection(hud);
            void Take(Vector3 center,float size,float pitch,float yaw)
            {
                var angle = Quaternion.Euler(pitch,yaw,0);
                lens.orthographicSize=size;
                lens.transform.SetPositionAndRotation(center-angle*Vector3.forward*40,angle);
            }
            float p;
            if(i<162)
            {
                p=Mathf.Clamp01(t/4.5f);
                Take(Vector3.Lerp(new Vector3(-2.8f,1.5f,-6.1f),new Vector3(0,1.63f,0),p*(2-p)),
                    7.3f+2*p,31+9*p,-38+15*p);
                sun.color=Color.Lerp(new Color(1,.67f,.39f),new Color(1,.91f,.77f),p);
                sun.transform.rotation=Quaternion.Euler(26+17*p,54,0);
            }
            else if(i<198)
            {
                p=(t-6.75f)/1.5f;
                Take(world.Position(2)+new Vector3(.15f,1,-.27f),1.97f-.32f*p,33,-45+21*p);
            }
            else if(i<243)
            {
                p=(t-8.25f)/1.875f;
                Take(world.Position(0)+new Vector3(-.61f,1,.0f),1.92f-.27f*p,29+6*p,-23+18*p);
            }
            else if(i<276)
            {
                p=(t-10.125f)/1.375f;
                Take(world.Position(3)+new Vector3(.23f,1,-.47f),1.71f+.25f*p,25,-37+21*p);
            }
            else if(i<360)
            {
                p=Mathf.Clamp01((t-13)/2);
                Take(new Vector3(.3f+p*3,1,-.75f),9.5f-3.4f*p*p,39,-23);
            }
            else if(i<395)
            {
                p=(t-15)/1.46f;
                Take(new Vector3(5.56f,1,-1.19f),1.97f-.22f*p,32,-16-19*p);
            }
            else if(i<440)
            {
                p=(i-395)/45f;
                Take(new Vector3(8.9f,1.05f,-3.59f),1.84f+.12f*p,31,-34+13*p);
            }
            else if(i<462)
            {
                p=(i-440)/22f;
                Take(new Vector3(1.72f,1.16f,-2.43f),1.98f-.49f*p,24,-26-26*p);
            }
            else
            {
                p=Mathf.Clamp01((i-462)/66f);
                Take(new Vector3(2*(1-p),1.3f,-1+p),7.7f+2.4f*p,36+6*p,-23+10*p);
                float night=Mathf.SmoothStep(0,1,(p-.48f)*2.5f);
                sun.color=Color.Lerp(Color.Lerp(new Color(1,.91f,.77f),new Color(1,.57f,.29f),p*2),new Color(.48f,.59f,1),night);
                sun.intensity=2.15f-night*1.32f;
                sun.transform.rotation=Quaternion.Euler(43-25*p,54+70*p,0);
                RenderSettings.ambientSkyColor=Color.Lerp(new Color(.76f,.83f,.96f),new Color(.31f,.39f,.65f),night);
                RenderSettings.ambientEquatorColor=Color.Lerp(new Color(.65f,.63f,.62f),new Color(.26f,.31f,.47f),night);
            }
            if(i%12==0 || i==312) Debug.Log($"SHOT {i} block {Game.Block} ms {Game.ElapsedMs} balance {Game.Copper}");
            if(i>=198 && i<440) world.CheckTiming(i);
            if(sample && i%12!=0 && i!=513) continue;
            yield return end;
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            File.WriteAllBytes(Path.Combine(directory,$"f{i:D4}.jpg"),shot.EncodeToJPG(98));
            Destroy(shot);
        }
        Debug.Log("FILM COMPLETE");
        Application.Quit(0);
    }
}

sealed partial class CourtyardWorld
{
    public void CheckTiming(int frame) => Debug.Log($"POSE {frame} {roster[0].Motion.Impact:F3} {roster[4].Motion.RangePhase:F3}");
    public void ShowSelection(bool value)
    {
        ring.gameObject.SetActive(value);
        outline.gameObject.SetActive(value);
    }
}
