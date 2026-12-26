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
| [1C](https://github.com/Gradyglenn41/Anima/issues/5) | Compare DDS images side by side, filter duplicates and choose replacements in bulk or individually. | Prototype |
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

[Issue #4](https://github.com/Gradyglenn41/Anima/issues/4) covers two stages. Test the folder engine independently so a reader or load-order problem cannot hold up loose comparisons. Both stages are read-only.

#### 1B.1 · Folders and individual DDS files

Add `compare` alongside `inspect`. Use one explicit baseline and repeat `--source` for alternatives. These examples illustrate the proposed interface with synthetic paths.

```powershell
.\Anima.exe compare --base ".\Base" --source ".\PackA" --source ".\PackB"
.\Anima.exe compare --game-root ".\Game" --source ".\PackA" --source ".\PackB"
```

The standalone base contains the asset tree directly. The game root contains Data, which can be virtual when launched through MO2. Do not infer an active profile from the root or fall back to another install. Compare disabled or uninstalled packs without enabling or reordering them.

1. Enumerate DDS files only in the supplied alternatives. For a single file require an unambiguous Data-relative path or an explicit mapping. Normalize slash direction and case for Windows matching. Reject unsafe paths and avoid following links or junctions. Flag ambiguous collisions within a source.
2. Look up the union of candidate paths against the baseline. Hash files as needed. Return a deterministic JSON report with the baseline first, then each source in input order. Keep origin, normalized path, size and SHA-256 separate. Unknown provider names stay unknown.
3. Distinguish identical and different content, absence from an individual source, an unresolved baseline and a read failure. Include candidate-only paths. A missing loose baseline cannot establish that an asset is new. Flag obvious companion maps and gaps without silently borrowing maps from another pack.

**Checkpoint.** Compare one source and then two against an explicit base. Include a shared path with different bytes, equal bytes from distinct sources, a candidate-only file and a missing normal. Change one source under the same name and verify the other and baseline stay unchanged. Check a virtual-only baseline and reversed loose priority against independent hashes in an isolated MO2 setup. Preserve a working loose-only commit before archive integration.

#### 1B.2 · Archive inputs and active winners

- **Plugin names.** The 1A reader assumes UTF-8. [MO2's writer](https://github.com/ModOrganizer2/modorganizer-game_gamebryo/blob/master/src/creation/creationgameplugins.cpp) can use the Windows system encoding. Handle non-ASCII names before matching plugins to archives. Test UTF-8 and a representative Windows code page with accented names and enabled order. If decoding is uncertain, flag it and avoid claiming an archive winner.
- **Candidate archive.** Review the reader's dependencies and distribution terms before adoption. Index an explicit SSE BSA or one inside a supplied mod folder. Stream requested entries only. Preserve archive and member identity, validate paths and compare selected bytes with an independent reference. Never unpack into game Data.
- **Active baseline.** Check visible loose files first. Determine applicable archives from effective settings, implicit content and enabled plugin order. The partial plugin list from 1A alone is insufficient. Never resolve by folder enumeration order. Verify a loose override, two competing active archives in both orders, an inactive archive and an archive-only path. Keep uncertain cases unresolved and reserve **new** for verified absence from the applicable sources.

An explicitly supplied BSA is a comparison source even if the game never loads it. Report archive reading and active priority separately. Neither requires a writer. Leave download containers to 1E and start from an installed variant for FOMOD choices.

### Phase 1C · Visual selection

- Show the baseline first, alternatives alongside it and the source of each panel. Synchronize pan and zoom. Group obvious companion maps and flag missing or uncertain matches. Avoid silently mixing alternatives.
- Offer a view limited to new or changed comparisons. Display accepted, rejected, undecided and excluded items. Support search, tags and notes. Review folder, category and provider defaults before applying them. Preserve explicit choices and locks.

### Save, build and undo

Start in 1D with a local JSON project separate from output. Store each reviewed map's relative path, selected provider, version if available and content hash alongside decisions and scope. Two providers may share a hash. A provider may update bytes without changing the path. Recheck affected inputs when a pack changes. Preserve choices across unrelated updates. Only add a database, broad indexing or thumbnail caches if measurements warrant them.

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

- **Comparison UI.** Build Anima's own selection controls over the same lookup logic as the command line. WPF is provisional. Keep TextureCompare as a design reference. Its tagged modules missed custom paths and companion maps. Only startup was verified in the packaged executable. Avoid incorporating its code without permission.
- **Archive reader.** The [1B diagnostic](docs/PHASE_1B.md) uses Mutagen for SSE BSA reads. Review GPL-3.0-only distribution requirements and the project's licensing decision before shipping linked binaries.
- **Rendering.** Keep NIFDiff external. Consider a small adapter or upstream change if a reproducible gap warrants it. Defer forks and a custom renderer.

[Project overview](README.md) · [Contributor guidance](AGENTS.md)
