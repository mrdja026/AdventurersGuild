using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    string Remaining() => Game.BlocksUntilReturn == 1 ? "1 block" : $"{Game.BlocksUntilReturn} blocks";

    void Recruitment()
    {
        if (Game.Shortlist.Count != 0)
        {
            Text(293, 97, 600, 32, $"{Prototype.Destination}   /   {Game.Scout}’s report", 24, Paper, true);
            Text(865, 99, 235, 28, $"{Coins.Format(Game.AvailableCopper)} to spend", 18, Gold, true, TextAnchor.MiddleRight);
            string note = Game.HiredId == null
                ? "One opening. The hiring budget reserves tonight’s bills and the new member’s wage and board."
                : "Signing complete. These are the original reports. Choose a name on the roster for current scores.";
            Text(294, 133, 805, 26, note, 17, Sage);
            for (int i = 0; i < Game.Shortlist.Count; i++)
                CandidateCard(292 + i * 412, Game.Shortlist[i]);
            return;
        }

        PaperPage(new Rect(292, 92, 808, 356));
        Text(316, 111, 500, 32, "Recruitment", 24, Ink, true);
        Text(790, 111, 286, 32, "ONE OPENING   /   FIGHTER", 15, Fern, true, TextAnchor.MiddleRight);
        Fill(new Rect(316, 157, 760, 2), Rest);
        if (Game.Scout == null)
        {
            Text(316, 180, 380, 25, "1    CHOOSE A RECRUITER", 15, Fern, true);
            for (int i = 0; i < Prototype.RecruiterNames.Count; i++)
            {
                string name = Prototype.RecruiterNames[i];
                if (Button(new Rect(316 + i * 180, 220, 168, 47), name, recruiter == name))
                    recruiter = name;
            }
            Text(710, 180, 358, 25, "2    SCOUTING DESTINATION", 15, Fern, true);
            Text(710, 227, 358, 30, $"{Prototype.Destination}   /   {Prototype.TripBlocks} blocks", 20, Ink, true);
            Text(316, 290, 760, 26, "Either scout can visit the settlement and bring back two reports. You decide who joins.", 17, Fern);
            if (recruiter == null)
            {
                Fill(new Rect(316, 343, 760, 52), Rest);
                Text(316, 343, 760, 52, "Select a recruiter to send", 17, Fern, true, TextAnchor.MiddleCenter);
            }
            else if (Button(new Rect(316, 343, 760, 52), $"Send {recruiter} to {Prototype.Destination}", true))
                SendScout(recruiter);
            return;
        }

        bool waiting = Game.BlocksUntilReturn > Prototype.TripBlocks;
        int arrival = Game.Block + Game.BlocksUntilReturn;
        string status = waiting ? $"{Game.Scout} departs next block" : $"{Game.Scout} is scouting in {Prototype.Destination}";
        Text(316, 184, 520, 34, status, 22, Ink, true);
        Text(832, 184, 244, 34, $"{Remaining()} until return", 17, Fern, true, TextAnchor.MiddleRight);
        float progress = (Prototype.TripBlocks - Game.BlocksUntilReturn + (float)Game.ElapsedMs / Prototype.BlockMs)
            / Prototype.TripBlocks;
        Fill(new Rect(316, 247, 760, 12), Rest);
        Fill(new Rect(316, 247, 760 * Mathf.Clamp01(progress), 12), Fern);
        Text(316, 284, 760, 30,
            $"Reports due   /   Week {arrival / 28 + 1}   {Days[arrival / 4 % 7]} {Times[arrival % 4]}", 18, Ink, true);
        Text(316, 340, 760, 26, Game.Speed == 0
            ? "Paused. Use Next block or choose a speed to continue."
            : "Stay here to pause on return, or open the weekly plan to keep time running.", 17, Fern);
    }

    void CandidateCard(int x, Candidate candidate)
    {
        PaperPage(new Rect(x, 173, 396, 467));
        Fill(new Rect(x, 173, 396, 67), Pine);
        Text(x + 20, 185, 202, 40, $"{candidate.Name}   /   {candidate.Role}", 22, Paper, true);
        Text(x + 225, 185, 151, 40, $"{Coins.Format(candidate.Cost)}", 21, Gold, true, TextAnchor.MiddleRight);
        for (int i = 0; i < 6; i++)
        {
            var ability = (Ability)i;
            int left = x + 18 + 60 * i;
            Text(left, 255, 60, 20, ability.ToString().Substring(0, 3).ToUpperInvariant(), 14, Fern, true, TextAnchor.MiddleCenter);
            Text(left, 276, 60, 29, candidate[ability].ToString(), 21, Ink, true, TextAnchor.MiddleCenter);
        }
        Fill(new Rect(x + 20, 318, 356, 2), Rest);
        Text(x + 20, 333, 356, 20, "ESTIMATED POTENTIAL", 14, Fern, true);
        Text(x + 20, 354, 356, 26, candidate.Estimate, 18, Ink, true);
        Text(x + 20, 395, 356, 20, "AMBITION", 14, Fern, true);
        Text(x + 20, 416, 356, 42, candidate.Ambition, 17, Ink, false, TextAnchor.UpperLeft, true);
        Text(x + 20, 464, 356, 20, "SCOUT’S NOTES", 14, Fern, true);
        Text(x + 20, 486, 356, 80, candidate.Observation, 17, Ink, false, TextAnchor.UpperLeft, true);
        var action = new Rect(x + 20, 575, 356, 46);
        int balance = Game.AvailableCopper - candidate.Cost;
        if (Game.HiredId != null || !Game.CanAfford(candidate))
        {
            bool signed = candidate.Id == Game.HiredId;
            string result = signed ? "Joined the guild" : Game.HiredId == null ? Game.Arrears > 0 ? "Clear outstanding debts first" : $"Need {Coins.Format(-balance)} more" : "Opening filled";
            Fill(action, signed ? Practice : Rest);
            Text(action.x, action.y, action.width, action.height, result, 17, Ink, true, TextAnchor.MiddleCenter);
        }
        else if (Button(action, $"Hire {candidate.Name}   /   {Coins.Format(balance)} free", true))
            Hire(candidate.Id);
    }
}
