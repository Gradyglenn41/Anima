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
| [1C.4](https://github.com/Gradyglenn41/Anima/issues/21) | Review many texture sets at once with linked normals, folder navigation and review queues. | [In review · results](docs/PHASE_1C4.md) |
| [1D.1](https://github.com/Gradyglenn41/Anima/issues/6) | Save, reopen and revalidate selections and exceptions. | After 1C.4 |
| [1D.2](https://github.com/Gradyglenn41/Anima/issues/6) | Approve batches, build a clean loose override and verify rollback. | First usable release |
| [1E](https://github.com/Gradyglenn41/Anima/issues/7) | Import straightforward ZIP and 7z downloads. | Convenience |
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

[PR #20](https://github.com/Gradyglenn41/Anima/pull/20) delivered the Windows x64 WPF viewer for [#5](https://github.com/Gradyglenn41/Anima/issues/5). It compares a pinned loose baseline with folders, mapped DDS files and SSE BSA members. It supports linked zoom and pan, per-map decisions, locks, exclusions and pending defaults in memory. The [Windows report](docs/PHASE_1C.md) records 55 tests and 17 independent hash matches. Previews show RGB only. Physical shell gestures and large-library performance still need coverage.

### Phase 1C.4

[Issue #21](https://github.com/Gradyglenn41/Anima/issues/21) focuses on deciding between packs without opening thousands of files individually. Start with one folder of roads, then expand to a full pack.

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

**Performance and verification.** Reuse existing indexes. Scan only the requested folder, search and provider scope. Keep unscanned results distinct from identical ones. Virtualize rows and decode visible thumbnails on demand with bounded memory. Cancel stale work. Run a Windows trial with at least 10,000 synthetic indexed paths and record first usable view, scoped scan time, rapid scrolling, cancellation and memory after repeated visits. Separately test real DDS files, a BSA, a virtual-only MO2 baseline and physical drag-and-drop where available. Check that navigation never shows another row's image or changes input files. Record limitations. Defer AI classification, databases and persistent thumbnail caches unless measurements justify them.

### Save, build and undo

#### 1D.1 · Save and revalidate

Use a versioned local JSON project separate from output. Persist set membership, explicit exceptions, locks, exclusions, deferrals and the review position. Allow bookmarks and notes when useful. Store each reviewed map's relative path, selected provider, version if available and content hash alongside decisions and scope. Include the archive and member for packed inputs. Session IDs expire when Anima closes. Two providers may share a hash. A provider may update bytes without changing the path. Recheck affected inputs when a pack changes. Preserve choices across unrelated updates. Only add a database, broad indexing or thumbnail caches if measurements warrant them.

Compare the current baseline, previous selection and new alternatives separately. Restore the review queue after reopening. Recheck changed sources, including normal-only changes. Adding a provider should surface new options without invalidating unrelated decisions.

#### 1D.2 · Approve and build

Preview pending defaults as a contact sheet. Apply provider, category and folder preferences from broadest to most specific. Protect explicit choices, exceptions, locks, exclusions and deferrals. Require an explicit approval of the displayed scope and show counts of skipped or blocked sets. A default alone never approves files. Revalidate each member before copying and keep affected sets pending if a required input fails.

| User decision | Expected result on rebuild |
| --- | --- |
| Keep the existing game asset | No redundant copy of the baseline |
| Select a replacement | Copy the approved files and required maps from verified sources |
| Leave a decision pending | Keep it in the review queue |
| Clear a previous replacement | Omit it from the next clean output so the underlying file can return |
| Reopen with the previous Anima output enabled | Recognize the existing selection using the project manifest. Do not discard it as a duplicate or use the old output as the only source. |

Preview the planned changes, affected paths, shared dependencies and missing inputs. Distinguish required maps from optional ones. Recheck each approved source before copying. Stop the affected export on changed bytes, missing required maps or unresolved sources. Verify the output against the approved hashes. Build a fresh, removable **loose-file** mod for the selected scope. Store the manifest outside the payload. After enabling it at the intended MO2 priority, verify the selected bytes. Check that disabling it restores the baseline.

**Release check.** Compare three packs on one road, save a choice, reopen with the output enabled, update one source under the same name, then clear and rebuild. The stale file must disappear without losing unrelated decisions.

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
