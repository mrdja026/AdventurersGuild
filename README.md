# Adventurers’ Guild · The riverside courtyard

Launch [Latest/GuildWeek.exe](Unity/Builds/Latest/GuildWeek.exe) for everyday play. Keep the supporting files beside it. **Stable** holds the last known working milestone. **Testing** is for temporary builds and can be empty. All three folders are local. If you are starting from a fresh checkout, open the `Unity` folder in Unity 6000.3.20f1, open `Assets/Scenes/GuildWeek.unity` and press **Play**. The courtyard is assembled at runtime.

When work finishes in parallel, build the combined project into **Testing** and verify it before promoting it to **Latest**. See the [build workflow](AGENTS.md#windows-builds-g99).

Open the [Prototype 0.2 visual history](docs/prototype-0.2/index.html) locally to compare the Blender studies, the approved environments and the Riverside workstations. The gallery includes its own images and works offline.

In [Latest](Unity/Builds/Latest/GuildWeek.exe), open **F2 → Battle**, select **Broken Wall**, **Split Patrol** or **Crossfire**, then choose **Battle with random heroes**. Use **F3** to toggle controls and **Track action** to zoom in. Compare the wide view with the [Blender renders](docs/prototype-0.2/index.html#field). **Home** recentres the training ground. The R camera shortcut has been removed.

### Follow a hero’s development

Open **Heroes → Development Journey**. Choose an ability or skill and select a weekly bar for completed sessions, drills and points. The bars show whole scores and earned ranks. Select a dated milestone to revisit that week. **Level tree** connects each earned level to its expedition, automatic power and feat. Choose pending feats under **Perks** at home.

With three daily sessions and nightly rest, a typical specialist earns +1 in three weeks and +2 in eight weeks total. Level 5 unlocks seven further weeks toward +3. A more proficient mentor must practice the same skill at the same time to help. Each ability point takes 168 completed sessions regardless of drill count. Related work and expeditions also contribute.

### Temporary trials · F2

Press **F2** at the title, from play or on the pause menu. Roster and battle changes run in memory. **F2** closes the panel and lets you play the trial. **Return to campaign** discards it. A red F2 ribbon marks test play. Sealed or traveling parties cannot be edited.

- **Training** — Pick a level and **Standard array**, select the Cleric and try **Practice 7 days**. Compare completed drills, skill points, Wisdom and the remaining shared increases. Repeat practice temporarily schedules three daytime blocks and nightly rest. The weekly plan is restored afterward. Plan 1 day and Plan 7 days run the entire guild’s actual schedule. Clear all training resets practice totals and ability scores for everyone in the trial.
- **Editor** — Select a hero. Use Scores, Skills, Feats and Traits to change the temporary copy. Adjust a bar or use the buttons for exact values. The selected level sets the limits. Lowering the level can trim earlier gains. Editing a level, score, skill or feat restarts that hero’s trial history. Morale, motivation, ambition and mentor edits keep it. Motivation is visible here only.
- **Battle** — Choose a posting and use the current party or roll four of six heroes. New seed changes the next random roster. The direct fight fills pending perk choices automatically, handles travel and starts observation at the first turn. Use the normal board for custom orders.
- **Campaign** — This tab controls real files. Clear campaign starts a new guild. Delete saves removes the local campaign, backup and temporary save. Both require confirmation. Settings remain intact.

New campaigns start with class-specific standard arrays and randomized fantasy names. Names and starting values in the earlier examples below refer to the original roster. The current progression trial is described in [the design notes](docs/Guild-Game-Design.md#07-growth-defeat-and-recovery).

### Heroes with Character

1. Open **Heroes → Mira → Chronicle**. Her interest is Warding. Practising it builds her skill and Intelligence. **Training** shows her last drill count. Future gains are estimates.
2. Choose **Mentorship** and pair Mira with Iva. Schedule them for the same practice on several days or send them on expeditions together. A good mentor can help an apprentice build habits that last after they part.
3. Read the **Battle journal** for choices during combat. After the party returns, check each hero’s illustrated chronicle. Follow a name to see the other side of a rescue. A friendship is a link in the book and gives no combat bonus.
4. At levels 2 through 5, use the perk link on the return report or open **Heroes → Perks** at home. Choose one of three random class perks and seal it. An unclaimed choice waits for you. Class abilities and spells still unlock automatically.

### Send the first expedition

1. Click the wooden notice board beside the bridge, **Quest board** in the courtyard or **Quests** in the book. The Silent Watch pays for the return of a lantern held by human mercenaries.
2. Start with **Broken Wall**, **Balanced** and **Protect Casters**. **Split Patrol** is hard and **Crossfire** is dangerous. Review the posted company and **Missed shifts**. Click a hero to swap in a reserve. Choose their target preferences, party stance and retreat policy. **Seal for dawn** commits the party. **To dawn** advances the guild to departure.
3. Choose **Watch party**. Use **Track action** to follow the current turn or **Slow** to study the rolls. The heroes decide how to fight and when to withdraw. **Esc** or **Quest board** returns to the journal. Visit the courtyard or manage the guild while the fight continues.
4. Check the return report for earnings, missed orders, XP and attribute gains. After a loss the party needs four blocks of recovery at home. Advance those blocks from the report or leave the book and let time run. Try again with different standing orders.

Open **Skills & spells** from the quest board or **Abilities** from a hero sheet. All six classes have a basic attack or cantrip, first aid and five powers unlocked through level 5. A full night of rest at home restores charges. Enemies use the same abilities at the same level. A downed hero can be rescued once per fight.

The [local preview](Unity/Logs/BuildPreviews/Hex/HexBattles.mp4) shows a complete Broken Wall trip and excerpts from the two harder variants. Hexes show the actual path and cover. Colored spell areas show which cells a power can affect. See [encounter results](docs/planning/HEX-ENCOUNTERS.md) for the measured odds with the starting party.

### Try the courtyard

Choose **New game** or **Continue**. Click **Watch** and use the number keys to follow a hero up close. Everyone works on Monday morning and trains that afternoon, including the reserves. The gold ring follows the selected adventurer. **Home** returns to the wide view.

| Key | Adventurer | Paid work | Practice | Focus |
| --- | --- | --- | --- | --- |
| 1 | Milos, Fighter | Cut timber | Shield strikes | Strength |
| 2 | Iva, Cleric | Prepare remedies | Healing | Wisdom |
| 3 | Vuk, Rogue | Repair locks | Pick a chest lock | Dexterity |
| 4 | Mira, Wizard | Appraise relics | Cast a ward | Intelligence |
| 5 | Tara, Ranger | Fletch arrows | Archery | Dexterity |
| 6 | Bora, Barbarian | Lift freight | Heavy axe | Strength |
| 7 | Rada or Dara, after hiring | Cut timber | Shield strikes | Strength |

**Watch** gives each block 12 seconds. **Next block** advances once and previews the transition while the clock stays paused. Use **Paused** to stop that preview. Faster speeds shorten the walk. Pay and skill gains follow the schedule even if you skip an animation.

| Control | Action |
| --- | --- |
| Hover, left click | Identify a figure, select an adventurer or open a recruiter’s screen |
| WASD, arrows, middle or right drag | Pan and leave follow mode |
| Wheel, Home | Zoom, reset the view |
| F, Space | Toggle follow, pause or resume |
| Tab, Esc | Tab switches views. Esc closes a panel or opens the pause menu in the courtyard |

**Guild book** or **Tab** opens today’s roster. Double-click a miniature or click the selected hero’s name in the courtyard to open **Heroes**. **Map** goes straight to Riverside. **Recruit** opens scouting. Return to the courtyard during a trip to see the scout on the bridge. **View shortlist** lights up on their return.

Editable Blender files and generation scripts live in [Art](Art). The player animates jointed FBX parts in C# and uses a shared paint palette and base-color textures. See [Credits](Unity/Assets/Guild/Resources/Courtyard/Credits.txt) or choose **Credits** in the courtyard for third-party models, adaptations, ground textures and licenses.

### Manage the guild

Choose a chapter tab to turn the page. You can switch tabs during a turn. Click the moving sheet to lay it flat. **Settings → Book motion → Reduced** makes chapter changes instant and keeps the written feedback and wax seals.

**Settings → Music** previews the volume while you adjust it. Choose **Apply** to keep it. [Lanterns on the River](Music/Lanterns-on-the-River.mp3) moves from quiet harp in the journal to a flute and lute dance in the courtyard and on the Training page. Watch a fight for drums and a wordless choir. Open the journal during combat to hear the quieter arrangement return.

**Pause** in the courtyard or during combat, or open the pause menu, to hear [Down, Down, Down, Down the Mitten](Music/Down-the-Mitten.mp3). A solo voice and harp open the song before the low choir joins the refrain. Vocals by CHiAKi (DiffSinger). The journal stays quiet when the clock is stopped. [Listen to the score](Music/README.md) or try the [latest player](Unity/Builds/Latest/GuildWeek.exe).

**Settings → Page sounds → Off** mutes opening, closing and turning the pages. **Book & dice** controls the whole set of effects and previews the quill. Choose **Apply** to keep the changes. Try editing an evening in **Week**. Change the training subject to hear the nib on paper, seal it to hear the signet land, then undo to hear the stroke across the old entry.

Try Vuk’s Monday evening shift. Choose **Training → Lockpicking** and look for the draft ribbon, the original task and the projected effect. **Seal order** marks the shift with a wax impression bearing his initial. **Day roster** highlights the changed block and shows a dated receipt. Red conflict messages explain which paid shift would need to change. **Undo order** restores the previous order.

- **Roster** shows the company’s day. Choose a name to see their **Heroes** sheet or a shift to edit it in **Week**. Number keys select a hero. Try **Show drill** for their signature practice or **Follow** to return to the courtyard.
- **Week** holds time, including detours to the market. Choose Training, Work or Rest. **Seal order** or Enter commits the assignment and fallback together. **Cancel** or Esc drops the draft. **Undo order** restores the last change on the same shift. Switching heroes, blocks or leaving the editor discards unsealed edits. The previous speed resumes on leaving. Changes to a started shift apply next week.
- **Training** previews all twelve practice animations and the selected hero’s skills. **Work** lists twelve jobs. Red diamonds mark specialties. Matching work grants two points toward the relevant attribute instead of one. Other classes get 75% of normal practice skill. Choose **Change block** and **Review in week** to prepare an order. Replace an existing paid shift with rest or practice before moving it. A job in progress still counts toward the daily limit.
- **Map** links places to jobs and merchants. Pick a hero before buying. **Market** reserves tonight’s costs. A personal tool costs 12–25 copper and adds one skill point per completed practice in that subject. See [Riverside](docs/planning/RIVERSIDE.md).
- **Ledger** contains payroll, journal, **Finish week** and **Replay plan**. Choose a red journal entry to revisit its repeating order. The treasury shows available cash, today's bill, last night's costs and personal wages. Ten copper make one silver and ten silver make one gold. Each night everyone earns 1c plus 20% of their own work, rounded up. A meal and a bed each cost 1c per person, gear repairs cost 1c per completed job and guildhall maintenance costs 1c daily. Receipts clear overdue pay and bills before a new hire. Purchases reserve tonight's costs.

### Try camp and local work

- Open **Openings** at the foot of the book for the merchant calendar. A number is the total number of funded shifts for the day. Check **Work** for availability. Earlier blocks win, then the matching class, then stable hero ID.
- Give Milos the same Monday morning clinic shift as Iva. Under **If full or closed**, choose **Shields** and seal the order. With Iva taking the opening, Milos practises instead. A fallback belongs to a weekly slot and defaults to Rest. Select a slot to see its next occurrence, resulting strain and any warning about lost sleep.
- Body and Mind track physical and mental fatigue. Work and practice strain both. A tired hero at 5 delivers 75%, an exhausted one at 8 delivers 50%, and either meter at 12 forces rest. The relevant load is the higher of the primary meter and half the other, rounded down. The weekly plan projects pay, typical practice and resulting fatigue.
- Daytime rest relieves both meters. Constitution helps physical recovery. Unassigned nights clear both, even with arrears. A night shift or practice skips that reset and adds extra strain.
- **End day** previews night orders. Confirm **Go to camp** to finish daytime orders and gather around the fire for this night. Existing work underway finishes. Watch the guild settle bills, autosave and pause at the morning report, or press **Dawn** to skip ahead. At normal speeds the week runs without a nightly confirmation. **End day → Last morning report** reviews the previous day.
- The Training build reads versions 1–7 and writes version 7. **Back up your save before switching builds** if you plan to return to an older player. Older players cannot read version 7. The first upgrade keeps earned scores, skill ranks, class levels and feats, and clears unfinished skill and ability progress once. Charts start at the upgrade. The level tree recovers dates from surviving chronicle entries where possible.

### Try both hires

1. From a new guild choose **Recruit**, select Sena or Oleg and send them to Riverside. Choose **2×** on the scouting page to pause at the report or press **Next block** twice.
2. With the default jobs, the guild has 1g 4s 6c and can spend 1g 2c on hiring after reserves. Rada costs 1g. Keep saving to hire Dara for 1g 5s after Friday morning. Market purchases and plan changes affect these dates.
3. Hire either Fighter and use the blank plan to assign one Timber shift and two Shields sessions. Compare skill with the other candidate on a replay. **Finish week** settles the remaining blocks. **Replay plan** asks before resetting progression, hires, cash, scouting and tools. It keeps the original six plans.
4. For a second comparison, change Milos from Timber to Shields on Tuesday morning. The default week ends at 1g 8s 6c before any purchases or hiring. The Shields variant ends at 1g 8s 1c with six extra Strength progress and 16 extra shield skill.

### Save and settings

**Menu** pauses play. Settings cover windowed or borderless display, resolution, shadow quality, UI scale, camera speed and mouse sensitivity. An unconfirmed display change rolls back after 15 seconds. The simulation keeps running in the background at its selected speed while menus and the weekly editor are closed.

**Save game** writes one local campaign. The game autosaves after plan changes, purchases, scouting, hiring, replay and nightly settlement. Confirming a return to the title or quitting during play saves too. **Continue** loads paused. The prototype uses `AdventurersGuild/campaign.guild` under Unity's persistent data directory, a previous-save backup and a separate display preferences file. Save compatibility and all tuning remain provisional.

If no expedition has been sealed, the original week-one exercise still runs. Milos fails at the gate and returns during Tuesday afternoon. The attempt earns six Strength progress once. The missed afternoon shift pays nothing and remains scheduled for week two. The names, scores, schedule, four-second blocks, wages and growth rates are test values in [Prototype.cs](Unity/Assets/Guild/Simulation/Prototype.cs). The base cap of 20 is confirmed.

### Run without Unity

From the repository root with the .NET 10 SDK, run the demo and then the checks.

~~~powershell
dotnet run --project Week
dotnet run --project Week -- test
dotnet run --project Week -- balance
dotnet run --project Week -- encounters
~~~

The `balance` command compares opening recruitment and week-one results across ten schedules using the original roster. See the [Prototype 0.2 playtest notebook](docs/Balancing.MD) for current observations and proposed experiments.

The console project compiles the same plain C# files as the Unity assembly `Guild.Simulation`. The separate `Guild.Unity` assembly handles input and presentation. The simulation accepts explicit elapsed milliseconds. It never reads the wall clock.

### Local tools

Run `python -I -B tools/context_status.py` to check context usage and compactions. Inside a Codex tool call it uses the current thread. In a separate terminal it selects the most recently updated local chat rooted here. Use `--thread <thread-id>` for a specific chat. The estimate uses the last reported request size, including cached tokens, and resets after compaction until a new sample arrives. Three compactions trigger the project lead's handoff workflow. The script only reads status.

Open the **parent** directory in Codex. This machine has a project-local Unity MCP entry pinned to its Unity child. Check `unity status` before editor work. For the local checkpoint installer and privacy notes, see below. Only the owner should trust the two hook commands after review. No trust is needed to play.

---

## Optional hook setup

Run from this project root in PowerShell. The installer uses absolute paths, so run it after choosing a permanent location.

~~~powershell
python -I -B hook-kit/install.py .
python -I -B tools/post_compact.py --check
~~~

The installer preserves the project instructions and existing decision register. It writes the project’s Python hook and local .codex/hooks.json. The latter stays out of Git because it contains local paths. If files conflict, inspect the proposed merge. Keep the current files intact. Review the code before granting trust. Short excerpts of user and agent messages can be written to local checkpoints. To disable excerpts set CAPTURE_EXCERPTS to False in tools/post_compact.py before trusting the hooks.

Codex requires review again after hook command changes. Check both events in `/hooks`. The command `python -I -B tools/post_compact.py --check` validates the decision register only. To recover missing records from this Codex session run `python -I -B tools/post_compact.py --recover`. Recovery uses the current register and labels its output. It cannot recreate the historical register or missing agent reports.

See hook-kit/Codex-Decision-Hook.md for the event format, optional privacy setting and troubleshooting. The generic guide explains standalone use. The register already exists here, so no --guild switch is needed.

## References

- [Unity Universal 3D template](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/creating-a-new-project-with-urp.html)
- [Codex project instructions](https://learn.chatgpt.com/docs/agent-configuration/agents-md)
- [Codex hook events and trust](https://learn.chatgpt.com/docs/hooks)

