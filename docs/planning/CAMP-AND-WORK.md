# A working day in Riverside

**Implemented playtest.** The owner approved G34–G37 including night orders, reduced pay, earlier shifts and specialty priority. The research and design reasoning follow. Tuning is provisional in `Prototype.cs`. See [week-one schedule comparisons](../Balancing.MD#week-one-at-home).

## What the owner chose

Physical and mental work can tire an adventurer in different ways. Effectiveness declines gradually. At extreme exhaustion the adventurer rests automatically. A night resting at camp clears fatigue.

Riverside offers scarce skilled shifts and more plentiful common labor on a predictable weekly pattern. Announce small changes in advance. When a shift is unavailable, use the player's fallback, initially Rest. Heroes otherwise follow the plan. Preserve open class access, one paid shift per person per day and activities already underway.

## G36 · Recovery specialist's proposal

**Iva's choice.** A fresh Iva practises Healing in the morning. She can take the clinic's single opening in the afternoon for 15c. If she rests first, she could earn 20c in the evening, but another guild member may take the opening before then. Taking the shift first leaves her fresh enough for a full practice immediately afterward.

The [2024 D&D glossary](https://www.dndbeyond.com/sources/dnd/br-2024/rules-glossary#LongRest) separates short and long rest. A long rest removes one exhaustion level there. The guild clears both kinds of everyday fatigue each night spent resting. [Against the Storm](https://wiki.hoodedhorse.com/Against_the_Storm/Breaks) lets villagers finish their task before returning to the hearth. Use that visible transition at block boundaries.

| Activity | Body | Mind |
| --- | ---: | ---: |
| Physical job | +4 | +1 |
| Mental job | +1 | +4 |
| Physical practice | +5 | +2 |
| Mental practice | +2 | +5 |
| Daytime rest | −5, plus up to 2 extra recovery from a positive Constitution modifier | −5 |
| Night at camp | Clear | Clear |

Assign costs by activity for everyone. For the modeled opening routines use Body for timber, fletching, freight and their paired practices. Use Mind for clinic, locks, appraisal and their practices. For a first trial classify patrol and Endurance as physical, the other five secondary pairs as mental. No passive recovery during active blocks. Keep the gate event unchanged for comparison.

1. Read fatigue before starting. Use the greater of the relevant meter and half the other rounded down. At 0–4 give full output, at 5–7 give 75%, at 8 or more give 50%. Either meter at 12 or more forces rest before job allocation.
2. Round reduced drills down with a minimum of one. Apply personal learning rate, specialty and equipment once afterward. Scale job receipts down to whole copper, keeping work attribute progress. Calculate the worker's share from actual earnings. Guarantee base wages as today.
3. Add the cost of the activity actually performed. Day rest stops at zero. An active night adds a further 3 to both meters and skips the reset. Unpaid meals or beds still accrue as debt without blocking sleep.

Three consecutive physical practices give a starter 8, 6 and 4 drills. Alternating physical, mental, physical gives 8, 8 and 6. Both sequences lead to rest in the fourth block. Drills and skill are different measures, particularly outside a specialty.

**End Day.** Default unassigned nights to Camp. Offer an evening command to finish evening orders, camp for this night and pause next morning. Preview any night orders being replaced, preserve the weekly template and finish any activity already started. Normal playback can run through camp without a mandatory click. Process wages, bills and saves once. A simpler alternative reserves every night for camp but would remove current night orders.

## G37 · Demand specialist's proposal

The proposed 450 residents fit the [D&D village size](https://media.dndbeyond.com/compendium-images/free-rules/dmg/settlement-tracker.pdf). Its [hireling rules](https://www.dndbeyond.com/sources/dnd/br-2024/equipment) distinguish skilled service from general labor. The [Institute of Historical Research](https://archives.history.ac.uk/gazetteer/fullintro.html) describes weekly markets in medieval England and Wales. [Battle Brothers](https://battlebrothersgame.com/dev-blog-95-contract-changes/) ties contracts to settlement events. Use Riverside's crossing, market and barges to explain orders. The quantities below are playtest choices, independent of historical wages.

Keep today's posted rates. Each opening funds one worker for one block on the specified day. A clinic opening covers a group of patients. The following sponsors and dates are suggestions.

| Assignment | Sponsor | Copper | Openings |
| --- | --- | ---: | --- |
| Timber | Ognjen | 8 | 3 daily |
| Freight | Petar | 5 | 3 daily |
| Fletching | Radomir | 6 | 1 daily |
| Clinic | Vesna | 20 | 1 except Friday |
| Lock repair | Luka | 11 | 1 except Wednesday |
| Appraisal | Lenka | 16 | 1 except Saturday |
| Bridge patrol | Branka | 12 | 1 Monday and Friday |
| Mediation | Neda | 13 | 1 Wednesday |
| Trap inspection | Luka | 18 | 1 Saturday |
| Scroll copying | Lenka | 9 | 1 Tuesday and Thursday |
| Guiding | Anka | 10 | 1 Wednesday and Sunday |
| Crew leadership | Petar | 14 | 1 Friday |

Announce next week's change in the planner. For example, on even weeks a late barge moves Thursday's scroll order to Friday. Expire unused openings at dawn. Three timber and three freight shifts by fresh workers cover all six heroes' costs and leave 5c daily, a way out of debt.

**When demand and fatigue meet**

1. At each start, handle absence and compulsory rest. Neither consumes an opening. Earlier blocks have priority. For simultaneous claims prefer a specialist, then stable hero ID. Preview the winner. Stable ties can favor the same person repeatedly, so test whether players prefer manual priority.
2. If a job is full, follow its saved fallback of Rest or one chosen practice. Give only that activity's costs and benefits. No job pay, repairs or work progress. A tired worker who actually works consumes a full opening. Keep the recurring plan intact.
3. Use the same result for previews, animation, step, fast playback and settlement. Save both meters, fallbacks, the dated assignment, reason and locked pay. Recover spent openings from completed shifts and respect work underway. Test mid-block reload, an old campaign, week rollover, changing a plan and editing after pay.
4. Show Body and Mind conditions with numbers in details. Show openings and consequences in the picker, for example “Clinic full · Iva working · Milos will practise Shields.” Animate heavy breathing, a pause to rub tired eyes and a return to the hall at camp. Group exceptions in the morning report. Keep private motivation hidden.

## What the two proposals change

Independent in-memory estimates using the first six heroes, 80c, immediate scouting, the missed gate block, no purchase or signing, existing costs, 3c extra hire reserve and Rest fallback. Dates measure first affordability. The combined calculation reproduced the current default, continuous training, specialties, clinic, timber and training-only baselines with both changes off. The implemented combined results match the C# balance run. Demand-only figures remain research estimates.

| Week one | Cash today | Demand alone | Both proposals | Skill with both | Dara with both |
| --- | ---: | ---: | ---: | ---: | --- |
| Default | 189c | 189c | 186c | 448 | Fri |
| Fill daytime rest with practice, camp nightly | 189c | 189c | 154c | 1,156 | Sun |
| Fill all rest with practice | 189c | 189c | 149c | 1,108 | Out of reach |
| Daily specialties, train all other blocks | 255c | 222c | 164c | 976 | Thu |
| Daily clinic, train all other blocks | 577c | 37c | 22c | 976 | Out of reach |
| Daily timber, train all other blocks | 157c | 52c | 32c | 980 | Out of reach |
| Six best posted shifts each morning, one practice then rest | 294c | 294c | 294c | 656 | Wed |

The last row follows the same restricted calendar even in the baseline column. Its 509c receipts cover 295c in costs. With one opening in every profession every day, choosing the six best would instead yield 409c at week end and unlock Dara on Tuesday. A finite calendar constrains the mix. Diminishing wages alone would allow unlimited patients and make forecasts less predictable.

Rada stays affordable after block 2 and Dara after block 17 on the default plan. Mira and Bora each lose eight skill on Monday evening. Mira's Sunday practice before appraisal reduces receipts by 4c and her share by 1c. Moving that practice after appraisal recovers 3c net. The clinic stress test includes skipped sleep and forced rests. With one afternoon practice and nightly camp, the guild fills all six weekly clinic openings and ends with 37c.

**Remaining tradeoff.** A full night's sleep erases the cost of a final evening drill. Daytime rest matters mainly before another demanding assignment. Check whether the income and skill tradeoff feels worthwhile before adding more penalties.

**Later work.** Evaluate the current trial first. Defer injury, morale, ambition, quality of lodging, expedition-specific strain, bargaining, reputation, seasonal shocks, simulated village wealth and larger settlements. A future expedition can consume Body and Mind through its own dated events. Larger settlements could add sponsors and openings.
