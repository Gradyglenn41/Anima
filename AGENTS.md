# Working on Anima

Start with [the roadmap](ROADMAP.md) and the assigned issue. The [0B trials](docs/PHASE_0B.md) are complete within the reported limits. Next is [1A · inspect one loose texture](https://github.com/Gradyglenn41/Anima/issues/3). Reuse those findings unless a specific question needs a new test.

## Working agreement

- Start from current `main` on a short-lived branch. Check `git status` first and preserve unrelated work. Keep each PR focused on one useful result. Link the issue and summarize what changed, what was tested and what is still uncertain.
- Prefer a working comparison over infrastructure. Add projects, dependencies, caches and automation when a measured need justifies them. Use C# and .NET 10 for the Windows x64 diagnostic. Defer the desktop framework decision until the comparison UI.
- Use existing readers and viewers where practical. Verify the license, revision, dependencies and required notices before copying or distributing code or binaries. A standalone trial does not grant redistribution rights.
- Keep `main` usable. Submit work for review and merge when the owner has authorized the merge and the relevant checks pass. Treat a successful merge and permission to deploy to someone's game as separate decisions.

## Public repository, private inputs

- Keep all private work outside the checkout or under the ignored `.local/` folder. This includes game and mod assets, archives, screenshots, previews, generated mods, personal projects, logs, profiles, paths and load orders. Do not paste them into issues, PRs, CI output or artifacts.
- Use synthetic or explicitly redistributable examples in public work. Prefer generating small fixtures in temporary folders. Do not force-add ignored files. Check the actual staged content before pushing. Ignore rules cannot detect personal information inside a report.
- Test real assets on Windows using disposable copies and an empty, isolated output. Keep original mods, game folders, profiles, saves, load order, MO2 Overwrite and installed tools unchanged. Respect the scope of any separate game project. A read-only trial needs no game launch, profile edits or deployment.
- For an authorized MO2 test, use an isolated setup, verify the game root and profile, and check restoration afterward. Keep real evidence local. Report only sanitized outcomes and mark unavailable checks unverified.

When a private assignment authorizes visual delivery, use only its verified owner-only phase folder for reviewed comparison PNGs. Keep raw evidence local and keep private links and folder IDs out of GitHub. The 1A diagnostic needs no screenshots.

## Phase 1A

- Build a small read-only `inspect` command with built-in file I/O and SHA-256. Follow the [acceptance checks](ROADMAP.md#phase-1a). Use an explicit game root or standalone base and a single safe Data-relative path. No whole-install scan, writes to inputs or silent fallback.
- Report the path, size and digest separately from the provider and profile. Equal bytes can come from different mods. Use `unknown` when identity is unverified. An absent loose file is `unresolved` until archive lookup exists. Keep I/O errors distinct.
- Check the visible plugin list when available. Identify partial data honestly. Do not infer a loose winner from plugin order. Test with synthetic fixtures and a targeted, isolated MO2 run. Keep app writes separate from deliberate changes to the disposable test setup.
- Defer WPF, viewer integration, archive libraries, plugin record parsing, project persistence and export. Add only the build and test infrastructure needed for this command.

## Product boundaries

- Run as an ordinary MO2 executable. Look up requested paths in virtual Data. A standalone session uses an explicit base. Never silently substitute the Steam install for a configured portable root.
- Keep each dropped provider independent of the active baseline. Distinguish the bytes read, the provider name if known, and the in-game result. In 1B check loose files before applicable archives. Review reader licensing and dependencies before adopting Mutagen.
- Keep NIFDiff standalone with isolated preview roots. Treat TextureCompare as a reference only. Build Anima's own comparison and selection workflow. Verify each map's source and hash before export, including required companions.
- Read SSE BSAs on demand from 1B onward. **Build loose overrides only.** Preserve sources, preview changes, build from approved inputs into clean output and verify rollback. Never pack, hide or remove a loose competitor to force a win. See [the deferred packaging decision](https://github.com/Gradyglenn41/Anima/issues/8).
- Keep review state separate from output. Rebuilding while a previous Anima output is enabled must preserve approved choices and remove cleared choices. Keep NPC-specific distribution separate from global materials.

## Checks

From the repository root with Git and Python 3 available, stage only intended files before reviewing the diff and running the checks.

```sh
git diff --cached --check
git diff --cached
python scripts/check_repo.py
```

Use `py -3` on Windows or `python3` on Linux if needed. The script checks tracked paths against repository ignore rules and verifies simple local Markdown file links. GitHub Actions runs it on pull requests and pushes to `main`. It needs no Skyrim install or extra packages.

On Windows x64, run `dotnet build Anima.slnx -c Release` and `dotnet test Anima.slnx -c Release --no-build`. See the [build and launch instructions](README.md) and [1A compatibility results](docs/PHASE_1A.md). Keep repeatable tests independent of MO2, and pair integration changes with a targeted Windows check. Record actual results separately from plans.
