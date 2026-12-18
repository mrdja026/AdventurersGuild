using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    string Remaining() => Game.BlocksUntilReturn == 1 ? "1 block" : $"{Game.BlocksUntilReturn} blocks";

    void Recruitment()
    {
        if (Game.Shortlist.Count != 0)
        {
            for (int i=0;i<Game.Shortlist.Count;i++) CandidateCard(68+i*531,Game.Shortlist[i]);
            return;
        }
        BookHeading(68,"THE RIVERSIDE CHAPTER","Letters of introduction");
        if (Event.current.type==EventType.Repaint) GUI.DrawTexture(new Rect(89,206,410,265),woodcut);
        Rule(94,495,399);
        WaxSeal(294,495,32);
        MenuLabel(68,539,453,35,"One opening    ·    Fighter",18,Sepia);
        BookHeading(599,Prototype.Destination+"    /    "+Prototype.TripBlocks+" BLOCKS","Recruitment");
        if (Game.Scout == null)
        {
            MenuLabel(606,236,439,75,"Select a scout to visit the inn and bring back two reports. You decide who joins.",18,Ink,true);
            for (int i=0;i<Prototype.RecruiterNames.Count;i++)
            {
                string name=Prototype.RecruiterNames[i];
                if (BookButton(new Rect(599+i*231,324,222,45),name,recruiter==name)) recruiter=name;
            }
            Rule(599,398,453);
            MenuLabel(605,418,441,72,$"Hiring budget   {Coins.Format(Game.AvailableCopper)}\nTonight’s bills and the recruit’s board are reserved.",16,Sepia,true);
            if (recruiter!=null && BookButton(new Rect(599,533,453,46),$"Send {recruiter} to {Prototype.Destination}",true))
                SendScout(recruiter);
            return;
        }
        int arrival=Game.Block+Game.BlocksUntilReturn;
        string status=Game.BlocksUntilReturn>Prototype.TripBlocks ? $"{Game.Scout} departs next block" : $"{Game.Scout} is scouting in {Prototype.Destination}";
        MenuLabel(599,255,453,41,status,20,Ink);
        MenuLabel(599,301,453,31,Remaining()+" until return",17,Fern);
        float progress=(Prototype.TripBlocks-Game.BlocksUntilReturn+(float)Game.ElapsedMs/Prototype.BlockMs)/Prototype.TripBlocks;
        Fill(new Rect(608,356,433,9),Sage);
        Fill(new Rect(608,356,433*Mathf.Clamp01(progress),9),Malachite);
        MenuLabel(599,393,453,35,$"Reports due   /   Week {arrival/28+1}   {Days[arrival/4%7]} {Times[arrival%4]}",17,Ink);
        MenuLabel(617,461,417,70,Game.Speed==0 ? "Use Next block or choose a speed to continue." :
            "Stay here to pause on return.",16,Fern,true);
    }

    void CandidateCard(int x, Candidate candidate)
    {
        BookHeading(x,$"{Game.Scout}’s report    /    {candidate.Role}    /    {Coins.Format(candidate.Cost)}",candidate.Name);
        for (int i=0;i<6;i++)
        {
            var ability=(Ability)i;
            int left=x+75*i;
            MenuLabel(left,209,75,20,Prototype.StatLabel(ability),14,Fern);
            ScriptTitle(left,229,75,30,candidate[ability].ToString(),21);
        }
        Rule(x,273,453);
        Text(x,284,453,21,"ESTIMATED POTENTIAL",13,Oxblood,true);
        Text(x,306,453,27,candidate.Estimate,17,Ink,true);
        Text(x,334,453,21,"AMBITION",13,Oxblood,true);
        Text(x,354,453,24,candidate.Ambition,16,Ink);
        Text(x,383,453,21,"SCOUT’S FIRST IMPRESSION",13,Oxblood,true);
        Text(x,406,453,43,candidate.Impression,16,Ink,false,TextAnchor.UpperLeft,true);
        Text(x,453,453,48,candidate.Observation,15,Sepia,false,TextAnchor.UpperLeft,true);
        MenuLabel(x,504,453,30,Game.HiredId==null ? $"Hiring budget   {Coins.Format(Game.AvailableCopper)}" :
            "Original scouting report",15,Sepia);
        var action=new Rect(x,545,453,40);
        int balance = Game.AvailableCopper - candidate.Cost;
        if (Game.HiredId != null || !Game.CanAfford(candidate))
        {
            bool signed = candidate.Id == Game.HiredId;
            string result = signed ? "Joined the guild" : Game.HiredId == null ? Game.Arrears > 0 ? "Clear outstanding debts first" : $"Need {Coins.Format(-balance)} more" : "Opening filled";
            Fill(action, signed ? Practice : Rest);
            Text(action.x, action.y, action.width, action.height, result, 17, Ink, true, TextAnchor.MiddleCenter);
        }
        else if (BookButton(action, $"Hire {candidate.Name}   /   {Coins.Format(balance)} free", true))
            Hire(candidate.Id);
    }
}
