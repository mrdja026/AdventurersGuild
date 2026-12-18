# The Silent Watch · hex combat study

**Playable in the Hex build · G67.** Start with Broken Wall and Protect Casters. The guild seals orders before dawn. From departure to return, the party moves, fights, spends charges, rescues allies and retreats on its own. The manager can follow the action, read the journal or work at home.

## Decisions from both interviews · G59–G66

- Aim for roughly three wins in four for a rested starting party on Balanced. Clearly mark dangerous postings. This target describes many battles, never a guarantee in an individual fight.
- Unlock the full class repertoire as each hero levels. Heroes choose abilities and spells themselves. Guild policy can shape priorities before departure. The manager has no combat controls.
- At zero HP allies can save a hero with healing or first aid before the hero is out for the fight. No permanent death.

- Keep the existing 3D clearing. Reveal subtle hexes when someone moves, highlighting their real path, cover and spell footprint.
- Choose a formation at the guild. Heroes choose their own starting hexes and all movement. No manual placement or movement commands.
- Basic attacks and cantrips are unlimited. Strong spells and martial abilities have limited uses that return at camp.
- Equal-level mercenaries have the same class skills and follow the same rules. Vary composition, levels and starting positions to tune the opening.

## Playtest 01 · G86–G89

The standard-array opening trial ran 20,000 times per posting with the same orders and seed ranges below. Broken Wall won 66.985%, Split Patrol 25.285% and Crossfire 7.57%. The new starting roster falls below the original 75% opening target. No enemy or payout retuning was applied. Use `dotnet run --project Week -- encounters` for the current trial.

F2 → Quick battle skips to the first turn in an isolated trial. New campaigns and test heroes use fantasy names. At levels 4 and 5 the Fighter learns Shield lock and King's guard, Cleric Dawn bell and Holy refuge, Rogue Smoke veil and Nightfall, Wizard Ice mirror and Whiteout, Ranger Snare shot and Thorn volley, and Barbarian Iron roar and War quake. See the field manual in **Heroes → Abilities** for costs and effects.

## Heroes with Character · G84

Personality breaks ties between equally useful attack positions. Repeated rescues can make a hero stay closer to help. The guild still sets all policies before departure. Level 2 mercenaries draw one perk from their own class.

The Characters player repeated the opening trial below with the same orders and two independent seed ranges. The combined win rates over 20,000 trips per posting were 73.615% for Broken Wall, 34.625% for Split Patrol and 12.085% for Crossfire. These measure the opening party. They do not establish the value of later perk combinations or the profitability of repeat trips.

## Earlier results in the Hex player

The Windows player’s simulation ran 10,000 encounters per posting with the original four at level 1, rested at dawn. Orders were Balanced, Class instinct, Protect Casters and withdrawal with one left. The second sample uses a separate range of seeds. Reproduce both with `dotnet run --project Week -- encounters`.

| Posting | Opponents | Wins 1–10,000 | Wins 50,001–60,000 | Mira down before acting¹ | Guild rescues¹ | Mean blocks away¹ | Mean shifts missed¹ |
| --- | ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| Broken Wall | 3 | 75.46% | 75.78% | 7.60% | 15,624 | 15.16 | 20.43 |
| Split Patrol | 4 | 35.90% | 37.31% | 0.39% | 21,236 | 17.79 | 23.65 |
| Crossfire | 5 | 11.09% | 10.79% | 0.15% | 23,687 | 18.59 | 24.93 |

¹ First sample. Rescue counts are individual actions. A hero who gets back up still counts as having fallen. Missed shifts count scheduled orders across the whole party.

Of 2,454 Broken Wall losses, 2,156 were policy withdrawals, 290 left no one standing and eight hit the round limit. These results apply to the complete rules and layouts together. They do not isolate the effect of a single change. The pre-hex baseline mixed companies of different sizes.

## Earlier Quest player baseline

The measurements below use the packaged Quest simulation at `77b5197`. These are controlled trials, not a reconstruction of the owner’s two encounters. For each seed from 1 through 10,000, start the original four on the default Monday schedule, seal The Silent Watch before the day starts, keep Class instinct, Balanced and retreat with one hero left, and advance four blocks to Tuesday dawn. All four start rested.

| Opening company | Fights | Guild wins | Win rate | Mira fell before acting |
| --- | ---: | ---: | ---: | ---: |
| Three mercenaries | 1,591 | 951 | 59.8% | 10.7% |
| Four mercenaries | 6,687 | 2,743 | 41.0% | 34.1% |
| Five mercenaries | 1,722 | 417 | 24.2% | 50.2% |
| **All postings** | **10,000** | **4,111** | **41.1%** | **33.1%** |

- **Stance alone barely moves the result.** Repeating the same fights gives 40.4% on Bold and 41.5% on Cautious. Even the three-mercenary group falls short of the owner’s target.
- **Initiative is especially hard on Mira.** With no enemy ahead of her, she always gets a turn. With four enemies ahead of her, she fell before acting in 1,056 of 1,657 trials. Across all trials at least one hero went down before taking a turn in 3,745 fights.
- **The current loss signal needs context.** 5,884 fights ended in a policy withdrawal and five in another unsuccessful outcome. “Withdrawal” means the retreat threshold was reached. The current model has no permanent deaths.
- **A weak back line is exposed.** [Battle.cs](../../Unity/Assets/Guild/Simulation/Battle.cs) allows every attacker to target anyone. Several roles favor casters or low current HP. Mira starts with eight HP. A Fighter intercepts only for an ally who is already wounded, and a Cleric can heal only a conscious ally. The animated run across the clearing imposes no movement cost. These mechanics suggest a way to improve survivability. They do not establish what a new rule’s win rate would be.

## Three openings for the same quest

****Broken Wall** is the standard opening. All variants keep the lantern objective. Each offers a freshly generated company with one level 2 mercenary and the others at level 1. The board shows their classes and levels.

| Setup | What the guild sees | What it tests |
| --- | --- | --- |
| **Broken Wall** | The guild starts behind staggered stone cover. Three mercenaries defend the lantern, one on a flank. No enemy has a clear one-move melee route to the starting back rank. | Can the party protect Mira and get her into the fight? |
| **Split Patrol** | Four mercenaries start in two separated pairs. All act from round one. | Can the party focus on the nearest pair before the other pair closes? |
| **Crossfire** | Five mercenaries cover two lanes divided by a fallen tree. Mark the notice dangerous. | Can the heroes spread out, use cover and rescue someone across a firing lane? |

**Camp in this trial.** Restore limited uses after a full night at camp. Time spent travelling through a night does not count. Keep the four home recovery blocks after defeat. Injury recovery and replenishing limited abilities are separate checks. A fresh spellbook alone cannot clear an injury.

## Approaches considered before implementation

| Option | Visible change | Tradeoff |
| --- | --- | --- |
| **A · Hold the line** | Persistent hex positions. Require adjacency for melee, check range and sight for ranged attacks, use rocks as cover and let a defender block a rush. Keep the current lantern objective. | The front rank can protect Mira before she has acted. Approaching takes time and the AI needs a route around blocked lanes. |
| **B · Counterplay** | On top of A, show a dangerous attack one turn ahead. If a mercenary aims a volley, heroes can spread, shelter or disrupt it automatically. | Easier to see a team anticipate a threat. Reserving actions and handling competing reactions take additional work. |
| **C · Race for the lantern** | Mercenaries patrol separate routes. Heroes could isolate a group, take the lantern and escape before reinforcements arrive. | Stronger objective variety. This changes G57, so it would need approval or a separate posting. |

**Recommendation.** Start with A and test B later on veteran enemies. Let the first job teach positioning by placing a broken wall and an open flank near the guild’s approach. Apply the same class rules at equal level. A mirrored upgrade gives both sides better attacks and rescues, so it cannot by itself promise the desired win rate.

### How a turn works

Use the six neighbors of each hex for movement. Each unit has one occupied hex. Spend a movement allowance along a legal path and take an action in initiative order. Evaluate clear lines, cover, danger, potential rescues and the standing priority. A melee hero cannot strike through an occupied hex. A ranged hero can move to find a clear lane. Keep the endpoint after the attack. The route, destination and roll belong to the simulation. The 3D view follows those facts even if the player joins mid-turn.

**Rescue trial.** Give a fallen hero one full cycle of initiative so a late-acting ally has the same chance as an early one. An adjacent ally can spend its action on first aid. A Cleric can use a ranged heal with a clear line. Try one rescue per hero per fight to bound repeated knockdowns. A viable rescue gets a chance before automatic retreat. If nobody is standing, the fight ends. A failed rescue takes the hero out of this fight. Keep the existing recovery rule after defeat. These limits are proposals.

## Formations at the guild

The standing orders show the selected formation and its tradeoff. Front-line roles claim legal starting positions first. Heroes then adapt to actual ranges and obstacles.

| Formation | Starting behavior | Vulnerability |
| --- | --- | --- |
| Protect Casters | Keep a defender between the nearest approach and the casters. Give the Cleric a path to both ranks. | A fast flank can pull the defender away. |
| Shield Wall | Anchor the strongest front line on a narrow approach. Keep ranged allies behind the line. | A tight group is vulnerable to area spells. |
| Spread | Start apart with clear firing lanes and enough space to avoid a single blast. | Rescuers may have farther to travel. |

## The party’s first repertoire

The [field manual](../../Unity/Assets/Guild/Presentation/QuestSkills.cs) and combat AI read the same [catalogue](../../Unity/Assets/Guild/Simulation/HexField.cs). Everyone can use a basic attack or cantrip and first aid. In the trial the first two powers cost one charge each and the third costs two. A full night at home refills two, three or four charges depending on level.

| Class | Level 1 | Level 2 | Level 3 |
| --- | --- | --- | --- |
| Fighter | Shield bash | Hold the line | Bastion |
| Cleric | Heal | Sanctuary | Radiance |
| Rogue | Flank | Cut pursuit | Shadow strike |
| Wizard | Ice lance | Binding frost | Blizzard |
| Ranger | Marked shot | Pinning shot | Hail of arrows |
| Barbarian | Rage | Break through | Earthshaker |

A reachable rescue comes first. Heroes can move for a clear shot, take cover, guard a lane or use a basic attack to finish a weak enemy. Area powers can protect allies or restrict enemies around the target. The journal explains the decision and roll. The camera reads the recorded path and area from that turn. Switching views cannot reroll it.

XP, costs, the level 3 ceiling, rescue limits and encounter timing are provisional. Further playtests should examine how quickly the party outgrows Broken Wall and whether the harder postings pay enough for the shifts they cost.
