# Phase 1C.4 · Texture set review

[Launch and shortcuts](../README.md#compare-visually) · [Issue #21](https://github.com/Gradyglenn41/Anima/issues/21) · [Earlier viewer checks](PHASE_1C.md)

## One decision per set

Overview groups normalized relative paths by directory and stem. The base image represents the set. Known suffixes are `_n`, `_msn`, `_s`, `_sk`, `_g`, `_m`, `_p` and `_h`. An unfamiliar suffix keeps its own stem. These conventions suggest relationships. They cannot establish a material's required slots. A missing normal is a conservative review warning. Other companion roles are optional hints.

**Select** and **Keep** recheck the provider and the visible loose baseline. A set decision records the checked membership, provider origin and kind, normalized path, exact packed member where applicable, and SHA-256 for each included map. Readable unambiguous companions follow the chosen provider in one undo step. Matching colors with different normals remain visible. A direct or nested SSE BSA has its own identity even when its sibling folder contains the same path.

- A missing normal, a standalone normal, an unreadable member or a mapped single file initially leaves the choice pending. A single mapping establishes nothing about sibling files. Competing normal variants require inspection. Neither ambiguous variant is silently included.
- Hover over a warning to see membership and known baseline gaps. No fallback is automatically selected. Inspect → Maps exposes individual images and **Use map**. Explicit exceptions remain visible when changing providers and supersede the corresponding group choice. Removing an exception restores the group rule. An explicit normal overrides either normal variant.
- Lock protects the set. Exclusion applies to that set and provider. Defer preserves exceptions. Clear removes the unlocked decision and its exceptions. Undo and redo keep whole decisions together. Session history uses structurally shared immutable dictionaries. Defaults preview eligible sets in a folder, category or provider. They stay pending, skip protected decisions and grant no file approval.
- Inspect reuses the linked viewer and its existing [RGB preview limits](PHASE_1C.md#decoder-and-supported-scope). The optional Maps controls stay inside that view. Changing maps or toggling views keeps the Overview list, provider page, search, category, folder, queue, checked results and scroll context.

## Review corrections

[The follow-up commit](https://github.com/Gradyglenn41/Anima/commit/6aa39f22f377ac99acf4270c1866a2c767913dec) in #23 addressed three cases after the original Windows trial.

- **Refresh.** The viewer reindexes inputs independently. If an input disappears, its last known names remain visible without reusing file handles or bytes. Restore it and refresh again, or select a failed top-level provider to locate its replacement. A different origin requires review. Nested archives are retried with their parent.
- **Use map.** The viewer rereads the baseline and selected provider before committing. It checks the source, member and exact displayed digest. A changed read or superseded request cannot commit the old preview.
- **Combined decision.** Provider cards and the Incomplete sets inventory describe the supplied packs. Completion uses the selected combination. A verified, deliberate normal can fill a missing slot. Removing the override reopens the gap. Unchecked or conflicting combinations still need attention.

[Windows CI](https://github.com/Gradyglenn41/Anima/actions/runs/52032214204) passed 67 tests, including five new regression cases covering unavailable providers, retry and relocation, fresh map reads, effective completion, undo and conflicting types. Both viewer configurations published. The measurements and hands-on findings below predate this patch. Include a short UI check of the corrections in [1D.1](../ROADMAP.md#phase-1d1).

## Scope and progress

Directory components provide categories. Unrecognized paths remain under Uncategorized. Folder selection includes descendants. The baseline stays at the left and up to three provider slots follow. One provider can stay pinned while paging. Number keys follow the labels above the visible columns. A missing cell keeps its column. A duplicate can be collapsed only after all known paths and hashes agree and both sets are complete. Each provider stays selectable.

| Queue | Membership |
| --- | --- |
| Needs review | Default. Includes unchecked rows and pending, changed or newly affected choices. Verified complete duplicates can drop out after a scan. |
| New alternatives | Sets affected by a later provider addition, including previously selected sets |
| Multiple distinct conflicts | Two or more different candidate map collections with known hashes |
| Changed sources | Observed membership, member or content changes, including stale decisions |
| Incomplete sets | A candidate has missing or uncertain membership or failed reads |
| Deferred / Selected | Explicit deferrals or choices, including individual exceptions under Selected |
| Identical | All candidates in scope verified equal to the baseline |
| Unresolved | No verified loose baseline color |
| All sets | Every candidate set in scope |

**Scan scope** uses category, folder, search and source filters before reading. It checks all rows in that scope independently of the queue, so a previously empty hash-based queue can populate. An explicit scan rechecks bytes. Navigation reuses checked results. Filtering or canceling stops further batches. Completed batches remain useful. Refresh rebuilds membership and invalidates thumbnails. Recheck the relevant scope after editing inputs. Newly discovered alternatives do not erase choices.

Category counts cover the full session. Complete explicit choices and verified all-provider duplicates count as resolved. Pending, changed and newly affected choices stay out of the completed count. The heading shows remaining sets within the active scope. Without auto-advance, the current list remains available after a choice. Reapply the filter or scan to recompute queue membership.

## Windows measurements

A private Release harness exercised the real WPF window on an isolated desktop. The measured candidate had **10,000 indexed DDS paths** grouped into 5,000 base and normal pairs across 50 folders. An independent base held another 10,000 files. Synthetic 64 × 64 BC1 files were 2,176 bytes each. Timings use a stopwatch from managed harness startup, so OS process creation is excluded. They describe one machine and a small-file workload.

| Measurement | Observed |
| --- | --- |
| Final run, index and first usable comparison | 904 ms to 5,000 list entries, 1.00 s to two rendered image controls, 1.20 s to the first ten images checked by the harness |
| Scoped scan, 100 sets | 74 ms on the final repeat. An earlier first trial took 3.07 s. Filesystem cache state was uncontrolled. |
| Cancellation | Requested about 45 ms into a full scan. UI reported cancellation by 53 ms from start. A subsequent folder scan finished with 100 of 100 checked. |
| Rapid navigation | Three passes of 50 jumps, 99 rows apart. Median step 17.6–17.7 ms, 95th percentile 18.5–19.2 ms including a requested 16 ms delay. These are dispatcher timings, not display frame rates. |
| Row recycling | Five rows initially and seven after jumps. All settled image bindings matched their row paths on each pass. The harness allowed 201–206 ms to check the settled view, including two 100 ms waits. |
| Process working set | 164.6 MiB initially. 176.7, 179.0 and 180.9 MiB after fast passes. Two more passes revisiting 14 separated positions reached 189.6 and 196.0 MiB. The thumbnail cache stayed at 128 entries on both passes. |
| Refresh | 267 ms to a populated view including harness waits. Seven rows and 203.2 MiB working set at the follow-up sample. |

Indexing groups names without decoding the collection. A recycling list with limited lookahead schedules two thumbnail workers. Each row cancels stale work on reuse. Frozen thumbnail copies are at most 216 pixels per side. The cache holds at most 128 images, about 23 MiB of raw pixels at four bytes per pixel. This bound excludes WPF surfaces, decoder temporaries, visible images, comparison metadata and session history. Full-size real maps can use much more memory. Cancellation is cooperative between reads and cannot interrupt a decoder already running.

## Verification and limits

- Release build and 62 Windows regression tests passed. Both Release and MO2 viewer configurations published. Tests cover folder identity, normal-only and single-file inputs, competing normals, locked reads, source changes, whole-set history, protected overrides, membership-sensitive equality and canceled reads. The CLI contract and dependencies are unchanged.
- Disposable real DDS comparisons covered roads, architecture, armor, character hand maps and seasonal foliage. Some controlled substitutions intentionally created conflicts. A single road pick retained both expected source digests. An equal base with a different normal stayed visible. A locked normal reported unreadable. A same-name edit between display and selection blocked approval and appeared in Changed sources.
- The WPF trial checked return from Inspect, explicit normal overrides, undo and redo, later set choices, locks, newly added providers, stable empty cells and scoped filters. A routed WPF file-drop event added a folder. Physical Explorer dragging was left unverified to avoid taking control of the active desktop. The monitored 187 source files retained their hashes and modification times.
- Selective Mutagen reads from direct and nested SSE BSAs showed independent providers. The selected pair retained both member names and digests. The packed normal matched a separate extraction. No effective game archive order was inferred. [Issue #4](https://github.com/Gradyglenn41/Anima/issues/4) remains separate.
- Isolated MO2 reproduced the Release startup failure with `0xC0000005`. The separate compatibility executable opened directly through MO2. An instrumented compatibility viewer read a virtual-only base and normal plus an independent candidate pair. All four hashes matched reference files. The physical game tree lacked the pair. No input changes occurred during the viewer interval. MO2 rewrote its own disposable profile metadata outside that interval. Overwrite stayed empty and the live plugin list remained unchanged. No game launch or system protection change was needed.

There is no watcher, persistent cache, database, project save, export or bulk approval. Names do not guarantee material compatibility. A verified read confirms bytes, not that every companion decodes or renders correctly. The trial does not establish performance for a complete high-resolution load order. For [1D.1](https://github.com/Gradyglenn41/Anima/issues/6), persist the set and exception records with stable source references, baseline evidence and review position in a versioned local project. Revalidate membership and bytes before counting restored choices. Preserve unaffected decisions and separate newly available alternatives from changed inputs. Leave approval and output to later work.
