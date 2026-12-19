# Adventurers’ Guild · Balancing

## My playtest notes

### Session 1 · Prototype 0.2

Date, starting week and party —

- When I understood my job —
- First hard choice and what I gave up —
- First payoff or setback —
- A hero I want to follow, and why —
- What changed while I was away at 1×, and how long I left it —
- First moment I wanted to stop —

**One more week?** What would I do next, and why?

### Running notes

| Week / day | What I tried | What happened | What felt right or wrong | Next thing to try |
|---|---|---|---|---|
| | | | | |

### Decisions after playing

| Date | Keep, change or revisit | Why | What to check next |
|---|---|---|---|
| | | | |

---

## Prototype 0.2 review · 19 December 2026

**I’d send another expedition.** I’d want another management week if I had someone to develop or a setback to fix. The simulation suggests that payroll may become easy to solve long before training pays off.

The notes above are for hands-on play. The evidence below comes from code, standalone simulations and existing player captures. All tuning suggestions are provisional. No balance changes were applied.

### Three things to try in the current game

| Decision | Try it | What would make it worth repeating? |
|---|---|---|
| Cover the party’s lost income | Send the usual four to Broken Wall. Give the Ranger Clinic and the Barbarian Appraisal on Tuesday through Thursday mornings. Move any other paid shift on those days. | Does the missed-shifts page help me spot the opportunity? Do I miss the training I gave up? |
| Develop one Fighter | Add Shields on Thursday and Sunday mornings. Compare the next rank and Strength progress with the starting plan. | Can I explain what rank +1 buys? Would I leave the Fighter home to earn it? |
| Prepare for a fight | Replace the Rogue’s Monday afternoon and Tuesday morning Lockpicking with Investigation. Depart Wednesday at dawn. | Can I see the morale bonus in the rolls? Would I prepare another hero this way? |

**Idle check.** Leave the courtyard running at 1× for two weeks, about 3 minutes 44 seconds of uninterrupted simulation. On return, try to identify the biggest change and choose a response in 15 seconds. The guild journal shows recent events, but its comparison footer stays on week one. If catching up is hard, try a rolling recap with net cash, one costly absence, a named hero’s progress and any pending perk. Keep the clock running.

### One withdrawal, three different decisions

In simulation seed 39, Wobbin revived Wizzle and Pipkin rescued Waffryn. The party still withdrew from Broken Wall, missed 22 orders and earned 25 XP each. The guild ended the week with **27c**.

- With the same party and better reserve jobs, both rescues and the withdrawal stayed the same. The guild finished with **99c**.
- Replacing Waffryn with Doompea instead led to a win and **210c**. Waffryn missed the trip XP. Would I bench the Wizard again?
- Switching to Spread also won this example. Across 500 paired starts, Spread won 319 fights and Protect Casters won 335. A normal retry changes the opponent seed. Even on the same seed, turn order can change who gets a particular roll.

### Opening difficulty

The [encounter comparison](../Week/EncounterTrials.cs) ran 20,000 standard-array starts per posting, split across two seed ranges. The party used Balanced stance, class priorities, Protect Casters and retreat with one left.

| Posting | Opening wins | Current bounty | XP on win / loss |
|---|---:|---:|---:|
| Broken Wall | 66.985% | 95c | 60 / 25 |
| Split Patrol | 25.285% | 145c | 85 / 35 |
| Crossfire | 7.570% | 195c | 110 / 45 |

Broken Wall falls short of the roughly 75% opening target. Changing the lineup cleared that target in the smaller comparison below. If the opening still feels too hard after trying different parties, separately test a level-1 opponent in place of Wall’s one level-2 mercenary. That removes a perk, a charge and an ability. Check early Wizard knockdowns, fight length, missed shifts and whether rotation still matters.

### Work, training or an expedition?

The following comparison used the same 2,000 starts for each Broken Wall plan. A scout left immediately, the party left Tuesday at dawn and nobody was hired. Cash and total guild skill points are week-one averages. Wins include trips finishing later. The hiring column counts only victorious parties home by week’s end. The 150c recruit required 172c including reserved costs.

| Plan | Eventual wins | Cash | Skill points | Could afford 150c hire after a win |
|---|---:|---:|---:|---:|
| Default four | 66.15% | 109.9c | 290.5 | 214 / 1,300 |
| Same four, reserves cover jobs | 66.15% | 181.7c | 261.5 | 1,300 / 1,300 |
| Ranger replaces Wizard | 79.45% | 163.1c | 271.5 | 1,164 / 1,569 |
| Everyone stays home on the starting plan | — | 186c | 416 | — |

**Reserve work bought about 72c for 29 skill points.** It changed no battle outcomes or return times. Swapping in the Ranger turned 499 losses into wins and 233 wins into losses. It also left a high earner at home.

Two rested workers alone supported six members and netted 46c a week for ten weeks with the other four idle. They took Clinic and Appraisal, substituting Crew Lead on Friday and Inspect Traps on Saturday. Watch for the point where money stops affecting decisions.

### Week one at home

**Keeping nights free paid off.** Filling only daytime rest with practice earned 5c and 48 skill points more than training through the night. It also avoided 45 forced rests.

These [schedule comparisons](../Week/Balance.cs) use the original six, 80c, immediate scouting, rest as the fallback and no expeditions, purchases or signings. The last two columns show the first day each hire was affordable after reserving costs. A dash means the guild could not afford that hire during week one.

| Schedule | Sunday cash | Guild skill gained | Forced rests | 100c hire | 150c hire |
|---|---:|---:|---:|---|---|
| Default | 186c | 416 | 0 | Mon | Fri |
| Replace all rest with practice | 149c | 1,025 | 45 | Mon | — |
| Replace daytime rest with practice, camp nightly | 154c | 1,073 | 0 | Mon | Sun |
| Take the six best available jobs each morning, practice once, camp nightly | 294c | 621 | 0 | Mon | Wed |
| Only practice, no paid work | 0c | 1,306 | 46 | — | — |

The default plan earned 355c and spent 249c. Training exclusively left 53c overdue. Results were rechecked with `dotnet Week/bin/Debug/net10.0/Week.dll balance` on 19 December 2026.

### Progression and attachment

| Fighter plan at home | First Shields rank | Strength 15 → 16 | Week-one cash |
|---|---:|---:|---:|
| Starting plan, four scheduled practices | Week 13 | Week 34 | 186c |
| Starting plan plus the 25c tool | Week 12 | Week 34 | 161c |
| Two extra practices each week | Week 9 | Week 25 | 186c |
| Three practices daily and camp nightly | Week 4 | Week 9 | 166c |

The scripted gate displaces one opening practice when no expedition is booked. Trips can displace more. Skill rank helps a hero teach a less experienced partner. Combat proficiency follows class level. The training page calls rank “Proficiency”, which may suggest an immediate combat benefit. Charisma sets initial morale, but later increases do not refresh it.

**A quicker payoff to watch for.** In 2,000 paired Wednesday departures, Investigation raised the Rogue’s morale from 0 to 2 and traded 16 Dexterity progress for 16 Intelligence progress without reducing departure cash. Wins rose from 66.15% to 67.4%. Adding Tuesday morning Warding for the Wizard raised wins to 69.5% and cost 3c by departure. Look for +1 morale on eligible attacks with at least three allies standing.

**What to preserve.** A suitable mentor can improve the Wizard’s effort after three shared practice days. Repeated rescues influence positioning. A first friendship is reciprocal without a stat bonus. Keep the names and stories visible, motivation hidden, and combat autonomous. Preserve camp, the recovery day and meaningful progress after defeat.

### What happens if I keep sending the same four?

For each posting, 500 simulated guilds kept the same four, chose the first offered perk, bought nothing and dispatched at most once each Monday when eligible.

| Posting | Had arrears at least once by week 2 | Reached level 2 by week 2 |
|---|---:|---:|
| Broken Wall | 89 / 500 | 227 / 500 |
| Split Patrol | 318 / 500 | 158 / 500 |
| Crossfire | 435 / 500 | 56 / 500 |

The fixed party won **468 of 494 Broken Wall trips finishing in week ten**. Both reserves remained level 1. The opponents still had one level-2 member and the rest at level 1. Watch whether a reserve ever earns a place and when a harder posting becomes worth the risk.

### Proposed changes to test separately

| If this happens in play | Smallest trial | How to judge it |
|---|---|---|
| A win still leaves the next signing out of reach | Broken Wall bounty 95c → 110c | Projected affordability among the 1,300 default winners home by week’s end rises from 16.5% to 51.0%. At 125c it reaches 63.2%. Do reserve jobs still matter? |
| One win and one loss leave too little reason for a third trip | Broken Wall victory 60 → 75 XP, loss stays 25 | A mixed start reaches 100 XP. Projected week-two level-ups rise from 227 to 419 of 500. Do I want to try the perk? Straight wins would reach level 5 in 11 trips instead of 14. |
| The Fighter’s training feels invisible | Start with six weekly Shields sessions instead of four | Check whether the earlier rank changes a mentoring decision and whether the extra sessions crowd out better choices. |

The reward projections reuse recorded outcomes and assume unchanged decisions. The reserve plan already funded the expensive hire after every win settled in week one. Keep the harder postings unchanged during comparisons. Reject changes that make Broken Wall the obvious permanent choice.

### Implementation and evidence

- [Rewards](../Unity/Assets/Guild/Simulation/Adventuring.cs) and [trip timing](../Unity/Assets/Guild/Simulation/Expedition.cs) share some constants across postings. Changing `QuestReward` alone raises all bounties. `QuestBlocks` changes the forecast. Actual time away depends on roads and turn duration.
- [Training](../Unity/Assets/Guild/Simulation/Progression.cs), [habits](../Unity/Assets/Guild/Simulation/Habits.cs) and [attack rolls](../Unity/Assets/Guild/Simulation/Battle.cs) use different progression rules. Doubling `SkillPerDrill` also doubles rank thresholds.
- [Campaign loading](../Unity/Assets/Guild/Simulation/Campaign.cs) reconstructs battles. Enemy and timing changes can affect prior reports or trips underway. Rewards settle on return. Use fresh comparisons for experimental rules.
- G141–G143 used the existing standalone assembly at revision `84b9e87` with prior local work present. All 56 check groups passed. The expedition and progression comparisons use standard starts. The week-one schedule comparison uses the original roster. Local scripts, CSVs and the full review are in `Unity/Logs/G141-1223/`, outside source control.

## Graphics and performance notes

The [Prototype 0.2 gallery](prototype-0.2/index.html) and approved captures show close matches for the Broken Wall arch, Split Patrol stockade and Crossfire graves. Riverside’s lodge looks darker and workers smaller than in the Blender practice close-up, with different camera framing. Keep the projected lighting, live shadows, grid and paths. Check motion before changing foliage or texture filtering.

| Priority | Observation and possible change | Effort / risk | Check |
|---|---|---|---|
| 1 | `BattleView.cs` clips Duke Mud to Duke Mu. Mira’s plate covers Vuk’s head and a movement arrow. Fit names and avoid placing plates over heads. | Small / low | Check crowded turns, HP, Aid and Out at 960×600 and 1920×1200. |
| 2 | `BattleHex.cs` loads the 10.86 MB fallback kit before trying the current field. Defer it until needed. | Small / low | Time first entry and check missing or malformed fields. |
| 3 | The yard may still render behind the opaque book in `GuildBoard.cs`. Confirm before skipping covered draws. | Small to medium / medium | Check Frame Debugger, portraits, page turns, menus and the return to the yard. |
| 4 | Opposing Wizards share purple and gold. Try a cached enemy cloth tint in `RangerLook.cs`. | Small to medium / medium | Check both teams with labels off, portrait colors and batching. |
| 5 | `RangerLook.cs` creates a bow renderer and two lines per skin. Limit these to the transforming Ranger. | Small / low | Count materials across portrait swaps and check bows and transformations. |

The approved 30-frame **paused** courtyard samples averaged 4.3 ms for Latest and 4.4 ms for Testing on an RTX 4080 SUPER. Move, Clean and Track show paused turns with camera movement. Live frame pacing, cold loads, allocation rates and the benefit of any proposed fix remain unmeasured.
