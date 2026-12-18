using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    static void PaceChecks()
    {
        for (int rank=1; rank<=3; rank++)
        {
            int threshold=Prototype.SkillThreshold(rank);
            Require(Prototype.SkillRank(threshold-1)==rank-1 && Prototype.SkillRank(threshold)==rank,
                "Rank changes at its cumulative threshold");
        }
        Require(Prototype.SkillThreshold(0)==0 && Prototype.AbilityThreshold==168*Prototype.PracticeGain,
            "Rank zero and ability pace");

        // Use actual shifts, including fatigue, camp, wages and availability.
        var ordinary=GuildWeek.DevRoster(DevPreset.Standard,92);
        var ranger=ordinary.Heroes.Single(h=>h.Id=="tara");
        for (int week=1;week<=9;week++)
        {
            Require(ordinary.DevAdvance(ranger.Id,7,Activity.Archery), "Advance specialist's week");
            Require(ranger.SessionsFor(Activity.Archery)==week*21 &&
                ranger.SkillFor(Activity.Archery)==Math.Min(week*252,2016) &&
                ranger.TrainedBonus(Activity.Archery)==(week<3 ? 0 : week<8 ? 1 : 2),
                $"Specialist progress in week {week}");
        }
        Require(ranger[Ability.Dexterity].Score==16 && ranger[Ability.Dexterity].Progress==21*8 &&
            ordinary.DevSetLevel(ranger.Id,5) && ranger.SkillFor(Activity.Archery)==2016,
            "Practice past skill cap develops the body without banking skill points");
        for (int week=1;week<=7;week++)
        {
            ordinary.DevAdvance(ranger.Id,7,Activity.Archery);
            Require(ranger.TrainedBonus(Activity.Archery)==(week==7 ? 3 : 2),
                "Seven additional weeks to the third rank");
        }

        // The Cleric has an existing ambition for Healing. Check the real F2
        // repeat command without equipment, coaching or character edits.
        var normal=GuildWeek.DevRoster(DevPreset.Standard,92);
        var cleric=normal.Heroes.Single(h=>h.Id=="iva");
        int first=0, second=0;
        for (int day=1;day<=56;day++)
        {
            normal.DevAdvance(cleric.Id,1,Activity.Restoration);
            if (cleric.TrainedBonus(Activity.Restoration)==1 && first==0) first=day;
            if (cleric.TrainedBonus(Activity.Restoration)==2 && second==0) second=day;
            if (day==7) Require(cleric.SkillFor(Activity.Restoration)==266 && first==0,
                "Seven days of healing practice are still below the first rank");
        }
        Require(first==20 && second==54 && cleric[Ability.Wisdom].Score==16,
            $"Healing reached ranks on days {first} and {second}");

        foreach (bool excellent in new[]{false,true})
        {
            var game=GuildWeek.DevRoster(DevPreset.Standard,92);
            var pupil=game.Heroes.Single(h=>h.Id=="tara");
            Require(game.DevSetMotivation(pupil.Id,excellent ? 1 : -1) &&
                game.DevSetMorale(pupil.Id,excellent ? 4 : -4),"Set effort conditions");
            if (excellent)
            {
                Require(game.BuyTool(pupil.Id,Activity.Archery) &&
                    game.DevSetAmbition(pupil.Id,Activity.Archery) &&
                    game.DevSetTraining("iva",Activity.Archery,Prototype.SkillThreshold(2)) &&
                    game.AssignMentor(pupil.Id,"iva"), "Set up expert instruction");
                for (int slot=0;slot<28;slot++)
                    game.Assign("iva",slot,slot%4==3 ? Activity.Idle : Activity.Archery);
            }
            int reached=0;
            for (int day=1; day<=112; day++)
            {
                game.DevAdvance(pupil.Id,1,Activity.Archery);
                if (pupil.TrainedBonus(Activity.Archery)==2 && reached==0) reached=day;
                if (day==55) Require(pupil[Ability.Dexterity].Score==15,"Too early for an ability increase");
                if (day==56) Require(pupil[Ability.Dexterity].Score==16,"One ability point in eight weeks");
            }
            Require(reached==(excellent ? 36 : 112), $"Rank two on day {reached}, excellent={excellent}");
        }

        // A mentor who earns +1 during this block can teach only next block,
        // even if the mentor resolves first. A mismatched subject never counts.
        var pairing=GuildWeek.DevRoster(DevPreset.Standard,92);
        Require(pairing.AssignMentor("tara","iva") &&
            pairing.DevSetTraining("iva",Activity.Archery,Prototype.SkillThreshold(1)-1),"Near-rank mentor");
        for (int slot=0;slot<3;slot++)
        {
            pairing.Assign("tara",slot,Activity.Archery);
            pairing.Assign("iva",slot,slot==2 ? Activity.Restoration : Activity.Archery);
        }
        var forecast=pairing.Forecast();
        foreach (var game in new[]{pairing,forecast})
        {
            game.Step(); game.Step(); game.Step();
            var records=game.Ledger.Where(e=>e.HeroId=="tara").ToArray();
            Require(records.Select(e=>e.Drills).SequenceEqual(new[]{8,6,4}) &&
                records.Select(e=>e.Skill).SequenceEqual(new[]{16,13,8}) &&
                records.All(e=>e.Progress==8),"Same-skill instruction uses the opening rank");
        }
    }
}
