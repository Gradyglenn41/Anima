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
| [1C](https://github.com/Gradyglenn41/Anima/issues/5) | Compare DDS images side by side in WPF and choose replacements in memory. | [Viewer in review · Windows checks](docs/PHASE_1C.md) |
| [1D](https://github.com/Gradyglenn41/Anima/issues/6) | Reopen decisions, build a clean loose override and verify rollback. | First usable release |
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

Build a read-only WPF viewer for Windows x64 using C# and .NET 10. The first useful comparison is a road texture from the current setup alongside a dropped replacement. Keep a working viewer at each step within [#5](https://github.com/Gradyglenn41/Anima/issues/5).

1. **View one difference.** Pin the MO2-visible baseline or explicit standalone base on the left. Drop one folder, mapped DDS or SSE BSA and show the actual images with linked zoom and pan. Label source, relative path, archive member where applicable, resolution and DDS format. A failed decode should clear the pane and explain the problem.
2. **Compare several packs.** Index each candidate once per session. Use the same lookup as the CLI. Read and decode visible selections on demand. Refresh affected sources when they change. Show multiple alternatives, search paths and optionally hide identical or rejected items. Preserve provider choices even for identical content. Keep unresolved, candidate-only and error rows visible. Distinguish an empty filter result from an unavailable baseline.
3. **Decide in memory.** Offer Keep current, Select, Defer and Clear. Keep the baseline fixed as decisions change. Inspect related maps from the chosen provider. Distinguish unchecked, missing, unreadable, ambiguous and verified reads. A name alone cannot prove the map is usable. Retain the source, member, normalized path and digest of reviewed bytes. Flag changed inputs for review.
4. **Extend the working comparison.** Support exclusion and locks. Preview folder, category or provider defaults before applying them and preserve explicit choices and locks. Keep tags and notes secondary to a usable comparison. Save and export belong in 1D.

**Windows check.** Start with one alternative, then compare three road packs with known differences and a duplicate. Verify the displayed source against independent bytes, switch quickly between paths, inspect a missing or unreadable normal and test a no-match filter. Confirm selections never change the baseline. Check a virtual-only file through an isolated MO2 launch and verify unchanged inputs. Record unsupported formats and unverified cases. No game launch is needed.

### Save, build and undo

Start in 1D with a local JSON project separate from output. Store each reviewed map's relative path, selected provider, version if available and content hash alongside decisions and scope. Include the archive and member for packed inputs. Session IDs expire when Anima closes. Two providers may share a hash. A provider may update bytes without changing the path. Recheck affected inputs when a pack changes. Preserve choices across unrelated updates. Only add a database, broad indexing or thumbnail caches if measurements warrant them.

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

- **Comparison UI.** Build Anima's own selection controls over the same lookup logic as the command line. Use WPF for 1C. Keep TextureCompare as a design reference. Its tagged modules missed custom paths and companion maps. Only startup was verified in the packaged executable. Avoid incorporating its code without permission.
- **Archive reader.** The [1B diagnostic](docs/PHASE_1B.md) uses Mutagen for SSE BSA reads. Keep this reader and verify distribution obligations for the exact build.
- **Rendering.** Keep NIFDiff external. Consider a small adapter or upstream change if a reproducible gap warrants it. Defer forks and a custom renderer.

## Distribution

Anima is licensed under [GPL-3.0-only](README.md#license). A local test build is separate from a public release. Before distributing binaries, including previews, complete these checks.

- Review the actual shipped dependencies and their licenses, including transitive and native components. Include the [license](LICENSE), copyright information and required third-party notices.
- Provide corresponding source for the exact build, including applicable dependency sources, changes and scripts needed to build and install it. Give recipients clear access instructions alongside the binaries.
- Verify the package contains no private assets, game files, screenshots, profiles, local paths or reports.

[Project overview](README.md) · [Contributor guidance](AGENTS.md)
