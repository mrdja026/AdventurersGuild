using System;
using System.Linq;
using Guild.Simulation;

static partial class Checks
{
    public static void Run()
    {
        int failed = 0;
        foreach (Action test in new Action[] {
            OpeningRoster, PaidShifts, WholeGuild, ChangeRoutines, GrowthAndGate, CapAndSkills,
            LateReturn, MidBlockEdit, InvalidAssignments, ClockAndPrivacy, MixedSpeeds, TuesdayChoice,
            ScoutTiming, OneSigning, IndependentFighters, MidBlockHire, TrainingTradeoff,
            AllAssignments, SwapSpecialties, RecruitSubjects, MissedPractice,
            CoinDisplay, HireTiming, DailyWork, LockedWages, FullWeek,
            NightlyCosts, ArrearsAndRecovery, HireUpkeep, MarketTools, CampaignContinuity,
            Exertion, RestAndPay, CampOverride, NightOrders, Scarcity, EarlierShift, Rotation, ForecastMatches, SleepComparison,
            BattleChecks.Run, DawnParty, BattleContinuity, ExpeditionOutcomes, FormationContinuity, CampResources,
            HabitChecks, PerkChecks, CharacterContinuity, DevRosterChecks, DevTrainingChecks, ProgressionChecks, PlaytestChecks,
            DevelopmentChecks, PaceChecks, EditorChecks
        })
        {
            try { test(); }
            catch (Exception ex) { failed++; Console.Error.WriteLine($"FAIL {test.Method.Name} {ex.Message}"); continue; }
            Console.WriteLine($"PASS  {test.Method.Name}");
        }
        if (failed != 0) throw new InvalidOperationException($"{failed} failed checks");
    }

    static void Require(bool condition, string message)
    {
        if (!condition) throw new InvalidOperationException(message);
    }

    static void Exertion()
    {
        int[] Drill(Activity middle)
        {
            var g=new GuildWeek();
            for (int slot=0;slot<4;slot++)
                g.Assign(Role.Fighter,slot,slot==1 ? middle : Activity.Shields);
            for (int i=0;i<3;i++) g.Step();
            Require(g.Heroes[0].Fatigue.NeedsRest && g.CurrentShift("milos").Reason==Change.Overworked,
                "Overwork forces rest even before switching subjects");
            g.Step();
            Require(g.Heroes[0].Fatigue.Body==0 && g.Heroes[0].Fatigue.Mind==0 &&
                g.Heroes[0].SessionsFor(Activity.Shields)==(middle==Activity.Shields ? 3 : 2),
                "Overnight rest clears both meters and grants no practice");
            return g.Ledger.Where(e=>e.HeroId=="milos" && e.Drills>0).Select(e=>e.Drills).ToArray();
        }
        Require(Drill(Activity.Shields).SequenceEqual(new[]{8,6,4}) &&
            Drill(Activity.Warding).SequenceEqual(new[]{8,8,6}), "Alternating effort preserves more drills");
    }

    static void RestAndPay()
    {
        foreach (bool rest in new[]{false,true})
        {
            var g=new GuildWeek();
            g.Assign("iva",0,Activity.Restoration);
            g.Assign("iva",1,rest ? Activity.Idle : Activity.Clinic);
            if (rest) g.Assign("iva",2,Activity.Clinic);
            g.Step();
            Require(g.Heroes[1].Fatigue.Mind==5 && g.Heroes[1].Fatigue.Body==2,"Mental work has a physical cost");
            if (rest) g.Step();
            Require(g.CurrentShift("iva").Pay==(rest ? 20 : 15), "Clinic earnings reflect preparation");
            g.Step();
            Require(g.Heroes[1].PayDue==(rest ? 5 : 4),"Shares follow reduced receipts");
        }
        var trial=new GuildWeek();
        trial.Step(); trial.Step(); trial.Step();
        Require(trial.Heroes[0].Fatigue.Body==2 && trial.Heroes[0].Fatigue.Mind==0,
            "Positive Constitution adds to physical rest only");
    }

    static void CampOverride()
    {
        var g=new GuildWeek { Speed=10 };
        g.Assign("milos",3,Activity.Shields);
        g.Advance(1);
        g.BeginCamp();
        Require(g.Block==3 && g.CurrentShift("milos").Reason==Change.Camp && g.Heroes[0].Earned==8,
            "End Day finishes daytime orders once and overrides this night");
        g=GuildWeek.Load(g.Save());
        Require(g.Camping && g.Current("milos")==Activity.Idle,"Camp survives reload before a night starts");
        g.EndDay();
        Require(g.Block==4 && !g.Camping && g.Speed==0 && g.Bills.Count==1 && g.Copper==105 &&
            g.Plan("milos",3)==Activity.Shields && !g.Settle(3),"One close with weekly template preserved");
    }

    static void NightOrders()
    {
        var g=new GuildWeek { Speed=1 };
        g.Assign("milos",3,Activity.Shields);
        g.Advance(3*Prototype.BlockMs+1);
        g.EndDay();
        var f=g.Heroes[0].Fatigue;
        Require(f.Body==10 && f.Mind==5 && g.Heroes[0].SessionsFor(Activity.Shields)==2 &&
            g.CurrentShift("milos").Pay==4,"An active night finishes and fatigue persists");
        g.EndDay();
        Require(g.Heroes[0].Fatigue.Body==0 && g.Heroes[0].Fatigue.Mind==0,"Full camp cures lost sleep");
    }

    static void Scarcity()
    {
        var g=new GuildWeek { Speed=1 };
        foreach (var h in g.Heroes) g.Assign(h.Id,0,Activity.Clinic);
        g.SetFallback("milos",0,Activity.Shields);
        Require(g.Current("iva")==Activity.Clinic && g.CurrentShift("milos").TakenBy=="Iva" &&
            g.Current("milos")==Activity.Shields && g.Current("vuk")==Activity.Idle,"Specialist and personal fallback");
        g.Advance(1);
        g.Assign("iva",0,Activity.Idle);
        g.SetFallback("milos",0,Activity.Idle);
        g=GuildWeek.Load(g.Save());
        g.Step();
        Require(g.Copper==100 && g.DueToday.Repairs==1 && g.Ledger.Count(e=>e.Reason==Change.NoOpening)==5 &&
            g.Heroes[0].Fatigue.Body==5 && g.Heroes[0].Skill==16 && g.Heroes[2].Fatigue.Body==0 &&
            g.Heroes[1].Earned==20,"Lock the winning shift and actual fallback through edits and reload");
        try { g.SetFallback("vuk",1,Activity.Timber); throw new InvalidOperationException("Paid fallback accepted"); }
        catch (ArgumentOutOfRangeException) { }
    }

    static void EarlierShift()
    {
        var g=new GuildWeek();
        g.Assign("iva",0,Activity.Idle);
        g.Assign("iva",1,Activity.Clinic);
        g.Assign("milos",0,Activity.Clinic);
        g.Step();
        g=GuildWeek.Load(g.Save());
        Require(g.CurrentShift("iva").TakenBy=="Milos" && g.Current("iva")==Activity.Idle,
            "Later specialists cannot reclaim a filled opening");
        g.EndDay();
        g.Assign("iva",6,Activity.Idle);
        g.Assign("iva",4,Activity.Clinic);
        Require(g.Current("iva")==Activity.Clinic,"Demand refreshes at dawn");
        g=new GuildWeek();
        g.Assign("iva",0,Activity.Idle);
        g.Assign("vuk",0,Activity.Clinic);
        g.Assign("bora",0,Activity.Clinic);
        Require(g.Current("bora")==Activity.Clinic && g.CurrentShift("vuk").TakenBy=="Bora",
            "Equal claimants use stable IDs");
        g=new GuildWeek();
        g.Assign("iva",0,Activity.Restoration);
        g.Assign("iva",2,Activity.Restoration);
        g.Assign("iva",3,Activity.Clinic);
        g.Assign("milos",0,Activity.Idle);
        g.Assign("milos",3,Activity.Clinic);
        g.Step(); g.Step(); g.Step();
        Require(g.Current("milos")==Activity.Clinic && g.CurrentShift("iva").Reason==Change.Overworked,
            "An exhausted specialist consumes no opening");
    }

    static void Rotation()
    {
        var g=new GuildWeek();
        g.Assign("milos",12,Activity.ScrollCopying);
        for(int i=0;i<12;i++) g.Step();
        Require(g.Current("milos")==Activity.ScrollCopying,"Thursday order in week one");
        for(int i=0;i<28;i++) g.Step();
        Require(g.CurrentShift("milos").Reason==Change.NoOpening && Prototype.Openings(Activity.ScrollCopying,11)==1 &&
            g.Plan("milos",12)==Activity.ScrollCopying,"Late barge changes dated supply only");
    }

    static void ForecastMatches()
    {
        var g=new GuildWeek { Speed=1 };
        g.Assign("milos",0,Activity.Clinic);
        g.SetFallback("milos",0,Activity.Endurance);
        g.Advance(11);
        var trial=g.Forecast();
        for(int i=0;i<57;i++)
        {
            foreach(var h in g.Heroes)
                Require(g.CurrentShift(h.Id).Equals(trial.CurrentShift(h.Id)),"Preview matches actual assignment over rollover");
            g.Step(); trial.Step();
        }
        Require(g.Copper==80+g.Ledger.Sum(e=>e.Copper),"Preview does not change receipts");
    }

    static void SleepComparison()
    {
        foreach(bool sleep in new[]{true,false})
        {
            var g=new GuildWeek();
            foreach(var h in g.Heroes)
                for(int i=0;i<28;i++)
                    if (g.Plan(h.Id,i)==Activity.Idle && (!sleep || i%4!=3))
                        g.Assign(h.Id,i,Prototype.Routine(h.Role).Training);
            for(int i=0;i<28;i++) g.Step();
            Require(g.Copper==(sleep ? 154 : 149) && g.Heroes.Sum(h=>h.Skill)==(sleep ? 1073 : 1025) &&
                g.Ledger.Count(e=>e.Reason==Change.Overworked)==(sleep ? 0 : 45),
                $"Sleep protects pay and training (camp {sleep}, skill {g.Heroes.Sum(h=>h.Skill)})");
        }
    }

    static void MarketTools()
    {
        foreach (var subject in Prototype.Trainings)
        {
            var game = new GuildWeek();
            var hero = game.Heroes[2];
            int before = game.Copper;
            int expected = Prototype.Preview(hero, subject).skill + Prototype.ToolGain;
            Require(game.BuyTool(hero.Id, subject) && !game.BuyTool(hero.Id, subject), "One tool per subject");
            Require(!game.BuyTool(hero.Id, Activity.Timber) && !game.Heroes[0].Equipped(subject), "Personal training tools");
            Require(game.Copper == before - Prototype.ToolPrice(subject), "Charge once");
            Require(Prototype.Preview(hero, subject).skill == expected, "Preview includes tool");
            game.Assign(hero.Id, 0, subject);
            game.Step();
            Require(hero.SkillFor(subject) == expected, "Real practice matches preview");
        }
        var g = new GuildWeek();
        Require(g.BuyTool("vuk", Activity.Shields) && g.BuyTool("vuk", Activity.Warding), "Two distinct tools");
        Require(!g.BuyTool("vuk", Activity.Tracking) && g.Copper >= Prototype.ToolPrice(Activity.Tracking),
            "Tonight's reserve prevents overspending");
    }

    static void CampaignContinuity()
    {
        var g = new GuildWeek { Speed = 1 };
        g.SendScout(Prototype.RecruiterNames[0]);
        g.Advance(1753);
        g.Assign(Prototype.FighterId, 0, Activity.Tracking);
        var restored = GuildWeek.Load(g.Save());
        Require(restored.Speed == 0 && restored.Current(Prototype.FighterId) == Activity.Timber &&
            restored.BlocksUntilReturn == g.BlocksUntilReturn, "Paused mid-job and scout in transit");
        restored.Speed = 1;
        restored.Advance(7000);
        g.Advance(7000);
        Require(restored.Save().SequenceEqual(g.Save()), "Continue without double-paying a shift");
        Require(g.Hire(g.Shortlist[0].Id), "Hire after saving");
        while (g.Block < 27) g.Step();
        Require(g.BuyTool(g.HiredId, Activity.Tracking), "Equip recruit");
        g.Assign(g.HiredId, 27, Activity.Tracking);
        byte[] bytes = g.Save();
        restored = GuildWeek.Load(bytes);
        Require(restored.Save().SequenceEqual(bytes), "Full campaign round trip");
        for (int i=0; i<30; i++) { restored.Step(); g.Step(); }
        Require(restored.Save().SequenceEqual(g.Save()), "Same outcomes into week three");
        bytes[5] ^= 1;
        try { GuildWeek.Load(bytes); throw new InvalidOperationException("Corrupt campaign accepted"); }
        catch (System.IO.InvalidDataException) { }
    }

    static void OpeningRoster()
    {
        var g = new GuildWeek();
        Require(g.ActiveSlots == 4 && g.Recruiters == 2, "Party and recruiters");
        Require(g.Heroes.Select(h => h.Role).SequenceEqual(new[] {
            Role.Fighter, Role.Cleric, Role.Rogue, Role.Wizard, Role.Ranger, Role.Barbarian
        }), "Starting party followed by reserves");
        var stats = g.Heroes.SelectMany(h => Enum.GetValues<Ability>().Select(a => h[a])).ToArray();
        Require(stats.Length == 36 && stats.All(s => s.Score >= 1 && s.Score <= 20), "Six scores per hero");
    }

    static void PaidShifts()
    {
        var g = new GuildWeek();
        // Exercise the original two-job example independently of the new workers.
        foreach (var hero in g.Heroes.Skip(2))
            g.Assign(hero.Id, 0, Activity.Idle);
        var wisdom = g.Heroes[1][Ability.Wisdom];
        int initialWisdom = wisdom.Score, initialProgress = wisdom.Progress;
        Require(g.Copper == 80, "Opening balance");
        g.Step();
        Require(g.Copper == 108 && g.Ledger.Single(e => e.Activity == Activity.Timber).Copper == 8
            && g.Ledger.Single(e => e.Activity == Activity.Clinic).Copper == 20, "Monday wages");
        var first = g.Report();
        Require(!g.Settle(0) && g.Copper == 108 && g.Report() == first, "Duplicate settlement");
        g.Step();
        var practice = g.Ledger.Single(e => e.Activity == Activity.Restoration);
        int gained = wisdom.Progress - initialProgress;
        gained += (wisdom.Score-initialWisdom)*Prototype.AbilityThreshold;
        Require(practice.Progress > 2 && practice.Skill > 0 && g.Heroes[1].Skill == practice.Skill
            && gained == 2 + practice.Progress && g.Copper == 108, "Restoration improves skill and Wisdom without pay");
    }

    static void CoinDisplay()
    {
        foreach (var (amount, display) in new[] {
            (0, "0c"), (9, "9c"), (10, "1s"), (99, "9s 9c"), (100, "1g"),
            (106, "1g 6c"), (120, "1g 2s"), (123, "1g 2s 3c"), (-123, "-1g 2s 3c"),
            (int.MinValue, "-21474836g 4s 8c")
        })
        {
            Require(Coins.Format(amount) == display, $"Compact denominations for {amount}");
            Require(Coins.Signed(amount) == (amount > 0 ? "+" : "") + display, $"One sign for {amount}");
        }
        Require(Prototype.Works.Select(Prototype.Pay).SequenceEqual(new[] {
            8, 20, 11, 16, 6, 5, 12, 13, 18, 9, 10, 14
        }), "Provisional wages in copper");
    }

    static void RejectSecondJob(GuildWeek g, Role role, int slot, int reserved)
    {
        var saved = g.Plan(role, slot);
        string id = g.Heroes.Single(h => h.Role == role).Id;
        Require(g.WorkConflict(id, slot) == reserved, "Planner identifies the exact blocking slot");
        try { g.Assign(role, slot, Activity.Clinic); }
        catch (InvalidOperationException)
        {
            Require(g.Plan(role, slot) == saved, "Invalid job preserves prior choice");
            return;
        }
        throw new InvalidOperationException($"Second job accepted for {role} in slot {slot}");
    }

    static void DailyWork()
    {
        var g = new GuildWeek();
        RejectSecondJob(g, Role.Fighter, 1, 0);
        g.Assign(Role.Fighter, 0, Activity.Clinic); // Replace the job in place.
        g.Assign(Role.Fighter, 0, Activity.Archery);
        g.Assign(Role.Fighter, 3, Activity.Timber); // Move it to the last block.
        RejectSecondJob(g, Role.Fighter, 0, 3);
        for (int block = 0; block < 5; block++) g.Step();
        var shifts = g.Ledger.Where(e => e.Role == Role.Fighter && e.Copper > 0);
        Require(shifts.Select(e => e.Block).SequenceEqual(new[] { 3, 4 }) &&
            shifts.Sum(e => e.Copper) == 12, "Midnight resets job allowance between adjacent blocks");
        Require(g.Ledger.Count(e => e.Block == 0 && e.Copper > 0) == 5, "Allowances belong to individual heroes");
    }

    static void LockedWages()
    {
        var g = new GuildWeek { Speed = 1 };
        g.Advance(1);
        g.Assign(Role.Fighter, 0, Activity.Shields);
        RejectSecondJob(g, Role.Fighter, 1, 0);
        g.Step();
        RejectSecondJob(g, Role.Fighter, 3, 0);
        g.Step();
        Require(g.Heroes[0].Earned == 8, "Editing a running job does not unlock a second wage");
        g.Assign(Role.Cleric, 0, Activity.Idle);
        RejectSecondJob(g, Role.Cleric, 2, 0);
        while (g.Block < GuildWeek.BlocksPerWeek) g.Step();
        g.Assign(Role.Cleric, 2, Activity.Clinic);
        g.Advance(3 * Prototype.BlockMs);
        Require(g.Ledger.Single(e => e.Block == GuildWeek.BlocksPerWeek + 2 &&
            e.Role == Role.Cleric).Copper == 15, "A completed shift cannot consume next week's allowance");
    }

    static void FullWeek()
    {
        var g = new GuildWeek { Speed = 10 };
        foreach (var hero in g.Heroes)
        {
            // Free all existing shifts before reserving the seven mornings.
            for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot++)
                g.Assign(hero.Id, slot, slot % 4 == 1 ? Activity.Tracking : Activity.Idle);
            for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot += 4)
                g.Assign(hero.Id, slot, (int)hero.Role < 3 ? Activity.Timber : Activity.Freight);
        }
        g.Advance(GuildWeek.BlocksPerWeek * Prototype.BlockMs / g.Speed);
        Require(g.Ledger.Count(e => e.Copper > 0) == 42 && g.Copper == 115 &&
            g.Heroes.All(h => h.Earned == ((int)h.Role < 3 ? 56 : 35) && h.Pocket == ((int)h.Role < 3 ? 21 : 14)), "All six can work every day and share earnings");
        Require(g.Ledger.Count(e => e.Drills > 0) == 41 && g.Ledger.Count(e => e.Missed) == 1,
            "All six train each afternoon, except the missed gate slot");
    }

    static void NightlyCosts()
    {
        var g = new GuildWeek();
        Require(g.Tonight == 19 && g.Bills.Count == 0 && g.Heroes.All(h => h.PayDue == 1),
            "All six have the same guarantee, including reserves");
        g.Step();
        var pay = new[] { 3, 5, 4, 5, 3, 2 };
        Require(g.Heroes.Select(h => h.PayDue).SequenceEqual(pay) && g.Heroes.All(h => h.Pocket == 0) &&
            g.Tonight == 41, "Round each worker's share up and wait for night");
        g = GuildWeek.Load(g.Save());
        while (g.Block < 4) g.Step();
        Require(g.Heroes.Select(h => h.Pocket).SequenceEqual(pay) && g.Tonight == 19 &&
            !g.Settle(3) && g.Bills.Count == 1 && g.Ledger.Last().Copper == -41,
            "Midday save preserves shares, then night closes only once");
        var balances = new[] { 105, 127, 137, 151, 161, 172, 186 };
        foreach (int day in Enumerable.Range(0, 7))
        {
            while (g.Block < (day + 1) * 4) g.Step();
            Require(g.Copper == balances[day] && g.Arrears == 0 && g.Bills.Count == day + 1,
                $"Default net income through day {day + 1}");
        }
        Require(g.Bills.Sum(b => b.Wages) == 42 && g.Bills.Sum(b => b.Shares) == 86 &&
            g.Bills.Sum(b => b.Meals) == 42 && g.Bills.Sum(b => b.Lodging) == 42 &&
            g.Bills.Sum(b => b.Repairs) == 30 && g.Bills.Sum(b => b.Hall) == 7 &&
            g.Heroes.Sum(h => h.Earned) == 355 && g.Heroes.Sum(h => h.Pocket) == 128 &&
            g.Ledger.Where(e => e.Activity == Activity.Upkeep).Sum(e => e.Copper) == -249,
            "All six expenses reconcile against receipts, pockets and ledger");
    }

    static void ArrearsAndRecovery()
    {
        var g = new GuildWeek();
        g.SendScout(Prototype.RecruiterNames[0]);
        foreach (var h in g.Heroes)
            for (int i = 0; i < GuildWeek.BlocksPerWeek; i++) g.Assign(h.Id, i, Activity.Idle);
        while (g.Block < 20) g.Step();
        Require(g.Copper == 0 && g.UnpaidBills == 13 && g.Arrears == 15 &&
            g.Heroes.Select(h => h.Owed).SequenceEqual(new[] { 0, 0, 0, 0, 1, 1 }),
            "The last four copper pay four heroes first");
        while (g.Block < GuildWeek.BlocksPerWeek) g.Step();
        g = GuildWeek.Load(g.Save());
        Require(g.Arrears == 53 && g.UnpaidBills == 39 && g.Heroes.Sum(h => h.Owed) == 14 &&
            g.Heroes.Sum(h => h.Pocket) == 28 && !g.Hire("rada") && g.AvailableCopper == 0 &&
            g.Bills.Count == 7 && g.Bills.All(b => b.Total == 19) && g.Report().Contains("Arrears"),
            "Unpaid wages and bills survive a save with no negative cash or fictitious wages");
        g.Assign(Role.Fighter, 0, Activity.Freight);
        g.Step();
        Require(g.Arrears == 48 && g.UnpaidBills == 39 && g.Heroes.Sum(h => h.Owed) == 9 &&
            g.Ledger.Last().Activity == Activity.Repayment && g.Ledger.Last().Copper == -5,
            "Small receipts repay wages before suppliers");
        g.Assign(Role.Cleric, 1, Activity.Clinic);
        g.Step();
        Require(g.Arrears == 28 && g.UnpaidBills == 28 && g.Heroes.All(h => h.Owed == 0),
            "Once wages clear, the remainder repays bills");
        g.Assign(Role.Wizard, 2, Activity.Appraisal);
        g.Assign(Role.Rogue, 2, Activity.RepairLocks);
        g.Assign(Role.Barbarian, 2, Activity.Patrol);
        g.Assign(Role.Ranger, 2, Activity.Timber);
        g.Step();
        Require(g.Arrears == 0 && g.Copper == 19 && g.Tonight == 42, "Debt clears before new wages fall due");
        g.Step();
        Require(g.Arrears == 23, "One day cannot pay the entire backlog");
        foreach (var h in g.Heroes) g.Assign(h.Id, 4, Prototype.Routine(h.Role).Work);
        g.EndDay();
        Require(g.Copper == 2 && g.Copper == Prototype.StartingCopper + g.Ledger.Sum(e => e.Copper) &&
            g.Heroes.Sum(h => h.Pocket) == g.Bills.Sum(b => b.Wages + b.Shares),
            "Recovery reconciles all outstanding bills and personal wages");
    }

    static void HireUpkeep()
    {
        foreach (var (id, day, end) in new[] { ("rada", 1, 65), ("dara", 5, 27) })
        {
            var g = Scout();
            var offer = g.Shortlist.Single(c => c.Id == id);
            while (g.Block < GuildWeek.BlocksPerWeek && !g.CanAfford(offer)) g.Step();
            Require(g.Block / 4 + 1 == day && g.Hire(id), "First safe signing day");
            while (g.Block < GuildWeek.BlocksPerWeek) g.Step();
            Require(g.Copper == end && g.Arrears == 0 && g.Heroes.Last().Pocket == 8 - day &&
                g.Heroes.Last().Earned == 0, "An idle hire draws wages, meals and lodging from signing day");
        }
    }

    static void WholeGuild()
    {
        var g = new GuildWeek();
        var week = new[] {
            (Role.Fighter, Activity.Timber, Activity.Shields, 8, Ability.Strength),
            (Role.Cleric, Activity.Clinic, Activity.Restoration, 20, Ability.Wisdom),
            (Role.Rogue, Activity.RepairLocks, Activity.Lockpicking, 11, Ability.Dexterity),
            (Role.Wizard, Activity.Appraisal, Activity.Warding, 16, Ability.Intelligence),
            (Role.Ranger, Activity.Fletching, Activity.Archery, 6, Ability.Dexterity),
            (Role.Barbarian, Activity.Freight, Activity.HeavyAxe, 5, Ability.Strength)
        };
        g.Step();
        Require(g.Copper == 146 && g.Ledger.Count == 6 && !g.Settle(0), "Six opening shifts settle once");
        g.Step();
        Require(g.Copper == 146 && g.Ledger.Count == 12, "No double pay during afternoon training");
        string report = g.Report();
        foreach (var (role, job, practice, pay, focus) in week)
        {
            var hero = g.Heroes.Single(h => h.Role == role);
            var work = g.Ledger.Single(e => e.Block == 0 && e.HeroId == hero.Id);
            var drill = g.Ledger.Single(e => e.Block == 1 && e.HeroId == hero.Id);
            Require(work.Activity == job && work.Copper == pay && hero.Earned == pay &&
                work.Progress == 2 && work.Skill == 0 && work.Drills == 0, $"{role} pay and progress");
            int expected = role==Role.Wizard || role==Role.Barbarian ? 6 : 8;
            int skill=expected==6 ? 13 : role==Role.Cleric ? 17 : 16;
            Require(drill.Activity == practice && drill.Copper == 0 && drill.Progress == Prototype.PracticeGain &&
                drill.Drills == expected && drill.Skill == skill && hero.Skill == drill.Skill, $"{role} practice");
            Require(hero[focus].Progress == Prototype.PracticeGain+2 &&
                Enum.GetValues<Ability>().Where(a => a != focus).All(a => hero[a].Progress == 0),
                $"{role} improves only {focus}");
            Require(work.Text.Contains(Prototype.StatLabel(focus)) && drill.Text.Contains(Prototype.StatLabel(focus)) &&
                report.Contains($"{hero.Name}  {focus}") && report.Contains($"{Prototype.Label(practice)} +{skill}"),
                $"{role} report and ledger show the actual gains");
        }
    }

    static void ChangeRoutines()
    {
        var g = new GuildWeek { Speed = 2 };
        foreach (var hero in g.Heroes) g.Assign(hero.Id, 1, Activity.Idle);
        g.Advance(1);
        foreach (var hero in g.Heroes)
        {
            var routine = Prototype.Routine(hero.Role);
            g.Assign(hero.Id, 0, routine.Training);
            Require(g.Current(hero.Id) == routine.Work, $"{hero.Role} finishes a running shift");
        }
        g.Advance(Prototype.BlockMs - 1);
        Require(g.Copper == 146 && g.Ledger.Count == 6 && g.Heroes.All(h => h.Skill == 0),
            "All six can rest and receive no practice credit");
        g.Advance((GuildWeek.BlocksPerWeek - 1) * Prototype.BlockMs / 2);
        var monday = g.Ledger.Where(e => e.Block == GuildWeek.BlocksPerWeek).ToArray();
        Require(monday.Length == 6 && monday.All(e => e.Activity == Prototype.Routine(e.Role).Training &&
            e.Copper == 0 && e.Skill > 0), "Edited assignments repeat next Monday");
    }

    static void GrowthAndGate()
    {
        var g = new GuildWeek();
        g.Assign(Role.Fighter, 0, Activity.Shields);
        g.Assign(Role.Fighter, 1, Activity.Timber);
        var s = g.Heroes[0][Ability.Strength];
        Require(s.Score == 15 && s.Progress == 0 && s.Modifier == 2, "Opening Strength");
        g.Step();
        Require(s.Progress == 8, "One training session");
        g.Step();
        Require(s.Progress == 10, "Two from work");
        Require(g.AttemptGate() && !g.GateOpen && s.Score == 15 && s.Progress == 16
            && s.Threshold == 168*Prototype.PracticeGain && s.Modifier == 2, "Failure grants six");
        Require(!g.AttemptGate() && !g.GateOpen && s.Progress == 16, "No gate farming");
    }

    static void CapAndSkills()
    {
        Require(new Stat(9).Modifier == -1, "Floor negative odd modifier");
        var high = new Stat(19, Prototype.AbilityThreshold-1);
        Require(high.Gain(int.MaxValue) == 1 && high.Score == 20 && high.Modifier == 5
            && high.Progress == 0 && high.Gain(8) == 0, "Clip excess at 20");
        var g = new GuildWeek();
        var hero = g.Heroes[0];
        hero[Ability.Strength].Gain(int.MaxValue);
        g.Assign(Role.Fighter, 0, Activity.Shields);
        g.Step();
        var drill = g.Ledger.Single(e => e.Activity == Activity.Shields);
        Require(drill.Progress == 0 && drill.Skill > 0 && hero.Skill == drill.Skill, "Skill after cap");
    }

    static void LateReturn()
    {
        var g = new GuildWeek();
        g.Assign(Role.Fighter, 4, Activity.Idle);
        g.Assign(Role.Fighter, 5, Activity.Timber);
        g.Assign(Role.Fighter, 6, Activity.Shields);
        for (int i = 0; i < 34; i++) g.Step();
        Entry Shift(int block) => g.Ledger.Single(e => e.Block == block && e.Activity == Activity.Timber);
        var missed = Shift(5);
        Require(missed.Missed && missed.Copper == 0 && missed.Progress == 0 && missed.Skill == 0,
            "No rewards for late return");
        Require(g.Ledger.Single(e => e.Block == 6 && e.Role == Role.Fighter).Skill == 16 &&
            Shift(33).Copper == 8 && g.Plan(Role.Fighter, 5) == Activity.Timber,
            "Resume that evening and repeat the original shift next week");
        Require(g.Ledger.Count(e => e.Activity == Activity.Gate) == 1, "One scripted challenge");
    }

    static void MidBlockEdit()
    {
        var g = new GuildWeek { Speed = 1 };
        g.Advance(1);
        g.Assign(Role.Fighter, 0, Activity.Shields);
        Require(g.Current(Role.Fighter) == Activity.Timber && g.Plan(Role.Fighter, 0) == Activity.Shields,
            "Editing a running shift changes only its future occurrences");
        g.Advance(Prototype.BlockMs - 1);
        Require(g.Copper == 146 && g.Heroes[0].Skill == 0, "Finish the original timber shift");
        g.Advance(28 * Prototype.BlockMs);
        var next = g.Ledger.Single(e => e.Block == 28 && e.Role == Role.Fighter);
        Require(next.Activity == Activity.Shields && next.Skill > 0 && next.Copper == 0,
            "Apply the new plan next Monday");
    }

    static void InvalidAssignments()
    {
        var g = new GuildWeek();
        void Reject(Role role, int slot, Activity activity)
        {
            try { g.Assign(role, slot, activity); }
            catch (ArgumentException) { return; }
            throw new InvalidOperationException($"Accepted {role} / {slot} / {activity}");
        }
        Reject(Role.Fighter, -1, Activity.Timber);
        Reject(Role.Cleric, 28, Activity.Clinic);
        Reject(Role.Cleric, 0, (Activity)(-1));
        Reject(Role.Fighter, 0, (Activity)999);
        Reject(Role.Fighter, 0, Activity.Gate);
        Reject(Role.Fighter, 0, Activity.Hire);
        Reject(Role.Fighter, 0, Activity.Repayment);
        Reject(Role.Fighter, 0, Activity.Upkeep);
        Reject(Role.Fighter, 0, Activity.Purchase);
        g.Step();
        Require(g.Copper == 146, "Rejected edits preserve Monday work");
    }

    static void AllAssignments()
    {
        var subjects = new[] {
            (Role.Fighter, Activity.Timber, Activity.Shields, Ability.Strength),
            (Role.Cleric, Activity.Clinic, Activity.Restoration, Ability.Wisdom),
            (Role.Rogue, Activity.RepairLocks, Activity.Lockpicking, Ability.Dexterity),
            (Role.Wizard, Activity.Appraisal, Activity.Warding, Ability.Intelligence),
            (Role.Ranger, Activity.Fletching, Activity.Archery, Ability.Dexterity),
            (Role.Barbarian, Activity.Freight, Activity.HeavyAxe, Ability.Strength),
            (Role.Fighter, Activity.Patrol, Activity.Endurance, Ability.Constitution),
            (Role.Cleric, Activity.Mediation, Activity.Persuasion, Ability.Charisma),
            (Role.Rogue, Activity.TrapInspection, Activity.Investigation, Ability.Intelligence),
            (Role.Wizard, Activity.ScrollCopying, Activity.Calligraphy, Ability.Dexterity),
            (Role.Ranger, Activity.Guiding, Activity.Tracking, Ability.Wisdom),
            (Role.Barbarian, Activity.CrewLead, Activity.Rallying, Ability.Charisma)
        };
        Require(Prototype.Works.SequenceEqual(subjects.Select(s => s.Item2)) &&
            Prototype.Trainings.SequenceEqual(subjects.Select(s => s.Item3)), "All job and practice pairs in planner order");
        foreach (var (role, job, training, focus) in subjects)
        {
            var game = new GuildWeek();
            Require(Prototype.Specialist(job) == role && Prototype.Specialist(training) == role &&
                Prototype.Focus(job) == focus && Prototype.Focus(training) == focus &&
                Prototype.Pay(job) > 0 && Prototype.Pay(training) == 0 &&
                !Prototype.IsTraining(job) && Prototype.IsTraining(training), $"Catalog for {job} and {training}");
            foreach (var starter in game.Heroes)
            {
                var trial = new GuildWeek();
                foreach (var h in trial.Heroes)
                    for (int i=0; i<28; i++) trial.Assign(h.Id,i,Activity.Idle);
                // Isolate the job and drill from the gate absence and night settlement.
                while (Prototype.Openings(job,trial.Block/4)==0 || trial.Block+1==Prototype.GateBlock)
                    trial.EndDay();
                var hero = trial.Heroes.Single(h=>h.Id==starter.Id);
                int start = trial.Block;
                trial.Assign(hero.Id,start,job);
                trial.Assign(hero.Id,start+1,training);
                int before = trial.Copper - trial.Arrears;
                trial.Step();
                int drills = hero.Role == Role.Wizard || hero.Role == Role.Barbarian ? 6 : 8;
                if (hero.Morale <= Prototype.LowMorale) drills -= 2;
                var estimate = Prototype.Preview(hero, training, 100);
                trial.Step();
                Require(trial.Copper - trial.Arrears == before + Prototype.Pay(job), $"Available {job} shift");
                bool specialist = hero.Role == role;
                int Points(int count) => count*2*(specialist ? 100 : 75)*(training==hero.Interest ? 110 : 100)/10000;
                var paid = trial.Ledger.Single(e => e.HeroId == hero.Id && e.Activity == job);
                var practice = trial.Ledger.Single(e => e.HeroId == hero.Id && e.Activity == training);
                Require(paid.Progress == (specialist ? 2 : 1) && paid.Copper == Prototype.Pay(job) &&
                    paid.Skill == 0 && practice.Copper == 0 && practice.Progress == Prototype.PracticeGain &&
                    practice.Drills==drills && practice.Skill == Points(drills) && hero.SkillFor(training) == practice.Skill,
                    $"{hero.Role} benefits from {job} and {training}");
                Require(Prototype.Preview(hero, job) == (paid.Progress, 0) &&
                    estimate.progress == Prototype.PracticeGain &&
                    estimate.skill == Points(drills + (hero.Role == Role.Wizard || hero.Role == Role.Barbarian ? 2 : 0)) &&
                    paid.Text.Contains(Prototype.StatLabel(focus)) && practice.Text.Contains(Prototype.StatLabel(focus)),
                    $"Public previews omit private effort, ledger reflects gains for {hero.Role} in {job} and {training}");
                foreach (var attribute in Enum.GetValues<Ability>())
                {
                    int opening = hero.Id == Prototype.FighterId && attribute == Ability.Strength
                        ? (start > Prototype.GateBlock ? Prototype.GateGain : 0) : 0;
                    Require(hero[attribute].Progress == opening + (attribute == focus ? paid.Progress + practice.Progress : 0),
                        $"{hero.Role} gains only {focus} from {job} and {training}");
                }
            }
        }
    }

    static void SwapSpecialties()
    {
        var g = new GuildWeek();
        var fighter = g.Heroes.Single(h => h.Role == Role.Fighter);
        var ranger = g.Heroes.Single(h => h.Role == Role.Ranger);
        foreach (var hero in new[] { fighter, ranger })
        {
            g.Assign(hero.Id, 0, Activity.Archery);
            g.Assign(hero.Id, 1, Activity.Shields);
        }
        g.Step();
        Require(fighter.SkillFor(Activity.Shields) == 0 && ranger.SkillFor(Activity.Archery) >
            fighter.SkillFor(Activity.Archery), "Tara leads in Archery, Milos gains no Shields");
        g.Step();
        Require(fighter.SkillFor(Activity.Shields) > ranger.SkillFor(Activity.Shields) &&
            fighter.Skill == 24 && ranger.Skill == 25, "The specialty advantage reverses");
        var summary = g.Report().Split(Environment.NewLine).Single(line => line.StartsWith(fighter.Name + "  "));
        Require(summary.Contains("Dexterity") && summary.Contains("Strength") &&
            summary.Contains("Shields +12") && summary.Contains("Archery +12"), "Separate skill and attribute totals");
    }

    static void RecruitSubjects()
    {
        var g = Scout();
        while (g.Block < 17) g.Step();
        int starterShields = g.Heroes[0].SkillFor(Activity.Shields);
        Require(g.Hire("dara"), "Sign the prospect");
        var hire = g.Heroes.Last();
        foreach (var activity in new[] { Activity.Shields, Activity.Archery, Activity.Endurance, Activity.Shields })
        {
            g.Assign(hire.Id, g.Block, activity);
            Require(Prototype.Preview(hire, activity).progress == Prototype.PracticeGain,
                "Each planned practice gives equal time toward the associated ability");
            g.Step();
            g.Step(); // Rest between sessions to isolate the learner sequence.
        }
        Require(g.Ledger.Where(e => e.HeroId == hire.Id && e.Drills > 0).Select(e => e.Drills)
            .SequenceEqual(new[] { 7, 7, 7, 2 }), "Each practice has an independent session sequence");
        Require(hire.SessionsFor(Activity.Shields) == 2 && hire.SkillFor(Activity.Shields) == 29 &&
            hire.SkillFor(Activity.Archery) == 15 && hire.SkillFor(Activity.Endurance) == 21 &&
            hire.Skill == 65 && g.Heroes[0].SkillFor(Activity.Shields) == starterShields, "Separate subjects and same-class learners");
    }

    static void MissedPractice()
    {
        var g = new GuildWeek();
        var fighter = g.Heroes[0];
        g.Assign(fighter.Id, Prototype.GateBlock, Activity.Persuasion);
        while (g.Block <= Prototype.GateBlock) g.Step();
        Require(g.Ledger.Single(e => e.Missed).Activity == Activity.Persuasion &&
            fighter[Ability.Charisma].Progress == 0 && fighter.SessionsFor(Activity.Persuasion) == 0 &&
            fighter.SkillFor(Activity.Persuasion) == 0, "Late return grants no session or secondary gains");
        Require(g.Ledger.Single(e => e.Activity == Activity.Gate).Text.Contains("STR"), "Gate keeps its own focus");
    }

    static (int, Role, Activity, bool, int, int, int) Key(Entry e) =>
        (e.Block, e.Role, e.Activity, e.Missed, e.Copper, e.Progress, e.Skill);

    static void ClockAndPrivacy()
    {
        var manual = new GuildWeek();
        for (int i = 0; i < 28; i++) manual.Step();
        Require(manual.Copper == 80 + manual.Ledger.Sum(e => e.Copper), "Reconcile ledger");
        Require(!manual.Report().Contains("determination", StringComparison.OrdinalIgnoreCase),
            "Keep motivation private");
        foreach (int speed in new[] { 1, 2, 5, 10 })
        {
            var g = new GuildWeek { Speed = speed };
            int first = Prototype.BlockMs / speed - 1;
            g.Advance(first);
            g.Speed = 0;
            g.Advance(28 * Prototype.BlockMs);
            Require(g.Block == 0 && g.ElapsedMs == first * speed && g.Copper == 80, $"Pause at {speed}x");
            g.Speed = speed;
            int duration = (28 * Prototype.BlockMs + speed - 1) / speed;
            g.Advance(duration - first);
            Require(g.Block == 28 && g.ElapsedMs == duration * speed - 28 * Prototype.BlockMs
                && g.Report() == manual.Report()
                && g.Ledger.Select(Key).SequenceEqual(manual.Ledger.Select(Key)),
                $"One long frame matches individual steps at {speed}x");
        }
    }

    static void MixedSpeeds()
    {
        var manual = new GuildWeek();
        for (int i = 0; i < 29; i++) manual.Step();
        var g = new GuildWeek { Speed = 1 };
        g.Advance(28 * Prototype.BlockMs - 3);
        g.Speed = 10;
        g.Advance(1);
        Require(g.Block == 28 && g.ElapsedMs == 7, "Sunday night rolls into Monday at 10x");
        g.Speed = 2;
        g.Advance(1);
        g.Speed = 1;
        g.Advance(Prototype.BlockMs - 9);
        Require(g.Block == 29 && g.ElapsedMs == 0 && g.Copper == manual.Copper
            && g.Ledger.Select(Key).SequenceEqual(manual.Ledger.Select(Key)),
            "Settle next Monday once after speed changes");
    }

    static void TuesdayChoice()
    {
        var work = new GuildWeek();
        var train = new GuildWeek();
        train.Assign(Role.Fighter, 4, Activity.Shields);
        for (int i = 0; i < 28; i++) { work.Step(); train.Step(); }
        int StrengthGain(GuildWeek g) => g.Ledger.Where(e => e.Role == Role.Fighter).Sum(e => e.Progress);
        Require(work.Copper == 186 && train.Copper == 181 && StrengthGain(train) - StrengthGain(work) == 6
            && train.Heroes[0].Skill > work.Heroes[0].Skill, "Tuesday trade-off");
    }

    static GuildWeek Scout(bool skipJobs = false)
    {
        var g = new GuildWeek();
        if (skipJobs)
            foreach (var hero in g.Heroes)
                for (int slot = 0; slot < Prototype.TripBlocks; slot++)
                    g.Assign(hero.Id, slot, Activity.Idle);
        Require(g.SendScout(Prototype.RecruiterNames[0]), "Dispatch first recruiter");
        for (int i = 0; i < Prototype.TripBlocks; i++) g.Step();
        Require(g.Shortlist.Count >= 2 && g.BlocksUntilReturn == 0, "Report arrives on time");
        return g;
    }

    static void ScoutTiming()
    {
        var g = new GuildWeek { Speed = 10 };
        g.Advance((GuildWeek.BlocksPerWeek - 1) * Prototype.BlockMs / g.Speed + 1);
        string scout = Prototype.RecruiterNames[1];
        Require(!g.SendScout("unknown") && g.SendScout(scout) && !g.SendScout(Prototype.RecruiterNames[0])
            && g.Scout == scout, "One selected recruiter per trip");
        g.Step();
        g.Speed = 0;
        g.Advance(GuildWeek.BlocksPerWeek * Prototype.BlockMs);
        Require(g.BlocksUntilReturn == Prototype.TripBlocks && g.Shortlist.Count == 0,
            "Partial Sunday block and pause do not count toward the trip");
        g.Speed = 10;
        g.Advance(Prototype.TripBlocks * Prototype.BlockMs / g.Speed - 1);
        Require(g.BlocksUntilReturn == 1 && g.Shortlist.Count == 0 && !g.Hire(Scout().Shortlist[0].Id),
            "Cannot see or sign anyone before the last boundary");
        g.Advance(1);
        Require(g.BlocksUntilReturn == 0 && !g.SendScout(scout) && g.Shortlist.Count >= 2,
            "Crossing the return boundary unlocks one report");
        Require(g.Shortlist.Select(c => c.Id).Distinct().Count() == g.Shortlist.Count &&
            g.Shortlist.Select(c => c.Name).Distinct().Count() == g.Shortlist.Count, "Distinct candidates");
        foreach (var c in g.Shortlist)
            foreach (var field in new[] { c.Ambition, c.Estimate, c.Observation })
                Require(!string.IsNullOrWhiteSpace(field) && !field.Contains("determination", StringComparison.OrdinalIgnoreCase),
                    "Reports contain public observations, ambitions and estimates");
    }

    static void HireTiming()
    {
        var g = Scout();
        Require(g.Copper == 146 && g.AvailableCopper == 102 && g.Shortlist.Single(c => c.Id == "rada").Cost == 100 &&
            g.Shortlist.Single(c => c.Id == "dara").Cost == 150, "Only Rada is affordable when the report arrives");
        while (g.Block < 16)
        {
            Require(!g.Hire("dara"), "The default plan cannot fund Dara before Friday morning");
            g.Step();
        }
        Require(g.Copper == 151 && !g.Hire("dara"), "Friday payroll still has priority over the fee");
        g.Step();
        Require(g.Block == 17 && g.Copper == 186 && g.Hire("dara") && g.Copper == 36 &&
            g.Ledger.Single(e => e.Activity == Activity.Hire).Copper == -150, "Friday wages cover the full fee once");
        var oneShort = Scout();
        oneShort.Assign(Role.Wizard, 16, Activity.Patrol);
        while (oneShort.Block < 17) oneShort.Step();
        Require(oneShort.AvailableCopper == 149 && !oneShort.Hire("dara") && oneShort.AvailableCopper == 149,
            "One copper short never rounds up");
    }

    static void OneSigning()
    {
        var g = Scout(skipJobs: true);
        var steady = g.Shortlist.OrderBy(c => c.Cost).First();
        var talent = g.Shortlist.OrderBy(c => c.Cost).Last();
        Require(steady.Estimate != talent.Estimate && steady.Ambition != talent.Ambition &&
            steady.Observation != talent.Observation && Enum.GetValues<Ability>().Any(a => steady[a] != talent[a]),
            "Recruiters describe two distinct prospects");
        int before = g.Copper;
        var initial = g.Report();
        Require(steady.Cost > before && !g.Hire(steady.Id) && !g.Hire(talent.Id) && !g.Hire("unknown")
            && g.HiredId == null && g.Heroes.Count == 6 && g.Copper == before && g.Report() == initial,
            "Invalid or unaffordable signing leaves the guild unchanged");
        g.Assign(Role.Cleric, g.Block, Activity.Clinic);
        g.Assign(Role.Wizard, g.Block, Activity.Appraisal);
        g.Assign(Role.Fighter, g.Block, Activity.Patrol);
        g.Assign(Role.Rogue, g.Block, Activity.Timber);
        g.Assign(Role.Barbarian, g.Block, Activity.Freight);
        g.Step();
        before = g.Copper;
        Require(g.AvailableCopper == steady.Cost && g.Hire(steady.Id) && g.Copper == g.Tonight &&
            g.HiredId == steady.Id && !g.Hire(steady.Id), "Sign once with exactly the fee and full upkeep reserved");
        var hero = g.Heroes.Single(h => h.Id == steady.Id);
        var fee = g.Ledger.Single(e => e.Activity == Activity.Hire);
        Require(steady.Cost > 0 && fee.HeroId == hero.Id && fee.Copper == -steady.Cost &&
            g.Copper == before - steady.Cost && hero.Earned == 0, "One fee, no wages on arrival");
        Require(hero.Name == steady.Name && hero.Role == steady.Role && g.ActiveSlots == 4 &&
            Enum.GetValues<Ability>().All(a => hero[a].Score == steady[a]), "Identity and scores survive signing");
        for (int slot = g.Block; slot < GuildWeek.BlocksPerWeek; slot += 4) g.Assign(hero.Id, slot, Activity.Timber);
        while (g.Block < GuildWeek.BlocksPerWeek) g.Step();
        while (g.Copper < talent.Cost && g.Block < 112) g.Step();
        Require(g.Copper >= talent.Cost && !g.Hire(talent.Id) && g.Heroes.Count == 7 && !g.SendScout(g.Scout),
            "Second offer stays closed even when affordable");
    }

    static void IndependentFighters()
    {
        var g = Scout();
        var c = g.Shortlist.First();
        Require(g.Hire(c.Id), "Hire second fighter");
        var recruit = g.Heroes.Single(h => h.Id == c.Id);
        var milos = g.Heroes.Single(h => h.Id == Prototype.FighterId);
        int practice = Prototype.ChoiceBlock, work = Prototype.GateBlock;
        g.Assign(c.Id, practice, Activity.Shields);
        g.Assign(c.Id, work, Activity.Timber);
        Require(g.Plan(milos.Id, practice) == Activity.Timber && g.Plan(c.Id, practice) == Activity.Shields,
            "Two plans for one class");
        int skill = milos.Skill;
        while (g.Block <= work) g.Step();
        var training = g.Ledger.Single(e => e.HeroId == c.Id && e.Activity == Activity.Shields);
        Require(milos.Skill == skill && recruit.Skill == training.Skill && training.Skill > 0 &&
            recruit[Ability.Strength].Progress == training.Progress + Prototype.WorkGain,
            "Training and work develop only the participant");
        Require(g.Ledger.Single(e => e.Activity == Activity.Gate).HeroId == milos.Id &&
            g.Ledger.Single(e => e.Missed).HeroId == milos.Id && recruit.Earned == 6,
            "Only Milos was away");
        while (g.Block <= work + GuildWeek.BlocksPerWeek) g.Step();
        Require(recruit.Earned == 12 && g.Copper == Prototype.StartingCopper + g.Ledger.Sum(e => e.Copper)
            && g.Ledger.Where(e => e.HeroId == c.Id).All(e => e.Text.Contains(c.Name)),
            "Individual wages repeat and reconcile with the fee and guild total");
    }

    static void MidBlockHire()
    {
        var g = Scout();
        int slot = g.Block;
        g.Speed = 1;
        g.Advance(1);
        string id = g.Shortlist[0].Id;
        Require(g.Hire(id), "Sign while a shift is running");
        g.Assign(id, slot, Activity.Timber);
        Require(g.Current(id) == Activity.Idle, "No retroactive assignment");
        g.Step();
        Require(g.Ledger.Where(e => e.HeroId == id).All(e => e.Activity == Activity.Hire), "No partial wages");
        g.Advance(GuildWeek.BlocksPerWeek * Prototype.BlockMs);
        Require(g.Ledger.Single(e => e.HeroId == id && e.Activity == Activity.Timber).Copper == Prototype.TimberPay,
            "Next occurrence earns full wages");
    }

    static void TrainingTradeoff()
    {
        (int skill, int drills)[] Sessions(bool expensive, int speed)
        {
            var g = Scout();
            var offers = g.Shortlist.OrderBy(c => c.Cost);
            string id = (expensive ? offers.Last() : offers.First()).Id;
            while (g.Block < 17) g.Step();
            Require(g.Hire(id), "Friday wages fund either offer");
            for (int i = 0; i < 6; i++) g.Assign(id, g.Block + i*2, Activity.Shields);
            g.Speed = speed;
            g.Advance(12 * Prototype.BlockMs / speed);
            var training = g.Ledger.Where(e => e.HeroId == id && e.Activity == Activity.Shields).ToArray();
            Require(training.Length == 6 && training.All(e => e.Drills > 0 && e.Progress == Prototype.PracticeGain && e.Skill > 0)
                && !g.Report().Contains("determination", StringComparison.OrdinalIgnoreCase),
                "Observable completed drills and gains only");
            return training.Select(e => (e.Skill, e.Drills)).ToArray();
        }
        var steady = Sessions(false, 1);
        var talent = Sessions(true, 1);
        Require(steady.Distinct().Count() == 1 && talent.Select(s => s.skill).Distinct().Count() > 1
            && talent.Max(s => s.skill) > steady[0].skill && talent.Sum(s => s.drills) < steady.Sum(s => s.drills),
            "The prospect trades consistent drill volume for higher skill upside");
        Require(talent.SequenceEqual(Sessions(true, 10)), "Practice outcomes independent of speed");
    }
}
