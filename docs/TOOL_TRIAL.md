# Viewer reuse trial

**Question** • Can Anima share one review workflow for characters and materials while existing tools handle the previews?

**Status** • Source review only. Both Windows trials are pending. Complete them before building a viewer or maintaining a fork.

## Starting evidence

| Tool | What to try | What to verify |
|---|---|---|
| [NIFDiff v1.4.176](https://github.com/floyd68/NIFDiff/releases/tag/v1.4.176) | Open several paths together. Compare models with linked cameras and images with linked zoom. | [Texture lookup](https://github.com/floyd68/NIFDiff/blob/v1.4.176/core/ResourceResolver.cpp#L625-L666) checks shared overrides before a model’s local asset root. Different panes can show the same source. |
| [TextureCompare v0.2.0](https://github.com/manfromanotherplace2137-ai/TextureCompare/releases/tag/v0.2.0) | Compare extracted DDS textures, save selections, reopen a project and export. | The [scanner](https://github.com/manfromanotherplace2137-ai/TextureCompare/blob/v0.2.0/src/texture_compare/core/scanner.py#L40-L79) starts with vanilla paths. The [exporter](https://github.com/manfromanotherplace2137-ai/TextureCompare/blob/v0.2.0/src/texture_compare/core/exporter.py#L140-L220) looks for a companion normal map. Check custom paths and the other maps a material needs. |

Record the version and source actually tested. Check release notes and open issues if using newer builds. The observations above apply to the linked revisions.

## Prepare a small local sample

Use disposable copies and a fresh output directory. Write down the expected provider and hash of each file independently of either viewer. Pick visibly different examples and keep model geometry constant for texture comparisons.

| Sample | Deliberate difference | Evidence to collect |
|---|---|---|
| Road surface | Two packs, four seasons and one winter-only choice | The effective choice in every season, including the return to spring |
| Building | Same model and relative texture path in two providers, plus a mod-only path | Actual source in each pane and any skipped file |
| Armor | Separate metal and leather materials, with one missing companion map | Which maps display, fall back, get copied or go missing |
| Character | Same head and body with two compatible skin sets | Appearance at the neck and wrists, plus whether both combinations can remain available |

## Run both trials

1. **NIFDiff.** Give each candidate its own local asset root with matching mesh and texture folders. Open both models together. Inspect the resolved files and compare with the expected hashes. Try a shared override on the disposable sample and check whether it masks the difference. Rotate the models and inspect the material slots.
2. **Seasonal layout.** Open eight matched images in pack order, spring through winter for each pack. Check whether both rows stay aligned when zoomed. Record whether the tool can label the seasons and return the selected provider to another application.
3. **TextureCompare.** Use the same extracted textures where applicable. Record omissions from the scan. Pick one winner, leave one item undecided and reopen the saved project. Export into an empty directory. Compare the output with the full expected map list, including the missing companion.
4. **Update and rollback.** Change one disposable source while preserving its name. Reopen the project and check whether the saved decision is flagged. Clear a choice, export into a second clean directory and verify the original inputs remain intact.
5. **Check the handoff.** Determine whether paths, choices and screenshots can pass between the tools without manual relabeling. Use a matched game capture for any final lighting or skin judgment. Mark unavailable evidence as unverified.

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

[Roadmap](../ROADMAP.md) · [Anima](../README.md)
