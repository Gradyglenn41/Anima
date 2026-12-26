# Anima roadmap

The first release should answer one question quickly. **Do I prefer this texture to the one my game uses now?** The user can compare a new pack without installing it, keep a decision and undo a replacement by disabling one output.

## Delivery order

| Phase | Outcome | Status |
| --- | --- | --- |
| [0A](https://github.com/Gradyglenn41/Anima/issues/1) | Public repository, contributor instructions, offline checks, CI and a Windows trial plan | Foundation |
| [0B](https://github.com/Gradyglenn41/Anima/issues/2) | Test NIFDiff, TextureCompare and selective BSA reads. Recommend what to reuse. | [Findings for review](docs/PHASE_0B.md) |
| [1A](https://github.com/Gradyglenn41/Anima/issues/3) | Launch from MO2 and look up a known loose file. Support an explicit standalone base. | Prototype |
| [1B](https://github.com/Gradyglenn41/Anima/issues/4) | Drop folders, individual DDS files and SSE BSAs. Match candidates against the current baseline. | Prototype |
| [1C](https://github.com/Gradyglenn41/Anima/issues/5) | Compare DDS images side by side, filter duplicates and choose replacements in bulk or individually. | Prototype |
| [1D](https://github.com/Gradyglenn41/Anima/issues/6) | Reopen decisions, build a clean loose override and verify rollback. | First usable release |
| [1E](https://github.com/Gradyglenn41/Anima/issues/7) | Import straightforward ZIP and 7z downloads. | Convenience |
| [1F](https://github.com/Gradyglenn41/Anima/issues/8) | Decide whether packed or hybrid output can preserve winners and justify its upkeep. | Deferred |
| [2A](https://github.com/Gradyglenn41/Anima/issues/9) | Inspect materials on meshes and in matched game views. | Later |
| [2B](https://github.com/Gradyglenn41/Anima/issues/10) | Compare complete materials and seasonal or regional choices. | Later |
| [3](https://github.com/Gradyglenn41/Anima/issues/11) | Organize presets and review multiple looks on the same NPC. | Later |
| [4](https://github.com/Gradyglenn41/Anima/issues/12) | Validate and export reviewed NPC distribution preferences. | Later |

**1F is optional.** Materials and Characters can proceed with loose output. The [Windows trial](docs/TOOL_TRIAL.md) determines which preview capabilities Anima needs to build.

## First usable release

### Find the baseline

Launch a portable Windows x64 executable from the MO2 dropdown. Work against the profile visible at launch. Allow an explicit game root for portable installs. On relaunch after a profile switch, repeat the lookup against the new environment. Outside MO2, let the user pick a base folder and label it as such.

For each requested Data-relative path, try the loose file in virtual Data. If absent, check active archives from the effective game settings and enabled plugins in the correct load order. Read the necessary plugin list, including implicit content where applicable. Avoid guessing from file timestamps or every BSA on disk. A known file can have an unknown source mod. Show **unresolved** when the effective file cannot be determined. Reserve **new** for a verified absence.

Test by changing loose priority and plugin order independently in a disposable setup. Compare known bytes and the enabled plugin list with independent references. Provide a small command-line lookup for repeatable checks. Leave full record parsing, a dedicated MO2 extension and any attempt to rebuild its conflict list out of the prototype.

### Compare only what the user drops

- Accept extracted mod roots, including disabled mods, and SSE BSAs. For a single DDS, ask for its relative path if ambiguous. Normalize paths and keep each source isolated, including custom paths absent from vanilla.
- Index archive entries and read only requested files for preview, hashing or export. Never unpack an entire installed mod into Data. For installers with choices, start from the selected installed variant. Leave full FOMOD handling and RAR support until there is demand.
- Show the baseline first, alternatives alongside it and the source of each panel. Synchronize pan and zoom. Group obvious companion maps and flag missing or uncertain matches. Avoid silently mixing alternatives.
- Collapse identical files. Offer a view limited to new or changed comparisons. Display accepted, rejected, undecided and excluded items. Support search, tags and notes. Review folder, category and provider defaults before applying them. Preserve explicit choices and locks.

### Save, build and undo

Start with a simple local project file. Track the selected provider and version when available, relative paths, relevant hashes, decisions and scope. Recheck affected inputs when a pack changes. Preserve choices across unrelated updates. Only add a database, broad indexing or thumbnail caches if measurements warrant them.

| User decision | Expected result on rebuild |
| --- | --- |
| Keep the existing game asset | No redundant copy of the baseline |
| Select a replacement | Copy the approved files and required maps from verified sources |
| Leave a decision pending | Keep it in the review queue |
| Clear a previous replacement | Omit it from the next clean output so the underlying file can return |
| Reopen with the previous Anima output enabled | Recognize the existing selection using the project manifest. Do not discard it as a duplicate or use the old output as the only source. |

Preview the planned changes, affected paths, shared dependencies and missing inputs. Stop affected exports when a required file is missing, changed or unresolved. Build a fresh, removable **loose-file** mod for the selected scope. Store the manifest outside the payload. After enabling it at the intended MO2 priority, verify the selected bytes. Check that disabling it restores the baseline.

**Release check.** Compare three packs on one road, save a choice, reopen with the output enabled, update one source under the same name, then clear and rebuild. The stale file must disappear without losing unrelated decisions.

### Archive reading and output

Reading a candidate BSA and determining which active BSA wins are separate tasks. Neither requires a BSA writer. Keep all exports loose, including selections read from archives.

Under normal Skyrim SE rules, a loose file at the same path wins over a packed replacement. Copying a loose winner into an archive while leaving it enabled changes nothing. Moving the source file would affect other users of that mod, including other profiles. Anima must leave installed sources alone.

Revisit packing only for a measured problem. A future trial could pack stable Anima-owned files with no remaining loose competitors, keep contested paths loose and verify archive activation, order, effective bytes and rollback. Include any loader plugin and rebuild costs in the decision. Compare startup, loading and stutter separately. Do not assume FPS or memory savings. Keeping everything loose is a valid final outcome.

## Materials

Reuse existing 3D previews where possible. Compare a flat texture, the same mesh with synchronized cameras and lighting, and matched game captures. Label fallbacks. Compare 1K, 2K and selective 4K at useful distances. Report estimated texture memory separately from measured game performance.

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

Prefer existing tools, then small adapters. Consider a focused upstream change or fork only after checking reuse terms and observed gaps. The initial Windows candidate is C# on .NET 10 with WPF, Mutagen and xUnit. Check compatibility with MO2 on a real launch before committing to that stack. Share lookup logic between the UI and command line. Add modules, test projects and build steps as features arrive.

[Project overview](README.md) · [Contributor guidance](AGENTS.md)
