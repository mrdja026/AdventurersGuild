# Guild balance and activity playtest

## Current playtest · G23–G32

Run `dotnet run --project Week -- balance`. Costs, pay and fees remain provisional. Results use six adventurers, 80 copper at the start, immediate scouting and no purchases. The report arrives Monday evening. Each hiring date is the first affordable alternative assuming no one has signed.

| Weekly plan | Rada (100c) | Dara (150c) | Paid shifts | Upkeep | Cash Sunday | Overdue | Total skill |
| --- | --- | --- | ---: | ---: | ---: | ---: | ---: |
| Default | Mon | Fri | 30 | 250c | 189c | 0 | 464 |
| Replace rest with training | Mon | Fri | 30 | 250c | 189c | 0 | 2192 |
| Daily specialties | Mon | Wed | 42 | 287c | 255c | 0 | 2000 |
| Daily clinic | Mon | Tue | 42 | 343c | 577c | 0 | 2000 |
| Daily timber | Wed | Sun | 42 | 259c | 157c | 0 | 2000 |
| All training | — | — | 0 | 133c | 0 | 53c | 2672 |

Default gross receipts of 359c cover 129c in wages and shares plus 121c in bills. The guild reserves the current night's costs plus 3c for the new member when hiring. Buying a tool can postpone a signing. At scout return only 2c remains free after signing Rada.

**Watch in playtesting.** Repeating clinic shifts across the roster makes Dara affordable on Tuesday. Rest currently has no mechanical advantage over training. Test demand limits and recovery incentives separately before changing pay. Neither is approved.

## Historical comparison

The following baseline and design notes predate the copper economy and cross-class build.

## Week one baseline · G21

The earlier comparison used the original six, 30 opening gold, a scout sent immediately and the same scripted absence. The report arrives after two blocks. Each candidate balance shows a separate hypothetical purchase. The simulation continues **without hiring** so every schedule uses the same roster. Skill sums practice gains across the guild.

| Plan | Gold at report | After Rada | After Dara | Sunday gold | Paid shifts | Practices | Skill |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Default | 88 | 70 | 46 | 204 | 18 | 29 | 464 |
| Only Milos works Monday morning, five others train | 42 | 24 | 0 | 158 | 13 | 34 | 544 |
| Replace rest with work | 88 | 70 | 46 | 1,362 | 138 | 29 | 464 |
| Replace rest with training | 88 | 70 | 46 | 204 | 18 | 149 | 2,384 |
| All work | 146 | 128 | 104 | 1,642 | 167 | 0 | 0 |
| All training | 30 | 12 | 12 short | 30 | 0 | 167 | 2,672 |

**What to watch.** One timber shift covers the gap to the expensive hire. The first 58 gold from six jobs leaves little pressure to choose the cheaper recruit. More importantly, the default plan leaves 120 hero-blocks at rest. Filling them earns another 1,158 gold or 1,920 skill without sacrificing any existing practice or work. Rest has no recovery benefit yet. A wage cut alone leaves that incentive intact.

Once access opens, compare six heroes cutting timber against six specialists working their own jobs. At today's rates, unlimited timber slots would yield 72 gold in a block versus 58. That is a projection. The current player cannot run it. Also test simultaneous assignments for crowded stations and overlapping tools.

## Recommended first playtest · G22 and G23

1. Open the six existing jobs and six practices to all heroes. Let each activity specify the affected attribute and practice skill. Keep skill totals and session counts per hero and subject. Preserve the existing default plan, known hire outcomes and scripted gate. Switching Dara to archery for a block should leave her next shield drill unchanged.
2. Give specialists a small learning advantage on matching activities. Trial faster skill learning in practice and a little more relevant attribute progress on matching paid work. Keep pay per job unchanged and work growth below practice. Show the specialty, attribute, skill and pay in a searchable or grouped picker. Keep hidden motivation private.
3. Compare Tara and Milos training archery side by side. Both should develop Dexterity and Archery, with Tara learning Archery faster. Milos keeps his Shields progress. Swap them to Shields and check that the advantage reverses. Replay with a new recruit and verify individual totals and animations.
4. Add Endurance and Persuasion first. They cover Constitution and Charisma, the two attributes with no repeatable activity today. Preview how training changes a freezing ford or sentry check before adding repeatable rewards.
5. Rerun the six schedules. Separately trial a finite number of paid contracts and a recovery benefit for rest, one change at a time. Compare affordability at scout return, Sunday gold, skill gained and whether an extra shift costs anything. Decide how hard the first hire should be before repricing it.

## Proposed additions · anyone can participate

| Class with an advantage | Paid work | Practice | Attribute | What the player sees |
| --- | --- | --- | --- | --- |
| Fighter | Guard the bridge | Endurance | Constitution | Patrol with shield, then run a weighted circuit |
| Cleric | Mediate disputes | Persuasion | Charisma | Hear two petitioners, then rehearse an appeal |
| Rogue | Inspect traps | Investigation | Intelligence | Probe a pressure plate, then trace a tripwire |
| Wizard | Copy spell scrolls | Calligraphy | Dexterity | Dip a quill, then trace fine glowing runes |
| Ranger | Guide travelers | Tracking | Wisdom | Point out a route, then kneel to inspect tracks |
| Barbarian | Lead a work crew | Rallying cries | Charisma | Signal a team lift, then call a marching cadence |

The activity review came from /root/curriculum. The lead adapted the Wizard and Barbarian examples to emphasize precision and leadership and avoid duplicating freight work. GDD questions Q07 and Q10 remain open. Keep all provisional rates in [Prototype.cs](../../Unity/Assets/Guild/Simulation/Prototype.cs). The table above records measurements from the G19 player rules, with no target prices or permanent growth rates implied.
