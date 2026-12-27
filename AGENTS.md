# Working on Anima

[1D.5 · Flexible visual comparisons](docs/PHASE_1D5.md) is under review in [#31](https://github.com/Gradyglenn41/Anima/issues/31), including [preview profiling · #32](https://github.com/Gradyglenn41/Anima/issues/32). Read the [phase plan](ROADMAP.md#phase-1d5), [1D.4 findings and corrections](docs/PHASE_1D4.md), [build safeguards](docs/PHASE_1D2.md) and [viewer workflow](README.md#compare-visually). Keep [#4](https://github.com/Gradyglenn41/Anima/issues/4) open for effective game archive priority.

## Working agreement

- Start from current `main` on a short-lived branch. Check `git status` first and preserve unrelated work. Keep each PR focused on one useful result. Link the issue and summarize what changed, what was tested and what is still uncertain.
- Prefer a working comparison over infrastructure. Add projects, dependencies, caches and automation when a measured need justifies them. Use C# and .NET 10 on Windows x64, with WPF for the viewer.
- Anima is [GPL-3.0-only](README.md#license). Reuse Mutagen for SSE BSAs and Pfim for DDS previews. Check license compatibility, revision, dependencies and notices before adding or updating libraries. Follow the [distribution checklist](ROADMAP.md#distribution) before shipping.
- Keep `main` usable. Submit work for review and merge when the owner has authorized the merge and the relevant checks pass. Treat a successful merge and permission to deploy to someone's game as separate decisions.

## Public repository, private inputs

- Keep all private work outside the checkout or under the ignored `.local/` folder. This includes game and mod assets, archives, screenshots, previews, generated mods, personal projects, logs, profiles, paths and load orders. Do not paste them into issues, PRs, CI output or artifacts.
- Use synthetic or explicitly redistributable examples in public work. Prefer generating small fixtures in temporary folders. Do not force-add ignored files. Check the actual staged content before pushing. Ignore rules cannot detect personal information inside a report.
- Test real assets on Windows using disposable copies and an empty, isolated output. Keep original mods, game folders, profiles, saves, load order, MO2 Overwrite and installed tools unchanged. Respect the scope of any separate game project. A read-only trial needs no game launch, profile edits or deployment.
- For an authorized MO2 test, use an isolated setup, verify the game root and profile, and check restoration afterward. Keep real evidence local. Report only sanitized outcomes and mark unavailable checks unverified.

When a private assignment authorizes visual delivery, use only its verified owner-only phase folder for reviewed comparison PNGs. Keep raw evidence local and keep private links and folder IDs out of GitHub. The command-line checks need no screenshots.

## Phase 1D.5

- Work in four checkpoints on one branch for #31. Reuse WPF Overview and Inspect. Deliver adaptive layouts and fullscreen, a temporary shortlist, bounded preview loading with measurements for #32, then Windows verification. Keep six-card batch review independent of pane count.
- Count Current as the first of 2–6 panes. Preserve stable provider identities and labeled shortcuts while navigating. Never reassign a key silently. Reflow on deliberate layout changes. Restore window state and focus on fullscreen exit. Keep pinned, unavailable and unresolved providers identifiable.
- Scope temporary hiding to the current comparison. Offer restore and restore all. Never turn hiding into a saved exclusion or selection. Preserve explicit picks, map exceptions, linked normals, filters and v1 projects. Keep original bytes and hashes authoritative even when showing a reduced preview.
- Measure 4K/8K navigation before and after, including time to useful images, peak and settled memory. Bound decode work and stale results. Keep the preview cap. Avoid increasing caches, forcing collection or adding a renderer. Document limitations honestly.
- Use disposable samples, including Northern Roads with Blended Roads assets and plugin excluded. Check the three #30 corrections in Windows, both publish configurations and a focused isolated MO2 output and rollback. Submit a single draft PR with tests and sanitized `docs/PHASE_1D5.md`. Leave #31 and #32 open for owner review. Defer import (#7), packing (#8), split sliders, flicker and mesh rendering.

## Approval and output invariants

- Inside Review batch, bound undo and redo to edits in that dialog. Preserve global history outside it. Advance after the last displayed key and wrap only at the end. If retry changes scope, retain holds and require a fresh view before approval.
- Keep zero-byte DDS files visible for diagnosis. Flag them as empty and block the affected effective set from approval and export, including optional maps and saved choices. Allow a verified explicit replacement. Keep the original provider warning and preserve unrelated decisions. A valid hash alone cannot establish usable texture content.
- Confirm output ownership, paths and hashes on reopen and reindex. If Current matches prior output, preserve the provider and ask for the output to be disabled before accepting that baseline. Validate kept bases and map exceptions separately. Stream approved bytes into staging with a bounded buffer and verify the staged hashes. Keep the 128 MiB limit on preview capture only.
- **A · Approve.** Preview the scoped contact sheet and counts before accepting a batch. Apply provider, category and folder preferences in that order. Protect explicit picks, map exceptions, locks, exclusions and deferrals. Approval applies only to the displayed decisions and evidence. A pending default grants no permission to copy.
- **B · Plan.** Show the effective maps, sources, dependencies, fallbacks and blockers. Keep normals attached unless explicitly overridden. Distinguish required and optional companions. Recheck membership, baseline, provider, exact archive member and SHA-256 against fresh reads before copying. Block ambiguous, unverifiable or changed inputs per set. Keep unrelated decisions intact.
- **C · Build.** Stage a clean loose mod outside game, source and deployment trees. Validate paths and output hashes. Keep a private manifest outside the payload. Use original providers even when prior output wins. Omit cleared files and redundant baseline copies. Preserve the last good build on failure. Never clean an arbitrary directory or modify installed mods.
- **D · Verify.** Use disposable data and an isolated MO2 setup for the [rebuild and rollback trial](ROADMAP.md#1d2--approve-and-build). Check effective hashes with output enabled and disabled. Anima must never enable its own output. Report actual Windows evidence and limitations separately. No live deployment, Skyrim launch, download import, packing or distribution in this phase.

## Project invariants

- Keep versioned JSON and compatibility with existing v1 projects. Keep project files, autosaves and backups private and separate from input roots, entire known game installations, MO2 Overwrite and generated mods. Store review data and references only. No asset copies or thumbnail database.
- Provide explicit Save, Save As and Open. After a destination is chosen, autosave settled edits safely. Write and validate a temporary file beside the destination, replace atomically and retain a recoverable previous version. Preserve the last good project on failed or interrupted writes. Report unsaved changes.
- Validate schema, paths and source references before replacing a session. Handle malformed or newer files without overwriting them. A missing pack is recoverable. Preserve its decisions and let the user retry or locate it. Do not infer provider identity from a display number, filename or matching hash.
- Restore the selected set, deliberate exceptions, locks, exclusions, deferrals, pending defaults and review position. Keep current baseline evidence, prior selections and new alternatives distinct. Recheck membership and hashes of reviewed maps before counting them as resolved. Leave unchecked or changed choices pending and preserve unaffected work.
- Test a real save and restart, same-name normal edits, reordered providers, a missing and relocated input, failed save, backup recovery and a new competing pack. Include a representative mixed-resolution Windows trial. See the [acceptance checks](ROADMAP.md#phase-1d1).
- Confirm a different game root before switching. Keep a launch mismatch unresolved. Retain valid reads across lock changes and retry revised picks. Preserve the active map and focus through background verification unless the user navigates elsewhere. Preserve `inspect`, `compare`, their JSON and exit codes. A game loose miss stays unresolved.

## Viewer invariants

- Select a set in one action. Keep unambiguous same-provider normals attached. Respect explicit map exceptions, locks and exclusions. Missing or conflicting maps require attention. Only hide identical sets after comparing every relevant member.
- Refresh inputs independently. Never reuse stale bytes from an unavailable source. Recheck both source and baseline before accepting a set or individual map. Evaluate completion using the effective combination while keeping original provider warnings visible.
- Preserve queue, folder, search, row, scroll position and scan scope across Overview and Inspect. Keep scans scoped, thumbnails bounded and stale work out of the UI.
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
