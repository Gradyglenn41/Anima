# Anima roadmap

The first release should answer one question quickly. **Do I prefer this texture to the one my game uses now?** The user can compare a new pack without installing it, keep a decision and undo a replacement by disabling one output.

## Delivery order

| Phase | Outcome | Status |
| --- | --- | --- |
| [0A](https://github.com/Gradyglenn41/Anima/issues/1) | Public repository, contributor instructions, offline checks, CI and a Windows trial plan | Complete |
| [0B](https://github.com/Gradyglenn41/Anima/issues/2) | Test NIFDiff, TextureCompare and selective BSA reads. Recommend what to reuse. | [Complete · results and limits](docs/PHASE_0B.md) |
| [1A](https://github.com/Gradyglenn41/Anima/issues/3) | Verify one loose file through MO2 and an explicit standalone base using a C# command-line diagnostic. | [Windows results for review](docs/PHASE_1A.md) |
| [1B](https://github.com/Gradyglenn41/Anima/issues/4) | Drop folders, individual DDS files and SSE BSAs. Match candidates against the current baseline. | Prototype |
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

Build a read-only Windows x64 command in C# on .NET 10 using built-in file I/O and SHA-256. A normal MO2 executable entry should work without an extension. Use the same lookup in standalone mode. Example calls with synthetic paths follow.

```powershell
.\Anima.exe inspect --game-root ".\Game" --path "textures\test\road.dds"
.\Anima.exe inspect --base ".\PackA" --path "textures\test\road.dds"
```

Use exactly one root. The game root contains `Data`. The standalone base contains the relative asset tree directly. Never silently switch to a different install. Validate the root, reject absolute or escaping asset paths and read only the requested file. Selecting a game root alone cannot prove that MO2 is active.

For a visible loose file, report the normalized relative path, byte count and SHA-256 digest. Report provider and profile separately, using `unknown` when unverified. Distinguish unreadable files and invalid inputs from a missing loose path, which stays `unresolved`. Read the profile-visible plugin list where available. Label partial lists and unavailable information explicitly. Do not parse plugin records or infer an archive winner in 1A.

| Isolated check | Expected evidence |
| --- | --- |
| Inspect a standalone fixture and a known virtual-only path through MO2 | Size and digest match independent references. A direct run outside MO2 cannot see the virtual-only loose file in the game root. |
| Reverse two loose providers and relaunch | Digest switches to the other provider with a different test payload. |
| Change plugin order alone and relaunch | Observed plugin order changes while the loose digest stays fixed. |
| Switch disposable profiles and relaunch | The diagnostic reflects the new profile's known inputs even if its name is unknown. |
| Request a missing loose file, an invalid root or an escaping path | Absence stays unresolved. Invalid requests fail clearly. |
| Exit and restore the test setup | Anima leaves the game, profiles, inputs and Overwrite untouched. Account separately for intentional changes to disposable fixtures. |

Use synthetic xUnit tests in CI and a brief sanitized Windows result for MO2 behavior. Document build and launch steps with the first implementation. Leave the UI, viewer launches, archives, project storage and exports to later phases.

### Compare only what the user drops

- Accept extracted mod roots, including disabled mods, and SSE BSAs. For a single DDS, ask for its relative path if ambiguous. Normalize the paths across all dropped sources and compare each against the baseline, including paths unique to a candidate. Collapse equal bytes in the view while retaining each provider's identity.
- In 1B, index SSE archive entries and read only requested files for preview, hashing or export. If no loose file is visible, check applicable archives using game settings and effective plugin order, including implicit content. Test competing and inactive archives. Mark uncertain results unresolved and reserve **new** for verified absence. Never unpack an entire installed mod into Data. For installers with choices, start from the selected installed variant. Leave full FOMOD handling and RAR support until there is demand.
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
- **Archive reader.** Mutagen streamed a selected entry in 0B. Before adopting it in 1B, review its GPL-3.0-only package terms, distribution compatibility and dependencies. Defer the choice of reader until that review.
- **Rendering.** Keep NIFDiff external. Consider a small adapter or upstream change if a reproducible gap warrants it. Defer forks and a custom renderer.

[Project overview](README.md) · [Contributor guidance](AGENTS.md)
