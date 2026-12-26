# Anima roadmap

Anima should let a modder answer three questions about a change. Which files supplied the preview? Does the combination look right? Can I reproduce or undo my decision?

The milestones below describe proposed work. The choice of renderer, interface framework and export formats remains open until the [tool trial](docs/TOOL_TRIAL.md).

## 1. Evaluate existing viewers

Test both NIFDiff and TextureCompare on the same small set of known assets before implementing a viewer. Verify the sources behind each preview and compare an exported selection with the expected files. Assess standalone use, a small connector, an upstream contribution and a narrowly scoped fork. Build only the missing functionality that materially improves the workflow.

**Milestone** • A recommendation backed by observed results, known limitations, licensing checks and estimated upkeep. If the tools already solve the preview problem, use them.

## 2. Share the catalog and review history

- Begin with a read-only scan of selected mod folders. Add MO2 profile and archive resolution where needed. Distinguish installed files, enabled providers, generated files and the assets that actually win.
- Record each provider, version, relative path, content hash and associated mesh or material. Group maps by the references that use them. Include custom assets even when vanilla has no matching file.
- Give both workspaces search, tags, filters, bulk edits and a way to resume a review. Save accepted, rejected and undecided choices with notes. Preserve manual choices when rescanning.
- Flag decisions affected by an update. A changed file under an unchanged name needs review. An unrelated mod update should leave existing decisions intact.

**Milestone** • Reopen a project, explain a duplicate path and identify which saved choices changed after replacing one test file.

## 3. Compare assets in context

Use one comparison workflow for both workspaces. Support flat textures, a model under controlled lighting and matched game screenshots. Synchronize image zoom and model cameras where the viewer supports it. Label the actual source of each panel and any fallback. Keep preview results distinct from in-game observations.

Start with existing 3D rendering. Compare 1K, 2K and selective 4K versions at a useful viewing distance. Report estimated texture memory separately from measured game performance. Use targeted in-game checks for visible seams, clipping and incorrect materials. Add a dedicated test environment only if repeated checks justify it.

### Characters

- Organize BodySlide presets and appearance assets with custom categories and compatibility rules. Support bulk edits with a review step. Optional classification suggestions should leave final choices with the user.
- Keep the NPC, expression, pose, body shape and lighting fixed when comparing skins. Change one variable at a time. Check head and body matching, neck, wrists, ankles, complexion, age, overlays, hair and eyes.
- Approve multiple combinations for variety. Distinguish an individual assignment, an eligible pool and an exclusion. Show why a combination is eligible or blocked. Preserve custom NPC assets and explicit choices.
- Plan skin and asset assignments with SynthEBD and body preset preferences with OBody. Evaluate OSkin separately for overlapping responsibilities. Give each assignment one owner and verify the actual supported formats before writing files.

**Milestone** • Compare two looks on the same NPC, keep both available for distribution, and pin one to that character without changing any unrelated assignment.

### Materials

| Assets | First comparison |
|---|---|
| Terrain, trees and flora | Tiling, blending, seasonal transitions, wetness and distant appearance |
| Architecture and clutter | Timber, stone, plaster, roofs and paving separately, then the assembled building, street and interior |
| Armor, weapons and clothing | Metal, leather, cloth and effects on a complete set under daylight and interior lighting |
| Creatures | Fur, scales and skin across the actual mesh and its seams |

Choose a **complete material**. Keep the relevant color, normal, roughness, metalness, height, glow and other maps with their definitions. Inspect texture sets, shared mesh paths and generated PBR assignments before allowing a local exception. Flag missing maps and unintended cross-pack combinations.

#### Seasonal review

Compare providers for a single season, then view each provider across the year. Include winter back to spring. Show the effective result after all choices and fallbacks. The following example uses hypothetical pack names.

| Road dirt | Spring | Summer | Autumn | Winter |
|---|---|---|---|---|
| Default choice | Pack A | Pack A | Pack A | Pack A |
| Seasonal exception | — | — | — | Pack B |
| Effective selection | Pack A | Pack A | Pack A | Pack B |

Check the autumn-to-winter and winter-to-spring boundaries, adjoining surfaces and a location outside the intended area. Keep one consistent default if it looks better across the full year. If the game cannot isolate an override, explain the shared dependency before export. Confirm finalists in game, including actual seasonal changes.

**Milestone** • A single winter override changes only the intended material. Clearing it restores the default without losing previous review decisions.

## 4. Generate reviewable outputs

Show a dry run listing intended changes, unresolved references, affected NPCs or locations and expected winners. Stop an affected export if a required file is missing or the selected source changed since review.

- **Materials** — Generate a separate removable MO2 output for the reviewed scope. Include a source manifest and rollback instructions. Check the result after relevant patch generation.
- **Characters** — Prepare reviewed compatibility and distribution choices for the selected tools. Validate a small representative sample before wider distribution.

Keep originals intact. Rebuild into a clean output so a discarded choice cannot survive as a stale file. A user should be able to disable a material override without losing character selections, and vice versa.

[Back to Anima](README.md)
