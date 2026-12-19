# Adventurers’ Guild — Game design document

**Design draft 0.3, 18 December 2026**  
Working name only. The final title is open.

## 01. The guild you run

You run a fantasy guild from behind the scenes. Hire an unusually gifted fighter and you still have to decide how to spend her Tuesday. She could train with a shield, earn the price of a sword at the timber yard, or escort the only cleric who can keep your expedition on its feet.

**The central decision is who gets to do what with the next block of time.** The player sets a weekly routine, assembles parties and watches people carry out those plans in a continuous isometric 3D world. Adventurers keep their identities through every setback. Nobody dies permanently.

**Starting guild.** Six adventurers and two recruiters. A Fighter, Cleric, Rogue and Wizard fill the four active slots. A Ranger and Barbarian start in reserve. All six base attributes grow through use and cap at 20. See section 12.

### The recurring loop

| Moment | Player decision | What changes |
| --- | --- | --- |
| Scout | Where should a recruiter look? | A shortlist arrives with notes and estimates of potential. |
| Plan | Who works, trains or travels? | Gold, skill growth, attributes and expedition readiness compete for the same hours. |
| Equip | Who needs a new weapon or someone else’s find? | Each hero carries individual items and chooses their own armor. |
| Explore | Which posting suits the party, and how should they prepare? | Heroes follow guild policies autonomously. The player can watch them or keep running the hall. |
| Review | Pick a perk, change a routine or recover lost gear. | The roster advances even when a party comes home injured. |

### How to read this design

**Confirmed** rules come from the design conversation. **Proposed** rules and examples are implementation candidates that can change after testing. All names, numbers and sample content in examples are illustrative. An open decision has a question ID and a literal **[Blank]** in section 16. Keep these decisions configurable until answered.

**Start coding** with the playable example in section 08. Sections 09 and 10 describe the state, build order and checks. Section 11 maps the player’s decisions to the interface.

## 02. Recruitment and hidden motivation

**Confirmed.** Send a recruiter to a place in the world. They return with candidates, scouting notes and an estimate of each candidate’s potential. The player chooses whom to hire and who travels together.

### What a scouting report can tell you

**Example report — Dara, Fighter.** The recruiter watched her at the riverside yard. “She picked up the shield drill in two attempts. I only saw one practice.” Estimated potential is high. Her ambition is to hold the line for an ally. Her Strength score suggests she could also earn gold hauling timber.

| System | Design rule | Observable evidence |
| --- | --- | --- |
| Attributes | Strength, Dexterity, Constitution, Intelligence, Wisdom and Charisma supply modifiers. | The sheet shows progress, the base score and its modifier. |
| Potential | Influences learning speed, natural affinities and access to exceptional abilities. It never sets a personal level ceiling. | Recruiters estimate talent. Skill history shows actual development. |
| Ambition | An individual skill interest increases learning per drill. | The schedule can flag a session that advances the goal. |
| Motivation | Hidden traits such as laziness or low determination can undermine promise. | The player sees outcomes. No trait name, hidden score or diagnostic tooltip appears. |
| Morale | Provides bonuses to the adventurer. | Show the active bonus and its effect. |

### Playable character evidence · G71–G78, G80

Read a recruit’s first impression and observe their choices. A hero favors one skill. Matching practice earns more skill points per drill. Time spent in practice develops the associated ability. The roster and training pages report completed drills. The illustrated chronicle records memorable choices, rescues, learning and level gains. Follow a person’s name to their page. The current trial pairs two unlinked friends after a rescue. This note has no mechanical effect.

Morale carries across days. Favorite practice, victories and rescues can lift it. Defeats and overdue personal pay can bring it down. High morale helps attack rolls when a majority of the company stands. Low morale reduces training effort and leaves ordinary rolls at base value.

### Example of hidden effort

Separate the rate of learning from time spent practising. A gifted recruit can learn quickly during focused practice yet finish fewer drills. Show completed drills across comparable sessions. Exclude missed sessions due to travel and injury from this comparison. Section 13 covers mentoring. Q04 covers tuning.

**Example.** Dara completes six drills and earns 12 skill progress. A steady peer completes ten and earns 10. If Dara later completes only four, she earns eight. The player has evidence to act on without seeing a private personality label.

## 03. The weekly schedule

**Confirmed.** Repeat four blocks every day of a seven-day week. They are morning, afternoon, evening and night. The player picks training subjects, assigns paid work suited to skills and assembles expedition parties. The shared clock supports pause, 1×, 2×, 5× and 10×. Idle progress happens while simulated time runs. Closing the game does not advance the world.

**Confirmed activity access (G23).** Any hero can try any paid job or training subject. Classes have advantages in their specialties. Every hero has access to twelve jobs and twelve subjects in the courtyard. The [playtest notebook](Balancing.MD) tracks training and recruitment outcomes.

### Camp and daily orders · G34–G37

**Confirmed.** Physical and mental fatigue affect work receipts and training. A daytime break helps, a night spent at camp clears fatigue, and extreme exhaustion forces rest. Night orders remain available. End Day lets the player send the guild to camp for one night while keeping the repeating plan. Work already underway finishes. The guild pays its bills once and pauses at the morning report after an explicit End Day. Ordinary playback continues automatically.

Riverside posts finite daily openings, with more common labor than skilled work and occasional changes announced in advance. All four blocks share that supply. Resolve absence and exhaustion before assigning jobs. Earlier shifts take priority. Prefer a matching specialist on simultaneous requests, then use the adventurer's stable ID. Unavailable work leads to a chosen practice or rest, defaulting to rest. Apply only the actual activity's fatigue and rewards. Keep the weekly order.

**Playtest.** See [camp and work](planning/CAMP-AND-WORK.md) for the Body and Mind thresholds, Constitution bonus, sponsors, late barge and calendar. Preserve the actual underway choice across saves. Fatigue is visible and separate from private determination. The scripted gate exercise applies only before the first real dispatch. Defeat requires a day of recovery. Expedition strain and the effect on ordinary work are playtest values.

### Example weekly template

| Adventurer | Monday morning | Monday afternoon | Tuesday morning |
| --- | --- | --- | --- |
| Dara, Fighter | Timber job | Shield practice | Forest expedition |
| Iva, Cleric | Heal townspeople | Restoration practice | Forest expedition |
| Vuk, Fighter | Sword practice | Timber job | Timber job |

**Confirmed overrun rule.** If a party returns halfway through the afternoon, skip the afternoon session. Resume at the evening block if eligible. Do not queue missed work, pay for it or award practice progress. Keep the weekly template.

### Proposed schedule processing

1. Keep the recurring template separate from each dated occurrence. Preview conflicts across the whole party before dispatch.
2. At a scheduled start, check the actual location and availability of the person. Someone still on the road cannot work at the timber yard.
3. Record a skipped occurrence with a readable reason. A completed occurrence can award gold or progress only once, even after a reload.
4. Process every crossed boundary in order at high speed. For an exact tie, finish arrivals and recovery before checking starts. Then evaluate eligibility.
5. Preserve the template after a one-off change. Let the player copy a useful week across compatible recruits.

### A decision worth testing

If guild work always earns more than adventuring, the safest strategy is to stay home forever. Track how often the player chooses to leave a profitable shift empty for a training session or a trip. Travel timing and clashes with departures need Q02.

## 04. Guild treasury, weapons and personal loot

**Confirmed.** Copper, silver and gold share one treasury. Each adventurer may work one paid shift per day. The remaining blocks allow training or rest. Paid work grants relevant attribute progress. The guild pays a daily wage and a share of each worker's receipts, plus meals, lodging, repairs and guildhall maintenance. Arrears take priority over recruitment. The Riverside market sells personal tools for specific practice skills. See G25–G32 and [Riverside](planning/RIVERSIDE.md).

**Equipment direction.** The player buys weapons and can buy armor. Adventurers choose armor from their own finds and the gear assigned to them. The player can reassign loot.

### Proposed first economy

| Transaction | Input | Result |
| --- | --- | --- |
| Timber shift | A qualified worker spends a block at the yard. | The employer pays in coin. The guild does not need a timber stockpile. |
| Clinic shift | A healer spends a block treating locals. | The town pays in coin. The healer is unavailable for an expedition during that block. |
| Purchase | The player selects an item and recipient. | Check funds, deduct once and put one item in the recipient’s inventory. |
| Transfer | The player selects an owned item and a recipient. | Move that exact item and reevaluate armor for affected holders. |

### Ownership and use are separate

**Example.** Iva finds a mail coat. It stays in her pack until she chooses to wear it or the player gives it to Dara. When the coat changes hands, Iva cannot keep its armor bonus. Dara may keep her current armor if the coat is unsuitable. A transfer is never a forced armor choice.

**Proposed armor rule.** Compare compatible pieces by effective armor class for this wearer. Keep the current piece on ties. Show a short explanation such as “Kept leather because it allows her full Dexterity bonus.” Leave special effects and weight out of this comparison until there is a reason to value them.

### Protect expedition history

Track where an item came from separately from who currently carries it. A new find remains at risk throughout its expedition, even if someone equips it. Gear carried out from home stays safe on defeat. Q05 covers transfers and weapon control. Q06 covers the recovery of previously dropped items. Q07 covers the wider economy.

## 05. A continuous world worth watching

**Confirmed.** The guild, workplaces, scouting destinations and encounters share a continuous world. The camera looks down on atmospheric low-poly 3D scenery from an isometric angle. The guild master has no physical avatar. The player can watch ordinary work or follow adventurers into small encounters.

### Proposed first walkable route

Start with the guild on a river bend. A lane passes the clinic and the timber yard, crosses a bridge and ends at a forest clearing. A recruiter can visit a settlement along the road. The clearing has room for a small fight and a recognizable landmark where a party could leave lost equipment.

| Place | What the player needs to see | What the player hears |
| --- | --- | --- |
| Guild hall | Departing parties, returning heroes and an open practice yard | A hearth, muted voices and wooden practice shields |
| Workplaces | A worker reaches a station and begins the right activity | Axe blows from the yard, low conversation at the clinic |
| Road and bridge | The formation, destination and distance left to walk | Boots change from dirt to planks. Water grows louder near the bridge. |
| Clearing | Readable silhouettes, an incoming attack and a recoverable pack | Birds recede under a short combat cue. The forest returns afterward. |

### Proposed camera and sound behavior

Select a roster entry to follow that person. Drag away to inspect another place. Keep a small return-to-party control available. Avoid snapping the camera to routine reports. Opening a report should take the player to the relevant person or site on request.

Keep ambience at natural pitch across game speeds. Limit repeated footsteps, axe strikes and hit sounds at 10×. Reserve the full dice sound for a roll the player is watching. Provide separate ambience, music, effects and interface volume controls.

**Continuity check.** Watch a worker in the yard while the party crosses the bridge. Return the camera to the party. Their position, encounter outcome and loot must agree with elapsed game time. Camera visibility cannot decide which actions resolve.

## 06. Autonomous encounters and d20 rolls

**Playable hex encounters · G59–G67.** Keep the 3D clearing. Show subtle hexes for movement, cover and spell areas. The guild picks a formation at home. Heroes place themselves and choose from their full level-appropriate repertoires. Basic attacks and cantrips are unlimited. Camp restores limited spells and martial powers. At zero HP, a teammate can attempt healing or first aid. Human mercenaries use the same class rules at equal level. Aim for about 75% wins for rested starters on Balanced through visible enemy composition, levels and positioning. Flag dangerous postings. See [the encounter study](planning/HEX-ENCOUNTERS.md) for measurements across Broken Wall, Split Patrol and Crossfire.

**Confirmed design · G46–G53.** The player manages the guild. On expedition the player is strictly an observer. A posting starts with the four active heroes. At the guild, swap reserves, set a stance, individual priorities and a retreat policy. Remember those preferences between quests. Heroes at home follow their schedules.

Once dispatched, the party selects its own actions, targets, abilities, reactions and retreats. Watch the full 3D battle at any point, read the journal or return to the guild. The game never prompts for a combat decision. Future changes to guild policies cannot alter a trip underway. Viewing a hero or a die roll has no effect on the outcome.

Connect postings into expandable campaigns. Use short returns after ordinary quests. An epic score accompanies the victory or defeat homecoming after a finale. If the bell tower falls, a rescue posting offers a chance to bring survivors home, recover lost finds and earn a different ending. See [the quest board plan](planning/QUEST-BOARD.md) for the interview decisions, proposed staging and checks. The first posting is playable. Story links and scored finales remain planned.

**First expedition · G54–G58.** The Silent Watch sends four heroes out at next dawn to recover a lantern from three to five human mercenaries. Each company draws its own mix from the same starting profiles as the heroes. Duplicate classes are possible. Risk and missed shifts are estimates. Observe from the animated clearing or read the journal. Victory earns guild coins. A loss allows another attempt after a full day of recovery at home.

### Resolve an action in this order

1. The hero chooses an action and target from class behavior, the situation and standing priorities. Establish the governing ability, proficiency and target number before rolling.
2. Calculate the ability modifier with **floor((score − 10) / 2)**. For example, 9 gives −1, 16 gives +3 and 20 gives +5.
3. Roll a d20. With advantage use the higher of two dice. With disadvantage use the lower. Add the ability modifier, applicable proficiency and situational bonuses.
4. Compare the total to armor class for an attack or the difficulty class for a check. Meeting the target succeeds. Explain relevant morale bonuses and fatigue penalties. Determination remains private.
5. Resolve any eligible hero reactions automatically. Apply consequences once. Record enough detail to explain the result afterward.

### Worked example — Vuk spots a spell cord

Milos holds the line as a shaman begins a spell. Vuk favors disruption. He spots the spell cord and tries to cut it. His check is **10 + 3 Dexterity + 2 proficiency + 1 morale − 1 Body fatigue = 15** against difficulty 15. He cuts the cord.

**Proposed comparison.** Repeat the same fixture without the morale bonus. The total is 14. The spell resolves once, the log explains the miss and the battle continues. The player can read both results afterward. Q03 covers possible automatic abilities.

### Proposed starting behaviors

| Class | First priority | Otherwise |
| --- | --- | --- |
| Fighter | Intercept an enemy threatening a vulnerable ally. | Engage a reachable threat and hold its attention. |
| Cleric | Heal an ally in immediate danger if able. | Support the front line or use a basic attack. |

**Keep the fight readable.** Show a decisive action and its consequence in the battle view. Keep the dice, target, modifiers and reasoning available in the journal. Act in d20 initiative order. A natural 1 misses and a natural 20 is a critical hit. The prototype doubles the damage dice on a critical. Q08 covers tuning.

## 07. Growth, defeat and recovery

**Confirmed.** Adventurers keep traditional classes. Adventuring earns experience. At each level the player chooses one of three class perks. Training improves skills and relevant attributes. Meaningful expedition attempts also develop attributes, even on failure. Paid jobs give a smaller gain. Ambitions influence training, morale grants bonuses and potential shapes how someone develops.

**Playtest 01 · G87–G88.** The trial covers levels 1–5. Every returning party member earns XP. Class powers unlock automatically. At home the manager chooses one of three random class feats at each of levels 2–5. The book calls these perks. A sixth perk joins each class pool at the third pick. Choices are distinct and exclude owned perks. Declined options may reappear. The seed, hero identity and prior choices reproduce pending draws on reload. See [the playable catalogue](../Unity/Assets/Guild/Simulation/Perks.cs).

New heroes start with the [class standard arrays](https://www.dndbeyond.com/sources/dnd/br-2024/creating-a-character). Our adaptation turns the starting increases and [level 4 improvement](https://www.dndbeyond.com/sources/dnd/br-2024/feats) into limits on growth earned through work, training and expeditions. At levels 1–3 each score can gain two points with three increases shared across all six. At levels 4–5 the cumulative limits rise to four per score and five shared. The ordinary maximum is 17, then 19. Existing higher scores survive. At the cap further practice can still improve the associated skill.

**Training progression · G92–G97.** With three sessions a day and nightly rest, the typical specialist reaches +1 in 3 weeks and +2 in 8 weeks total. At level 5 the next step takes another 7 weeks. The trial uses cumulative thresholds of 756, 2,016 and 3,780 skill points. No points accumulate beyond the current cap. With excellent support, +2 takes around 5–6 weeks. Sustained poor conditions can stretch it to 16 weeks.

**Heroes → Development Journey** shows weekly bars of earned scores and ranks. Weekly details show sessions, drills and skill points. Dated milestones link back to their week. **Level tree** shows only earned levels. Each branch records the expedition, automatic power, and the feat and date when chosen. Pending choices remain on the Perks page at home. Upgrading once retains completed gains, resets partial skill and ability progress and begins the chart from verified current values.

**F2 → Editor** allows temporary changes to levels, scores, skill ranks, progress, class feats, morale, motivation, ambition and mentorship. The selected level governs all limits. Numeric development edits and feat changes start a new trial history. No edits after sealing an expedition. Direct choice of feats and the motivation display are confined to trials.

The training meters stop at +2 at levels 1–4 and +3 at 5. These meters are separate from combat proficiency, which follows the [level table](https://www.dndbeyond.com/sources/dnd/br-2024/playing-the-game). The XP thresholds of 100, 275, 500 and 800, charge counts and perk values remain provisional.

### Example Fighter level-up

| Offer | Trigger and effect | Why pick it? |
| --- | --- | --- |
| Riposte | After a successful block, make a counterattack. | Reward a fighter who holds the front line. |
| Cover | Intercept a strike aimed at an adjacent ally. | Protect a fragile party member. |
| Rally | When an ally falls low, grant a brief defensive bonus. | Help a group survive without immediate healing. |

**Combat personality · G71–G73.** Once the guild seals its policies, heroes act autonomously. In this trial a tie between equally useful attacking positions against the same target lets a hero venture farther or stay close to companions. After repeated rescues the hero learns to keep help within reach. Rescues and retreat policy retain precedence.

### What defeat changes

**Confirmed.** A defeated party returns injured. Injured adventurers cannot leave on another expedition. Equipment taken from home stays with its owner. New loot from the failed expedition remains in the world for recovery. There is no permanent death.

**Proposed recovery flow.** Leave a visible pack at the defeat site containing the exact lost item instances. Show the contents and location in the report. A healthy party can travel there and collect them. If the whole roster is injured, the clock and recovery must still advance.

**Example.** A fighter enters with a purchased sword, finds a mail coat and equips it. After defeat, the sword comes home and the coat is in the pack. Remove the coat’s armor bonus immediately and choose again from what remains.

**Open details.** Q06 covers recovery rules and a second defeat. Q09 covers injuries and restrictions on work. Q10 covers XP, growth rates and bonuses at the cap.

## 08. First playable scenario

The gold-only numbers in the original example below are historical. See the [Prototype 0.2 playtest notebook](Balancing.MD) for current comparisons.

**Proposed test fixture.** Follow one recruit from scouting to a failed expedition and a successful recovery. Use fixed rolls and short travel times. The following values exist only to make mistakes visible during development.

### A week at the river guild

| Step | Player action | Expected result |
| --- | --- | --- |
| 1. Scout | Send a starting recruiter to the riverside settlement. Hire Dara, a Fighter. | Her estimated potential and observation notes appear. Her hidden motivation stays private. |
| 2. Earn | Start the test ledger after hiring with 30 gold. Assign Dara to timber work for 12 and Iva to healing for 8. | Both shifts complete. The balance is 50 gold. |
| 3. Equip | Spend 20 on a sword for Dara and 10 on leather armor. | The guild has 20 gold. Dara chooses the leather if it is her best compatible piece. |
| 4. Train | Schedule shield practice, then place Dara alongside Iva, Vuk and Mira before dispatch. | Practice advances Dara’s shield skill and Strength. The party sets off together. |
| 5. Explore | Follow the party or stay at the guild. They find a coat and face the shaman at the clearing. | In this scripted loss Vuk misses as in the comparison above. The party returns injured. The coat stays at the clearing. |
| 6. Return | Let the return overlap a paid shift. Attempt an immediate redeployment. | The missed shift pays nothing. Injured heroes are ineligible until recovered. The ledger still shows 20. |
| 7. Retrieve | After recovery, revisit the clearing, win and retrieve the coat. For this test, set Dara’s XP just below the next level before this fight. | One coat returns. Dara receives exactly three perk offers. Pick one and observe it in the next fight. |

### What makes this a useful prototype

Ask the player why Dara trained less than expected, where the coat went, and who should take the next paid shift. If they can answer those questions using the world and the reports, the simulation is communicating its decisions. If they cannot, improve the feedback before adding more classes or locations.

## 09. Simulation data and save state

**Proposed implementation.** Start with one authoritative simulation clock. A weekly schedule describes intent. A dated activity records what happened. The renderer reads that state. A distant hero can use a cheaper walking animation without changing the timing of the trip.

| Record | Minimum information to preserve |
| --- | --- |
| Guild and clock | Current simulation time, speed, gold, roster, recruiters, staff schedules and a ledger keyed by transaction ID. |
| Adventurer | Stable ID, class, six base scores, six progress balances, skills, level, XP, selected perks, pending offers, ambition, morale, injury, position and current activity. |
| Private development | True potential, affinities, motivation and mentor days per pair. Build a separate public view with estimates, visible traits and recorded outcomes. |
| Recruiter and report | Recruiter ID, destination, trip phase, candidate IDs, estimates, observations and hire status. Hiring preserves the candidate’s identity. |
| Weekly block | Person, weekday, start, end, activity type, subject and destination. Each dated occurrence tracks its status, reason and settlement. |
| Expedition | Campaign and posting IDs, party IDs, policies at departure, route, current location, encounter, departure time, phase, finds, settlement and return report. |
| Item and lost pack | Unique item ID, origin trip, current holder or world pack, equipment slot and compatibility. A pack records location and remaining item IDs. |
| Autonomous action | Actor, reason, target, ability, dice, modifiers, threshold, automatic response, committed outcome and whether effects were applied. |

### Boundaries that prevent common bugs

**One person, one place.** An adventurer can have many future assignments and only one current physical activity. A returning party is still away until it arrives. Injury eligibility is separate from location.

**One item, one holder.** Equipment slots reference carried items. Moving an item clears invalid slot references before computing bonuses. Collecting a pack twice cannot duplicate its contents.

**One outcome per event.** Save settled opportunity IDs for attribute gains and mentoring credit. Persist pending decisions and random state. Loading a save cannot reroll a candidate, duplicate pay, deal damage twice or refresh a perk offer.

## 10. Build order and acceptance checks

**Proposed implementation sequence.** Start with a small test scene and a simulation you can run without rendering. Keep formulas and sample values in editable definitions. A larger world can wait until a single week is interesting to manage.

| Milestone | Deliverable | Pass condition |
| --- | --- | --- |
| 1. A working week | Clock, four daily blocks, roster, two jobs, a drill, six attribute balances and a ledger. | Compare pay and growth at 1× and 10×. A gain that takes a score from 19 to 20 must never push it to 21. |
| 2. A promising recruit | One recruiter route, two candidates, a party mentor and one retired specialist. | Identity persists. Only shared activity builds habits. Coaching affects skill progress once. |
| 3. A walkable route | Guild, workplaces, bridge, clearing, party travel, follow camera and local sound. | You can follow the trip without a scene change. Looking elsewhere leaves travel time unchanged. |
| 4. A readable fight | Four heroes, a small enemy group and a read-only battle view. | A tie succeeds. Watching, leaving and rejoining the battle produce the same outcome as unattended play. |
| 5. A costly defeat | Personal gear, automatic armor, a lost pack, injuries and recovery. | The section 08 scenario ends with one recovered coat, no missing original gear and the correct ledger balance. |
| 6. A better second trip | XP, a saved perk choice, a return trip and a weekly report. | Reload before selection. The same three offers appear. Exactly one chosen perk changes the next encounter. |

### Additional regression checks

- Return late on Sunday and cross into Monday at 10×. Skip the missed occurrence and keep next week’s template intact.
- Transfer equipped armor. Only the new holder may gain its benefit. Check tooltips, combat calculations and reload behavior.
- Save mid-battle. Restore the same rolls and verify a single outcome without any player input. Editing future policies cannot change the expedition underway.
- Leave the full roster injured with zero gold. Confirm the player has a way back into the game.

## 11. The player’s controls

**Book motion and assignment feedback (G43–G44).** Turning a chapter lifts a sheet at the spine, with the previous and next spreads printed on opposite sides. Drafts, conflicts, confirmed orders, cancellations and reversals use distinct labels and ink. A sealed order bears the hero’s initial. A dated receipt ties it to the roster when the player returns. Reduced motion preserves those cues. Rendering a turn or stamping an order never advances the clock or decides the outcome.

**Book sounds (G45, G69).** Hear the binding open and close, paper lift, the nib scratch in a new draft and the signet press into wax. A short stroke crosses out a cancelled or reversed order. A conflict earns a light tap. The roster receipt stays silent. Page sounds can be silenced separately. The volume of the book and dice, music level and book motion are independent preferences.

**Gameplay music (G68).** [Lanterns on the River](../Music/README.md) plays quietly behind the journal and title screen. The courtyard and Training chapter share a folk dance. Drums, horns and wordless voices enter when the player watches a fight. An encounter running in the background leaves the current arrangement alone. All three arrangements share a pulse that continues through pauses and changes in simulation speed.

**Official game anthem (G85, G90, G91).** The owner approved the [MittenSong recording of Down, Down, Down, Down the Mitten](../Music/Down-the-Mitten.mp3). It opens with a female lead humming over harp. The low choir sings all four “down”s with her, then softens as she calls Mitten’s name. Brass and drums build to the final chorus. Hear it in the pause menu or when deliberately pausing in the courtyard, on Training or while watching a battle. Reading the journal stays quiet. Automatic clock stops keep the current view’s usual score.

**Implemented interface trial (G39–G42).** The guild book opens on the company’s daily roster. The courtyard also links directly to a standing adventurer and to Riverside. The linked pages share the selected adventurer and weekly block. Hero sheets display scores, modifiers, progress, fatigue and class specialties. A preview stage poses the same rigged miniatures as the courtyard. Practising in the folio has no effect on rewards.

Work and Training feed a weekly draft. Time holds in Week and during a visit to a merchant from Week. Sealing writes the assignment and its fallback together. The repeat date, competing shifts, availability and projected fatigue are visible before committing. The map indexes existing employers and tools. Its geography remains illustrative. The [player guide](Player-Guide.md) lists the controls. The broader views below describe later possibilities.

**Proposed interface.** Keep the world visible while the player makes routine decisions. Show the weekday, time, speed, gold and a count of unresolved choices. Selecting a person in the world or the roster opens the same profile. The player can always get back to the weekly plan.

| View | What it shows | What the player can do |
| --- | --- | --- |
| Guild roster | Class, level, ambition, morale bonus, current activity, location and next available time | Filter for healthy adventurers, compare two heroes or follow someone. |
| Recruitment | Recruiter location, destination, return estimate and scouting reports | Pick a destination, compare candidates and hire. |
| Weekly planner | One row per person, including staff. Show travel conflicts and results. | Set work, teaching, support or paired practice. Inspect missed shifts. |
| Character sheet | Six scores, progress sources, modifiers, traits, perks, gear and injuries | Choose a perk, inspect armor reasoning, purchase gear or reassign an item. |
| Quest board | Campaign, objective, route, party, readiness, schedule clashes and carried gear | Swap reserves, set standing policies and dispatch the party. |
| Expedition | Live 3D battle, current objective and a journal of actions, dice, modifiers and consequences | Follow a hero, read the journal or return to the guild. All combat actions belong to the heroes. |
| Guild reports | Income, missed sessions, observed progress, injuries and lost equipment | Jump to an affected hero, edit next week or locate a dropped pack. |

### Example end-of-day report

**Dara returned mid-afternoon.** She missed the timber shift and earned no pay. Earlier practice improved her shield skill and Strength. She is recovering and cannot join a party. The mail coat is still at the forest clearing.

**Attention rule to test.** Group ordinary updates in a report. Present a decision immediately only when its timing matters. Check that a player who stepped away can explain the guild balance, a missed shift and the location of lost loot without reading the combat log.

## 12. Organic attribute growth

**Confirmed core rule.** Every hero can develop each of the six base attributes up to **20 (+5)**. This ceiling applies equally to all classes and potential ratings. Relevant training and meaningful expedition actions earn progress even when a check fails. Paid work contributes a little. Every ability point requires equal practice time under G94. G87 applies the lower level-based limits during this trial. Levels still offer one of three class perks.

| Attribute | Focused training | Expedition opportunity | Paid work |
| --- | --- | --- | --- |
| Strength | Heavy shield drills | Force a jammed gate | Haul timber |
| Dexterity | Balance and footwork | Disarm a trap | Repair locks |
| Constitution | Endurance circuits | Endure a freezing crossing | Carry supplies |
| Intelligence | Study ancient scripts | Decipher a ward | Identify relics |
| Wisdom | Diagnostic practice | Notice an ambush | Treat townspeople |
| Charisma | Negotiation practice | Persuade a sentry | Mediate a dispute |

### Scoring for sustained practice · G94

A completed practice session grants eight ability progress, even at the skill cap. Every increase takes 168 sessions (1,344 progress) regardless of current score, drill count or ambition. A meaningful expedition attempt grants six progress and a relevant job grants two for a specialist or one otherwise. The shared and per-score limits still apply.

**Example.** A Cleric starting at 15 Wisdom can reach 16 after eight weeks of focused Healing. At the +2 skill cap, another eight weeks can bring Wisdom to 17 without banking any skill points toward +3.

### Prevent farming and double counting

**Proposed.** Bind progress to a hero, an opportunity ID and its governing attribute. Settle it once after reactions. Rerolling the gate, clicking it again, counterattacking repeatedly or loading a save cannot multiply the award. Count a real obstacle, once per character who meaningfully tackled it. No credit for watching, missing a session or repeating a trivial action.

**Test.** Keep the same reward for an honest failed check and a success. Confirm identical balances at 1× and 10×, including after reload. The sheet explains the activity behind each gain while keeping determination private.

## 13. Mentoring and determination

**Confirmed.** Hidden determination affects effort in context. Ambition, morale and practice partners matter. Shared expeditions and paired practice with a high-determination party mentor can build lasting habits. Simply sharing a roster does nothing. The mentor changes behavior while the recruit keeps their natural potential.

### Playable mentorship · G75–G77, G93

Assign a mentor to an apprentice on the hero page. Training together or going on an expedition together can build lasting work habits. For extra skill learning, both heroes must practice the same subject and the mentor must be at least one full rank ahead when the session begins. Otherwise the apprentice learns at the solo rate. A successful apprenticeship permanently improves future solo effort and lets the former apprentice teach others. See [the trial tuning](../Unity/Assets/Guild/Simulation/Habits.cs). The number of days remains provisional.

### Retired practice example from before G93–G94

| Factor | Test effect | Design intent |
| --- | --- | --- |
| Focused drills | Start at six out of ten. Low determination subtracts two. High adds two. | A gifted recruit may still practise inconsistently. |
| Personal context | Add one for a matching ambition and one for high morale. | Choose training that matches the person. |
| Peer practice | Add two for practising the same skill with a qualifying party mentor. Clamp the total to 1–10. | Reward training together. |
| Learning rate | Multiply completed drills by the learner’s skill rate. Apply matching staff instruction afterward. | A fast learner gets more skill progress per drill. Attribute progress uses completed drills once. |

### Earlier partnership example from before G93–G94

**Example.** Dara earns two shield skill points per drill. Alone on a neutral day she completes four drills, gaining eight skill progress and four Strength progress. With matching ambition, high morale and a suitable mentor she finishes eight. She gains 16 shield progress and eight Strength progress before any staff instruction.

**Proposed lasting effect.** Count one day per pair when both finish paired practice or participate in a shared expedition challenge. After three distinct qualifying days with the same mentor, low effort becomes ordinary in future solo sessions. A determined Cleric can model good habits on a trip without teaching swordsmanship.

**Safeguards.** One mentor per learner in a block. Shared roster time, absences and repeated reloads grant no credit. Keep earned days through injury. Test solo practice before and after mentorship with the other factors fixed.

**Player-facing report.** “Dara completed eight drills with Iva. Last time alone she finished four.” Never expose the mentor threshold or hidden personality score. The tuning is open under Q04.

## 14. Hireable retired staff

**Confirmed.** Hire retired adventurers as staff. A specialist teaches a focus connected to their class. You can assign the same person to earn gold or provide a related benefit. Decide how to use their time in the weekly planner.

### Proposed assignments by class

| Veteran | Teaching focus | Paid work | Support instead of pay |
| --- | --- | --- | --- |
| Fighter | Shields or swords | Drill the watch | Give a front liner +1 armor class for the first encounter. |
| Cleric | Restoration | Treat locals | Advance one patient’s recovery by one block. |
| Barbarian | Heavy weapons | Haul timber | Give advantage on the party’s first Strength check. |
| Rogue | Lockpicking | Repair locks | Give advantage on the first trap check. |
| Ranger | Tracking | Guide travelers | Reveal one hazard before departure. |
| Wizard | Warding | Identify relics | Give advantage on the first save against magic. |

### One instructor, three competing uses

**Example.** Retired Fighter Neda teaches shields on Monday morning. In the afternoon she can drill the watch for gold or prepare Dara for an evening expedition. At night she is free. Choosing support forgoes the fee. A missed student leaves an empty seat and the other students still train.

**Proposed coaching rule.** A specialist teaches up to three present students. One instructor adds 25% to matching skill progress. Dara’s eight focused drills yield 16 shield progress, rising to 20 with Neda. Strength still gains eight. A party mentor affects effort. A retired teacher improves technique. The same person cannot perform both roles in that block.

**Proposed limits.** Staff take one duty per block and stay home. Reserve a single party benefit for the next expedition. Consume it on the first matching event and clear any unused effect on return. Apply individual treatment immediately on completion and prevent overlapping treatment for one patient.

**Staff decisions still open.** Hiring terms, rest, staff improvement and retirement of your own heroes need Q13. All numeric bonuses are test values.

## 15. Unity, C#, URP and Blender

**Confirmed stack.** Build the desktop game in Unity with C#, the Universal Render Pipeline (URP) and Blender. The camera supplies the isometric view. URP gives us a practical way to draw the obscured parts of a hero behind a tree or roof. We considered Godot 4 Forward+ with Blender. The owner chose Unity. No performance comparison is implied.

### Proposed code boundaries

| Component | Responsibility |
| --- | --- |
| Guild.Simulation | Plain C# owns the clock, activities, ability progress, dice, assignments, inventories and recovery. Use an explicit random seed and integer game time. Keep Unity scene references out. |
| Guild.Unity | Translate UI input into commands. Display snapshots and events with prefabs, the camera, sound and animation. A missed animation event cannot change rewards. |
| Tests | Run simulation tests without a scene. Use Unity Play Mode to check selection, reimport, animation and audio. Compare the same scripted week at 1× and 10×. |

### A courtyard test before making the whole town

1. Model an arch, bridge, courtyard and one character rig in Blender. Keep editable .blend files outside Unity’s Assets folder. Export .fbx files with named walk, idle and practice clips. Check size against a one-meter cube.
2. Give the imported model a parent prefab for behavior and equipment sockets. Swap a sword, change a walk clip in Blender and reimport. Verify the assigned weapon, animations and materials still work.
3. Start with an orthographic camera at 45° yaw and about 35.26° downward tilt. Zoom with orthographic size. Test clicking a hero under the arch. Compare roof fading with a URP Render Objects silhouette for selected characters.
4. Walk four heroes past a lantern at dusk. Check silhouettes, sound pitch, frame times and off-camera progress in a desktop build. Try simple mist and warm lights before adding expensive effects.

### Official Unity references

[Model formats and FBX](https://docs.unity3d.com/6000.0/Documentation/Manual/3D-formats.html), [script assemblies](https://docs.unity3d.com/6000.0/Documentation/Manual/assembly-definition-files.html) and [URP occlusion example](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/renderer-features/how-to-custom-effect-render-objects.html).

## 16. Open decisions

Each answer is intentionally open. Replace the corresponding **[Blank]** when decided. The examples elsewhere in this document do not settle these questions.

### Decide before each affected system

| ID | Question for the guild designer | Answer |
| --- | --- | --- |
| Q01 | How much gold does the starting guild have? Which weapons and armor come with its six adventurers? | [Blank] |
| Q02 | How long is a day at 1×? Does travel take part of a block? What happens if a party member is absent at departure? | [Blank] |
| Q03 | Which hero abilities can trigger an automatic response, and what resources can they consume? | [Blank] |
| Q04 | How many shared days build a lasting habit? Should this improvement ever fade? | [Blank] |
| Q05 | When can two heroes exchange items? Who chooses which weapon to wield when a hero owns several? | [Blank] |
| Q06 | Do lost packs last forever? Who can retrieve them, and what happens if the recovery party also loses? | [Blank] |
| Q07 | What sets job pay, hiring fees and shop prices? Do heroes take a share? What happens to gold and contract rewards on defeat? | [Blank] |
| Q08 | What are the final values for turn timing, health, damage, proficiency and retreat thresholds? | [Blank] |
| Q09 | Should recovery allow light duties or be shortened by a guild cleric? | [Blank] |
| Q10 | Which activities award class XP? How fast do scores and skills rise? Can equipment or temporary effects raise effective scores above 20? | [Blank] |

### Before expanding beyond the prototype

**Q11 — World and goals.** How many parties can run at once? What persists or respawns in cleared areas? How do further campaign chains unlock? **[Blank]**

**Q12 — Project setup.** What is the final title, first desktop OS, Unity version and save model? **[Blank]**

**Q13 — Staff.** Can your own heroes retire into staff roles and return? How do pay, rest and specialization work? **[Blank]**
