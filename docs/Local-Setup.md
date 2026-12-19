# Local tools and decision hooks

[Project overview](../README.md) · [Player guide](Player-Guide.md)

Run `python -I -B tools/context_status.py` to check context usage and compactions. Inside a Codex tool call it uses the current thread. In a separate terminal it selects the most recently updated local chat rooted here. Use `--thread <thread-id>` for a specific chat. The estimate uses the last reported request size, including cached tokens, and resets after compaction until a new sample arrives. Three compactions trigger the project lead's handoff workflow. The script only reads status.

Open the **parent** directory in Codex. This machine has a project-local Unity MCP entry pinned to its Unity child. Check `unity status` before editor work. For the local checkpoint installer and privacy notes, see below. Only the owner should trust the two hook commands after review. No trust is needed to play.

---

## Optional hook setup

Run from this project root in PowerShell. The installer uses absolute paths, so run it after choosing a permanent location.

~~~powershell
python -I -B hook-kit/install.py .
python -I -B tools/post_compact.py --check
~~~

The installer preserves the project instructions and existing decision register. It writes the project’s Python hook and local .codex/hooks.json. The latter stays out of Git because it contains local paths. If files conflict, inspect the proposed merge. Keep the current files intact. Review the code before granting trust. Short excerpts of user and agent messages can be written to local checkpoints. To disable excerpts set CAPTURE_EXCERPTS to False in tools/post_compact.py before trusting the hooks.

Codex requires review again after hook command changes. Check both events in `/hooks`. The command `python -I -B tools/post_compact.py --check` validates the decision register only. To recover missing records from this Codex session run `python -I -B tools/post_compact.py --recover`. Recovery uses the current register and labels its output. It cannot recreate the historical register or missing agent reports.

See hook-kit/Codex-Decision-Hook.md for the event format, optional privacy setting and troubleshooting. The generic guide explains standalone use. The register already exists here, so no --guild switch is needed.

## References

- [Unity Universal 3D template](https://docs.unity3d.com/6000.0/Documentation/Manual/urp/creating-a-new-project-with-urp.html)
- [Codex project instructions](https://learn.chatgpt.com/docs/agent-configuration/agents-md)
- [Codex hook events and trust](https://learn.chatgpt.com/docs/hooks)

