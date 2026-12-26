# Working on Anima

Start with the [roadmap](ROADMAP.md#phase-1c), [issue #5](https://github.com/Gradyglenn41/Anima/issues/5) and [1B results](docs/PHASE_1B.md). See the [Phase 1C viewer results](docs/PHASE_1C.md) for current coverage. The CLI already handles folders, mapped DDS files and SSE BSA candidates. Effective game archive order remains open in [#4](https://github.com/Gradyglenn41/Anima/issues/4) and can proceed independently.

## Working agreement

- Start from current `main` on a short-lived branch. Check `git status` first and preserve unrelated work. Keep each PR focused on one useful result. Link the issue and summarize what changed, what was tested and what is still uncertain.
- Prefer a working comparison over infrastructure. Add projects, dependencies, caches and automation when a measured need justifies them. Use C# and .NET 10 on Windows x64, with WPF for the viewer.
- Anima is [GPL-3.0-only](README.md#license). Retain Mutagen for SSE BSA reads. Check license compatibility, revision, dependencies and notices before adding a DDS decoder or other library. Follow the [distribution checklist](ROADMAP.md#distribution) before shipping.
- Keep `main` usable. Submit work for review and merge when the owner has authorized the merge and the relevant checks pass. Treat a successful merge and permission to deploy to someone's game as separate decisions.

## Public repository, private inputs

- Keep all private work outside the checkout or under the ignored `.local/` folder. This includes game and mod assets, archives, screenshots, previews, generated mods, personal projects, logs, profiles, paths and load orders. Do not paste them into issues, PRs, CI output or artifacts.
- Use synthetic or explicitly redistributable examples in public work. Prefer generating small fixtures in temporary folders. Do not force-add ignored files. Check the actual staged content before pushing. Ignore rules cannot detect personal information inside a report.
- Test real assets on Windows using disposable copies and an empty, isolated output. Keep original mods, game folders, profiles, saves, load order, MO2 Overwrite and installed tools unchanged. Respect the scope of any separate game project. A read-only trial needs no game launch, profile edits or deployment.
- For an authorized MO2 test, use an isolated setup, verify the game root and profile, and check restoration afterward. Keep real evidence local. Report only sanitized outcomes and mark unavailable checks unverified.

When a private assignment authorizes visual delivery, use only its verified owner-only phase folder for reviewed comparison PNGs. Keep raw evidence local and keep private links and folder IDs out of GitHub. The command-line checks need no screenshots.

## Phase 1C

- Start with a real road DDS in a pinned baseline and one alternative. Add more candidates without rebuilding the entire comparison on every click. Reuse the 1B lookup in-process. Index each source once per session, refresh changed sources and load selected maps on demand. Keep the window responsive and discard stale preview results.
- Preserve `inspect`, `compare`, JSON and exit codes. Report an explicit filter with no candidate match clearly. Test this separately from an unresolved baseline. A visible game loose file is usable even when its provider is unknown. Never infer an active archive winner or a new asset from a loose miss.
- Keep source identity, archive member, normalized path and hash tied to the bytes shown. Group equal content only for display. Treat filename matches as hints. Check companions within the selected source and distinguish unchecked, missing, unreadable, ambiguous and verified reads.
- Follow the [viewer checks](ROADMAP.md#phase-1c). Keep decisions in memory. Preserve explicit choices when previewing bulk changes. Leave persistence and loose builds to [#6](https://github.com/Gradyglenn41/Anima/issues/6).
- Prefer Release. Keep the CET opt-out confined to the separate `MO2` configuration and publish directory for affected setups. Verify the actual viewer host in isolated MO2. Retest Release after MO2 or USVFS upgrades. Never change system-wide protection. See the [Windows findings](docs/PHASE_1A.md).
- Record focused automated tests and isolated Windows results separately. Describe any missing coverage. Use synthetic inputs for public examples and keep private comparisons out of GitHub.

## Product boundaries

- Run as an ordinary MO2 executable. Look up requested paths in virtual Data. A standalone session uses an explicit base. Never silently substitute the Steam install for a configured portable root.
- Keep each dropped provider independent of the active baseline. Distinguish the bytes read, the provider name if known, and the in-game result. Check loose files before applicable archives.
- Keep NIFDiff standalone with isolated preview roots. Treat TextureCompare as a reference only. Build Anima's own comparison and selection workflow. Verify each map's source and hash before export, including required companions.
- Read SSE BSAs on demand from 1B.2 onward. **Build loose overrides only.** Preserve sources, preview changes, build from approved inputs into clean output and verify rollback. Never pack, hide or remove a loose competitor to force a win. See [the deferred packaging decision](https://github.com/Gradyglenn41/Anima/issues/8).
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
