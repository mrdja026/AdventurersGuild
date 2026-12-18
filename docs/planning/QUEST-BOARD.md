# The Riverside quest board

**Design after the owner interview · G46–G53.** The Windows player currently has the weekly scheduler, hero folios, Riverside map and a scripted late return. The board, autonomous battles and scored homecomings below are planned. No encounter code, assets, save changes or balance values were added in this milestone.

## What the owner chose

**You manage the guild. The heroes fight their own battles.** At the guild, choose a posting, prepare the party and set standing policies. The moment they leave, their decisions belong to them. Watch their journey, inspect a roll or go back to running the hall. The expedition never asks for an input. Changing a policy at home can only affect a future departure.

| At the guild | On the road | Coming home |
| --- | --- | --- |
| Take a posting in a connected campaign. Start with the four active heroes and allow reserve swaps. Everyone staying home follows their own plan. | Choose a party stance, a priority for each hero and a retreat rule before departure. Remember these for next time. The party acts automatically. A full 3D battle is available to watch at any point while it unfolds. | Short returns between quests. A victory or defeat cinematic with epic music closes the finale. If the bell tower falls, open a rescue quest with lost finds to recover and a different ending to earn. |

Morale bonuses and relevant fatigue penalties appear in the d20 breakdown. Private determination shapes effort. The battle view has camera controls, a read-only journal and a way back to the guild. It has no command bar, target selection, retreat button or reaction prompts.

## A first campaign to try

**Proposed title and staging** · *The Last Bell of Riverside*

> **Wanted by the wardens of Riverside**
>
> The bell rang once at sunset. The watch should have rung it three times.
>
> Cross the bridge, follow the cart tracks and find the missing watch.
>
> Bring back their lantern so we know you reached them.

| Posting | What happens | What carries forward |
| --- | --- | --- |
| I · The Silent Watch | Find the watch at the clearing. The Rogue can spot a tripwire. The Fighter can shield the others if it springs. | The watch captain describes a saboteur at the bell tower. A short gate return and a new notice follow success. |
| II · Hold the Bell Tower | Protect the bell keeper while a shaman prepares to bring down the tower. Winning depends on the objective. A single failed roll can put the keeper in danger without immediately ending the fight. | Save the tower and the bells welcome the heroes home. Lose it and the party walks back through falling ash. A survivor pins up the next notice. |
| III · Under the Broken Bell | **Defeat branch.** Escort trapped villagers to the bridge. Pass the site of the lost pack. The rescue can succeed even if the party leaves the pack behind. | People come home. The tower stays broken. Villagers ring a small handbell at the guild gate. The player earns a distinct ending. |

The rescue and alternate ending are confirmed. Names, dialogue, watch captain, props, objectives and exact sequence are proposals. A new campaign can add postings linked by outcomes. A chain can end without ending the guild save.

## How accepting a quest could feel

1. **Read the notice.** A wooden board by the guild gate and a tab beside the map lead to the same notices. A seal marks an active story. Ordinary paid shifts stay on Work. Pin a notice to see the route, objective, hazards, promised reward, possible finds and estimated return.
2. **Count the cost.** The facing page shows the four standing miniatures with readiness, visible morale, Body and Mind. Swap a reserve into a slot. Recalculate missed work and practice for the actual party. Show a warning such as “Iva may miss the afternoon clinic. The guild still owes her wage.” Leave the weekly template intact.
3. **Write standing orders.** Start from the last party stance and retreat rule. Remember each priority by hero ID. Show a new member’s default before sealing. For example, take a protective stance, give Milos a preference for protection, Iva for healing, Vuk for disruption and Mira for warding. The party withdraws if it can no longer protect the wounded. These are sample choices.
4. **Seal and depart.** Recheck eligibility as the party leaves. If someone is injured or away, hold the posting and identify the missing hero. Never silently replace a signed member. While they travel, show the route and current objective beside **Watch party**. Everyone left behind continues normal work, practice and camp.
5. **Watch or look away.** Join the live 3D encounter at its current moment. Follow a hero or pull back to see the clearing. Switching to the courtyard leaves the battle running. Show a short caption for a consequential check and keep the arithmetic in the journal. Let the player return to a missed event through its report.
6. **Read the return.** Show the objective result, injuries, missed shifts, gains, treasury changes and exact pack location. Settle once. Keep the dated report available even if the player skipped the film or was away when the party arrived.

## One roll the player can explain

**Illustrative check, using Vuk’s current Dexterity of 16.** Milos holds the line. The shaman raises his staff. Vuk favors disruption, spots the spell cord and tries to cut it. The journal could show the following.

| d20 | Dexterity | Proficiency | Morale | Body fatigue | Total | Difficulty |
| ---: | ---: | ---: | ---: | ---: | ---: | ---: |
| 10 | +3 | +2 | +1 | −1 | **15** | **15** |

**Vuk cuts the cord.** Meeting the target succeeds. Without the morale bonus, he would miss by one. A mental task such as deciphering a ward could instead use Mind fatigue. Keep the reason for each modifier visible. Never print a determination score. The example does not establish bonus sizes, fatigue thresholds or proficiency rules.

Use the existing d20 order in [design §06](../Guild-Game-Design.md#06-autonomous-encounters-and-d20-rolls). The hero selects an action and target. The simulation determines applicable modifiers before rolling. Apply advantage or disadvantage to the dice. Compare the total to armor class or difficulty. Record effects once. Meaningful attempts can develop an attribute on failure too. If a future perk grants a reroll, the hero resolves it autonomously.

## What the player sees and hears at the gates

**Proposed direction.** Frame the same approach across the river in all three films. Use the actual returning heroes, their injuries and any people or finds they saved. Let the player recognize what changed before showing a result label.

- **Victory.** A distant bell answers the party’s approach. The camera moves beside them across the bridge. The gate opens on the first full statement of an original brass, strings and drum theme. The keeper joins the welcome.
- **Defeat.** Open on the same bridge with the tower missing from the skyline. A companion takes an injured hero’s weight. Low strings carry the same melody under a lone horn. The music swells as the doors open. At the hearth a survivor unfolds a soot-stained notice.
- **Rescue.** A child’s handbell gives the opening notes. The survivors walk into the light ahead of the party. The whole theme returns over the sound of the crowd. Leave the ruined silhouette visible across the river.

Offer **Watch**, **Skip** and **Replay** from the report. Queue the film if the player is busy. The return and the story branch are already settled. Watching a film cannot pay the party again or change who survived.

## Implementation sequence for approval

| Stage | Smallest useful result | Check before expanding |
| --- | --- | --- |
| 1 · A posting and a round trip | Give the plain C# simulation one party of stable IDs, one notice, saved orders, departure, travel and return. Use a scripted outcome. | The reserve departs and the replaced hero follows the home schedule. Heroes away miss dated shifts without pay. Arrivals win ties with shift starts. At 1× and 10× the same time produces the same ledger. Save and resume in transit. |
| 2 · One autonomous encounter | Run one small fight with class priorities, retreat, an objective, fixed test dice and an explanatory log. Keep provisional numbers in `Prototype.cs`. | Verify the tie above, the one-point miss, morale and fatigue, a retreat and injury lockout. Replaying or reloading cannot duplicate effects or growth. |
| 3 · The board and live battle | Connect the sealed notice to the party and show full 3D combat with a Watch control. Drive movement, attacks and impact from dated actions. | Join midway, switch to the guild, edit future policies and compare the current trip against an unattended run. Identical decisions, wounds, clock, loot and pay. Animation events never decide a hit. |
| 4 · Two paths home | Link the finale to victory or defeat, then the rescue. Track home equipment separately from new finds. Show short returns and the scored finale films. | Reload immediately before and after settlement. Skip and replay. Protect original gear, recover each find at most once and keep the rescue available after a loss. |

The current [week simulation](../../Unity/Assets/Guild/Simulation/GuildWeek.cs) has a party capacity and a scripted absence. It needs a saved lineup and a real trip. Use the same simulated clock as the guild. Running unfocused advances play, menus that pause the world still pause it, and closing the game adds no time. Avoid tying combat to camera visibility, real time or animation length.

## Still open

- **Departure and pace.** Try departure at the next block boundary and travel within blocks. Test whether battles are readable at the current accelerated speeds. Smaller parties and simultaneous parties remain open.
- **Combat.** Decide action timing, health, damage, natural rolls, proficiency, fatigue magnitude, morale sources and retreat consequences. Decide whether automatic reactions ever spend a resource. Every hero decides independently within the policies set at departure.
- **Recovery.** G09 protects home gear, prevents permanent death and bars the injured from a new trip. Decide how long healing takes, what injured heroes can do at home, what happens after a second loss and how a penniless, fully injured guild can recover.
- **Story.** Decide the failure paths for the first posting and the rescue, when films play automatically and how the next chain appears. Keep final rewards, exact timings and save format provisional.
