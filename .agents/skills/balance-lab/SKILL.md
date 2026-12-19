---
name: balance-lab
description: Answer the owner's questions about Adventurers' Guild progression, incentives, balance experiments and Guild Balance Lab results. Use on request in chat. Skip unrelated dashboard development and routine game changes.
---

# Guild Balance Lab

Start with the owner's question. Read the relevant entries in Game_Decisions.json, docs/Balancing.MD and the design document. Keep playtest observations separate from simulations and unapproved experiments. Do not run background monitoring or publish recommendations to the dashboard.

## Parallel review

For a balance investigation the lead delegates one independent check to the project agent balance_lab, using the same contributor alias and the relevant decision IDs (G148 covers the workflow). Give it the question and inputs without the expected answer. Ask it to report findings, changed files and checks. The lead checks the baseline or a competing explanation in parallel and reconciles any disagreement. Workers use the analysis steps below without delegating again. If the custom agent is unavailable, use its project instructions in .codex/agents/balance_lab.toml for a general worker or run the checks directly if delegation is unavailable.

## Analysis

- Trace a proposed control to the actual C# consumer in Unity/Assets/Guild/Simulation and the displayed value in Presentation. Check whether the value affects a forecast, a real outcome, or both. Prefer the shared simulation over duplicating formulas in Python or TypeScript.
- Use an existing lab scenario or result when available and verify its revision and effective parameters. Until the dashboard exists, Week/Week.csproj links the same simulation files. From the repository root, use dotnet run --project Week -- balance for original-roster weekly schedules or dotnet run --project Week -- encounters for standard-array opening fights. Inspect Week/Program.cs before choosing a command. Neither command accepts arbitrary tuning values. Label arithmetic projections and never present them as simulated variants.
- Match seed ranges, starting roster, orders, duration and decision policy. Change one factor unless the question asks for a combined strategy. A normal retry advances the opponent seed. Check how many trips actually finished by the cutoff and distinguish returning winners from all starters. For multiweek runs use GuildWeek.NewCampaign(seed), stable hero IDs and real Step settlement. Report how many never reached the milestone within the test. Count debts and missed work alongside rewards. Separate class level, skill rank and attribute progress.
- Use isolated simulation state. Keep any new evidence under Unity/Logs/. Leave live campaigns, settings, players, defaults, shared records and the owner's notebook untouched during analysis. An experiment or question grants no permission to promote settings.

Answer with the finding, the numbers and conditions behind it, and the most useful tradeoff or uncertainty. Give a reproducible command or run ID when applicable. Recommend a reversible test only when the owner asks for advice. Name anything still requiring hands-on play.
