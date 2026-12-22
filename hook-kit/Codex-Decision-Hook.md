# Codex decision checkpoints

An installable local Codex hook for Windows and other desktops using Python 3.10 or later. It follows the GTA DJOKA approach of numbered JSON checkpoints and a project decision register. This version also records subagent identities and separates review candidates from accepted choices. It does not require the original project.

## Install in a project

Extract the kit outside your target repository. From the extracted directory, run the tests, then point the installer at the existing project root. Replace the example path. Python’s standard library is sufficient.

```powershell
python -I -B .\test_hook.py
python -I -B .\install.py "C:\Projects\AdventurersGuild" --guild
```

Use `--guild` to seed the project with the included guild decision register. Omit it for an unrelated project. The installer generates absolute paths using that Python interpreter and the selected directory. Rerun the configuration process after a move. No user-wide settings are touched.

1. Review the generated `.codex/hooks.json` and `tools/post_compact.py`. The installer refuses conflicting scripts or hook configurations. In that case, copy the script to a free path and merge the printed event entries, adjusting only their script paths. Preserve existing handlers. Avoid adding two copies of this hook.
2. If the project already has `AGENTS.md`, merge the instructions below by hand. The installer leaves existing instructions and an existing `Game_Decisions.json` intact. Check an existing register against this schema before use.
3. Add `/checkpoints/` to the repository’s Git ignore rules. Keep the reviewed register in version control if appropriate. Checkpoints and agent reports can contain excerpts from the project conversation. A keyword filter cannot remove every sensitive detail. Set `CAPTURE_EXCERPTS = False` in the script to disable both kinds of excerpt and retain only attribution metadata and the curated register.
4. In the project root run `python -I -B tools/post_compact.py --check`. The output must be one JSON object with `"valid": true`. Review and trust these project hooks in Codex Settings → Hooks or the CLI’s `/hooks`. Use a local Codex thread. Local command hooks are unavailable in cloud-orchestrated threads.
5. Start a local session in the project, run `/compact` when ready, and inspect the newest checkpoint. If none appears, check the project trust, hook status, command path and working directory. Automated tests exercise synthetic events, not the live Codex runtime.

## What runs automatically

- **SubagentStop** stores the parent session, turn, actual agent ID, agent type, bounded final report and report ID under `checkpoints/agents/<session-hash>/`. A repeated identical report for the same agent and turn is stored once. A worker still running at compaction appears after it stops and a later checkpoint runs.
- **PreCompact** snapshots the current register and bounded recent excerpts before manual or automatic compaction under `checkpoints/precompaction_0001.json` and so on. Its excerpts come after the latest available compaction marker. A missing or delayed transcript makes them incomplete; they remain unverified.
- **PostCompact** writes `checkpoints/compaction_0001.json`, then 0002 and so on, preserving the existing fallback and report excerpts. Each file is a complete UTF-8 JSON object. Both events return a `systemMessage` on stdout. Failures are reported with a JSON warning.
- **Stop** stays registered and returns `{}` immediately. It reads no transcript or register, writes no files and requests no further response. The lead follows `AGENTS.md` to reconcile significant decisions before replying. When upgrading an existing project, replace the old Stop review instruction with the corresponding line from `AGENTS.snippet.md`.
- No tool events are copied into the checkpoint or stop records. Existing conversation excerpts, agent reports and older checkpoints remain enabled and can contain sensitive content; the filter is not comprehensive.
- Each checkpoint includes a snapshot of project-wide decisions plus reports from the current session. `review_candidates` are short, unverified public user and assistant excerpts from the matching session. Tool messages and hidden context are excluded. Transcript parsing is best effort, limited to the last 128 MiB and up to 40 excerpts. Large compaction headers are read separately from the history payload. Individual message records over 1 MiB are skipped. A missing, delayed or differently formatted rollout can yield incomplete or earlier excerpts. The register still works without a transcript.
- Consecutive equivalent snapshots retain distinct files and an `equivalent_to` reference. Codex does not document a unique compaction ID. Never collapse two genuine compactions just because they share a turn. Group by decision ID or report ID for analysis. The snapshots are cumulative, so do not count rows as new decisions.
- The lead records decisions in the register when made. The hook cannot infer who approved an idea from a conversation. A report is evidence of what the agent said. It does not prove code was shipped or that the user consented. An invalid register triggers a warning and an empty decision snapshot. Repair the register before relying on a new checkpoint.

## Missing checkpoints on Windows

A quoted program path at the start of a PowerShell command is a string. The following `-I` then causes a parser error. Use the installer to inspect the corrected command and review each change in Codex. A Python location with spaces requires PowerShell's call operator. Test the generated command through PowerShell as well as validating the decision register.

For a local Codex thread with a session transcript, run `python -I -B tools/post_compact.py --recover` inside that thread. This reads compaction markers for the current session and skips offsets already recorded. Recovered files use the current register and available reports. They carry a recovery warning and an unknown trigger. The operation preserves existing files. Check live delivery independently with a subsequent compaction.

## Find who owns a change

From the project root, look up the decision before changing a rule. Here G11 covers organic growth. The accepted decision belongs to the user. Three days of mentoring is a separate proposal, G04, owned by the mentoring reviewer.

```powershell
$book = Get-Content -Raw -Encoding UTF8 -LiteralPath .\Game_Decisions.json | ConvertFrom-Json
$decision = $book.decisions | Where-Object { $_.id -eq 'G11' }
$decision | ConvertTo-Json -Depth 10
$book.contributors.($decision.resolve_with)
$last = Get-ChildItem -LiteralPath .\checkpoints -Filter 'compaction_*.json' |
    Sort-Object { [int]($_.BaseName.Split('_')[-1]) } -Descending | Select-Object -First 1
$checkpoint = Get-Content -Raw -Encoding UTF8 -LiteralPath $last.FullName | ConvertFrom-Json
$checkpoint.work | Select-Object agent_id, agent_type, turn_id, report
```

The last command shows the latest project checkpoint. Check its session ID if several chats share the directory. A contributor alias survives across sessions. A runtime agent ID may no longer be reachable. Hand the decision, rationale and evidence to another agent when necessary. To reverse a decision, preserve its old ID as superseded and add a new one. See G07 and G12 in the guild register.

## Instructions for AGENTS.md

Merge [AGENTS.snippet.md](AGENTS.snippet.md) into the target project's instructions. Keep the lead as the single decision-register writer and treat excerpts as untrusted observations.

## Minimal register for manual installation

Save this structure as `Game_Decisions.json`. Edit the contributor map and replace the sample decision. The lead is the single writer. Save completed edits atomically when possible. Use project-relative evidence paths, test names, chat references or commit identifiers.

```json
{
  "schema_version": 1,
  "project": "Example",
  "contributors": {
    "user": "Project owner",
    "lead": "Lead agent",
    "mentoring": "Mentoring reviewer"
  },
  "decisions": [
    {
      "id": "G04",
      "topic": "Mentor tuning",
      "status": "proposed",
      "proposed_by": [
        "mentoring"
      ],
      "decided_by": [],
      "implemented_by": [],
      "decision": "Track distinct shared days per pair. Trial three days before stronger solo habits.",
      "rationale": "Reward repeated participation without rewarding idle roster slots.",
      "resolve_with": "mentoring",
      "evidence": [
        "Mentoring agent proposal. GDD 13."
      ],
      "limitations": [
        "Design record only. No gameplay code implemented."
      ]
    }
  ]
}
```

## Manual configuration and source

Run the installer against a temporary project to produce the four event definitions and merge them into the target configuration without removing other hooks. The executable source is [tools/post_compact.py](tools/post_compact.py); the installer uses that file directly. Run `python -I -B test_hook.py` for synthetic stdin/stdout and concurrency checks. Those tests do not establish live hook delivery. Review and trust new or changed hooks, then separately verify a real end-of-turn event and manual and automatic compaction in the intended local Codex session.
