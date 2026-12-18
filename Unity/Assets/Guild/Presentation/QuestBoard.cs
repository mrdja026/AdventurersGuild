using System;
using System.Collections.Generic;
using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    // Only the unsealed selections live here. A dispatched party, including
    // every policy and its progress, always comes from the simulation.
    GuildWeek questSource;
    int questTrip = -1, swapSlot = -1;
    readonly string[] questIds = new string[4];
    readonly Dictionary<string, Priority> priorities = new Dictionary<string, Priority>();
    Posting questPosting;
    Formation questFormation;
    Stance questStance;
    Retreat questRetreat;
    bool nextNotice, showCosts;
    float signedAt = -10;

    void QuestSpread()
    {
        if (questSource != Game || questTrip != Game.TripNumber)
        {
            if (questSource != Game) signedAt = -10;
            questSource = Game;
            questTrip = Game.TripNumber;
            for (int i = 0; i < questIds.Length; i++) questIds[i] = Game.Party[i];
            questPosting = Game.Mission;
            questFormation = Game.Formation;
            questStance = Game.PartyStance;
            questRetreat = Game.PartyRetreat;
            priorities.Clear();
            swapSlot = -1;
            nextNotice = showCosts = showInitiative = false;
            logEnd = 0;
        }

        bool planning = Game.Phase == TripPhase.Ready || Game.Phase == TripPhase.Home && nextNotice;
        string caption = planning ? "NOTICE FROM THE RIVERSIDE WATCH" :
            Game.LegacyTrip ? "RIVERSIDE WATCH" :
            PostingName(Game.Mission).ToUpperInvariant()+"    /    "+FormationName(Game.Formation).ToUpperInvariant();
        BookHeading(68, caption, "The Silent Watch");
        if (Event.current.type == EventType.Repaint)
        {
            if (!questPlate) questPlate = GuildEngraving.DrawQuest();
            GUI.DrawTexture(new Rect(68,197,453,147),questPlate);
        }

        if (!planning)
        {
            QuestJournal();
            return;
        }
        QuestNotice();
        if (showCosts) MissedOrders();
        else if (swapSlot >= 0) Reserves();
        else PickParty();
    }

    static string QuestDate(int block) =>
        $"W{block/28+1} {Days[block/4%7]} {Times[block%4]}";

    Hero Member(string id)
    {
        foreach (var h in Game.Heroes)
            if (h.Id == id) return h;
        throw new ArgumentException("Unknown party member", nameof(id));
    }

    static string PostingName(Posting notice) => notice == Posting.BrokenWall ? "Broken Wall" :
        notice == Posting.SplitPatrol ? "Split Patrol" : "Crossfire";

    static string FormationName(Formation pattern) => pattern == Formation.ProtectCasters ? "Protect Casters" :
        pattern == Formation.ShieldWall ? "Shield Wall" : "Spread";

    void QuestNotice()
    {
        MenuLabel(68,345,453,28,"Clear the camp and return the watchman’s lantern.",16,Ink);
        for (int i = 0; i < 3; i++)
        {
            var option = (Posting)i;
            int x = 68 + i*153;
            bool active = option == questPosting;
            bool dangerous = option == Posting.Crossfire;
            var bounds = new Rect(x,375,147,47);
            if (Hit(bounds,active ? dangerous ? Oxblood : Malachite : Wash) && !active)
            {
                questPosting = option;
                TouchBookmark();
            }
            Border(bounds,active ? Ink : PageTrim);
            if (active) Border(new Rect(x+3,378,141,41),Gilt);
            OrderLabel(new Rect(x,378,147,22),PostingName(option),active ? Paper : Ink,true);
            string danger = i == 0 ? "Standard" : i == 1 ? "Hard" : "Dangerous";
            Text(x,398,147,20,danger,13,active ? Gold : dangerous ? Oxblood : Sepia,true,TextAnchor.MiddleCenter);
        }
        var enemy = Game.Company(questPosting);
        string terrain = questPosting == Posting.BrokenWall ? "Stone cover on the approach" :
            questPosting == Posting.SplitPatrol ? "Two patrols close in" : "Two firing lanes";
        Text(68,424,453,22,$"{enemy.Count} mercenaries   ·   {terrain}",15,Ink,true,TextAnchor.MiddleCenter);
        for (int i = 0; i < enemy.Count; i++)
        {
            var foe = enemy[i];
            float width = 453f/enemy.Count;
            MenuLabel(68+width*i,445,width,22,$"{foe.Role} {foe.Level}",14,Sepia);
            if (i > 0) Diamond(68+width*i,456,4,PageTrim);
        }
        Rule(68,471,453);

        int leave = Game.NextDepartureBlock;
        Text(82,472,228,24,"DEPART AT DAWN",12,Sepia,true);
        Text(322,472,188,24,"ESTIMATED RETURN",12,Sepia,true,TextAnchor.MiddleRight);
        Text(82,494,231,24,QuestDate(leave),16,Ink,true);
        Text(296,494,214,24,QuestDate(leave+Game.Estimate(questPosting)),16,Ink,true,TextAnchor.MiddleRight);
        WaxSeal(102,555,21,"R");
        Text(132,532,92,18,"BOUNTY",12,Sepia,true);
        Text(132,550,92,25,Coins.Format(Game.Bounty(questPosting)),19,Malachite,true);
        bool previous = Game.Phase == TripPhase.Home;
        if (previous && BookButton(new Rect(223,537,128,38),"Last report"))
        {
            nextNotice = false;
            TouchBookmark();
        }
        int left = previous ? 358 : 244;
        if (BookButton(new Rect(left,537,517-left,38),showCosts ? "Back to party" : "Missed shifts   ›"))
        {
            showCosts = !showCosts;
            swapSlot = -1;
            TouchBookmark();
        }
    }

    // Show the value at stake in the weekly template. Actual earnings depend
    // on merchant demand and readiness and the encounter can end early or late.
    void MissedOrders()
    {
        int start = Game.NextDepartureBlock, count = Game.Estimate(questPosting);
        BookHeading(599,"BEFORE YOU SIGN","Orders at risk");
        MenuLabel(599,197,453,46,$"These plans overlap the estimated {count} blocks away.\nThe weekly orders stay on the books.",15,Ink);
        int total = 0;
        for (int i = 0; i < questIds.Length; i++)
        {
            string id = questIds[i];
            int jobs = 0, drills = 0, gross = 0;
            for (int b = start; b < start+count; b++)
            {
                var task = Game.Plan(id,b%GuildWeek.BlocksPerWeek);
                int pay = Prototype.Pay(task);
                if (pay > 0) { jobs++; gross += pay; }
                if (Prototype.IsTraining(task)) drills++;
            }
            total += gross;
            int y = 248+i*49;
            var hero = Member(id);
            Fill(new Rect(599,y,453,1),OrderLine);
            RosterFigure(new Rect(599,y+2,48,45),hero);
            OrderLabel(new Rect(650,y,87,48),hero.Name,Ink);
            Text(737,y,212,48,$"{jobs} paid   ·   {drills} practice",15,Fern);
            Text(948,y,97,48,Coins.Format(gross),16,Ink,true,TextAnchor.MiddleRight);
        }
        Rule(599,447,453);
        Text(604,453,306,25,"Potential pay missed",17,Ink,true);
        Text(914,453,131,25,Coins.Format(total),17,Oxblood,true,TextAnchor.MiddleRight);
        MenuLabel(599,481,453,47,"At full rates before fatigue and local demand.\nWages and upkeep still fall due.",15,Fern);
        if (BookButton(new Rect(603,537,443,38),"Return to the party",true))
        {
            showCosts = false;
            TouchBookmark();
        }
    }

    void PartyLine(Hero h, int y)
    {
        RosterFigure(new Rect(599,y+1,48,48),h);
        OrderLabel(new Rect(648,y+2,97,23),h.Name,Ink);
        Text(648,y+23,96,20,$"{h.Role}  ·  L{h.Level}",13,Sepia);
        int rest = Game.RecoveryBlocks(h.Id);
        if (rest > 0)
        {
            MenuLabel(761,y,137,48,rest == 1 ? "Injured\n1 block left" : $"Injured\n{rest} blocks left",14,Oxblood);
            return;
        }
        var f = h.Fatigue;
        MenuLabel(759,y+2,142,22,$"Body {f.Body}   Mind {f.Mind}",14,
            f.NeedsRest ? Oxblood : Ink);
        MenuLabel(757,y+23,148,21,$"Morale {Battle.Morale(h):+0;-0;0}  ·  {h.Charges}/{h.MaxCharges} charges",13,h.Charges == 0 ? Oxblood : Malachite);
    }

    void Reserves()
    {
        var old = Member(questIds[swapSlot]);
        BookHeading(599,"RESERVES","Replace "+old.Name);
        MenuLabel(599,195,453,48,"Choose a reserve. "+old.Name+" will stay at the guild\nand follow the weekly plan.",15,Ink);
        int y = 250;
        foreach (var other in Game.Heroes)
        {
            if (Array.IndexOf(questIds,other.Id) >= 0) continue;
            Fill(new Rect(599,y-3,453,1),OrderLine);
            PartyLine(other,y);
            if (BookButton(new Rect(910,y+6,138,38),"Choose",true))
            {
                questIds[swapSlot] = other.Id;
                swapSlot = -1;
                PenQuest();
                return;
            }
            y += 67;
        }
        MenuLabel(599,464,453,48,"The reserve brings their own standing orders.\nCheck readiness before sealing the notice.",15,Sepia);
        if (BookButton(new Rect(603,537,443,38),"Keep "+old.Name))
        {
            swapSlot = -1;
            TouchBookmark();
        }
    }

    Priority QuestPriority(string id) =>
        priorities.TryGetValue(id,out var value) ? value : Game.Policy(id);

    static string PriorityName(Priority policy) => policy == Priority.Class ? "Class instinct" :
        policy == Priority.Weakest ? "Lowest HP" : "Casters";

    void PenQuest() => PlayBook(penVoice, Sound.Quill1+(penTake++ % 3), .44f, .1f);

    void PickParty()
    {
        BookHeading(599,"STANDING ORDERS","The travelling party");
        Text(601,195,157,22,"TAP TO SWAP",12,Sepia,true,TextAnchor.MiddleCenter);
        Text(761,195,139,22,"READINESS NOW",12,Sepia,true,TextAnchor.MiddleCenter);
        Text(907,195,144,22,"PRIORITY",12,Sepia,true,TextAnchor.MiddleCenter);
        for (int i = 0; i < questIds.Length; i++)
        {
            int y = 218+i*50;
            string id = questIds[i];
            bool swap = Hit(new Rect(600,y+1,156,47),Wash);
            PartyLine(Member(id),y);
            MenuLabel(728,y,28,48,"›",23,Sepia);
            if (swap)
            {
                swapSlot = i;
                TouchBookmark();
                return;
            }
            var policy = QuestPriority(id);
            if (BookButton(new Rect(907,y+6,144,37),PriorityName(policy)+"  ›"))
            {
                priorities[id] = policy == Priority.Class ? Priority.Weakest :
                    policy == Priority.Weakest ? Priority.Casters : Priority.Class;
                PenQuest();
            }
            Fill(new Rect(599,y+49,453,1),OrderLine);
        }

        MenuLabel(599,420,123,23,"STANCE",12,Sepia);
        MenuLabel(729,420,193,23,"FORMATION",12,Sepia);
        MenuLabel(929,420,123,23,"RETREAT",12,Sepia);
        var stanceBox = new Rect(599,445,123,37);
        if (BookButton(stanceBox,questStance+"  ›"))
        {
            questStance = questStance == Stance.Balanced ? Stance.Bold :
                questStance == Stance.Bold ? Stance.Cautious : Stance.Balanced;
            PenQuest();
        }
        if (BookButton(new Rect(729,445,193,37),FormationName(questFormation)+"   ›"))
        {
            questFormation = questFormation == Formation.ProtectCasters ? Formation.ShieldWall :
                questFormation == Formation.ShieldWall ? Formation.Spread : Formation.ProtectCasters;
            PenQuest();
        }
        string retreat = questRetreat == Retreat.HalfDown ? "Two down" :
            questRetreat == Retreat.LastStanding ? "One left" : "Never";
        if (BookButton(new Rect(929,445,123,37),retreat+"  ›"))
        {
            questRetreat = questRetreat == Retreat.HalfDown ? Retreat.LastStanding :
                questRetreat == Retreat.LastStanding ? Retreat.Never : Retreat.HalfDown;
            PenQuest();
        }
        string issue = Game.DispatchIssue(questIds);
        string hint = questFormation == Formation.ProtectCasters ? "A defender screens the back rank." :
            questFormation == Formation.ShieldWall ? "A tight front line risks area spells." :
            "Wider gaps slow rescues but limit blast damage.";
        if (stanceBox.Contains(Event.current.mousePosition))
            hint = questStance == Stance.Bold ? "Favor attack over armor." :
                questStance == Stance.Cautious ? "Favor armor over attack." : "No change to attack or armor.";
        MenuLabel(599,484,453,44,issue.Length == 0 ? hint : issue,15,issue.Length == 0 ? Fern : Oxblood,true);
        if (BookButton(new Rect(600,533,162,46),"Skills & spells")) OpenCompanySkills();
        if (LedgerButton(533,"Seal for dawn",issue.Length == 0,issue.Length == 0,772,279))
            SealQuest();
    }

    void OpenCompanySkills()
    {
        for (int i = 0; i < Game.Heroes.Count; i++)
            if (Game.Heroes[i].Id == questIds[0])
            {
                OpenSkillBook(i);
                break;
            }
    }

    bool SealQuest()
    {
        if (!DispatchQuest(questIds,Array.ConvertAll(questIds,QuestPriority),questStance,questRetreat,questPosting,questFormation))
            return false;
        signedAt = BookTime;
        nextNotice = false;
        return true;
    }
}
