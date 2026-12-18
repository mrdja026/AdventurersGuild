# The Silent Watch · hex combat study

**Planning only.** This study follows the first quest playtest. The shipped game and its saves remain unchanged.

## Decisions from both interviews · G59–G66

- Aim for roughly three wins in four for a rested starting party on Balanced. Clearly mark dangerous postings. This target describes many battles, never a guarantee in an individual fight.
- Unlock the full class repertoire as each hero levels. Heroes choose abilities and spells themselves. Guild policy can shape priorities before departure. The manager has no combat controls.
- At zero HP allies can save a hero with healing or first aid before the hero is out for the fight. No permanent death.

- Keep the existing 3D clearing. Reveal subtle hexes when someone moves, highlighting their real path, cover and spell footprint.
- Choose a formation at the guild. Heroes choose their own starting hexes and all movement. No manual placement or movement commands.
- Basic attacks and cantrips are unlimited. Strong spells and martial abilities have limited uses that return at camp.
- Equal-level mercenaries have the same class skills and follow the same rules. Vary composition, levels and starting positions to tune the opening.

## What the current game does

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

**Recommended first test — Broken Wall with Protect Casters.** These are untested setups from the post-interview review. The lantern objective stays the same. The standard opening gets its own target. List harder variants separately and show their danger before dispatch.

| Setup | What the guild sees | What it tests |
| --- | --- | --- |
| **Broken Wall** | The guild starts behind staggered stone cover. Three mercenaries defend the lantern, one on a flank. No enemy has a clear one-move melee route to the starting back rank. | Can the party protect Mira and get her into the fight? |
| **Split Patrol** | Four mercenaries start in two separated pairs. All act from round one. | Can the party focus on the nearest pair before the other pair closes? |
| **Crossfire** | Five mercenaries cover two lanes divided by a fallen tree. Mark the notice dangerous. | Can the heroes spread out, use cover and rescue someone across a firing lane? |

Proposed camp rule for testing G65 with G58. Restore limited uses after a full night at camp. Time spent travelling through a night does not count. Keep the four home recovery blocks after defeat. Injury recovery and replenishing limited abilities are separate checks. A fresh spellbook alone cannot clear an injury.

## Three approaches to combat

| Option | Visible change | Tradeoff |
| --- | --- | --- |
| **A · Hold the line** | Persistent hex positions. Require adjacency for melee, check range and sight for ranged attacks, use rocks as cover and let a defender block a rush. Keep the current lantern objective. | The front rank can protect Mira before she has acted. Approaching takes time and the AI needs a route around blocked lanes. |
| **B · Counterplay** | On top of A, show a dangerous attack one turn ahead. If a mercenary aims a volley, heroes can spread, shelter or disrupt it automatically. | Easier to see a team anticipate a threat. Reserving actions and handling competing reactions take additional work. |
| **C · Race for the lantern** | Mercenaries patrol separate routes. Heroes could isolate a group, take the lantern and escape before reinforcements arrive. | Stronger objective variety. This changes G57, so it would need approval or a separate posting. |

**Recommendation.** Start with A and test B later on veteran enemies. Let the first job teach positioning by placing a broken wall and an open flank near the guild’s approach. Apply the same class rules at equal level. A mirrored upgrade gives both sides better attacks and rescues, so it cannot by itself promise the desired win rate.

### What a turn could look like

Use the six neighbors of each hex for movement. Each unit has one occupied hex. Spend a movement allowance along a legal path and take an action in initiative order. Evaluate clear lines, cover, danger, potential rescues and the standing priority. A melee hero cannot strike through an occupied hex. A ranged hero can move to find a clear lane. Keep the endpoint after the attack. The route, destination and roll belong to the simulation. The 3D view follows those facts even if the player joins mid-turn.

**Rescue trial.** Give a fallen hero one full cycle of initiative so a late-acting ally has the same chance as an early one. An adjacent ally can spend its action on first aid. A Cleric can use a ranged heal with a clear line. Try one rescue per hero per fight to bound repeated knockdowns. A viable rescue gets a chance before automatic retreat. If nobody is standing, the fight ends. A failed rescue takes the hero out of this fight. Keep the existing recovery rule after defeat. These limits are proposals.

## Formations to try at the guild

The folio could show a small sketch and a one-line tradeoff alongside the party. A formation expresses intent. Heroes claim legal starting hexes to fit that intent and adapt if separated. All three examples are proposals.

| Formation | Starting behavior | Vulnerability |
| --- | --- | --- |
| Protect Casters | Keep a defender between the nearest approach and the casters. Give the Cleric a path to both ranks. | A fast flank can pull the defender away. |
| Shield Wall | Anchor the strongest front line on a narrow approach. Keep ranged allies behind the line. | A tight group is vulnerable to area spells. |
| Spread | Start apart with clear firing lanes and enough space to avoid a single blast. | Rescuers may have farther to travel. |

## The party’s first repertoire

**Illustrative, pending review.** Give every hero a useful opening turn. Basic actions stay available. New levels expand the set the hero can choose from. The guild’s existing plan for a choice of class perks can modify how a hero specializes without forcing the player to pick spells for each encounter.

| Hero | Early choices | What a later level could add |
| --- | --- | --- |
| Milos · Fighter | Strike, shield an adjacent ally, brace a lane | **Hold the line** stops a foe trying to slip past into the back rank. |
| Iva · Cleric | Sun bolt, ward an exposed ally, heal or rescue | **Sanctuary** creates safe ground for a rescue. |
| Vuk · Rogue | Dagger, flank, disengage | **Cut pursuit** lets Vuk slow an enemy closing on Mira. |
| Mira · Wizard | Frost bolt, a short protective ward, step out of a threatened hex | **Binding frost** slows a cluster of enemies. Avoid friendly targets. |
| Tara · Ranger | Shoot, mark a threat, move to a clear firing lane | **Pinning shot** limits movement on the target’s next turn. |
| Bora · Barbarian | Greataxe, rage, shove an adjacent foe | **Break through** opens a blocked lane to a threatened ally. |

**Proposed ability decisions.** Check legal targets and remaining uses first. Favor a viable rescue, a way to avert an imminent knockout or a decisive attack over routine damage. Prefer a cantrip when a stronger spell would have the same effect. Reserve a limited use for a credible emergency when possible. Never spend a charge without a legal effect. Resolve competing rescues in initiative order and recompute after each action. Record the hero’s reason and remaining uses in the journal. A new round, a camera change or reloading cannot restore charges.

**Example from the clearing.** A mercenary rushes the shortest path to Mira. Milos braces at the gap between a rock and the lantern. The mercenary must engage him or walk around the rocks. Mira sees two foes sharing a lane and casts Binding frost. If Vuk drops, Iva steps into cover and helps him up. A short journal line explains the choice, such as “Iva crossed two hexes to reach Vuk. First aid saved him before time ran out.” There is never a prompt for the guild manager.

## What to test before changing the opening job

1. Run the shipped setup, then hex positions alone, then the expanded repertoires and rescue, then any opening-job adjustments. Compare the same 10,000 seeds and a separate unseen batch. Report win rates by risk and enemy count as well as the overall result.
2. Track how often a hero drops before acting, how often a rescue succeeds, party withdrawals, total defeats, fights ending at the turn limit, time away and missed shifts. Check for repeated healing loops. A change that only makes combat take longer is not enough.
3. Verify paths never cross blockers, melee requires reach, occupied hexes remain unique, and a hero cannot cast through solid cover. Neither moving extra hexes nor rescuing the same ally repeatedly should farm progress. Keep travel and attack time on the shared clock.
4. Compare saved and resumed combat with continuous observation and unattended play at different speeds. Routes, spent abilities, rolls, health, rewards and the arrival block must match. Inspect the journal for understandable choices and no future outcomes.

The shipped build has attributes and practice progress. Class levels, combat experience, a full ability catalogue, and spending and restoring abilities need implementation. The interview has not authorized a gameplay change in this round.
