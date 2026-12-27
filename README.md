# Anima

Anima is a Windows toolkit in development for comparing Skyrim Special Edition textures and managing NPC appearance. Its read-only commands inspect a loose file or compare alternatives through Mod Organizer 2 (MO2) or against a standalone asset tree.

The [Phase 1C.4 viewer](docs/PHASE_1C4.md) groups each base texture with matching maps from the same provider. Use Overview to compare several sets at once, then open [Inspect](docs/PHASE_1C.md) for linked detail views. The [Phase 1D.1 viewer](docs/PHASE_1D1.md) saves decisions locally and verifies them when you reopen a project. [Phase 1D.2](docs/PHASE_1D2.md) adds approval pages and verified loose output. The [Phase 1D.3 trial](docs/PHASE_1D3.md) measures a 14-provider collection, including review effort and rollback. [Phase 1D.4](docs/PHASE_1D4.md) adds continuous review, focused queues and progress reporting.

## Build and test

Use Windows x64 and the .NET 10 SDK. Run these commands from the repository root.

~~~powershell
dotnet build Anima.slnx -c Release
dotnet test Anima.slnx -c Release --no-build
dotnet publish src/Anima -c Release -o artifacts/release
dotnet publish src/Anima.Viewer -c Release -o artifacts/viewer
~~~

Keep the publish directory together. The viewer needs the x64 .NET 10 Desktop Runtime. The Windows SDK for .NET 10 includes it.

## Compare visually

~~~powershell
.\artifacts\viewer\Anima.Viewer.exe
.\artifacts\viewer\Anima.Viewer.exe --base ".\Base" --source ".\PackA" --source ".\PackB" --only "textures\test\road.dds"
.\artifacts\viewer\Anima.Viewer.exe --base ".\Base" --source ".\Pack.bsa" --source ".\alternate.dds" --path "textures\test\road.dds"
~~~

1. Choose **Set base** for the folder containing the textures tree. Drop one or more mod folders, SSE BSAs or DDS files onto the window. Confirm a relative target for each individual DDS. The viewer uses `--only` as a starting selection. Other paths stay available.
2. Start in **Needs review**. Narrow the list by category, folder, search or provider. **Scan scope** checks all sets matching those filters, including rows outside the current queue. Use it before relying on hash-based queues. Click again to cancel. Category counts show resolved and remaining sets.
   - **Competing providers** finds sets covered by multiple candidates, even before scanning.
   - **Baseline differences** finds a verified change against Current, including a single replacement. **Unscanned** means the comparison is incomplete. **Identical** requires matching complete sets.
   - **Needs attention** includes stale, blocked, incomplete and unresolved work. **All textures** includes every set in scope. Queues may overlap.
3. Current always occupies the first slot, even when the winner is unresolved. Choose **Keep** or **Select** for a whole set. A choice includes the same provider's unambiguous, readable companions. A warning or pending proposal needs attention. A mapped DDS carries no sibling information. Hover over the map count or warning to see membership and known gaps.
4. Choose **Panes** for two through six total slots, including Current. The default is four. Use **Pin** and the page arrows for large provider lists. Earlier pins stay in place as space allows. When there are more pins than fixed slots, remaining pins lead the rotating alternatives. A provider filter gives a direct pair. Uncheck **Collapse duplicates** to expand equal sets. On entry to a focused queue, the first comparison helps choose the columns. Current, saved picks and new or changed providers take priority. The numbers stay fixed as you move. Use the page arrows for additional providers, or **All providers** to remove a provider filter.
5. Double-click a row or press Space for **Inspect**. Press **F11** for fullscreen and **Esc** to return. Use the wheel to zoom, drag to pan and click the zoom value to fit. Open **Maps** for an individual map and **Use map** for a deliberate exception. Remove that exception to follow the set again. **Defaults** previews pending suggestions only.
6. **Refresh** after changing inputs. An unavailable provider keeps its previous paths without providing cached bytes. Restore the source and retry **Refresh**, or choose the failed top-level input under **Provider** and use **Locate unavailable input**. A nested archive belongs to its folder. Anima verifies the relocated source before counting its selections as resolved. Changing the baseline starts a fresh review.

**Shortlist.** In Inspect, **Hide** removes just that alternative for the current comparison. The other visible panes grow to fill the space. Use **Hidden** to restore one or all. Changing sets or leaving Inspect clears the temporary list. Hiding never approves a choice or changes exclusions. The keyboard numbers follow the visible labels. Use **Exclude** only for a project decision. Return to Overview for sidebar controls on compact displays.

**Preview quality.** A mip is a lower-resolution image already in the DDS. Inspect shows the displayed and original sizes. Zoom to request more detail. **Scaled** indicates downsampling after decode. Six panes can show up to 2K at fit and 4K on zoom. Use two panes for supported 8K detail. A project keeps pane count and pins, not hidden candidates or decoded images. [Windows measurements and limits](docs/PHASE_1D5.md) cover memory and fallback costs.

**Map exceptions.** Both **Select set** and **Use map** recheck the displayed source and current baseline. If either changes, refresh and inspect the result again. For example, select a road from one pack and deliberately use a matching normal from another. The first pack still reports its missing normal, but the combined choice can count as resolved. Undo or remove the exception to restore the original gap. A competing normal type stays pending.

## Save and resume

1. Start with **New** (Ctrl+N), choose a base and add providers. **Save** (Ctrl+S) asks for a private `.anima.json` file. Its filename supplies the project name. Keep it outside the entire game installation, source mods, Overwrite and output trees.
2. Use **Open** (Ctrl+O) or run `.\artifacts\viewer\Anima.Viewer.exe --project ".\Projects\Roads.anima.json"`. For virtual Data, launch with the intended MO2 profile and `--game-root`, then use Open. If the saved game location differs, cancel or explicitly open it for review. A mismatch with the launch root stays unresolved until you relaunch against the intended installation. Missing inputs retain their choices. Use **Refresh** or locate them under **Provider**.
3. The asterisk marks unsaved work. After a save or successful open, Anima autosaves settled edits. **Save As** (Ctrl+Shift+S) switches to another file. **Recover** opens a previous `.anima.json.bak` as an unsaved copy. Give it a fresh name. Undo and redo stay in the current session.
4. Check **Changed sources** for stale decisions and **New alternatives** for competing packs, including locked choices. Verification runs in the background. Hash-based queues may need **Scan scope**. See the [project format, limits and Windows results](docs/PHASE_1D1.md).

## Approve and build

1. **Select set** explicitly approves a linked set. For a batch, open **Inspect → Defaults** on a provider. Apply a whole-provider preference, then category and folder refinements. These remain pending. A more specific proposal survives a broader one.
2. Narrow the scan scope using the sidebar. **Review batch** shows the current image, proposed base and normal for up to six eligible sets per page. **Approve & Continue** rechecks only the ready cards shown for approval and opens the next page. **Continue** passes a fully blocked page. Use **Defer** on a single card. Open **Blocked** or **Deferred** and choose **Retry shown** after fixing a provider or when ready to reconsider. After a manual page jump, approval continues beyond the last displayed card and wraps to skipped cards at the end. If retry changes the collection scope, the dialog closes with holds intact. Reopen **Review batch** and retry from the updated list. Inside the dialog, Ctrl+Z and Ctrl+Y affect only actions from this visit. Close it to access earlier history in the main window. Save to retain holds and your place across restarts. History stays in the current session.
3. **Export preview** saves the project if needed and verifies all project decisions, including those outside the current filter. Check every **Copy** row, fallback, omitted duplicate and blocked set. **Build … only** replaces the output with the verified subset. It omits blocked sets, including their previously generated files.
4. **Build** creates a fresh folder beside the saved project. For `Roads.anima.json`, the removable mod is `Roads.anima.json.build\Anima Output`. Keep the adjacent `manifest.json` private. Hover over the success message for the folder location. Anima never installs or enables the mod.
5. Clear a decision, save and rebuild to remove its files. Replace a disposable test copy as a unit to avoid retaining obsolete files. Disable that copy to restore underlying winners. If a previous build masks the baseline, disable it and verify the underlying files before relying on them.

**When Current matches your last build**, Anima keeps your existing decision if you try to choose that output as a baseline. To choose the underlying map, disable the test output in MO2, relaunch Anima under that profile and refresh. To remove an override, clear the decision and rebuild. You can keep the original base and deliberately choose a different normal. Save As starts a separate output identity.

**Empty DDS** means a source file has zero bytes. Its set cannot pass batch approval or export while the empty map is selected. Choose another pack or use **Inspect → Maps → Use map** to replace the affected map from a readable provider. The original pack keeps its warning.

Export streams approved files, including companions above 128 MiB. Image previews retain their 128 MiB per-file limit. Inspect can verify a known oversized map by hash without decoding it. A capped preview alone does not invalidate a saved choice. See the [Windows verification report](docs/PHASE_1D2.md) for safety checks, output ownership and the unresolved game archive boundary.

## Review shortcuts

| Shortcut outside text entry | Action |
| --- | --- |
| F11 / Esc | Toggle fullscreen / leave fullscreen |
| 1–6 | Choose the labeled column, including current on 1 |
| Up / Down | Move between sets |
| Space | Toggle Overview and Inspect |
| D | Defer the set |
| Ctrl+Z / Ctrl+Y | Undo or redo one decision |

Enable **Auto-advance** to move after choosing or deferring. Otherwise the current row stays available for adjustment. Reapply a filter or scan to update queue membership. The [comparison CLI](docs/PHASE_1B.md) retains its existing per-file behavior.

**Through MO2**, add the published Anima.Viewer.exe as an executable, set **Start in** to its directory and use <code>--game-root "D:\Example\Game"</code> with the actual managed game root containing Data. Launch it under the desired profile, then drop candidates. Only loose files visible to that process establish the baseline. A missing loose file remains unresolved.

Try Release first. If startup fails on an affected MO2 setup, use <code>dotnet publish src/Anima.Viewer -c MO2 -o artifacts/viewer-mo2</code> and point MO2 at the separate Anima.Viewer.exe in that folder. This opts the app host out of hardware shadow-stack protection. Leave system settings alone.

## Inspect one file

~~~powershell
.\artifacts\release\Anima.exe inspect --base ".\PackA" --path "textures\test\road.dds"
.\artifacts\release\Anima.exe inspect --game-root ".\Game" --path "textures/test/road.dds"
~~~

Replace the sample directories and path with your own. The base contains the asset tree directly. The game root contains Data. Use one local root and a path relative to that tree, without a leading Data component. Slash direction is normalized. Absolute asset paths, traversal, empty components, device names, alternate data streams and links or junctions are rejected. Use stable directories while inspecting.

| Exit | Meaning |
|---|---|
| 0 | Visible loose file with size in bytes and SHA-256, or help requested |
| 1 | Unresolved. No visible loose file. An archive may still contain it. |
| 2 | Invalid arguments, root or path |
| 3 | Read failure, for example a locked file |

Successful and unresolved inspections print one JSON object to stdout. Errors go to stderr. Provider and profile stay unknown. Matching bytes do not identify a mod. Game mode also reports explicitly enabled entries in the process-visible Skyrim Special Edition plugins.txt in Local AppData. This list is partial, may belong to another setup outside MO2 and may be unavailable. If BOM-less UTF-8 and the Windows code page disagree, the UTF-8 reading is tentative and marked `uncertain`. Standalone mode skips the list. Keep output private.

## Compare alternatives

~~~powershell
.\artifacts\release\Anima.exe compare --base ".\Base" --source ".\PackA" --source ".\PackB"
.\artifacts\release\Anima.exe compare --game-root ".\Game" --source ".\PackA" --source ".\alternate.dds" --path "textures\test\road.dds"
~~~

Supply the directory containing the asset tree for each pack. For a single DDS, always follow its source with an explicit Data-relative mapping. Only candidates are enumerated recursively. Links and junctions are rejected. Keep roots stable during comparison.

JSON lists the baseline first, then numbered providers in input order. IDs refer to that run only. Rows are sorted by lowercase relative path. Each present file has a size and SHA-256. Equal content keeps separate source IDs. Missing candidates, unresolved baselines, uncompared alternatives and read errors have distinct statuses. A candidate normal is checked only within its source. The suffix hints are advisory and cannot prove material membership.

Exit 0 means the comparison ran, including differences and unresolved rows. Exit 2 means invalid input. Exit 3 indicates a read failure or collision. Check partial JSON for affected rows when available. Output includes local paths and should stay private.

### Compare Skyrim SE archives

~~~powershell
.\artifacts\release\Anima.exe compare --base ".\Base" --source ".\Pack.bsa" --only "textures\test\road.dds"
.\artifacts\release\Anima.exe compare --base ".\Base" --base-archive "A.bsa" --base-archive "B.bsa" --source ".\Pack"
.\artifacts\release\Anima.exe compare --game-root ".\Game" --game-ini ".\Profile\Skyrim.ini" --source ".\Pack"
~~~

- **Alternatives.** Supply a BSA directly or inside a folder. Each archive has its own source ID and each result retains the member path. A folder's loose match is identified by `shadowedBy`. Use `--only` to restrict results to one candidate path. An explicit miss reports a diagnostic on stderr and keeps the empty JSON result and exit meaning. Otherwise all candidate DDS paths are requested. Indexing reads names and comparison streams selected bytes without extracting to disk.
- **Standalone baseline.** Supply BSA names relative to the base in increasing priority. A loose file wins, then the last listed archive containing the member. Unlisted archives are ignored. This models an explicitly selected stack.
- **Game baseline.** Use `--game-ini` with a known effective settings file to discover possible archive matches. The report separates INI, implicit and enabled-plugin evidence. Negative IDs refer to indexed baseline archives. Anima cannot verify the entire active order yet. A loose miss remains `unresolved` even with matching archives.

See [Windows comparison results, sample JSON and distribution considerations](docs/PHASE_1B.md).

## Run the CLI through MO2

1. Add an executable in MO2. Set **Binary** to the published Anima.exe and **Start in** to its directory.
2. Set **Arguments** to <code>inspect --game-root "D:\Example\Game" --path "textures\test\road.dds" --pause</code> with the actual managed game root and asset path.
3. Select the profile and launch Anima. Press Enter to close the console. Omit the optional pause for automation. Relaunch after changing profiles.

**Compatibility option.** The default host failed before startup on the [tested MO2 2.5.2 setup](docs/PHASE_1A.md). For this case run <code>dotnet publish src/Anima -c MO2 -o artifacts/mo2</code> and point MO2 at that executable. This build opts out of hardware shadow-stack protection for Anima's host only. Prefer Release when it works. No system-wide security change is needed.

## Comparison workflow

1. Launch Anima from Mod Organizer 2 (MO2) like any other executable. When working outside MO2, choose a base folder.
2. Drop in mod folders or Skyrim SE archives. Compare a texture with the current winner without changing the active profile.
3. Keep the current choice, pick a replacement, or defer the decision. Review related maps together and hide duplicates.
4. Save the project. Build a separate, removable **loose-file override** containing the approved replacements. Reopen it later to review only what changed.

For example, compare three road surfaces, keep the existing stone and replace only the dirt. When a fourth pack arrives, previous decisions should still be there.

## Two workspaces

| Workspace | What you review | Result |
| --- | --- | --- |
| [Materials](ROADMAP.md#materials) | Landscapes, architecture, equipment, flora, creatures and clutter in matched views | A default material and supported seasonal or regional exceptions |
| [Characters](ROADMAP.md#characters) | BodySlide presets, skin sets, hair, eyes, overlays and NPC compatibility | Multiple approved looks, individual choices and distribution preferences for SynthEBD and OBody |

Both workspaces share the catalog, previews and review history. Changing one NPC's skin must never replace everyone's textures.

## Start here

- [Roadmap and tracked work](ROADMAP.md)
- [Windows trial for NIFDiff, TextureCompare and BSA reading](docs/TOOL_TRIAL.md)
- [Development workflow and local checks](AGENTS.md)

The repository is public. Keep personal projects, game files, captures, archives, machine paths and load orders outside Git.

## License

Copyright © 2026 Anima contributors.

You may redistribute and modify Anima under the [GNU General Public License, version 3 only](LICENSE) as published by the Free Software Foundation (SPDX identifier `GPL-3.0-only`). Anima comes without warranty, including any implied warranty of merchantability or fitness for a particular purpose.

Third-party components retain their own licenses. Anima uses [Mutagen.Bethesda.Core 0.55.0](https://www.nuget.org/packages/Mutagen.Bethesda.Core/0.55.0) for selective SSE archive reads and [Pfim 0.11.4](https://www.nuget.org/packages/Pfim/0.11.4) under the [MIT license](src/Anima.Viewer/Pfim-LICENSE.txt) for DDS previews. The project license grants no rights to redistribute game or mod assets.

Before distributing binaries, check the exact direct and transitive dependencies, include the license and required notices, and provide the corresponding source and build instructions for that version. See the [release checklist](ROADMAP.md#distribution).
