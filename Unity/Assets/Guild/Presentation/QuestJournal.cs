using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    bool showInitiative;
    int logEnd; // Zero follows the latest completed action. Older pages stay put during combat.

    void QuestJournal()
    {
        var phase = Game.Phase;
        bool pending = phase == TripPhase.Pending;
        bool home = phase == TripPhase.Home;
        var fight = Game.Encounter;

        if (home)
        {
            string result = fight.Victory ? "Victory" : fight.Withdrew ? "Withdrawal" : "Defeat";
            string notice = fight.Victory ? "The watch has its lantern back." : "The lantern remains in the clearing.";
            Fill(new Rect(68,350,453,35),fight.Victory ? Malachite : Oxblood);
            Text(79,350,155,35,result,17,Paper,true);
            Text(213,350,296,35,QuestDate(Game.HomeBlock),15,Paper,true,TextAnchor.MiddleRight);
            MenuLabel(68,389,453,24,notice,16,Ink);
            int rescues = 0;
            foreach (var t in fight.Turns)
                if (t.Rescue && t.Actor < Game.Party.Count) rescues++;
            string saved = rescues > 0 ? $"   ·   {rescues} rescued" : "";
            string xp = Game.LegacyTrip ? "" : $"   ·   +{Game.QuestXp(Game.Party[0])} XP each";
            MenuLabel(68,416,453,22,
                $"{Coins.Signed(Game.QuestIncome)}   ·   {Game.MissedShifts} missed orders{xp}{saved}",15,Fern);
            Rule(68,444,453);
            for (int i = 0; i < Game.Party.Count; i++)
            {
                string id = Game.Party[i];
                int x = 80+214*(i%2), y = 451+23*(i/2);
                string earned = "No growth";
                foreach (var turn in fight.Turns)
                    if (turn.Actor == i && !turn.MovementOnly)
                    {
                        earned = $"+{Game.QuestGrowth(id)} {Prototype.StatLabel(turn.Ability)} progress";
                        break;
                    }
                var hero = Member(id);
                bool advanced = !Game.LegacyTrip && hero.Level > fight.Units[i].Level;
                if (advanced) earned = "Reached level "+hero.Level;
                if (HasChoice(hero))
                {
                    if (BookButton(new Rect(x,y,204,21),$"{hero.Name}  ·  Lv {hero.Level}  ·  Choose perk  ›",true))
                    {
                        FollowLifeLink(id);
                        OpenLife(LifePage.Perks);
                        return;
                    }
                }
                else Text(x,y,211,22,hero.Name+"   "+earned,14,advanced ? Malachite : Ink,true);
            }
            bool recovering = Game.Injured(Game.Party[0]);
            MenuLabel(68,501,453,22,recovering ? "The party needs a day at home to recover." :
                "Your party is back on the weekly plan.",14,recovering ? Oxblood : Malachite);
            if (BookButton(new Rect(71,532,158,45),"Skills & spells")) OpenCompanySkills();
            if (LedgerButton(532,fight.Victory ? "Next posting" : "Prepare retry",true,true,238,280))
            {
                nextNotice = true;
                TouchBookmark();
                return;
            }
        }
        else
        {
            string status = phase switch
            {
                TripPhase.Pending => "Orders sealed",
                TripPhase.Outbound => "On the forest road",
                TripPhase.Fighting => "Battle at the clearing",
                _ => "On the road home"
            };
            ScriptTitle(69,357,451,36,status,24);
            string date = phase == TripPhase.Returning ? "Home by   "+QuestDate(Game.HomeBlock) :
                (pending ? "Departure   " : "Departed   ")+QuestDate(Game.DepartureBlock);
            MenuLabel(69,397,451,25,date,16,Sepia);
            Rule(68,433,453);
            string note = phase switch
            {
                TripPhase.Pending => "The party leaves at dawn. The guild keeps\nits usual hours until then.",
                TripPhase.Outbound => "The party follows the tracks to the clearing.",
                TripPhase.Fighting => "Your heroes choose their own actions.\nThe fight continues while you run the guild.",
                _ => fight.Victory ? "The heroes carry the lantern back to Riverside." :
                    "The party returns injured and empty-handed."
            };
            float age = BookMotion ? BookTime-signedAt : 1;
            float drop = 1-Mathf.SmoothStep(0,1,age/SealContact);
            WaxSeal(111,478-drop*9,25+drop*11,"R");
            Text(155,446,353,63,note,16,Ink,false,TextAnchor.MiddleLeft,true);
            if (pending)
                MenuLabel(68,534,453,36,"Choose To dawn above to skip ahead to departure.",15,Malachite);
            else
            {
                if (BookButton(new Rect(71,532,158,45),"Skills & spells")) OpenCompanySkills();
                if (LedgerButton(532,"Watch party",true,true,238,280)) WatchBattle();
            }
        }

        if (pending || phase == TripPhase.Outbound) SignedOrders();
        else BattleJournal(fight);
    }

    void SignedOrders()
    {
        BookHeading(599,"EXPEDITION "+Game.TripNumber,"The company");
        MenuLabel(599,202,260,22,"ADVENTURER",13,Sepia);
        MenuLabel(883,202,166,22,"PRIORITY",13,Sepia);
        for (int i = 0; i < Game.Party.Count; i++)
        {
            int y = 229+i*57;
            var h = Member(Game.Party[i]);
            Fill(new Rect(599,y,453,1),OrderLine);
            RosterFigure(new Rect(604,y+3,48,51),h);
            OrderLabel(new Rect(663,y,191,56),h.Name+"   ·   "+h.Role,Ink);
            MenuLabel(883,y,166,56,PriorityName(Game.Policy(h.Id)),16,Fern);
        }
        Rule(599,462,453);
        MenuLabel(599,474,453,26,Game.PartyStance+" stance    ·    "+
            (Game.PartyRetreat == Retreat.HalfDown ? "Retreat at two down" :
             Game.PartyRetreat == Retreat.LastStanding ? "Retreat at one left" : "No retreat"),16,Ink);
        MenuLabel(599,517,453,46,"The guild clerk will record each roll here\nwhen the battle begins.",15,Sepia);
    }

    void BattleJournal(Battle fight)
    {
        BookHeading(599,"EXPEDITION "+Game.TripNumber+"    /    "+QuestDate(Game.DepartureBlock),
            showInitiative ? "Initiative" : "Battle journal");
        if (BookButton(new Rect(599,200,221,32),"Rolls",!showInitiative))
        {
            showInitiative = false;
            logEnd = 0;
            TouchBookmark();
        }
        if (BookButton(new Rect(829,200,223,32),"Initiative & health",showInitiative))
        {
            showInitiative = true;
            TouchBookmark();
        }
        if (showInitiative)
        {
            BattleRollCall(fight);
            return;
        }

        int count = Game.CompletedTurns;
        if (count == 0)
        {
            MenuLabel(599,287,453,58,"Initiative rolled. Waiting for the first action.",16,Ink);
            return;
        }
        const int page = 3;
        int end = logEnd == 0 ? count : Mathf.Min(logEnd,count);
        int first = Mathf.Max(0,end-page);
        for (int i = first; i < end; i++)
        {
            int y = 240+(i-first)*96;
            var t = fight.Turns[i];
            Color ink = t.Actor < Game.Party.Count ? Malachite : Oxblood;
            Fill(new Rect(599,y+2,3,84),ink);
            string target = t.MovementOnly ? "" : "   ›   "+fight.Units[t.Target].Name;
            string action = $"R{t.Round}   {fight.Units[t.Actor].Name}   ·   {t.Action}{target}";
            Text(610,y,318,23,action,15,ink,true);
            string result = t.Rescue ? $"Saved  +{t.Amount} HP" :
                t.MovementOnly ? "Brace" : t.Healing ? $"+{t.Amount} HP" : !t.Hit ? "Miss" :
                (t.Critical ? "Crit  " : "")+$"−{t.Amount} HP";
            Text(929,y,120,23,result,14,t.Rescue ? Oxblood : ink,true,TextAnchor.MiddleRight);
            if (fight.IsHex)
            {
                string moved = t.Path.Count == 2 ? "1 step" : (t.Path.Count-1)+" steps";
                string line = t.Path.Count > 1 ? moved+"   ·   "+t.Reason : t.Reason;
                int uses = fight.Charges(t.Actor,i+1);
                string state = t.Cost > 0 ? (uses == 1 ? "1 charge left" : $"{uses} charges left") :
                    t.Area.Count > 0 ? $"{t.Area.Count} hexes" : "";
                if (t.Hit && t.Remaining == 0 && !t.MovementOnly)
                    state = fight.Downed(t.Target,i+1) ? "Can rescue" : "Out";
                Text(610,y+23,329,20,line,14,Sepia);
                Text(940,y+23,109,20,state,13,Fern,true,TextAnchor.MiddleRight);
                Text(610,y+47,439,40,t.Breakdown,14,Ink,false,TextAnchor.UpperLeft,true);
            }
            else Text(610,y+25,440,46,t.Breakdown,14,Ink,false,TextAnchor.UpperLeft,true);
            Fill(new Rect(599,y+91,453,1),OrderLine);
        }
        if (first > 0 && BookButton(new Rect(599,536,108,37),"‹   Older"))
        {
            logEnd = first;
            TouchBookmark();
        }
        MenuLabel(710,536,167,37,$"{first+1}–{end}   of   {count}",15,Sepia);
        if (end < count)
        {
            if (BookButton(new Rect(877,536,82,37),"Newer"))
            {
                logEnd = end+page >= count ? 0 : end+page;
                TouchBookmark();
            }
            if (BookButton(new Rect(963,536,89,37),"Latest",true))
            {
                logEnd = 0;
                TouchBookmark();
            }
        }
    }

    void BattleRollCall(Battle fight)
    {
        Text(606,240,163,24,"COMBATANT",12,Sepia,true);
        Text(782,240,121,24,"D20 + DEX",12,Sepia,true);
        if (fight.IsHex) MenuLabel(877,240,80,24,"CHARGES",12,Sepia);
        Text(953,240,96,24,"HP",12,Sepia,true,TextAnchor.MiddleRight);
        int done = Game.CompletedTurns;
        for (int row = 0; row < fight.Units.Count; row++)
        {
            int i=fight.InitiativeOrder[row];
            var unit = fight.Units[i];
            var ink = i < Game.Party.Count ? Malachite : Oxblood;
            int y = 265+row*31;
            if (Game.Phase==TripPhase.Fighting && fight.Turns[Game.TurnIndex].Actor==i)
                Fill(new Rect(599,y,453,31),Wash);
            Fill(new Rect(599,y,453,1),OrderLine);
            Fill(new Rect(599,y+4,3,23),ink);
            string rank = fight.IsHex ? " "+unit.Level : "";
            Text(610,y,169,31,unit.Name+" · "+unit.Role+rank,14,ink,true);
            int dex = unit.Initiative-unit.InitiativeDie;
            Text(782,y,126,31,$"{unit.InitiativeDie} {dex:+0;-0;+0} = {unit.Initiative}",15,Ink);
            int hp = fight.Hp(i,done);
            if (fight.IsHex) MenuLabel(887,y,60,31,fight.Charges(i,done).ToString(),15,ink);
            if (hp > 0)
                Text(950,y,99,31,$"{hp} / {unit.MaxHp}",14,Ink,true,TextAnchor.MiddleRight);
            else
                Text(950,y,99,31,fight.IsHex && fight.Downed(i,done) ? "Can rescue" : "Out",14,Oxblood,true,TextAnchor.MiddleRight);
        }
        MenuLabel(599,549,453,29,"Guild in green    ·    Mercenaries in red",14,Sepia);
    }
}
