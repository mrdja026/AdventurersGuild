using Guild.Simulation;
using UnityEngine;
using UnityEngine.Rendering;
using static UnityEngine.Mathf;

public sealed partial class GuildBoard
{
    CourtyardWorld.Portrait portrait;
    Texture2D compass, die, escutcheon;
    bool showDrill;
    Vector3 PortraitHand => portrait?.Hand ?? Vector3.zero;

    void TickPortrait()
    {
        if (InCourtyard || chapter != Chapter.Heroes) showDrill = false;
        bool training = chapter == Chapter.Training && !choosingBlock;
        if (MenuVisible || InCourtyard || (chapter != Chapter.Heroes && !training) ||
            chapter==Chapter.Heroes && ReadingJourney)
        {
            portrait?.Hide();
            return;
        }
        if (!lens) lens = Camera.main;
        if (!lens) return;
        if (portrait == null)
        {
            compass = EngraveCompass();
            die = GuildEngraving.TwentySidedDie();
            escutcheon = GuildEngraving.AbilityFrame();
            portrait = new CourtyardWorld.Portrait(world, lens);
        }
        var hero = Game.Heroes[selected];
        var pose = training || showDrill ? Prototype.Routine(hero.Role).Training : Activity.Idle;
        if (training && Prototype.IsTraining(trainingSubject)) pose = trainingSubject;
        portrait.Show(hero.Id, pose);
    }

    void ReleasePortrait()
    {
        portrait?.Release();
        if (compass) Destroy(compass);
        if (die) Destroy(die);
        if (escutcheon) Destroy(escutcheon);
        if (riverPlate) Destroy(riverPlate);
    }

    void DrawPortrait(Rect frame, Hero hero, Activity pose)
    {
        if (Event.current.type != EventType.Repaint || !compass) return;
        GUI.DrawTexture(frame, compass);
        if (portrait.Id != hero.Id || portrait.Pose != pose) return;
        var shadow = frame;
        shadow.position += new Vector2(.016f * frame.width, .019f * frame.height);
        GUI.DrawTexture(shadow, portrait.Image, ScaleMode.StretchToFill,
            true, 0, new Color(.18f, .08f, .02f, .16f), 0, 0);
        GUI.DrawTexture(frame, portrait.Image);
    }

    void HeroSpread()
    {
        var hero = Game.Heroes[selected];
        if (ReadingJourney)
        {
            JourneySpread(hero);
            return;
        }
        bool inParty = false;
        foreach (string id in Game.Party) if (id == hero.Id) inParty = true;
        string rank = inParty ? "Active party" : "Reserve";
        var drill = Prototype.Routine(hero.Role).Training;
        Rule(78, 154, 103);
        ScriptTitle(181, 131, 227, 44, hero.Name, 36);
        Rule(408, 154, 103);
        string subtitle = $"Lv {hero.Level}   {hero.Role}    ·    {rank}" + (showDrill ? $"    ·    {Prototype.Label(drill)} preview" : "");
        Text(68, 174, 453, 24, subtitle, 17, Sepia, true, TextAnchor.MiddleCenter);
        HeroNames();
        if (lifePage != LifePage.Scores)
        {
            LifeSpread(hero);
            return;
        }
        DrawPortrait(new Rect(158, 196, 272, 272), hero, showDrill ? drill : Activity.Idle);
        if (BookButton(new Rect(411, 393, 110, 34), "Chronicle", true)) OpenLife(LifePage.Chronicle);
        if (BookButton(new Rect(411, 352, 110, 34), HasChoice(hero) ? "New perk" : "Perks", HasChoice(hero)))
            OpenLife(LifePage.Perks);
        if (BookButton(new Rect(68, 352, 110, 34), "Mentor")) OpenLife(LifePage.Mentors);
        if (BookButton(new Rect(68, 393, 110, 34), "Abilities", true)) OpenSkillBook(selected);
        if (BookButton(new Rect(68, 434, 110, 32), "Follow")) FollowMember();
        if (BookButton(new Rect(411, 434, 110, 32), showDrill ? "Stand" : "Show drill")) showDrill = !showDrill;
        if (BookButton(new Rect(68, 473, 267, 34), "Development Journey", true)) OpenLife(LifePage.Journey);
        if (BookButton(new Rect(343, 473, 178, 34), "Level tree")) OpenLife(LifePage.Levels);

        int body = hero.Fatigue.Body, mind = hero.Fatigue.Mind;
        Text(68, 513, 214, 26, $"Body   {body}   {Fatigue.Condition(body)}", 16,
            body >= Prototype.Tired ? Oxblood : Fern, false, TextAnchor.MiddleRight);
        Diamond(294, 526, 6, PageTrim);
        Text(307, 513, 214, 26, $"Mind   {mind}   {Fatigue.Condition(mind)}", 16,
            mind >= Prototype.Tired ? Oxblood : Fern);

        string remaining=hero.RemainingIncreases==1 ? "1 ABILITY INCREASE LEFT" :
            hero.RemainingIncreases+" ABILITY INCREASES LEFT";
        BookHeading(599, remaining+"   /   ACROSS ALL SCORES", "Ability scores");
        if (die && Event.current.type == EventType.Repaint)
            GUI.DrawTexture(new Rect(969, 131, 52, 52), die);
        for (int i=0;i<6;i++)
        {
            var ability=(Ability)i;
            var stat=hero[ability];
            int x=600+153*(i%3), y=196+114*(i/3);
            if (Event.current.type==EventType.Repaint && escutcheon)
                GUI.DrawTexture(new Rect(x,y,144,109),escutcheon);
            OrderLabel(new Rect(x+4,y+5,136,23),ability.ToString(),Ink,true);
            ScriptTitle(x+19,y+30,51,41,stat.Score.ToString(),29);
            Text(x+76,y+32,51,32,stat.Modifier.ToString("+0;-0;+0"),18,Paper,true,TextAnchor.MiddleCenter);
            int limit=hero.TrainingCap(ability);
            bool full=stat.Score>=limit;
            float fraction=full ? 1 : (float)stat.Progress/stat.Threshold;
            Fill(new Rect(x+21,y+78,102,4),Sage);
            if (fraction>0) Fill(new Rect(x+21,y+78,102*fraction,4),Malachite);
            MenuLabel(x+4,y+83,136,20,full ? "At training limit" : $"{stat.Progress}/{stat.Threshold}  ·  limit {limit}",
                13,full ? Oxblood : Sepia);
        }
        Text(599, 425, 453, 25, "CLASS SPECIALTIES", 13, Sepia, true);
        Text(753, 425, 299, 25, "Interest   ·   "+Prototype.Label(hero.Interest), 14, Malachite, true, TextAnchor.MiddleRight);
        int column = 0;
        foreach (var subject in Prototype.Trainings)
        {
            if (Prototype.Specialist(subject) != hero.Role) continue;
            string label = $"{Prototype.Label(subject)}   ·   {hero.SkillFor(subject)} skill";
            if (BookButton(new Rect(599 + 231 * column++, 451, 222, 36), label)) BrowseSubject(subject);
        }
        int slot = Game.Block % GuildWeek.BlocksPerWeek;
        var shift = Game.CurrentShift(hero.Id);
        string sponsor = shift.Pay > 0 ? $"    ·    {Prototype.Sponsor(shift.Actual)}" : "";
        Fill(new Rect(599, 497, 3, 42), Oxblood);
        Text(612, 494, 250, 22, $"Now    ·    {Days[slot / 4]} {Times[slot % 4]}", 15, Fern);
        Text(862, 494, 190, 22, $"{Coins.Format(hero.Earned)} gross", 15, Fern, false, TextAnchor.MiddleRight);
        Text(612, 515, 440, 26, Outcome(shift, slot) + sponsor, 17, Ink, true);
        if (BookButton(new Rect(599, 548, 222, 39), "Open weekly plan", true)) Go(Chapter.Week);
        bool practice = Prototype.IsTraining(shift.Actual);
        string destination = practice ? "Find toolmaker" : shift.Pay > 0 ? "Find workplace" : "Guildhall map";
        if (BookButton(new Rect(830, 548, 222, 39), destination)) OpenAtlas(shift.Actual);
    }

    sealed partial class GuildEngraving
    {
        public static Texture2D AbilityFrame()
        {
            var p = new GuildEngraving(288,218);
            p.Outline(Sepia, 1,13, 13,1, 131,1, 143,13, 143,96, 131,108, 13,108, 1,96, 1,13);
            p.Outline(Gilt, 5,14, 15,5, 129,5, 139,14, 139,94, 129,104, 15,104, 5,94, 5,14);
            for (int i=0;i<2;i++)
            {
                int x=i==0 ? 9 : 135;
                p.Polygon(Oxblood,x-4,9,x,5,x+4,9,x,13);
                p.Outline(Sepia,x,73,x,95,72+(i==0 ? -51 : 51),95);
            }
            // A heraldic shield distinguishes the signed modifier from the base score.
            p.Polygon(Oxblood,79,34,90,34,101,30,112,34,123,34,121,56,115,64,101,73,87,64,81,56);
            p.Outline(Gilt,82,37,91,37,101,33,111,37,120,37,118,55,113,62,101,70,89,62,84,55,82,37);
            p.Outline(Gilt,17,29,42,29,45,26,48,29,72,29);
            p.Outline(Gilt,17,71,42,71,45,74,48,71,72,71);
            return LedgerTexture("Ability and modifier",p.W,p.H,p.pixels);
        }

        public static Texture2D TwentySidedDie()
        {
            var plate = new GuildEngraving(128, 128);
            plate.Polygon(Oxblood, 32, 2, 58, 17, 58, 47, 32, 62, 6, 47, 6, 17);
            plate.Polygon(plate.roof, 6, 17, 32, 2, 58, 17, 32, 11);
            plate.Polygon(Calfskin, 6, 47, 14, 42, 50, 42, 58, 47, 32, 62);
            plate.Outline(Gold, 32, 2, 32, 11, 50, 42, 14, 42, 32, 11, 6, 17, 14, 42, 6, 47);
            plate.Outline(Gold, 32, 11, 58, 17, 50, 42, 58, 47);
            plate.Outline(Gold, 14, 42, 32, 62, 50, 42);
            return LedgerTexture("Twenty-sided die", plate.W, plate.H, plate.pixels);
        }
    }

    // Draw the compass rose, inscribed hexagram and the miniature's plinth once.
    static Texture2D EngraveCompass()
    {
        const int size = 640;
        var plate = new Color32[size * size];
        for (int row = 0; row < size; row++)
        for (int col = 0; col < size; col++)
        {
            float x = (col - 320) * .5f, y = (row - 320) * .5f;
            float r = Sqrt(x*x + y*y);
            byte alpha = 0;
            if (Abs(r - 139) < .6f || Abs(r - 118) < .5f) alpha = 155;
            if (r < 139 && (Abs(Abs(y) - 69) < .4f ||
                Abs(Abs(x * .866f + y * .5f) - 69) < .4f ||
                Abs(Abs(x * .866f - y * .5f) - 69) < .4f)) alpha = 88;
            if (r > 122 && r < 158)
            {
                float spoke = Atan2(y, x) * 12 / PI;
                float d = Abs(spoke - Round(spoke));
                if (Abs(r - 139) + 138 * d < 17) alpha = 182;
                if (r > 128 && r < 133 && Abs(d * 6 - Round(d * 6)) < .09f) alpha = 132;
            }
            float foot = Sqrt(x*x + 44 * (y + 137)*(y + 137));
            if (foot < 102) alpha = (byte)(100 * (1 - foot / 102));
            if (Abs(foot - 102) < 3) alpha = 155;
            plate[row * size + col] = new Color32(142, 94, 46, alpha);
        }
        return LedgerTexture("Roll of adventurers", size, size, plate);
    }
}

sealed partial class CourtyardWorld
{
    // Keep the book's figure, equipment, lights and camera outside the yard.
    // Only geometry and pigments are shared. No seat, path or clock is touched.
    internal sealed class Portrait
    {
        const int Layer = 30;
        readonly CourtyardWorld world;
        readonly Transform stage;
        readonly Camera view, yard;
        readonly int previousMask;
        Walker actor;
        Transform hand;
        Workshop props;
        public Activity Pose { get; private set; }
        public string Id { get; private set; }
        public RenderTexture Image { get; }
        public Vector3 Hand => hand && stage.gameObject.activeSelf ? hand.localPosition : Vector3.zero;

        public Portrait(CourtyardWorld world, Camera yard)
        {
            this.world = world;
            this.yard = yard;
            previousMask = yard.cullingMask;
            yard.cullingMask &= ~(1 << Layer);
            stage = new GameObject("Portrait stage").transform;
            stage.SetParent(world.root, false);
            stage.position = Vector3.right * 100;
            Image = new RenderTexture(640, 640, 24, RenderTextureFormat.ARGB32) { name = "Hero portrait" };
            view = new GameObject("Portrait camera").AddComponent<Camera>();
            view.transform.SetParent(stage, false);
            view.targetTexture = Image;
            view.cullingMask = 1 << Layer;
            view.orthographic = true;
            view.aspect = 1;
            view.allowHDR = view.allowMSAA = false;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = Color.clear;
            view.farClipPlane = 9;
            var lamp = new GameObject("Portrait fill").AddComponent<Light>();
            lamp.transform.SetParent(stage, false);
            lamp.transform.localPosition = new Vector3(1.8f, 3.2f, -2.3f);
            lamp.type = LightType.Point;
            lamp.cullingMask = view.cullingMask;
            lamp.range = 6;
            lamp.intensity = 17;
            lamp.color = new Color(1, .9f, .77f);
        }

        public void Show(string id, Activity next)
        {
            if (!stage.gameObject.activeSelf) stage.gameObject.SetActive(true);
            if (Id != id || Pose != next)
            {
                if (actor != null)
                {
                    actor.Root.gameObject.SetActive(false);
                    Object.Destroy(actor.Root.gameObject);
                }
                Id = id;
                Pose = next;
                var pivot = new GameObject(id + " portrait").transform;
                world.Place(id, 0, 0, 0).SetParent(pivot, false);
                world.Equip(pivot, id);
                actor = new Walker(pivot, id, 0, world.paints);
                hand = pivot.Find(id + (id == "mira" ? "_HandR" : "_HandL"));
                pivot.SetParent(stage, false);
                pivot.gameObject.SetActive(true);
                bool tools = next == Activity.Archery || next == Activity.Lockpicking;
                bool low = next == Activity.Lockpicking || next == Activity.Investigation || next == Activity.Tracking;
                bool raised = next == Activity.Restoration || next == Activity.Warding ||
                              next == Activity.HeavyAxe || next == Activity.Archery || next == Activity.Endurance;
                pivot.localRotation = Quaternion.Euler(0, tools || low ? 118 : next == Activity.Idle ? 159 : 144, 0);
                pivot.localPosition = tools || low ? Vector3.left * .39f : Vector3.zero;
                props = null;
                if (tools)
                {
                    var kit = new GameObject("Portrait tools").transform;
                    kit.SetParent(pivot, false);
                    props = new Workshop(world, kit, next, world.Arcane, pivot.TransformPoint(0, 1.5f, 5), true);
                }
                // The first sample creates any held drill tools. Include them in the layer pass.
                actor.Motion.Pose(next, Time.unscaledTime, 0, 0);
                foreach (var mesh in pivot.GetComponentsInChildren<MeshRenderer>(true))
                {
                    mesh.gameObject.layer = Layer;
                    mesh.shadowCastingMode = ShadowCastingMode.Off;
                }
                view.orthographicSize = raised ? 1.39f : 1.21f;
                var angle = Quaternion.Euler(low ? 15 : 10, 0, 0);
                var centre = Vector3.up * (raised ? 1.21f : low ? .89f : 1.075f);
                view.transform.SetLocalPositionAndRotation(centre - angle * Vector3.forward * 4, angle);
            }
            else actor.Motion.Pose(next, Time.unscaledTime, 0, 0);
            props?.Perform(actor);
        }

        public void Hide()
        {
            if (stage.gameObject.activeSelf) stage.gameObject.SetActive(false);
        }

        public void Release()
        {
            if (yard) yard.cullingMask = previousMask;
            if (view) view.targetTexture = null;
            if (stage) Object.Destroy(stage.gameObject);
            Image.Release();
            Object.Destroy(Image);
        }
    }
}
