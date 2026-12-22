# FulboUY - Claude Code Tooling Plan

Status: proposal. Date: 2026-10-16. Nothing in this document has been created or configured yet.
Facts about Claude Code come from the official documentation read on 2026-10-16 (links at the end). The installed Claude Code version was not checked. TODO(Juan): confirm the version before relying on version-specific behavior.

## Order of adoption

1. **Plan mode** for the first feature (D5, organizer per match).
2. **Permission rules**: deny `git push` and deny access to `.env`.
3. **Parallel work** with subagents in worktrees, only after D5 is merged or at least stable, and only for tasks that do not depend on each other.
4. **Frontend subagent**, when there is frontend work to delegate.
5. **Hooks**, only for rules a permission cannot express (for example, run tests before a commit).
6. **GitHub Actions** with Claude, last. A plain CI workflow (`dotnet build`, `dotnet test`) comes first and does not need Claude.

## Tools

| Tool | What it is (docs say) | Use in FulboUY |
| --- | --- | --- |
| Plan mode | Claude reads and proposes a plan without editing. Enter with `Shift+Tab`, `/plan`, or `claude --permission-mode plan`. Approve with "Yes, and use auto mode", "Yes, manually approve edits", or keep planning. `Ctrl+G` edits the plan in a text editor. In interactive terminal sessions with bypass permissions available, edits are not blocked in plan mode. | D5 and D6: they change authorization, entities and migrations. |
| Skills | `.claude/skills/<name>/SKILL.md`. `disable-model-invocation: true` stops automatic loading. `description` plus `when_to_use` is truncated at 1,536 characters; keep `SKILL.md` under 500 lines. | Already present: `fulbo-api-feature`, `local-ci-check`, `fulbo-review`. |
| Subagents | `.claude/agents/<name>.md` with frontmatter (`name` and `description` required; `tools`, `model`, `permissionMode`, `isolation: worktree` optional). They run inside the Claude Code session, with their own context, and return a summary. By default up to 20 run at once and they can nest three levels. They use extra tokens. | A frontend agent. A reviewer already exists as the `fulbo-review` skill, so check for overlap before adding a reviewer agent. |
| Hooks | Commands that run on events such as `PreToolUse`, `PostToolUse`, `SessionStart`, `Stop`. Configured under `hooks` in settings with a `matcher`. A `PreToolUse` hook that exits with code 2 blocks the call and its stderr is the reason. Hooks have no schedule; they fire on matching events. | Optional. See below. |
| Permissions | `permissions.allow`, `ask` and `deny` in settings. A matching `deny` always wins over `allow`. | `deny` for `git push` and for `.env`. |
| Worktrees | `claude --worktree <name>` creates `.claude/worktrees/<name>/` on branch `worktree-<name>`, based on the remote default branch unless `worktree.baseRef` is `"head"`. `.worktreeinclude` copies gitignored files such as `.env`. A subagent can use `isolation: worktree`. | Parallel features, later. |
| GitHub Actions | `anthropics/claude-code-action@v1`. Setup with `/install-github-app` or manually. Secret `ANTHROPIC_API_KEY` or `CLAUDE_CODE_OAUTH_TOKEN`. Uses GitHub Actions minutes and tokens. | Last step. The repository is public, so permissions and secrets need care. |

## Controlled commits

- Allow `Bash(git commit *)` and deny `Bash(git push *)`. Local commits can then be automatic, and a push needs an explicit decision, which matches the project rules.
- Limit (docs say): `Bash(git push *)` does not match variants such as `git -C . push` or `git -c ... push`. A `deny` rule alone is not a wall. Add a `PreToolUse` hook on `Bash` that inspects the full command if this matters.
- Keep these rules in `.claude/settings.local.json`. It is already in `.gitignore` and stays uncommitted.
- Commit messages: Conventional Commits, in English, with no attribution trailers. That is an instruction to the agent, not something a permission rule enforces.

## `.env` protection

- Primary defense: `.env`, `.env.local` and `.env.production` are already in `.gitignore`.
- Add a `deny` rule for reading and editing `.env` files in `.claude/settings.local.json`. TODO(Juan): confirm the exact rule syntax in the permissions page before writing it.
- A hook is not required for this.

## Parallel work

- Parallel agents only help when tasks are independent.
- Sequential: D5 first (it changes authorization and the database). D6 depends on it.
- Parallel after D5: the backend of a feature and its frontend screen, once the API contract is fixed.
- Each parallel agent should use its own worktree so edits do not collide.
- Not verified: "agent teams" and "background agents" are linked from the docs but were not read.

## Open items

- `.claude/worktrees/` is not in `.gitignore`. Add it before the first worktree, or use `.git/info/exclude`.
- Check whether a frontend subagent adds anything the existing skills do not.
- Decide whether any hook is worth its maintenance cost.
- Confirm the installed Claude Code version.

## Sources

- Permission modes: https://code.claude.com/docs/en/permission-modes
- Hooks guide: https://code.claude.com/docs/en/hooks-guide
- Subagents: https://code.claude.com/docs/en/sub-agents
- Worktrees: https://code.claude.com/docs/en/worktrees
- Permissions: https://code.claude.com/docs/en/permissions
- GitHub Actions: https://code.claude.com/docs/en/github-actions
- Skills: https://code.claude.com/docs/en/skills (facts taken from the project handoff; not re-read on 2026-10-16)
