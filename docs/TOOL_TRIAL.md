# Phase 0B · Windows viewer and archive trial

[Issue #2](https://github.com/Gradyglenn41/Anima/issues/2) · [Working agreement](../AGENTS.md)

Can we use existing tools to compare today's texture against a dropped alternative, then export the selected loose files reliably? Test two viewers and one existing Skyrim SE archive reader. Use the same samples for both workspaces where practical.

**[Windows results and remaining checks](PHASE_0B.md)** · The following procedure documents the trial for future repeats. Do not implement Anima, fork a tool, pack BSAs, create a loader plugin or modify an MO2 setup during 0B.

## Starting evidence

| Tool | What to try | What to verify |
|---|---|---|
| [NIFDiff v1.4.176](https://github.com/floyd68/NIFDiff/releases/tag/v1.4.176) | Open several paths together. Compare models with linked cameras and images with linked zoom. | [Texture lookup](https://github.com/floyd68/NIFDiff/blob/v1.4.176/core/ResourceResolver.cpp#L625-L666) checks shared overrides before a model’s local asset root. Different panes can show the same source. |
| [TextureCompare v0.2.0](https://github.com/manfromanotherplace2137-ai/TextureCompare/releases/tag/v0.2.0) | Compare extracted DDS textures, save selections, reopen a project and export. | The [scanner](https://github.com/manfromanotherplace2137-ai/TextureCompare/blob/v0.2.0/src/texture_compare/core/scanner.py#L40-L79) starts with vanilla paths. The [exporter](https://github.com/manfromanotherplace2137-ai/TextureCompare/blob/v0.2.0/src/texture_compare/core/exporter.py#L140-L220) looks for a companion normal map. Check custom paths and the other maps a material needs. |
| [Mutagen archive reader](https://mutagen-modding.github.io/Mutagen/Archives/) or [BSArch](https://www.nexusmods.com/newvegas/mods/64745) | List a known SSE BSA and retrieve one selected texture with an existing tool. | Verify bytes against an independent reference. Record any need for full extraction and temporary space. |

Record the version and source actually tested. Check release notes and open issues if using newer builds. The observations above apply to the linked revisions.

## Prepare a small local sample

Use an isolated Windows work folder outside the game and MO2. Keep test assets, captures, logs, paths and hashes of private files local. Use existing available tools or official releases. Do not change live settings or install into a game directory. Work on disposable copies with empty output folders. Use current authorized assets only. No game launch or live profile change is needed.

Treat one known local root as the current baseline and a second as a dropped alternative. This simulates the comparison. Real MO2 verification belongs to 1A. Record each expected provider and content hash independently before testing. Use visibly different files at the same relative path, one identical pair and one mod-only path. Keep geometry constant.

| Sample | Deliberate difference | Evidence to collect |
|---|---|---|
| Road surface | Two packs, four seasons and one winter-only choice | The effective choice in every season, including the return to spring |
| Building | Same model and relative texture path in two providers, plus a mod-only path | Actual source in each pane and any skipped file |
| Armor | Separate metal and leather materials, with one missing companion map | Which maps display, fall back, get copied or go missing |
| Character | Same head and body with two compatible skin sets | Appearance at the neck and wrists, plus whether both combinations can remain available |

## Test the viewers

1. **NIFDiff.** Give each candidate its own local asset root with matching mesh and texture folders. Open both models together. Inspect the resolved files and compare with the expected hashes. Try a shared override on the disposable sample and check whether it masks the difference. Rotate the models and inspect the material slots.
2. **Seasonal layout.** Open eight matched images in pack order, spring through winter for each pack. Check whether both rows stay aligned when zoomed. Record whether the tool can label the seasons and return the selected provider to another application.
3. **TextureCompare.** Use the same extracted textures where applicable. Record omissions from the scan. Pick one winner, leave one item undecided and reopen the saved project. Export into an empty directory. Compare the output with the full expected map list, including the missing companion.
4. **Update and rollback.** Change one disposable source while preserving its name. Reopen the project and check whether the saved decision is flagged. Clear a choice, export into a second clean directory and verify the original inputs remain intact.
5. **Check the handoff.** Determine whether paths, choices and screenshots can pass between the tools without manual relabeling. Use existing matched game captures if available. Otherwise leave in-game lighting, seams or seasonal behavior unverified. A static preview cannot establish the runtime result.

## Test one archive reader

1. Use an existing, known Skyrim SE BSA. List its entries, locate a DDS by relative path and read that entry into memory or a disposable file. Compare the bytes against a trusted independent copy or second reader. Check a missing path too. No source archive should change.
2. Use a different loose DDS at the same path in the disposable sample. Establish the expected loose winner, then compare against the archived candidate with the loose copy absent from a second sample. Distinguish what the tools actually selected from what the game would be expected to load. Do not claim automatic resolution when you manually chose the file.
3. Record whether the reader needs a full unpack, what it costs to integrate and whether the viewer needs a temporary path. If a full extract is the only option, document the limitation and move on. Skip large extracts. Reading a file alone does not verify active archives or plugin order.
4. Keep exports loose. Briefly assess the [packing question](https://github.com/Gradyglenn41/Anima/issues/8) using existing evidence. If the original loose competitor stays enabled, a packed copy cannot supersede it. No packing experiment, performance study or profile changes are part of this trial.

## Decide how much to build

For each case, record **expected**, **observed**, **missing capability** and **smallest fix**. Distinguish a useful preview from an export that reproduces the chosen files. Keep test assets local and share only sanitized findings.

| If the trial shows… | Preferred next step |
|---|---|
| Existing tools cover the work | Keep them standalone and document the handoff. |
| Only provider mapping, selection or launch automation is missing | Add a small Anima adapter and reuse the existing preview applications. |
| A small change inside a viewer would solve the gap | Consider an upstream contribution or a focused fork. Compare maintenance cost with the manual work saved. |
| Neither tool can represent a needed choice | Implement the missing decision or export logic in Anima. Revisit rendering only for a demonstrated visual gap. |

NIFDiff uses a native Windows interface and Direct3D. TextureCompare uses Python and PySide6. A shared project file or launcher could avoid embedding both interfaces in one window. Leave the implementation language open until the trial identifies which parts need to communicate.

### Source reuse

Check the exact revision, dependencies and notices before copying or distributing code. NIFDiff provides an [MIT license](https://github.com/floyd68/NIFDiff/blob/v1.4.176/LICENSE) and [third-party notices](https://github.com/floyd68/NIFDiff/blob/v1.4.176/THIRD_PARTY_NOTICES.md). TextureCompare’s [v0.2.0 source tree](https://github.com/manfromanotherplace2137-ai/TextureCompare/tree/v0.2.0) has no explicit license file. Confirm applicable permissions before incorporating its code. Independent standalone evaluation remains an option.

## Deliver the result

Open a draft PR for issue #2 with a short `docs/PHASE_0B.md`. Link it from this page. Include tool versions and public sources, reuse terms, one row per check and a recommendation for [1A](https://github.com/Gradyglenn41/Anima/issues/3). Separate capabilities observed in Windows from source review or expectations. A compact table is enough.

| Check | Expected | Observed | Status | Gap and smallest fix |
| --- | --- | --- | --- | --- |
| Example case | Intended result | Actual behavior or missing evidence | Pass, fail or unverified | What to reuse, change or defer |

Continue independent checks if a tool or sample is unavailable. Document the exact remaining check and any blocker without including private details. Leave the PR open for review. A partial trial is useful but must not be reported as complete.

[Roadmap](../ROADMAP.md) · [Anima](../README.md)
