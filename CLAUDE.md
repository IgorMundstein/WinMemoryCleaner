@AGENTS.md

Before editing code, workflows, or documentation, match the request against `.agents/skills/*/SKILL.md` and read the relevant skill file in full.

## Build and Validation Command Rules
- Invoke `.github/scripts/invoke-build-and-test.ps1` and `.github/scripts/validate-repo.ps1` directly using `pwsh -NoProfile -ExecutionPolicy Bypass -File <script> ...` in standalone Bash tool calls.
- Never assign `pwsh` to a shell variable or chain build, validation, `grep`, `git`, or `gh` commands in the same Bash call.
