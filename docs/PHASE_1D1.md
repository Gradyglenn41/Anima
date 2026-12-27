# Phase 1D.1 · Persistent texture projects

The [viewer](../README.md#save-and-resume) can resume a local review after a restart. This is the persistence portion of [issue #6](https://github.com/Gradyglenn41/Anima/issues/6). It makes no changes to reviewed assets or game configuration. [1D.2](../ROADMAP.md#1d2--approve-and-build) covers approval and output.

## Project format

A project is a version 1 UTF-8 JSON object. Save it as `.anima.json`. The initial name comes from the filename. Paths, filenames, membership and hashes are private. Keep the project and backup together in a dedicated local project folder. Open only trusted files, since opening a project reads the referenced directories.

| Field | Meaning |
| --- | --- |
| `version`, `name`, `root`, `game` | Schema, display name, resolved absolute baseline directory and whether it represents game Data |
| `sources` | Ordered providers with project-local GUIDs, absolute origins, folder/DDS/BSA kind, optional mapped target, parent GUID for nested BSAs and normalized DDS paths |
| `choices` | Directory and stem keys with action, source GUID, lock, pending status, scope, review generation, original set and loose baseline evidence, plus explicit map exceptions |
| `exclusions` | Set key and excluded provider GUID |
| `generation`, `alternatives` | Review revision and the revision in which a competing provider was seen for each affected key |
| `view` | Queue, category, folder, search, provider filter and pin, page, focused set, scroll offset, tile size, display options, Inspect and active map |

The empty GUID identifies the baseline. A null source represents a decision without a set provider. A map records read status, byte length, SHA-256 when available and exact archive member where applicable. An exception records its own provider, proof and baseline hash. Saved paths reconstruct membership using the viewer's recognized suffix rules. Neither display numbers nor hashes establish identity. Undo, redo, decoded images and scan results stay in memory. There are no asset payloads, thumbnails or external database.

## Writes and recovery

- **New** starts a clean review. **Save As** switches the active destination. Opening another file stages validation and source indexing before replacing the current session. Unsaved work prompts for save, discard or cancel on leaving.
- A valid open or successful explicit save enables autosave after two seconds of settled edits. Review edits during a background write remain dirty. The project bar shows saving, successful save, unsaved work or a failure.
- Anima writes a unique sibling temporary file, flushes it, reads it back with strict schema and reference checks and moves it into place. Updates check the existing project digest and use Windows file replacement with one `.anima.json.bak`. A first save has no predecessor. Unchanged writes skip rotation. Orphan `.tmp` files are ignored. Use one editor per project. The digest check detects existing changes but cannot prevent simultaneous replacements.
- **Recover** opens a chosen backup detached from autosave. Check its contents and save under a fresh name. If a file is corrupt, newer than supported, changed externally or read-only, keep it intact and use another destination. Restore any missing parent directory before saving there.
- Use an existing local directory outside the game, mods, Overwrite and generated output. The viewer checks the whole saved game installation, the game installation supplied at launch, standalone roots, immediate single-file source directories, links and reserved path components such as `Data`, `mods`, `Overwrite`, `output` and `artifacts`. It cannot infer arbitrary external deployment directories. Local absolute paths and a 128 MiB project limit apply. Restore a missing baseline root before opening. Changing the configured base starts a fresh review.

## Verification and queues

Opening rebuilds the source name index. A folder keeps its own identity, and a nested archive is matched by its path within that specific folder. A missing source retains the last known names without reusable file handles or bytes. Restore it and refresh, or choose the failed provider and locate the replacement. Relocating a parent keeps its child references. A vanished selected set survives as a review row.

The viewer checks reviewed sets in background batches of up to 12. It reads the current loose baseline, selected source and any exception providers. It compares membership, status, exact archive members and hashes against the saved evidence. Unchecked choices stay pending. An incomplete provider can still supply a usable base if an explicit compatible normal completes the combined selection. The raw warning remains visible.

**Changed sources** surfaces stale evidence. **New alternatives** uses provider membership and the last decision revision. A competing provider keeps the old choice and lock while reopening the question for review. Unlock and choose again to acknowledge the alternative. A matching duplicate cannot replace a missing source. **Scan scope** is still needed for comparisons outside saved evidence and visible previews. Hash-dependent queues can initially be empty. The restored position depends on the current filters and available rows. A game loose miss remains unresolved pending [#4](https://github.com/Gradyglenn41/Anima/issues/4).

## Windows checks

Release built cleanly on Windows x64. All 84 automated tests passed. Coverage includes duplicate content in reordered providers, individual mapping, locks, exclusions, pending scope, deferral, history reset, override evidence, same-name edits, changed baseline, exact archive member and membership, orphan rows, relocation and a new competitor across another save. Storage tests cover malformed references, traversal, unsupported versions, stale writers, protected paths, missing directories, read-only files, leftover temporary data and recovery after corruption. No forced power-loss test was performed.

A private WPF harness exercised the viewer in separate processes on a noninteractive desktop using disposable copies. It invoked the viewer commands and supplied paths directly for file and relocation dialogs. Native picker interactions, physical Explorer dragging and the interactive close prompt remain manual checks.

| Trial | Observed result |
| --- | --- |
| Merged [#23](https://github.com/Gradyglenn41/Anima/pull/23) | Moving a provider left others usable. Retry and explicit relocation restored it. Use map refused a post-preview normal edit. A matching normal repaired a missing slot, undo restored the gap and an incompatible model normal stayed pending. |
| Save, exit and reopen | A locked base from one pack and normal from another reopened in Inspect with the normal active and the search restored. Returning to Overview and pinning a column autosaved and created a backup. A later restart restored the pin. |
| Changed and missing inputs | A same-name normal replacement flagged the locked selection. Moving the pack kept the prior choice pending. Locating the original bytes verified it again. A new pack surfaced just the one affected row within the filtered four-set scope. |
| SSE BSA | A direct archive and a nested duplicate supplied the same set. The unchanged choice verified. Renaming the normal member in a disposable archive invalidated the selected set despite the duplicate. |
| Recovery | Opening malformed JSON retained the live review. Recover opened a valid predecessor without a write destination. Saving it separately succeeded. |
| Isolated MO2 | The standard Release host still exited with access violation 0xC0000005. The separate MO2 host opened successfully. Instrumented save and fresh-process reopen verified a virtual loose baseline absent from physical Data. Game, source, profile and Overwrite snapshots matched across viewer execution. MO2 itself rewrote disposable profile metadata. The real plugin list remained unchanged during monitored runs. No game launch was needed. |

## Review corrections in #25

- When a saved game installation differs from the active game location, Open and Recover show both paths before indexing its sources. Declining preserves the current session. Opening a different installation from the one supplied with `--game-root` leaves the game baseline unresolved. Relaunch through the intended profile with the matching root. A matching path alone cannot identify the active MO2 profile.
- Project writes reject the saved and launch game directories and their descendants before creating temporary files. A sibling project directory remains usable.
- Locking or unlocking a choice retains applicable in-flight reads. A revised choice is checked again and a cleared choice drops out of the checked count.
- A saved row can return after its queue fills in. Keep the Inspect map and scroll offset with the matching row. New navigation supersedes a pending restore.

The original Windows trial above predates these corrections. [Windows CI on the correction commit](https://github.com/Gradyglenn41/Anima/actions/runs/52042921310) passed 90 tests, including path comparisons, both protected game trees, lock and unlock during verification, replacement of a pick and a WPF reopen of the Changed sources view with the second row's normal selected. Confirm the interactive root prompt, scroll position and live navigation during a longer verification run in the next isolated Windows trial.

## Measurements

Single local observations from the instrumented viewer. Times start at harness entry in a fresh process, except save duration. Indexed means the filtered list had rows. First preview means a rendered image was available in the restored view. Working set was sampled after opening. Storage load, filesystem caching, logging and first-use runtime costs varied substantially.

| Project | JSON bytes | Save | Indexed | First preview | Working set |
| --- | ---: | ---: | ---: | ---: | ---: |
| 65 sets, locked exception, Inspect | 15,435 | 0.81 s | 1.02 s | 1.25 s | 324 MiB |
| 22 sets, 2K and 4K loose alternatives | 7,419 | 0.17 s | 1.14 s | 1.45 s | 366 MiB |
| 46 sets, direct and nested BSA | 9,378 | 2.18 s | 1.33 s | 1.48 s | 148 MiB |
| 5,000 synthetic sets, 10,000 candidate maps, 250 selections | 711,240 | 0.83 s | 3.63 s | 6.53 s | 187 MiB |

The mixed-resolution trial restored both reviewed sets. The dispatcher observed verification for about 0.16 s, finishing 1.38 s after launch. The initial unfiltered import peaked at 665 MiB. The synthetic run restored row 199 and its scroll offset without dirtying the file. All 250 selections verified by 6.79 s, with about 0.33 s between the first observed verification tick and completion. Eight dispatcher ticks ran during that interval, with a maximum observed gap of 51 ms. These intervals omit work before the first tick. Another synthetic run showed two previews by 1.64 s. A slow real-pack run took 18.7 s to first preview and 40.2 s to finish verification, with a maximum observed tick gap of 66 ms. Treat these figures as individual observations.

## Next decisions

Keep JSON for now. Measure cold storage and peak decoder memory separately before adding infrastructure. For 1D.2, preview pending defaults and protected or blocked sets, verify the effective maps again immediately before a build, and test a clean removable loose output with rollback. Keep automatic archive resolution separate. This phase adds no batch approval, deployment, packing or export.
