using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering;

public sealed partial class GuildBoard
{
    [Serializable]
    struct Options
    {
        public int width, height, quality, scale, pan, sensitivity, bookAttenuation;
        public int musicAttenuation;
        public bool borderless, reduceMotion, mutePages;
        public FullScreenMode Mode => borderless ? FullScreenMode.FullScreenWindow : FullScreenMode.Windowed;
    }

    Options currentOptions, draft;
    float revertAt;
    readonly List<Vector2Int> sizes = new List<Vector2Int>();
    static readonly string[] QualityLabels = { "Low", "Medium", "High" };
    string PreferencesPath => Path.Combine(SaveDirectory,"display.json");
    float UiScale => currentOptions.scale * .01f;
    float CameraSpeed => currentOptions.pan * .01f;
    float MouseSensitivity => currentOptions.sensitivity * .01f;

    void InitSettings()
    {
        var desktop=Screen.currentResolution;
        void Include(int w,int h)
        {
            var size=new Vector2Int(w,h);
            if (!sizes.Contains(size)) sizes.Add(size);
        }
        Include(Screen.width,Screen.height);
        foreach (var resolution in Screen.resolutions)
            if (resolution.width>=960 && resolution.height>=600 &&
                resolution.width<=desktop.width && resolution.height<=desktop.height)
                Include(resolution.width,resolution.height);
        sizes.Sort((a,b)=>a.x==b.x?a.y.CompareTo(b.y):a.x.CompareTo(b.x));
        currentOptions=new Options{
            width=Screen.width,height=Screen.height, borderless=Screen.fullScreen, quality=2,
            scale=100,pan=100,sensitivity=100
        };
        if (SmokeTest || !File.Exists(PreferencesPath)) return;
        try
        {
            var saved=JsonUtility.FromJson<Options>(File.ReadAllText(PreferencesPath));
            if (saved.quality<0 || saved.quality>=QualityLabels.Length || saved.scale<75 || saved.scale>100 ||
                saved.pan<50 || saved.pan>200 || saved.sensitivity<50 || saved.sensitivity>200) return;
            if (Application.platform!=RuntimePlatform.WebGLPlayer && sizes.Contains(new Vector2Int(saved.width,saved.height)))
            {
                if (!Application.isEditor && (saved.width!=Screen.width || saved.height!=Screen.height ||
                    saved.Mode!=Screen.fullScreenMode))
                    Screen.SetResolution(saved.width,saved.height,saved.Mode);
            }
            else
            {
                saved.width=Screen.width;
                saved.height=Screen.height;
                saved.borderless=Screen.fullScreen;
            }
            saved.bookAttenuation=Mathf.Clamp(saved.bookAttenuation,0,100);
            saved.musicAttenuation=Mathf.Clamp(saved.musicAttenuation,0,100);
            currentOptions=saved;
            AdjustLighting(saved.quality);
        }
        catch (Exception e) { Debug.LogWarning("Guild preferences could not be read. "+e.Message); }
    }

    // The Windows build ships one URP pipeline. Preserve its depth texture for hero outlines.
    static void AdjustLighting(int quality)
    {
        var light=RenderSettings.sun;
        if (!light) return;
        light.shadows=quality==0 ? LightShadows.None : quality==1 ? LightShadows.Hard : LightShadows.Soft;
        light.shadowResolution=quality==0 ? LightShadowResolution.Low :
            quality==1 ? LightShadowResolution.Medium : LightShadowResolution.High;
    }

    void OpenSettings()
    {
        draft=currentOptions;
        if (Screen.fullScreenMode==FullScreenMode.Windowed)
        {
            draft.width=Screen.width;
            draft.height=Screen.height;
            var size=new Vector2Int(draft.width,draft.height);
            if (!sizes.Contains(size)) sizes.Add(size);
            currentOptions.width=draft.width;
            currentOptions.height=draft.height;
        }
        TurnTo(Leaf.Settings);
    }

    void ApplySettings()
    {
        if (Application.platform!=RuntimePlatform.WebGLPlayer && !Application.isEditor && !SmokeTest && (draft.width!=currentOptions.width ||
            draft.height!=currentOptions.height || draft.borderless!=currentOptions.borderless))
        {
            Screen.SetResolution(draft.width,draft.height,draft.Mode);
            revertAt=Time.realtimeSinceStartup+15;
            TurnTo(Leaf.DisplayCheck);
        }
        else KeepSettings();
    }

    void KeepSettings()
    {
        currentOptions=draft;
        if (BookLevel==0) HushBook();
        else if (currentOptions.mutePages) paperVoice.Stop();
        AdjustLighting(currentOptions.quality);
        TurnTo(HomePage);
        if (SmokeTest) return;
        try
        {
            Directory.CreateDirectory(SaveDirectory);
            File.WriteAllText(PreferencesPath,JsonUtility.ToJson(currentOptions,true));
            notice="Settings saved.";
        }
        catch (Exception e)
        {
            Debug.LogWarning("Guild preferences could not be written. "+e.Message);
            notice="Settings applied for this session only.";
        }
    }

    void RevertDisplay()
    {
        Screen.SetResolution(currentOptions.width,currentOptions.height,currentOptions.Mode);
        draft=currentOptions;
        TurnTo(Leaf.Settings);
        notice="Display reverted.";
    }

    int SettingRow(int y,string label,string value)
    {
        Text(609,y,158,33,label,16,Ink,true);
        MenuLabel(798,y,151,33,value,15,Ink);
        int change=0;
        if (Nudge(768,y,"‹")) change=-1;
        if (Nudge(950,y,"›")) change=1;
        Fill(new Rect(609,y+31,375,1),new Color32(205,178,133,255));
        return change;
    }

    bool Nudge(int x,int y,string symbol)
    {
        var r=new Rect(x,y+2,33,29);
        bool click=Hit(r,Pine);
        MenuLabel(r.x,r.y-2,r.width,r.height,symbol,24,Paper);
        return click;
    }

    void SettingsPage()
    {
        ScriptTitle(600,91,395,52,"Settings",36);
        Rule(604,148,387);
#if UNITY_WEBGL && !UNITY_EDITOR
        MenuLabel(609,164,375,42,"Resize your browser or use fullscreen.",15,Sepia,true);
#else
        if (SettingRow(154,"Display mode",draft.borderless?"Borderless":"Windowed")!=0)
            draft.borderless=!draft.borderless;
        int resolution=SettingRow(186,"Resolution",$"{draft.width} × {draft.height}");
        if (resolution!=0)
        {
            int index=sizes.IndexOf(new Vector2Int(draft.width,draft.height));
            var size=sizes[(index+resolution+sizes.Count)%sizes.Count];
            draft.width=size.x;
            draft.height=size.y;
        }
#endif
        int quality=SettingRow(218,"Graphics quality",QualityLabels[draft.quality]);
        draft.quality=(draft.quality+quality+QualityLabels.Length)%QualityLabels.Length;
        draft.scale=Mathf.Clamp(draft.scale+5*SettingRow(250,"UI scale",draft.scale+"%"),75,100);
        draft.pan=Mathf.Clamp(draft.pan+10*SettingRow(282,"Camera speed",draft.pan+"%"),50,200);
        draft.sensitivity=Mathf.Clamp(draft.sensitivity+10*SettingRow(314,"Mouse sensitivity",draft.sensitivity+"%"),50,200);
        if (SettingRow(346,"Book motion",draft.reduceMotion ? "Reduced" : "Full")!=0)
            draft.reduceMotion=!draft.reduceMotion;
        int volume=100-draft.bookAttenuation;
        int change=SettingRow(378,"Book & dice",volume==0 ? "Off" : volume+"%");
        if (change!=0)
        {
            volume=Mathf.Clamp(volume+change*10,0,100);
            draft.bookAttenuation=100-volume;
            HushBook();
            PlayBook(penVoice,Sound.Quill1,.52f,level:volume*.01f);
        }
        if (SettingRow(410,"Page sounds",draft.mutePages ? "Off" : "On")!=0)
            draft.mutePages=!draft.mutePages;
        int music=100-draft.musicAttenuation;
        int step=SettingRow(442,"Music",music==0 ? "Off" : music+"%");
        draft.musicAttenuation=Mathf.Clamp(draft.musicAttenuation-10*step,0,100);
        if (LedgerButton(480,"Apply",true,true,606,178)) ApplySettings();
        if (LedgerButton(480,"Cancel",false,true,810,178)) TurnTo(HomePage);
        if (!string.IsNullOrEmpty(notice)) MenuLabel(612,528,370,27,notice,14,Oxblood);
    }
}
