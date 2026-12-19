using Guild.Simulation;
using System;
using System.IO;
using UnityEngine;

public sealed partial class GuildBoard
{
    readonly bool SmokeTest = Array.IndexOf(Environment.GetCommandLineArgs(),"-guildSmoke")>=0;
    string SaveDirectory, SaveMessage;
    string CampaignPath => Path.Combine(SaveDirectory,"campaign.guild");
    bool CanContinue => File.Exists(CampaignPath) || File.Exists(CampaignPath+".bak");
    bool recovered, saveFailed;

    void InitCampaignFiles()
    {
        SaveDirectory = SmokeTest
            ? Path.Combine(Application.temporaryCachePath,"GuildSmoke",Guid.NewGuid().ToString("N"))
            : Path.Combine(Application.persistentDataPath,"AdventurersGuild");
        InitBalanceTrial();
    }

    string RulesPath => Path.Combine(SaveDirectory,"balance.rules");
    int? trialSeed;

    void InitBalanceTrial()
    {
        var args=Environment.GetCommandLineArgs();
        int index=Array.IndexOf(args,"-guildTrial");
        if (index<0) return;
        // Fail closed even if the trial argument or profile is damaged.
        SaveDirectory=Path.Combine(Application.temporaryCachePath,"GuildTrial",Guid.NewGuid().ToString("N"));
        if (index+2>=args.Length || !Guid.TryParseExact(args[index+1],"N",out var id) ||
            !int.TryParse(args[index+2],out var seed)) return;
        SaveDirectory=Path.GetFullPath(Path.Combine(Application.dataPath,"../../../Logs/BalanceLab/play",id.ToString("N")));
        trialSeed=seed;
    }

    bool SaveCampaign()
    {
        if (DevActive || Game.IsPlaytest) return false;
        try
        {
            Directory.CreateDirectory(SaveDirectory);
            string file=CampaignPath, temp=file+".tmp";
            byte[] bytes=Game.Save();
#if UNITY_WEBGL && !UNITY_EDITOR
            // IDBFS mirrors file writes to browser storage. File.Replace is not
            // supported on every WebAssembly filesystem.
            if (!recovered && File.Exists(file)) File.Copy(file,file+".bak",true);
            File.WriteAllBytes(file,bytes);
#else
            using (var output=new FileStream(temp, FileMode.Create, FileAccess.Write, FileShare.None))
            {
                output.Write(bytes,0,bytes.Length);
                output.Flush(true);
            }
            // Never replace the good backup with a damaged primary.
            if (File.Exists(file)) File.Replace(temp,file,recovered?null:file+".bak");
            else File.Move(temp,file);
#endif
            recovered=saveFailed=false;
            SaveMessage="Campaign saved.";
            return true;
        }
        catch (Exception e)
        {
            Debug.LogWarning(e.Message);
            saveFailed=true;
            SaveMessage="Could not save. Check disk space and folder access.";
            return false;
        }
    }

    void Autosave()
    {
        if (inCampaign && !SmokeTest && !DevActive) SaveCampaign();
    }

    void SetCampaign(GuildWeek next)
    {
        Game=next;
        ChangeSpeed(0);
        fractionMs=0;
        watch=following=false;
        previous=openingWeek=null;
        comparison=summary=recruiter=null;
        focus=Vector3.up;
        viewSize=DefaultSize;
        history=Vector2.zero;
        PickMember(0);
        hovered=-1;
        overNotice=false;
        // OnGUI can draw the new campaign before LateUpdate runs a first tick.
        world.Tick(Game,selected,0,0);
        ShowCourtyard(true);
        ReviewWeek();
    }

    bool NewCampaign()
    {
        var old=Game;
        try
        {
            var rules=trialSeed.HasValue || File.Exists(RulesPath)
                ? BalanceRules.Decode(File.ReadAllText(RulesPath)) : BalanceRules.Original;
            Game=GuildWeek.NewCampaign(trialSeed ?? Guid.NewGuid().GetHashCode(),rules);
        }
        catch (Exception e)
        {
            Debug.LogWarning(e.Message);
            SaveMessage="Could not read balance settings. Restore defaults in Balance Lab.";
            return false;
        }
        if (!SaveCampaign()) { Game=old; return false; }
        SetCampaign(Game);
        return true;
    }

    bool LoadCampaign()
    {
        foreach (string file in new[]{CampaignPath,CampaignPath+".bak"})
        {
            if (!File.Exists(file)) continue;
            try
            {
                var loaded=GuildWeek.Load(File.ReadAllBytes(file));
                SetCampaign(loaded);
                recovered=file!=CampaignPath;
                SaveMessage=recovered?"Recovered the previous save.":"Campaign loaded.";
                saveFailed=false;
                return true;
            }
            catch (Exception e) { Debug.LogWarning(e.Message); }
        }
        SaveMessage="No readable campaign found. Your files have been kept.";
        return false;
    }
}
