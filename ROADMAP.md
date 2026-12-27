# Anima roadmap

The first release should answer one question quickly. **Do I prefer this texture to the one my game uses now?** The user can compare a new pack without installing it, keep a decision and undo a replacement by disabling one output.

## Delivery order

| Phase | Outcome | Status |
| --- | --- | --- |
| [0A](https://github.com/Gradyglenn41/Anima/issues/1) | Public repository, contributor instructions, offline checks, CI and a Windows trial plan | Complete |
| [0B](https://github.com/Gradyglenn41/Anima/issues/2) | Test NIFDiff, TextureCompare and selective BSA reads. Recommend what to reuse. | [Complete · results and limits](docs/PHASE_0B.md) |
| [1A](https://github.com/Gradyglenn41/Anima/issues/3) | Verify one loose file through MO2 and an explicit standalone base using a C# command-line diagnostic. | [Complete · Windows results](docs/PHASE_1A.md) |
| [1B.1](https://github.com/Gradyglenn41/Anima/issues/4) | Compare extracted folders and individual DDS files with the active or standalone baseline. | [Verified on Windows](docs/PHASE_1B.md) |
| [1B.2](https://github.com/Gradyglenn41/Anima/issues/4) | Read SSE BSAs selectively and verify which active archive supplies a path. | [Selective reads verified, active winners open](docs/PHASE_1B.md) |
| [1C](https://github.com/Gradyglenn41/Anima/issues/5) | Compare DDS images side by side in WPF and choose replacements in memory. | [Complete · Windows checks](docs/PHASE_1C.md) |
| [1C.4](https://github.com/Gradyglenn41/Anima/issues/21) | Review many texture sets at once with linked normals, folder navigation and review queues. | [Complete · results](docs/PHASE_1C4.md) |
| [1D.1](https://github.com/Gradyglenn41/Anima/issues/6) | Save, reopen and revalidate selections and exceptions. | [Complete · Windows results](docs/PHASE_1D1.md) |
| [1D.2](https://github.com/Gradyglenn41/Anima/issues/6) | Approve batches, build a clean loose override and verify rollback. | [Complete · Windows results](docs/PHASE_1D2.md) |
| [1D.3](https://github.com/Gradyglenn41/Anima/issues/27) | [Measure collection review and rebuilds](docs/PHASE_1D3.md). | Complete |
| [1D.4](https://github.com/Gradyglenn41/Anima/issues/29) | [Continue batch review, surface competing textures and explain progress](docs/PHASE_1D4.md). | Complete |
| [1D.5](https://github.com/Gradyglenn41/Anima/issues/31) | [Compare Current with up to five alternatives](docs/PHASE_1D5.md). | Owner review |
| [1E](https://github.com/Gradyglenn41/Anima/issues/7) | Import straightforward ZIP and 7z downloads. | After 1D.5 |
| [1F](https://github.com/Gradyglenn41/Anima/issues/8) | Decide whether packed or hybrid output can preserve winners and justify its upkeep. | Deferred |
| [2A](https://github.com/Gradyglenn41/Anima/issues/9) | Inspect materials on meshes and in matched game views. | Later |
| [2B](https://github.com/Gradyglenn41/Anima/issues/10) | Compare complete materials and seasonal or regional choices. | Later |
| [3](https://github.com/Gradyglenn41/Anima/issues/11) | Organize presets and review multiple looks on the same NPC. | Later |
| [4](https://github.com/Gradyglenn41/Anima/issues/12) | Validate and export reviewed NPC distribution preferences. | Later |

**1F is optional.** Materials and Characters can proceed with loose output. The [Windows trial](docs/PHASE_0B.md) showed that a shared override can mask a difference and that a saved choice can silently export changed bytes. Anima will track source identity and verify exports itself.

## First usable release

### Phase 1A

The [Windows diagnostic](docs/PHASE_1A.md) verified a virtual-only file through MO2, a change of loose priority, independent plugin reordering and profile switching. A direct run outside MO2 could not see the virtual-only file. Two providers with identical bytes remained indistinguishable by digest. Keep `inspect` as the single-file reference for future comparisons. See the [build and launch instructions](README.md).

Use Release by default. The separate `MO2` build worked with MO2 2.5.2 and USVFS 0.5.6.1. Its executable opts out of hardware shadow-stack protection. Keep separate build outputs, leave system settings unchanged and retest Release after upgrades. The successful workaround does not establish the cause of every startup crash.

### Phase 1B

[PR #18](https://github.com/Gradyglenn41/Anima/pull/18) delivered the read-only comparison engine. The [Windows report](docs/PHASE_1B.md) records 49 passing tests and independent checks across 47 DDS paths. [Issue #4](https://github.com/Gradyglenn41/Anima/issues/4) remains open for effective game archive priority. This work can proceed independently of the viewer.

#### 1B.1 · Folders and individual DDS files

`compare` checks only paths supplied by candidates against one explicit standalone base or game root. A single DDS needs a Data-relative mapping. Keep the baseline first, providers in input order, and source identity separate from path, size and hash. The [CLI examples](README.md#compare-alternatives) cover standalone and MO2 usage. The loose-only checkpoint is `3a991c1`.

#### 1B.2 · Archive inputs and active winners

Mutagen reads selected members of direct or nested SSE BSAs. An explicit standalone stack checks loose files first, then archives from highest to lowest declared priority. Windows tests verified priority reversal and loose overrides. UTF-8 and Windows code page tests cover non-ASCII plugin names. Uncertain names remain unreliable evidence.

**Open in #4.** Game mode can report possible archives. Verify effective INI overlays, implicit content, applicable archive names and enabled plugin order against an independent reference. Check an archive-only path, two competing archives in both orders, an inactive competitor and a loose override. Until verified, leave a game loose miss unresolved even when one archive matches. Reserve “new” for confirmed absence from all applicable sources.

### Phase 1C

[PR #20](https://github.com/Gradyglenn41/Anima/pull/20) delivered the Windows x64 WPF viewer for [#5](https://github.com/Gradyglenn41/Anima/issues/5). It compares a pinned loose baseline with folders, mapped DDS files and SSE BSA members. It supports linked zoom and pan, per-map decisions, locks, exclusions and pending defaults in memory. The [Windows report](docs/PHASE_1C.md) records 55 tests and 17 independent hash matches. Previews show RGB only. See 1C.4 for the larger synthetic trial. Physical Explorer dragging remains unverified.

### Phase 1C.4

[PR #23](https://github.com/Gradyglenn41/Anima/pull/23) delivered [#21](https://github.com/Gradyglenn41/Anima/issues/21). Overview groups texture conflicts across providers. Inspect supports deliberate map exceptions. The final corrections preserve unavailable inputs on refresh, verify individual overrides against fresh reads and count resolved sets using the combined selection.

#### One row per texture set

A row for `roads/road01.dds` can include `road01_n.dds` and `road01_h.dds` from that directory. Show the base image by default. Keep the normal attached and offer an optional **Maps** control inside Inspect. Picking a complete set takes one action. The user can inspect or explicitly override a map when needed.

| Situation | Expected behavior |
| --- | --- |
| Clear match in one source | Keep the base and its same-source companions together. Show which maps are included. Retain each path, provider, archive member and hash. |
| Same base color, different normal | Keep the row visible with a **Normal differs** badge. Let the user inspect the normals before choosing. |
| Known identical sets | Collapse duplicate previews only after checking membership and every relevant map. Preserve provider identity and allow expansion. |
| Missing or uncertain companion | Show the gap and any known baseline fallback. Never silently approve a mixed set. Distinguish unchecked, missing, ambiguous, unreadable and changed maps. |
| Standalone normal, mapped single file or unfamiliar name | Keep it accessible. Avoid guessing a base or expanding the scope of a mapped file. |
| Existing per-map exception or lock | Protect it and show the resulting combination. One undo restores the entire previous set decision. |

Group by normalized relative directory and stem using known suffixes as hints. Keep different directories distinct. Treat a loose source and its nested archive as separate providers. A filename match alone cannot establish material membership or whether a map is required. Unresolved game data stays unresolved under [#4](https://github.com/Gradyglenn41/Anima/issues/4).

#### Overview and Inspect

- **Overview** shows several conflicts at once. Pin the current baseline on the left and keep alternatives in stable columns with placeholders for gaps. Allow thumbnail sizing and provider pinning as space permits. Keep more providers accessible without shifting a shortcut to a different pack between rows.
- **Inspect** reuses the linked viewer. Double-click or press Space to enter and return. Preserve filters, search, active queue, scan results, focused row and scroll position. Switching maps should keep the same review context.
- **Navigation** follows the texture directories with per-folder progress and a fallback for unclassified paths. Offer keyboard choices for the labeled columns, previous/next, defer, undo/redo and optional auto-advance. Leave typing in search alone.
- **Queues** start with Needs review. Filter for newly added alternatives, multiple distinct options, changed sources, incomplete sets, deferred, selected, identical or unresolved items. Count sets once per view. Keep pending proposals and stale decisions out of completed counts. When a new pack arrives, surface affected sets without erasing prior choices. Cross-session tracking starts in 1D.1.

**Performance.** The [Windows trial](docs/PHASE_1C4.md) grouped 10,000 synthetic 64 × 64 DDS paths into 5,000 sets. The first two images appeared in 1.00 s on the final run. This establishes navigation on small inputs. Measure real 2K and 4K files before revisiting caching or storage.

### Save, build and undo

#### Phase 1D.1

[PR #25](https://github.com/Gradyglenn41/Anima/pull/25) delivered versioned JSON projects. Review corrections protect whole game roots, confirm installation changes, preserve verification through lock edits and retain the focused map when queues repopulate. Keep JSON. The 5,000-set trial saved about 695 KiB in 0.83 s. Measure storage and decoding separately if slow opens recur.

**Resume a private project.** See the [format and Windows trial](docs/PHASE_1D1.md) and [issue #6](https://github.com/Gradyglenn41/Anima/issues/6). The user should be able to save a collection, close the viewer, add another pack later and see only the decisions worth revisiting.

1. **Save and reopen.** Use versioned local JSON. Record stable project-specific provider identifiers, source type and location, mapped paths, parent archive relationships, exact BSA members and baseline context. Keep content hashes separate from identity. Save set membership, chosen maps, per-map exceptions, locks, exclusions, pending defaults and their scope, and deferred decisions. Keep thumbnails and asset bytes out of the project.
2. **Protect progress.** Offer Save, Save As and Open. Autosave after the first explicit save or opening a valid project. Coalesce edits, validate a temporary file in the same directory, atomically replace the destination and retain one previous good copy. Report failures and offer recovery without silently replacing the current session or the last valid copy. Reject unsupported versions and invalid paths safely.
3. **Restore context.** Return to the prior category, folder, provider order and pin, queue, filters, selected set and scroll position where available. Retain notes and bookmarks if supported. Keep the existing Overview and Inspect workflow. Undo history can remain session-only.
4. **Verify decisions.** Recheck reviewed membership, exact source, member and hashes before marking selections complete. Allow progressive validation for large collections and keep unchecked choices pending. Recompute completion after applying explicit exceptions. Never auto-approve a substitution. Keep verified unrelated decisions intact.

| Reopen scenario | Expected result |
| --- | --- |
| Same providers in a different order, including duplicate bytes | Restore the chosen provider and all map exceptions by stable reference. |
| Same filename, different normal or archive member | Flag affected selections even when the base image matches. Preserve the prior evidence. |
| Source moved, temporarily inaccessible or removed | Keep a visible unavailable reference and previous decisions. Offer retry or explicit relocation. Verify the new location before trusting it. |
| New pack challenges a locked choice | Keep the lock and selection. Show new alternatives separately from changed inputs. |
| Baseline changed or cannot be verified through MO2 | Distinguish the current result from saved evidence. Leave unresolved paths visible. |
| Interrupted save, corrupt project or newer schema | Preserve the open session and good copy. Test recovery and report failures clearly. |

**Windows acceptance.** Test save, restart, recovery and adding a pack using disposable data. Include a representative mix of real 2K and 4K textures, loose and archived inputs. Report project size, opening time, time to a usable view, revalidation time and memory. Keep private evidence local. Recheck physical Explorer drop when practical. Defer SQLite and persistent caching unless measurements justify them.

#### 1D.2 · Approve and build

The [implementation and Windows results](docs/PHASE_1D2.md) cover the four checkpoints for [#6](https://github.com/Gradyglenn41/Anima/issues/6), v1 project loading and the #25 follow-up checks. [PR #26](https://github.com/Gradyglenn41/Anima/pull/26) protects normal overrides, rechecks previous output after indexing and streams large files into staging. Automatic game archive resolution remains open under [#4](https://github.com/Gradyglenn41/Anima/issues/4).

| Checkpoint | Deliverable and acceptance |
| --- | --- |
| **1D.2A · Batch approval** | Show a contact sheet with affected, protected, skipped and blocked counts. Apply provider, then category, then folder preferences. Protect explicit choices, exceptions, locks, exclusions and deferrals. Approve only the displayed scope, support undo and retain approvals across restart. A default alone authorizes nothing. |
| **1D.2B · Export preview** | Show each target path, source, map role, fallback, shared dependency and blocker. Follow the selected base for normals unless explicitly overridden. Test missing and incompatible normals plus an optional mask or glow. Recheck fresh membership, exact BSA member, provider identity, baseline and approved hashes before copying. A changed or unavailable required member blocks the whole set pending review. Unknown game baselines stay unresolved under #4. |
| **1D.2C · Clean build** | Stage approved sets as loose files from original providers in a new isolated folder. Reject unsafe paths, collisions and unowned destinations. Verify every output hash before publishing a build. Keep a private project manifest outside the payload. Preserve the last good build on failure or cancellation. Never edit source mods or auto-enable output. |
| **1D.2D · Rebuild and rollback** | In isolated MO2 record baseline hashes, enable the output at the intended priority, verify the winners and reopen with it enabled. Check the previous manifest and path hashes before attributing output to this project. When ownership or underlying content is uncertain, disable the test output and recheck. Rebuild from original providers and verify disabling the mod restores the underlying winners. |

| User decision | Expected result on rebuild |
| --- | --- |
| Keep the existing game asset | No redundant copy of the baseline |
| Select a replacement | Copy the approved files and required maps from verified sources |
| Leave a decision pending | Keep it in the review queue |
| Clear a previous replacement | Omit it from the next clean output so the underlying file can return |
| Reopen with the previous Anima output enabled | Recognize the existing selection using the project manifest. Do not discard it as a duplicate or use the old output as the only source. |

**Acceptance trial.** Compare three packs on one road, save a choice and a separate unaffected set, then build. Reopen with output enabled, change one source under the same name and confirm the affected set is blocked. Clear it and rebuild. The stale file must disappear and the unrelated choice must survive. Include a failed copy and verify the prior build remains usable. Keep private evidence local or in an authorized private comparison folder. Packaging and public release are separate decisions.

#### Phase 1D.3

[Completed in #28](https://github.com/Gradyglenn41/Anima/pull/28) for [#27](https://github.com/Gradyglenn41/Anima/issues/27). The [Windows trial](docs/PHASE_1D3.md) measured 14 providers, 2,510 distinct paths and 1,379 sets. All 75 initial replacements and 73 rebuilt replacements won in isolated MO2. Disabling output restored all 355 sampled baseline paths. Effective game archive priority remains open under [#4](https://github.com/Gradyglenn41/Anima/issues/4).

Known oversized companions can be verified without decoding. The subsequent review added an empty DDS guard for linked sets, batch approval and publication. Preserve actual sizes and hashes for diagnosis. A valid explicit map exception can repair a set.

#### Phase 1D.4

[Completed in #30](https://github.com/Gradyglenn41/Anima/pull/30) for [#29](https://github.com/Gradyglenn41/Anima/issues/29). The [Windows replay](docs/PHASE_1D4.md) approved 36 sets in eight pages with zero automatic blocker repeats. Review now prioritizes relevant providers, distinguishes verified baseline differences from provider coverage and reports verification progress. The follow-up bounds dialog history, continues from the last displayed key and preserves holds when a refreshed scope requires reopening.

#### Phase 1D.5

[Implementation, Windows trial and limitations](docs/PHASE_1D5.md). The fit-view replay peaked at 657 MiB. Native zoom and files without suitable mip levels cost more.

[Flexible visual comparisons · #31](https://github.com/Gradyglenn41/Anima/issues/31). Compare one set across **two to six total panes** including Current. This is independent of batch approval, which continues to show up to six different sets per page. Keep the multi-row Overview for browsing.

| Checkpoint | Outcome |
| --- | --- |
| **1D.5A · Layout** | Let the reviewer choose the pane count. Start with four where space allows. Keep Overview columns readable with paging. In Inspect use side-by-side for two or three, 2×2 for four and 3×2 for five or six. Fullscreen stays on the active monitor. Escape restores the prior window, view and focus. |
| **1D.5B · Shortlist** | Keep Current visible, including an unresolved placeholder. Pin alternatives, temporarily hide candidates for this set and restore one or all. Reflow after deliberate layout changes. Keep labels, provider IDs and keys 1–6 aligned. Preserve filters, locks, exclusions, exceptions, linked normals, zoom, pan and map switching. Hiding a pane never approves, excludes or edits a decision. |
| **1D.5C · Preview cost** | Profile the existing decode path first. Size previews to actual pane pixels where feasible. Prefer suitable DDS mip levels when supported. Request full detail on zoom within existing limits. Bound concurrent decodes and retained buffers, discard obsolete work and label reduced previews. Verify original bytes for approval and export. |
| **1D.5D · Windows validation** | Exercise 2–6 panes, mixed resolutions, small windows and 4K, pins and paging, keyboard selection, fullscreen exit, rapid changes, missing and identical maps, differing normals and v1 reopen. Recheck all three #30 corrections, then verify a disposable loose build and isolated MO2 restoration. |

**Memory evidence.** [#32](https://github.com/Gradyglenn41/Anima/issues/32) tracks profiling within this phase. The 1D.4 trial peaked at 3,927 MiB during 4K/8K inspection. The cause of residual working memory is unconfirmed. Compare time to first image, detail latency, peak and settled working set, managed memory and repeated passes. Distinguish retained thumbnails from transient full-size decodes. Keep the 128 MiB capture ceiling. Avoid forced collection and speculative cache expansion.

**Handoff.** Submit one draft PR with focused tests and a sanitized `docs/PHASE_1D5.md`. Keep the layout useful for later [mesh comparisons](https://github.com/Gradyglenn41/Anima/issues/9). Defer split sliders, flicker, a new renderer, persistent caching and database changes.

#### Phase 1E

[Download import · #7](https://github.com/Gradyglenn41/Anima/issues/7) follows 1D.5. Inventory simple ZIP and 7z inputs, identify data roots and explicit variants, retain stable source and member identities, then compare against installed folders and verify loose exports. Review FOMOD metadata for hints. Request an installed or extracted variant when layouts are ambiguous. Defer a full installer and require representative inputs before considering RAR.

### Archive reading and output

Reading a candidate BSA and determining which active BSA wins are separate tasks. Neither requires a BSA writer. Keep all exports loose, including selections read from archives.

Under normal Skyrim SE rules, a loose file at the same path wins over a packed replacement. Copying a loose winner into an archive while leaving it enabled changes nothing. Moving the source file would affect other users of that mod, including other profiles. Anima must leave installed sources alone.

Revisit packing only for a measured problem. A future trial could pack stable Anima-owned files with no remaining loose competitors, keep contested paths loose and verify archive activation, order, effective bytes and rollback. Include any loader plugin and rebuild costs in the decision. Compare startup, loading and stutter separately. Do not assume FPS or memory savings. Keeping everything loose is a valid final outcome.

## Materials

Launch NIFDiff as a standalone preview with isolated roots. Check resolved paths for shared overrides before trusting a comparison. Flag any unverified pane. Compare a flat texture, the same mesh with synchronized cameras and lighting, and matched game captures. Label fallbacks. Compare 1K, 2K and selective 4K at useful distances. Report estimated texture memory separately from measured game performance.

| Assets | First comparison |
| --- | --- |
| Terrain, trees and flora | Tiling, blending, wetness, distant appearance and seasonal transitions |
| Architecture and clutter | Timber, stone, plaster, roofs and paving, then the full building, street and interior |
| Armor, clothing and weapons | Metal, leather, cloth and effects together under daylight and interior lighting |
| Creatures | Fur, scales, skin and seams across the actual mesh |

Review color, normal, roughness, metalness, height, glow and other maps with the definitions that reference them. Inspect texture sets, shared paths and generated PBR assignments. Warn when an intended local change would affect other assets.

### Seasonal review

View two providers across all four seasons, then compare them within a season. Show actual selections and fallbacks. A sample road choice might look like this.

| Road dirt | Spring | Summer | Autumn | Winter |
| --- | --- | --- | --- | --- |
| Default | Pack A | Pack A | Pack A | Pack A |
| Exception | — | — | — | Pack B |
| Effective | Pack A | Pack A | Pack A | Pack B |

Only allow an isolated exception when the target supports it. Verify autumn to winter, winter back to spring, the adjoining surface and a location outside the intended area. Recheck after relevant patch generation. Clearing the exception must restore the default.

## Characters

Share the catalog and history with Materials. Organize BodySlide presets, skin sets, eyes, hair and overlays using tags, compatibility rules and reviewed bulk edits. Preserve manual choices. Keep any classification suggestions optional.

Compare two looks while holding the NPC, body, pose, expression and lighting fixed. Inspect complexion, age, head and body matching, neck, wrists, ankles and visible clipping. Confirm finalists in game when possible. Build a dedicated test environment only if repeated checks justify it.

Keep several eligible looks, pin one to a specific NPC and record exclusions with reasons. Preserve custom NPC assets. Check supported SynthEBD and OBody formats before writing any assignments. Evaluate OSkin only for a gap and give each assignment one owner. Dry-run a small sample, show affected NPCs and verify downstream results. Character output must be reversible independently of global material overrides.

## Implementation choices

- **Comparison UI.** Build Anima's own selection controls over the same lookup logic as the command line. Use WPF for Overview and Inspect. Keep TextureCompare as a design reference. Its tagged modules missed custom paths and companion maps. Only startup was verified in the packaged executable. Avoid incorporating its code without permission.
- **Archive reader.** The [1B diagnostic](docs/PHASE_1B.md) uses Mutagen for SSE BSA reads. Keep this reader and verify distribution obligations for the exact build.
- **Rendering.** Keep NIFDiff external. Consider a small adapter or upstream change if a reproducible gap warrants it. Defer forks and a custom renderer.

## Distribution

Anima is licensed under [GPL-3.0-only](README.md#license). A local test build is separate from a public release. Before distributing binaries, including previews, complete these checks.

- Review the actual shipped dependencies and their licenses, including transitive and native components. Include the [license](LICENSE), copyright information and required third-party notices.
- Provide corresponding source for the exact build, including applicable dependency sources, changes and scripts needed to build and install it. Give recipients clear access instructions alongside the binaries.
- Verify the package contains no private assets, game files, screenshots, profiles, local paths or reports.

[Project overview](README.md) · [Contributor guidance](AGENTS.md)
