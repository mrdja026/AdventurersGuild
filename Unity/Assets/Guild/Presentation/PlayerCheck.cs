#if UNITY_STANDALONE && !UNITY_EDITOR
using System;
using System.Collections;
using Guild.Simulation;
using UnityEngine;

public sealed partial class GuildBoard
{
    // Opt-in integration check against the real scene, player assemblies and board controls.
    void Start()
    {
        if (trialSeed.HasValue)
        {
            bool started=NewCampaign();
            if (SmokeTest)
            {
                bool ok=started && LoadCampaign() && Game.Copper==Game.Rules["cash"] &&
                    Game.Rules.Encode()==BalanceRules.Decode(System.IO.File.ReadAllText(RulesPath)).Encode();
                Debug.Log((ok ? "PASS" : "FAIL")+" isolated balance trial "+Game.Copper);
                Application.Quit(ok ? 0 : 1);
                return;
            }
            if (started) ResumeGame();
            return;
        }
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-guildSmoke") >= 0)
            StartCoroutine(Array.IndexOf(Environment.GetCommandLineArgs(), "-guildWeekly") >= 0
                ? CheckWeeklyOrders() : Array.IndexOf(Environment.GetCommandLineArgs(), "-guildAway") >= 0
                ? CheckAwayAtDawn() : Array.IndexOf(Environment.GetCommandLineArgs(), "-guildCast") >= 0
                ? CheckCast() : Array.IndexOf(Environment.GetCommandLineArgs(), "-guildRanger") >= 0
                ? CheckRanger() : Array.IndexOf(Environment.GetCommandLineArgs(), "-guildMusic") >= 0
                ? CheckMusic() : CheckRecruitment());
    }

    IEnumerator CheckWeeklyOrders()
    {
        yield return null;
        var game = GuildWeek.NewCampaign(1);
        var id = game.Heroes[2].Id;
        for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot++)
        {
            game.Assign(id, slot, Activity.Idle);
            game.SetFallback(id, slot, Activity.Idle);
        }
        game.Assign(id, 0, Activity.Lockpicking);
        game.Assign(id, 12, Activity.Timber);
        game.SetFallback(id, 12, Activity.Shields);
        SetCampaign(game);
        ShowCourtyard(false);
        var original = game.Save();
        bool Unchanged() => System.Linq.Enumerable.SequenceEqual(original, game.Save());

        BeginOrder(2, 0, wholeWeek: true);
        ForecastOrders();
        bool ok = allDays && !OrderDraftPending && !SealOrder() && projected[12].Request == Activity.Timber;
        DraftOrder(Activity.Lockpicking); // Same as Monday, different on the other days.
        ForecastOrders();
        for (int day = 0; day < 7; day++) ok &= projected[day * 4].Request == Activity.Lockpicking;
        ok &= OrderDraftPending && Unchanged();
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "-guildScreens") >= 0)
        {
            yield return new WaitForSecondsRealtime(2);
            ScreenCapture.CaptureScreenshot("WeeklyOrders.png");
            yield return null;
        }
        ok &= SealOrder() && !allDays;
        var saved = GuildWeek.Load(game.Save());
        var before = GuildWeek.Load(original);
        foreach (var hero in game.Heroes)
        for (int slot = 0; slot < GuildWeek.BlocksPerWeek; slot++)
        {
            bool target = hero.Id == id && slot % 4 == 0;
            ok &= saved.Plan(hero.Id, slot) == (target ? Activity.Lockpicking : before.Plan(hero.Id, slot));
            ok &= saved.Fallback(hero.Id, slot) == (target ? Activity.Idle : before.Fallback(hero.Id, slot));
        }
        ok &= UndoOrder() && Unchanged() && !UndoOrder();
        Debug.Log((ok ? "PASS" : "FAIL") + " weekly training, preview, isolation, save and undo");

        BeginOrder(2, 2, Activity.Clinic, true);
        ok &= OrderConflict == 12 && !SealOrder() && Unchanged();
        CancelOrder();
        ok &= !allDays && Unchanged();
        BeginOrder(2, 8, Activity.Clinic, true);
        DraftFallback(Activity.Lockpicking);
        ok &= SealOrder();
        for (int day = 0; day < 7; day++)
            ok &= game.Plan(id, day * 4) == Activity.Clinic && game.Fallback(id, day * 4) == Activity.Lockpicking;
        ok &= UndoOrder() && Unchanged();

        BeginOrder(2, 6, Activity.Shields, true);
        BeginOrder(2, 6);
        ok &= !allDays && !OrderDraftPending;
        DraftOrder(Activity.Shields);
        ok &= SealOrder() && game.Plan(id, 6) == Activity.Shields && game.Plan(id, 2) == Activity.Idle;
        ok &= UndoOrder() && Unchanged();
        BeginOrder(2, 6, Activity.Shields, true);
        PickMember(1);
        ok &= !allDays && !SealOrder() && Unchanged();
        Debug.Log(ok ? "PASS weekly orders" : "FAIL weekly orders");
        Application.Quit(ok ? 0 : 1);
    }

    IEnumerator CheckAwayAtDawn()
    {
        var game=GuildWeek.NewCampaign(1);
        SetCampaign(game);
        var ids=new string[4];
        for (int i=0;i<ids.Length;i++) ids[i]=game.Party[i];
        if (!game.Dispatch(ids,new Priority[4],Stance.Balanced,Retreat.LastStanding))
        {
            Debug.LogError("FAIL dawn expedition dispatch"); Application.Quit(1); yield break;
        }
        StartCamp();
        world.Tick(game,0,0,0);
        bool homeBefore=world.Visible(0);
        NextBlock();
        bool valid=homeBefore && game.OnQuest && leaf==Leaf.Morning;
        for (int i=0;i<ids.Length;i++) valid &= !world.Visible(i);
        valid &= world.Visible(4);
        ResumeGame();
        yield return null;
        for (int i=0;i<ids.Length;i++) valid &= !world.Visible(i);
        while (game.OnQuest) game.Step();
        world.Tick(game,0,0,0);
        for (int i=0;i<ids.Length;i++) valid &= world.Visible(i);
        Debug.Log(valid ? "PASS dawn expedition visibility" : "FAIL dawn expedition visibility");
        Application.Quit(valid ? 0 : 1);
    }

    IEnumerator CheckRecruitment()
    {
        // Batch players do not present frames or signal splash completion.
        bool capture = !Application.isBatchMode && Array.IndexOf(Environment.GetCommandLineArgs(), "-guildScreens") >= 0;
        if (capture)
        {
            float deadline = Time.realtimeSinceStartup + 10;
            while (!UnityEngine.Rendering.SplashScreen.isFinished && Time.realtimeSinceStartup < deadline)
                yield return null;
            yield return new WaitForSecondsRealtime(0.5f);
            ScreenCapture.CaptureScreenshot("Courtyard.png");
            yield return null;
        }
        yield return null;
        var camera = Camera.main;
        bool CanPick(int index)
        {
            var target = world.Position(index) + Vector3.up;
            return world.Pick(camera.ScreenPointToRay(camera.WorldToScreenPoint(target))) == index;
        }
        if (!InCourtyard || !camera.orthographic)
        {
            Debug.LogError("FAIL courtyard camera or selection");
            Application.Quit(1);
            yield break;
        }
        for (int index = 0; index < Game.Heroes.Count + Game.Recruiters; index++)
            if (!CanPick(index))
            {
                Debug.LogError($"FAIL opening selection {index}");
                Application.Quit(1);
                yield break;
            }
        if (capture)
        {
            credits = true;
            ScreenCapture.CaptureScreenshot("Credits.png");
            yield return null;
            credits = false;
        }
        if (capture && Array.IndexOf(Environment.GetCommandLineArgs(), "-guildFilm") >= 0)
            yield return Film();

        if (capture && Array.IndexOf(Environment.GetCommandLineArgs(), "-guildQuest")>=0)
            yield return CheckExpedition(Array.IndexOf(Environment.GetCommandLineArgs(), "-guildQuestFilm")>=0);

        if (capture && Array.IndexOf(Environment.GetCommandLineArgs(), "-guildDev")>=0)
            yield return CheckDevTools();

        if (capture && Array.IndexOf(Environment.GetCommandLineArgs(), "-guildCharacters")>=0)
            yield return CheckCharacters();

        ShowCourtyard(false);
        if (capture)
        {
            if (Array.IndexOf(Environment.GetCommandLineArgs(), "-guildFolio")>=0) yield return FilmBook();
            yield return CheckBookMotion(Array.IndexOf(Environment.GetCommandLineArgs(), "-guildTurns")>=0);
            // Capture the remaining static spreads using the accessible instant navigation mode.
            currentOptions.reduceMotion=true;
        }
        if (chapter!=Chapter.Roster) { Debug.LogError("FAIL default roster"); Application.Quit(1); yield break; }
        if (capture) ScreenCapture.CaptureScreenshot("Roster.png");
        yield return null;
        Go(Chapter.Heroes);
        for (int i=0;i<Game.Heroes.Count;i++)
        {
            PickMember(i);
            showDrill=false;
            yield return null;
            if (capture) ScreenCapture.CaptureScreenshot($"Hero{i}.png");
            yield return null;
            showDrill=true;
            yield return null;
            Vector3 firstHand=PortraitHand;
            float displacement=0, sampleUntil=Time.realtimeSinceStartup+.32f;
            do
            {
                yield return null;
                displacement=Mathf.Max(displacement,Vector3.Distance(firstHand,PortraitHand));
            } while (Time.realtimeSinceStartup<sampleUntil);
            if (firstHand==Vector3.zero || displacement<.001f ||
                Game.Block!=0 || Game.ElapsedMs!=0 || Game.Ledger.Count!=0 || !CanPick(i))
            {
                Debug.LogError($"FAIL portrait {i} {firstHand} {PortraitHand}");
                Application.Quit(1);
                yield break;
            }
            if (capture) ScreenCapture.CaptureScreenshot($"Drill{i}.png");
            yield return null;
        }
        PickMember(2);
        foreach (var subject in Prototype.Trainings)
        {
            BrowseSubject(subject);
            yield return null;
            if (portrait==null || portrait.Pose!=subject || portrait.Id!=Game.Heroes[selected].Id)
            {
                Debug.LogError($"FAIL subject preview {subject}");
                Application.Quit(1);
                yield break;
            }
            if (capture) ScreenCapture.CaptureScreenshot($"Practice{subject}.png");
            yield return null;
        }
        BeginOrder(2,2,Activity.Lockpicking);
        ChangeSpeed(5);
        yield return null;
        OpenMarket(Activity.Lockpicking);
        yield return null;
        Go(marketReturn);
        if (!OrderDraftPending || !Editing || Game.Speed!=5 || Game.ElapsedMs!=0 || selected!=2 ||
            bookSlot!=2 || draftTask!=Activity.Lockpicking || marketSubject!=Activity.Lockpicking)
        {
            Debug.LogError("FAIL market detour or clock hold");
            Application.Quit(1);
            yield break;
        }
        ChangeSpeed(0);
        CancelOrder();
        OpenAtlas(Activity.Freight);
        if (capture) ScreenCapture.CaptureScreenshot("Riverside.png");
        yield return null;
        if (capture)
        {
            OpenAtlas(Activity.Clinic);
            ScreenCapture.CaptureScreenshot("Green.png");
            yield return null;
        }
        PickMember(0);
        bookSlot=0;
        BrowseSubject(Activity.Clinic);
        if (capture) ScreenCapture.CaptureScreenshot("Work.png");
        yield return null;
        BeginOrder(0,0,Activity.Clinic);
        DraftFallback(Activity.Shields);
        ForecastOrders();
        if (projected[0].Actual!=Activity.Shields || projected[0].TakenBy!="Iva" ||
            projected[1].Efficiency!=75 || Game.Plan(Prototype.FighterId,0)!=Activity.Timber ||
            Game.Fallback(Prototype.FighterId,0)!=Activity.Idle)
        {
            Debug.LogError("FAIL fallback forecast or early write");
            Application.Quit(1);
            yield break;
        }
        if (capture) ScreenCapture.CaptureScreenshot("Fallback.png");
        yield return null;
        CancelOrder();
        if (CurrentOrderMark!=OrderMark.Cancelled || OrderDraftPending || draftTask!=Activity.Timber || draftFallback!=Activity.Idle)
        {
            Debug.LogError("FAIL cancel order");
            Application.Quit(1);
            yield break;
        }
        if (capture) ScreenCapture.CaptureScreenshot("Cancelled.png");
        yield return null;
        BeginOrder(0,0,Activity.Clinic);
        DraftFallback(Activity.Shields);
        if (!SealOrder() || CurrentOrderMark!=OrderMark.Sealed || !UndoOrder() || CurrentOrderMark!=OrderMark.Undone || Game.Plan(Prototype.FighterId,0)!=Activity.Timber ||
            Game.Fallback(Prototype.FighterId,0)!=Activity.Idle)
        {
            Debug.LogError("FAIL seal and undo");
            Application.Quit(1);
            yield break;
        }
        BeginOrder(0,0,Activity.Clinic);
        DraftFallback(Activity.Shields);
        SealOrder();
        Go(Chapter.Roster);
        if (capture) ScreenCapture.CaptureScreenshot("SealedFallback.png");
        yield return null;
        Go(Chapter.Orders);
        if (capture) ScreenCapture.CaptureScreenshot("Orders.png");
        yield return null;
        Go(Chapter.Roster);
        Debug.Log("PASS guild book, portrait poses, shop detour, forecast, cancel, seal and undo");
        NextBlock();
        NextBlock();
        if (Game.Heroes[0].Fatigue.Body!=10) { Debug.LogError("FAIL fallback load"); Application.Quit(1); yield break; }
        if (capture)
        {
            ScreenCapture.CaptureScreenshot("Strain.png");
            yield return null;
        }
        BeginOrder(selected,2,Activity.Shields);
        SealOrder();
        PickMember(1);
        BeginOrder(selected,2,Activity.Restoration);
        SealOrder();
        BeginOrder(selected,3,Activity.Warding);
        SealOrder();
        PickMember(0);
        TurnTo(Leaf.Camp);
        if (capture) ScreenCapture.CaptureScreenshot("EndDay.png");
        yield return null;
        StartCamp();
        ChangeSpeed(0);
        for(int i=0;i<96;i++) world.Tick(Game,0,.04f,.04f);
        if (!Game.Heroes[0].Fatigue.NeedsRest || !Game.Heroes[1].Fatigue.NeedsRest ||
            world.Walking(0) || world.Walking(1))
        {
            Debug.LogError("FAIL exhausted camp arrivals");
            Application.Quit(1);
            yield break;
        }
        focus=new Vector3(-3,1,1.25f);
        viewSize=3.9f;
        yield return null;
        var wrist=world.Joint(0,"milos_HandL");
        var brow=world.Joint(1,"iva_HandL");
        bool breathing=false,thinking=false;
        for(int i=0;i<50;i++)
        {
            world.Tick(Game,0,.08f,.08f);
            breathing |= Vector3.Distance(wrist,world.Joint(0,"milos_HandL"))>.04f;
            thinking |= Vector3.Distance(brow,world.Joint(1,"iva_HandL"))>.16f;
        }
        if (capture) ScreenCapture.CaptureScreenshot("Camp.png");
        yield return null;
        if (!breathing || !thinking || Game.Block!=3 || !Game.Camping)
        {
            Debug.LogError($"FAIL camp pose {breathing}/{thinking}");
            Application.Quit(1);
            yield break;
        }
        ChangeSpeed(10);
        float untilDawn=Time.realtimeSinceStartup+8;
        while (Game.Speed!=0 && Time.realtimeSinceStartup<untilDawn) yield return null;
        if (capture) ScreenCapture.CaptureScreenshot("Dawn.png");
        yield return null;
        if (Game.Block!=4 || Game.Bills.Count!=1 || Game.Heroes[0].Fatigue.Body!=0 || leaf!=Leaf.Morning)
        {
            Debug.LogError("FAIL dawn");
            Application.Quit(1);
            yield break;
        }
        Debug.Log("PASS fallback, camp poses, day close and morning report");
        ResumeGame();
        SetCampaign(new GuildWeek());
        ShowCourtyard(false);
        ChangeSpeed(1);
        Game.Advance(100);
        BeginOrder(0,0,Activity.Shields);
        ForecastOrders();
        if (OrderDate(0)!=28 || !SealOrder() || Game.Current(Prototype.FighterId)!=Activity.Timber)
        {
            Debug.LogError("FAIL locked current shift");
            Application.Quit(1);
            yield break;
        }
        BeginOrder(0,1,Activity.Timber);
        ForecastOrders();
        if (SealOrder() || CurrentOrderMark!=OrderMark.Conflict || OrderConflict!=0) { Debug.LogError("FAIL paid shift limit"); Application.Quit(1); yield break; }
        if (capture) ScreenCapture.CaptureScreenshot("Conflict.png");
        yield return null;
        CancelOrder();
        Go(Chapter.Roster);
        if (Game.Speed!=1 || Editing) { Debug.LogError("FAIL resume"); Application.Quit(1); yield break; }
        SetCampaign(new GuildWeek());
        if (!EveryAssignment())
        {
            Application.Quit(1);
            yield break;
        }
        world.Tick(Game,0,0,0);

        // Sample the actual presentation clock separately from settlement.
        Vector3 startPoint = world.Position(0);
        int morningBalance = Prototype.StartingCopper;
        foreach (var h in Game.Heroes) morningBalance += Prototype.Routine(h.Role).Pay;
        bool Performing(bool training)
        {
            var hands = new Vector3[Game.Heroes.Count];
            var moved = new bool[hands.Length];
            for (int i=0;i<hands.Length;i++)
            {
                var h = Game.Heroes[i];
                var routine = Prototype.Routine(h.Role);
                if (Game.Current(h.Id)!=(training ? routine.Training : routine.Work) ||
                    world.Walking(i) || !CanPick(i)) { Debug.LogError("FAIL station "+h.Name); return false; }
                hands[i] = world.Joint(i,h.Id+"_HandL");
            }
            for (int sample=0;sample<24;sample++)
            {
                world.Tick(Game,0,.04f,.12f);
                for (int i=0;i<hands.Length;i++)
                    moved[i] |= Vector3.Distance(hands[i],world.Joint(i,Game.Heroes[i].Id+"_HandL"))>.035f;
            }
            for (int i=0;i<hands.Length;i++)
                if (!moved[i]) { Debug.LogError("FAIL stationary hand "+Game.Heroes[i].Name); return false; }
            return true;
        }
        if (!Performing(false)) { Application.Quit(1); yield break; }
        Restart();
        world.Tick(Game,0,0,0);
        Vector3 Joint(string name) => world.Joint(0,name);
        Vector3 axe = Joint("milos_ChopAxe");
        world.Tick(Game,0,.82f,.82f);
        if (Vector3.Distance(axe,Joint("milos_ChopAxe")) < .15f || Game.Copper != Prototype.StartingCopper)
        {
            Debug.LogError("FAIL woodcutting motion");
            Application.Quit(1);
            yield break;
        }
        NextBlock();
        ChangeSpeed(0);
        bool Travel(int steps)
        {
            for (int tick=0;tick<steps;tick++)
            {
                world.Tick(Game,0,.025f,.075f);
                for (int i=1;i<Game.Heroes.Count;i++)
                    for (int j=0;j<i;j++)
                        if (Vector3.Distance(world.Position(i),world.Position(j))<.82f)
                        {
                            Debug.LogError($"FAIL crowded opening route {i}/{j}");
                            return false;
                        }
            }
            return true;
        }
        if (!Travel(46)) { Application.Quit(1); yield break; }
        Vector3 midway = world.Position(0);
        Vector3 boot = Joint("milos_FootL");
        world.Tick(Game,0,0,1);
        if (!world.Walking(0) || !CanPick(0) || Vector3.Distance(startPoint,midway)<1 ||
            world.Position(0)!=midway || boot!=Joint("milos_FootL"))
        {
            Debug.LogError("FAIL route or pause");
            Application.Quit(1);
            yield break;
        }
        world.Tick(Game,0,.06f,.18f);
        if (Vector3.Distance(boot-midway,Joint("milos_FootL")-world.Position(0))<.05f)
        {
            Debug.LogError("FAIL stationary legs");
            Application.Quit(1);
            yield break;
        }
        if (!Travel(108)) { Application.Quit(1); yield break; }
        if (world.Walking(0) || Vector3.Distance(world.Position(0),new Vector3(5.1f,0,-1.4f))>.01f ||
            Game.Block!=1 || Game.Copper!=morningBalance || !Performing(true))
        {
            Debug.LogError("FAIL training arrival or settlement");
            Application.Quit(1);
            yield break;
        }
        Debug.Log("PASS articulated work, travel, pause and arrival");
        Debug.Log("PASS all six paid and training poses");
        Restart();
        yield return null;
        ShowCourtyard(false);
        for (int i=2;i<6;i++)
        {
            PickMember(i);
            var h=Game.Heroes[i];
            int slot=27;
            var original=Game.Plan(h.Id,slot);
            BeginOrder(selected,slot,Activity.Endurance);
            SealOrder();
            if (Game.Plan(h.Id,slot)!=Activity.Endurance)
            {
                Debug.LogError("FAIL planner "+h.Name);
                Application.Quit(1);
                yield break;
            }
            BeginOrder(selected,slot,original);
            SealOrder();
        }
        PickMember(2);
        if (capture)
        {
            ScreenCapture.CaptureScreenshot("Planner.png");
            yield return null;
            BeginOrder(selected,1,Activity.Lockpicking);
            ScreenCapture.CaptureScreenshot("Picker.png");
            yield return null;
            SealOrder();
        }
        if (!SaveCampaign() || !Game.BuyTool(Game.Heroes[selected].Id, Activity.Endurance) || !SaveCampaign() ||
            !LoadCampaign() || !Game.Heroes[2].Equipped(Activity.Endurance))
        {
            Debug.LogError("FAIL campaign persistence");
            Application.Quit(1);
            yield break;
        }
        PickMember(2);
        ShowCourtyard(false);
        OpenMarket(Activity.Endurance);
        if (capture) ScreenCapture.CaptureScreenshot("Market.png");
        yield return null;
        for (int b=0;b<5;b++) NextBlock();
        Go(Chapter.Ledger);
        if (capture) ScreenCapture.CaptureScreenshot("Treasury.png");
        yield return null;
        journal=true;
        if (capture) ScreenCapture.CaptureScreenshot("Journal.png");
        yield return null;
        ChangeSpeed(5);
        OpenPause();
        if (capture) ScreenCapture.CaptureScreenshot("Pause.png");
        yield return null;
        OpenTitle();
        if (capture) ScreenCapture.CaptureScreenshot("Title.png");
        yield return null;
        OpenSettings();
        if (capture) ScreenCapture.CaptureScreenshot("Settings.png");
        yield return null;
        draft.quality = 0;
        ApplySettings();
        if (Game.Block != 5 || Game.ElapsedMs != 0 || Game.Speed != 5 || RenderSettings.sun.shadows != LightShadows.None)
        {
            Debug.LogError("FAIL menu pause or graphics setting");
            Application.Quit(1);
            yield break;
        }
        draft.quality = 2;
        ApplySettings();
        System.IO.File.WriteAllBytes(CampaignPath, new byte[] { 0 });
        if (!LoadCampaign() || !recovered || Game.Heroes[2].Equipped(Activity.Endurance) || !SaveCampaign())
        {
            Debug.LogError("FAIL backup recovery");
            Application.Quit(1);
            yield break;
        }
        Debug.Log("PASS market, save, backup recovery, menu pause and shadow presets");
        ResumeGame();
        ShowCourtyard(false);
        Restart();
        for (int i = 0; i < 2; i++)
        {
            yield return null;
            if (capture && i == 0)
            {
                Go(Chapter.Recruit);
                ScreenCapture.CaptureScreenshot("Dispatch.png");
                yield return null;
            }
            if (Game.Heroes.Count != 6 || Game.Copper != Prototype.StartingCopper ||
                !SendScout(Prototype.RecruiterNames[i])) break;
            if (i == 0)
            {
                ChangeSpeed(10);
                float start = Time.realtimeSinceStartup;
                while (Game.Speed > 0 && Time.realtimeSinceStartup - start < 10) yield return null;
                if (Game.Speed != 0 || Game.ElapsedMs != 0 || Game.Block != Prototype.TripBlocks) break;
            }
            else for (int block = 0; block < Prototype.TripBlocks; block++)
            {
                NextBlock();
                if (block != 0) continue;
                ShowCourtyard(true);
                viewSize = 5;
                focus = new Vector3(6,1,-1);
                ChangeSpeed(0);
                world.Tick(Game,0,3,3);
                if (capture) ScreenCapture.CaptureScreenshot("Training.png");
                yield return null;
                if (!CanPick(0) || !CanPick(1))
                {
                    Debug.LogError("FAIL training selection");
                    Application.Quit(1);
                    yield break;
                }
                focus = Vector3.up;
                viewSize = DefaultSize;
                OpenRecruitment();
            }
            if (Game.Shortlist.Count != 2) break;
            if (capture && i == 0) ScreenCapture.CaptureScreenshot("Shortlist.png");
            var offer = Game.Shortlist[i];
            while (!Game.CanAfford(offer) && Game.Block < 23) NextBlock();
            int beforeHire = Game.Copper;
            var originalSlot = Game.Plan(Prototype.FighterId, Game.Block);
            yield return null;
            if (!Hire(offer.Id) || Game.Copper != beforeHire - offer.Cost) break;
            int slot = Game.Block;
            BeginOrder(selected,slot,Activity.Timber);
            SealOrder();
            BeginOrder(selected,slot+1,Activity.Shields);
            SealOrder();
            BeginOrder(selected,slot+2,Activity.Shields);
            SealOrder();
            NextBlock();
            NextBlock();
            NextBlock();
            Go(Chapter.Heroes);
            yield return null;
            if (capture) ScreenCapture.CaptureScreenshot($"Hire{i}.png");
            yield return null;
            Go(Chapter.Roster);
            if (capture) ScreenCapture.CaptureScreenshot($"JoinedRoster{i}.png");
            yield return null;
            var recruit = Game.Heroes[selected];
            ShowCourtyard(true);
            if (capture && i == 1) ScreenCapture.CaptureScreenshot("Joined.png");
            yield return null;
            if (world.Position(selected) == world.Position(0) || !CanPick(selected))
            {
                Debug.LogError($"FAIL selection of {recruit.Name} at {world.Position(selected)}");
                break;
            }
            ShowCourtyard(false);
            if (recruit.Id != offer.Id || recruit.Earned != Prototype.TimberPay || recruit.SkillFor(Activity.Shields) <= 0 ||
                Game.Plan(Prototype.FighterId, slot) != originalSlot) break;
            Debug.Log($"Player check {recruit.Name} earned {recruit.Earned}, shields {recruit.Skill}");
            FinishWeek();
            Go(Chapter.Ledger);
            journal=true;
            if (capture && i == 1) ScreenCapture.CaptureScreenshot("Comparison.png");
            yield return null;
            Restart();
            if (i == 1 && Game.Heroes.Count == 6 && Game.Scout == null && selected == 0)
            {
                Debug.Log("PASS Guild recruitment player check");
                Application.Quit(0);
                yield break;
            }
        }
        Debug.LogError("FAIL Guild recruitment player check");
        Application.Quit(1);
    }

    // Exercise every model with borrowed equipment and duplicate stations.
    // Test a separate week so the normal opening remains reproducible.
    bool EveryAssignment()
    {
        foreach (var choices in new[]{Prototype.Works,Prototype.Trainings})
        foreach (var activity in choices)
        {
            bool job=Prototype.Pay(activity)>0;
            for(int applicant=0;applicant<(job ? 6 : 1);applicant++)
            {
                var demo=new GuildWeek();
                foreach (var h in demo.Heroes)
                    for (int slot=0; slot<28; slot++) demo.Assign(h.Id,slot,Activity.Idle);
                while (job && Prototype.Openings(activity,demo.Block/4)==0) demo.EndDay();
                for(int n=0;n<6;n++)
                    if (!job || (n+6-applicant)%6 < Prototype.Openings(activity,demo.Block/4)) demo.Assign(demo.Heroes[n].Id,demo.Block,activity);
                if (demo.Current(demo.Heroes[applicant].Id)!=activity)
                {
                    Debug.LogError($"FAIL missing assignment {activity}");
                    return false;
                }
                world.Tick(demo,0,0,0);
                var start=new Vector3[demo.Heroes.Count];
                var moves=new bool[start.Length];
                for(int i=0;i<start.Length;i++)
                {
                    start[i]=world.Joint(i,demo.Heroes[i].Id+"_HandL");
                    for(int j=0;j<i;j++)
                        if(demo.Current(demo.Heroes[i].Id)==activity && demo.Current(demo.Heroes[j].Id)==activity &&
                            Vector3.Distance(world.Position(i),world.Position(j))<1.1f)
                        {
                            Debug.LogError($"FAIL {activity} shared station {i}/{j}");
                            return false;
                        }
                }
                for(int tick=0;tick<32;tick++)
                {
                    world.Tick(demo,0,.04f,.12f);
                    for(int i=0;i<start.Length;i++)
                        moves[i]|=Vector3.Distance(start[i],world.Joint(i,demo.Heroes[i].Id+"_HandL"))>.025f;
                }
                for(int i=0;i<start.Length;i++)
                    if((!job || i==applicant) && !moves[i])
                    {
                        Debug.LogError($"FAIL {activity} stationary hand {i}");
                        return false;
                    }
            }
        }
        Debug.Log("PASS 144 cross-class poses and simultaneous assignment spacing");
        return true;
    }

    static float CaptureStereo(System.IO.BinaryWriter output)
    {
        int samples=AudioRenderer.GetSampleCountForCaptureFrame()*2;
        using var audio=new Unity.Collections.NativeArray<float>(samples,Unity.Collections.Allocator.Temp);
        if (!AudioRenderer.Render(audio)) return -1;
        float peak=0;
        for (int i=0;i<samples;i++)
        {
            peak=Mathf.Max(peak,Mathf.Abs(audio[i]));
            output.Write(audio[i]);
        }
        return peak;
    }

    IEnumerator CheckExpedition(bool film)
    {
        const int fps=24;
        var end=new WaitForEndOfFrame();
        var folder=System.IO.Path.Combine(Application.dataPath,"Expeditions");
        System.IO.Directory.CreateDirectory(folder);
        Time.captureFramerate=fps;
        var original=Game;
        bool valid=world.PointsAtBoard(lens.ScreenPointToRay(lens.WorldToScreenPoint(world.NoticeTop-Vector3.up)));
        int movieFrame=0;
        System.IO.BinaryWriter mix=null;
        if (film)
        {
            recordingBook=AudioRenderer.Start();
            valid &= recordingBook;
            if (recordingBook) mix=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(folder,"mix.f32")));
            Debug.Log($"Quest audio {AudioSettings.outputSampleRate} Hz {AudioSettings.speakerMode}");
        }
        for (int variant=0;variant<3;variant++)
        {
            var mission=(Posting)variant;
            var formation=(Formation)variant;
            var game=new GuildWeek(new[]{1,8,13}[variant]);
            // Gain levels through the real trip and camp rules for the veteran preview.
            if (variant==2)
            {
                while (game.Heroes[0].Level<3)
                {
                    var ids=new string[4];
                    for (int i=0;i<4;i++) ids[i]=game.Party[i];
                    if (!game.Dispatch(ids,new Priority[4],Stance.Balanced,Retreat.LastStanding))
                        throw new InvalidOperationException("Could not dispatch practice party");
                    game.EndDay();
                    while (game.OnQuest || game.Injured(ids[0])) game.Step();
                    game.EndDay();
                }
            }
            SetCampaign(game);
            OpenQuests();
            int homeFrame=-1;
            int acted=0;
            for (int f=0;f<240*fps;f++)
            {
                if (f==2) { nextNotice=true; questPosting=mission; questFormation=formation; }
                if (f==50) OpenSkillBook(3);
                if (f==108) CloseSkillBook();
                if (f==130) showCosts=true;
                if (f==161) showCosts=false;
                if (f==183) valid &= SealQuest() && Game.Phase==TripPhase.Pending;
                if (f==220)
                {
                    AdvanceToDeparture();
                    valid &= Game.Phase==TripPhase.Outbound && Game.Mission==mission && Game.Formation==formation;
                    if (!Game.OnQuest) break;
                    WatchBattle();
                }
                if (f==396 && Game.Phase==TripPhase.Fighting && variant==0)
                {
                    valid &= clearing!=null && Game.CompletedTurns>0;
                    ExitBattle();
                    showInitiative=true;
                }
                if (f==432) showInitiative=false;
                if (f==472 && Game.OnQuest)
                {
                    var saved=GuildWeek.Load(Game.Save());
                    valid &= saved.Mission==mission && Game.CompletedTurns==saved.CompletedTurns && Game.TurnIndex==saved.TurnIndex;
                    if (!WatchingBattle) WatchBattle();
                    trackAction=true;
                }
                if (f==659) trackAction=false;
                if (f==689 && variant!=0 && Game.OnQuest) ChangeSpeed(10);
                if (!film && f==800 && Game.OnQuest) ChangeSpeed(10);
                yield return end;
                if (f>=220 && Game.Phase==TripPhase.Home && homeFrame<0)
                {
                    homeFrame=f;
                    valid &= !WatchingBattle && chapter==Chapter.Quests && Game.Encounter.IsHex &&
                        Game.Injured(Game.Party[0])!=Game.Encounter.Victory;
                    Debug.Log($"Quest {mission}, formation {Game.Formation}, level {Game.Heroes[0].Level}, turns {Game.CompletedTurns}, copper {Game.QuestIncome}, misses {Game.MissedShifts}");
                }
                bool moment=Game.Phase==TripPhase.Fighting && Game.CompletedTurns>acted;
                if (moment) acted=Game.CompletedTurns;
                bool record=film && (variant==0 || f>=15 && f<103 || f>=285 && f<680);
                bool sample=f==28 || f==88 || f==152 || f==200 || f==299 || f==415 || f==460 ||
                    Game.Phase==TripPhase.Fighting && Game.TurnIndex<8 && Game.TurnProgress>=.19f && Game.TurnProgress<.217f ||
                    moment && acted<=12 || homeFrame>=0 && f==homeFrame+30;
                if (record || sample)
                {
                    var shot=ScreenCapture.CaptureScreenshotAsTexture();
                    var bytes=shot.EncodeToJPG(95);
                    if (sample) System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,$"v{variant}_{f:D4}.jpg"),bytes);
                    if (record) System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,$"film{movieFrame++:D4}.jpg"),bytes);
                    Destroy(shot);
                }
                if (mix!=null)
                {
                    if (record)
                    {
                        float peak=CaptureStereo(mix);
                        valid &= peak>=0 && peak<1;
                    }
                    else
                    {
                        using var scratch=new Unity.Collections.NativeArray<float>(
                            AudioRenderer.GetSampleCountForCaptureFrame()*2,Unity.Collections.Allocator.Temp);
                        valid &= AudioRenderer.Render(scratch);
                    }
                }
                if (homeFrame>=0 && f==homeFrame+60) break;
            }
            valid &= homeFrame>=220 && acted>0 && Game.Mission==mission && Game.Formation==formation;
            trackAction=false;
        }
        if (mix!=null)
        {
            mix.Dispose();
            HushBook();
            recordingBook=false;
            AudioRenderer.Stop();
        }
        Time.captureFramerate=0;
        SetCampaign(original);
        if (!valid) { Debug.LogError("FAIL guild expedition"); Application.Quit(1); yield break; }
        Debug.Log($"PASS three postings, formation, abilities, combat, journal and return. Frames {movieFrame}");
        yield return null;
    }

    IEnumerator CheckBookMotion(bool film)
    {
        const int fps=30;
        Time.captureFramerate=fps;
        var end=new WaitForEndOfFrame();
        var folder=System.IO.Path.Combine(Application.dataPath,"Turning");
        System.IO.Directory.CreateDirectory(folder);
        bool passed=true;
        void Check(bool result, string action)
        {
            if (result) return;
            Debug.LogError($"FAIL {action} in {chapter}, turn={turning}, age={BookTime-turnStarted}, mark={CurrentOrderMark}");
            passed=false;
        }
        foreach (var clip in bookClips)
            Check(clip && clip.loadState==AudioDataLoadState.Loaded && clip.channels==1 && clip.samples>0,"audio resource");
        bool renderAudio=Array.IndexOf(Environment.GetCommandLineArgs(),"-guildAudio")>=0;
        recordingBook=renderAudio && AudioRenderer.Start();
        System.IO.BinaryWriter soundtrack=null;
        float peak=0;
        int cues=0, lastSound=-10;
        if (renderAudio)
        {
            Check(recordingBook,"offline audio capture");
            soundtrack=new System.IO.BinaryWriter(System.IO.File.Create(System.IO.Path.Combine(folder,"mix.f32")));
            Debug.Log($"Book mix {AudioSettings.outputSampleRate} Hz {AudioSettings.speakerMode}");
        }
        int originalCoins=Game.Copper;
        string hero=Game.Heroes[2].Id;
        var originalTask=Game.Plan(hero,2);
        for (int frame=0;frame<15*fps;frame++)
        {
            switch (frame)
            {
                case 30: PickMember(2); Go(Chapter.Heroes); break;
                case 63: showDrill=true; break;
                case 96: BrowseSubject(Activity.Lockpicking); break;
                case 152: BeginOrder(2,2); break;
                case 180: SelectPane(OrderPane.Training); break;
                case 198: DraftOrder(Activity.Lockpicking); break;
                case 232:
                    Check(CurrentOrderMark==OrderMark.Draft && Game.Plan(hero,2)==originalTask,"draft");
                    Check(SealOrder() && CurrentOrderMark==OrderMark.Sealed,"seal");
                    break;
                case 278: Go(Chapter.Roster); break;
                case 320:
                    Check(CurrentOrderMark==OrderMark.Sealed && Game.Plan(hero,2)==Activity.Lockpicking,"receipt");
                    break;
                case 338: OpenAtlas(Activity.RepairLocks); break;
                case 390: BeginOrder(2,2); break;
                case 414: Check(UndoOrder() && CurrentOrderMark==OrderMark.Undone,"undo"); break;
                case 433: ShowCourtyard(true); break;
            }
            yield return end;
            if (recordingBook)
            {
                float framePeak=CaptureStereo(soundtrack);
                Check(framePeak>=0,"audio frame");
                peak=Mathf.Max(peak,framePeak);
                if (framePeak>.005f)
                {
                    if (frame-lastSound>3) cues++;
                    lastSound=frame;
                }
            }
            if (frame==37 || frame==104)
                Check(turning && forward==(frame==104) && leafMesh && leafMesh.vertexCount>0,"turn "+frame);
            if (frame==60 || frame==128) Check(!turning,"settled "+frame);
            if (!film && !(frame>=28 && frame<=50 || frame>=96 && frame<=116 ||
                frame==178 || frame==203 || frame==223 || frame==238 || frame==252 || frame==315 || frame==431)) continue;
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(folder,$"turn{frame:D4}.jpg"),shot.EncodeToJPG(97));
            Destroy(shot);
        }
        if (recordingBook)
        {
            HushBook();
            // Open, six turns, tab, draft, stamp, strike and close. The receipt is silent.
            Check(cues==12,"book cue count "+cues);
            int attenuation=currentOptions.bookAttenuation;
            currentOptions.bookAttenuation=100;
            TouchBookmark();
            Check(!tapVoice.isPlaying,"muted bookmark");
            currentOptions.bookAttenuation=attenuation;
            recordingBook=false;
            AudioRenderer.Stop();
            Check(peak>.02f && peak<1,"book mix level");
            Debug.Log($"Book audio peak {peak}, cues {cues}");
        }
        soundtrack?.Dispose();
        Time.captureFramerate=0;
        ShowCourtyard(false);
        yield return null;
        Go(Chapter.Work);
        yield return null;
        Go(Chapter.Ledger);
        yield return null;
        Check(turning && forward && chapter==Chapter.Ledger,"rapid tabs");
        var click = new Event { type=EventType.MouseDown, mousePosition=new Vector2(550,67) };
        var paper = new Rect(34,99,1052,506);
        Check(!CatchTurningPage(paper,click) && turning,"bookmark access");
        click.mousePosition=new Vector2(903,560);
        Check(CatchTurningPage(paper,click) && !turning && !CatchTurningPage(paper,click),"page click interception");
        currentOptions.reduceMotion=true;
        Go(Chapter.Map);
        yield return null;
        Check(!turning && !incoming && Game.Plan(hero,2)==originalTask &&
            Game.Block==0 && Game.ElapsedMs==0 && Game.Copper==originalCoins && Game.Ledger.Count==0,"instant navigation");
        PickMember(0);
        ShowCourtyard(false);
        if (!passed)
        {
            Application.Quit(1);
            yield break;
        }
        Debug.Log("PASS bidirectional page turns, rapid tabs, draft, seal, roster receipt, undo and reduced motion");
    }

    // Optional uncut folio walkthrough from the same cameras and controls as play.
    IEnumerator FilmBook()
    {
        const int fps=24;
        Time.captureFramerate=fps;
        var end=new WaitForEndOfFrame();
        var directory=System.IO.Path.Combine(Application.dataPath,"BookTour");
        System.IO.Directory.CreateDirectory(directory);
        for (int frame=0;frame<fps*24;frame++)
        {
            if (frame==2*fps) Go(Chapter.Heroes);
            if (frame>=2*fps && frame<20*fps)
            {
                int tick=frame-2*fps;
                PickMember(tick/(fps*3));
                showDrill=tick%(fps*3)>=fps;
            }
            if (frame==20*fps) OpenAtlas(Activity.Freight);
            if (frame==22*fps)
            {
                BeginOrder(0,0,Activity.Clinic);
                DraftFallback(Activity.Shields);
            }
            yield return end;
            var shot=ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory,$"frame{frame:D4}.jpg"),shot.EncodeToJPG(95));
            Destroy(shot);
        }
        Time.captureFramerate=0;
        ShowCourtyard(false);
        yield return null;
    }

    IEnumerator Film()
    {
        const int fps = 24;
        Time.captureFramerate = fps;
        var end = new WaitForEndOfFrame();
        var directory = System.IO.Path.Combine(Application.dataPath,"Walkthrough");
        System.IO.Directory.CreateDirectory(directory);
        var original=Game;
        Game=new GuildWeek();
        // Show six non-specialists on the new jobs and practice subjects.
        for(int i=0;i<6;i++)
        {
            string id=Game.Heroes[i].Id;
            Game.Assign(id,0,Prototype.Works[6+(i+1)%6]);
            Game.Assign(id,1,Prototype.Trainings[6+(i+1)%6]);
        }
        Watch();
        following = true;
        viewSize = 2.86f;
        PickMember(5);
        for (int frame=0;frame<fps*24;frame++)
        {
            if (frame==fps*2) PickMember(4);
            if (frame==fps*4) PickMember(0);
            if (frame==fps*6) PickMember(3);
            if (frame==fps*8) PickMember(1);
            if (frame==fps*10) PickMember(2);
            if (frame==fps*12) { following=false; focus=Vector3.up; viewSize=8.6f; }
            if (frame==fps*14) { following=true; viewSize=2.86f; PickMember(5); }
            if (frame==fps*16) PickMember(2);
            if (frame==fps*18) PickMember(1);
            if (frame==fps*19+12) PickMember(4);
            if (frame==fps*21) PickMember(0);
            if (frame==fps*22+12) PickMember(3);
            yield return end;
            var shot = ScreenCapture.CaptureScreenshotAsTexture();
            System.IO.File.WriteAllBytes(System.IO.Path.Combine(directory,$"frame{frame:D4}.jpg"), shot.EncodeToJPG(95));
            Destroy(shot);
        }
        Game=original;
        Time.captureFramerate = 0;
        viewSize = DefaultSize;
        following = false;
        focus = Vector3.up;
        Restart();
        yield return null;
        yield return null;
    }
}
#endif
