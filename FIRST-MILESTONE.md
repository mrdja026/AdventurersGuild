# First milestone — one working guild week

Build a runnable management prototype. The first useful decision is whether to send a fighter to the timber yard for gold or let them practise shields for faster growth. Show the cost of that choice by running the same week twice with different schedules.

## Before editing

1. Read AGENTS.md, the decision register and design sections 01–03, 09–12 and 15–16. Check the repository status and paths. In a fresh extracted folder with no enclosing repository, initialize a local Git repository. Leave existing repositories intact.
2. Check the available C# toolchain. Use the existing Unity MCP to identify the editor version, project root and render pipeline when available. Treat a connection to a different project as read-only. No Blender edits are needed in this milestone.
3. If the user requested hooks, run the included installer from the project root as described in README.md. Leave hook trust to the user. Continue development even if the hooks are pending review.

## First, prove the simulation

Implement and test a small plain C# library and a runnable week demo. Keep the core compatible with the chosen Unity version. Use the local .NET SDK for a fast test loop. Avoid network-only dependencies where practical. Keep a single copy of simulation source so Unity and tests use the same rules.

- Start with six heroes, two recruiters and four active party slots as in G01. The recruiters can remain idle. Include six base attributes for each hero and the D&D floor modifier, including negative odd scores.
- Model a repeating seven-day week with morning, afternoon, evening and night. Pause freezes progress. At 1×, 2×, 5× and 10× settle every crossed block once. Use an explicit elapsed-time input. No real-time sleeps.
- Let a Fighter cut timber or practise with a shield and a Cleric treat townspeople or practise restoration. Keep a list of pay and progress events that explains every balance. Training advances the skill and the relevant attribute. Paid jobs give less attribute progress.
- Use a scripted absence to exercise a missed block. Skip its pay and progress, then resume at the next eligible block. The weekly plan remains unchanged. Use one scripted failed gate attempt to demonstrate organic growth. No full combat system required.
- Keep provisional values in a named fixture. Start the example ledger at 30 gold. One timber shift pays 12 and a clinic shift pays 8. Use the section 12 growth example. Make it clear which rules are test values.
- Print a before-and-after report with gold, work, training, missed shifts and attribute changes. Document the exact commands to run it and the tests.

## Verify these cases

1. At 30 gold, completing the two shifts yields 50. Reprocessing the same dated shift cannot pay twice.
2. Strength 15 with 135 progress gains 8 from practice, 2 from work and 6 from a failed gate attempt. It ends at 16 with 1 progress and a +3 modifier. A repeated attempt at the same obstacle gives no extra credit. The original failure stands.
3. Score 9 gives −1. A large award at 19 stops at 20 (+5). A later training block can still advance its skill. Never leak hidden determination into player reports.
4. A late return skips the current block and leaves next week’s plan intact. Compare one full week across all speeds, including a paused interval.
5. Swapping the timber shift for training produces less gold and more Strength progress. Make the difference easy to inspect.

## Then, if the correct Unity project is connected

Make one minimal, runnable scene with a roster, four blocks per day, a job/training selector, pause, speed controls, current gold and a next-block button. Show the reason for a gain or a skip. Use simple placeholders. Run it and check the Unity console. If editor work is blocked, leave a runnable console demo with a precise handoff.

Stop after this milestone. Defer custom art, full combat, pathfinding, procedural recruitment, AI behavior editors, save migrations, staff and mentor balancing. Update the scratchpad and decision evidence. Report exactly what ran, what remains provisional and how to reproduce the week.
