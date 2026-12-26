# Phase 0B · Windows viewer and archive results

[Issue #2](https://github.com/Gradyglenn41/Anima/issues/2) · [Trial procedure](TOOL_TRIAL.md) · [Roadmap](../ROADMAP.md)

**Keep NIFDiff as a standalone preview.** It displayed distinct textures on identical models until a shared override made both panes use the same file. TextureCompare saved a choice but silently exported different bytes after a source update. Anima needs to verify the provider and contents behind each decision. Neither result justifies a renderer or a fork.

## What ran

The Windows trials used disposable roots A and B, independent SHA-256 inventories, identical geometry and fresh loose output directories. Some texture substitutions deliberately exaggerated differences. Resolver logs identified which files NIFDiff opened. Export checks compared actual files with the expected source bytes. No game launch, profile change or packing took place.

Both release ZIPs matched their published SHA-256 digests. NIFDiff ran from the release executable. TextureCompare's packaged executable reached the project screen. The comparison tests ran the unmodified tagged Python modules on Windows with Python 3.13.0, PySide6 Essentials 6.12.1 and Pillow 13.0.0. The harness used native and offscreen Qt windows, selection signals, the project store and direct exporter calls. The package specifies Python 3.14 or newer. Its full interactive workflow remains unverified.

## Preview and source identity

| Check | Expected | Observed on Windows | Result and smallest fix |
|---|---|---|---|
| Building | Same house, different roofs | Separate roots resolved the expected distinct roof files. Both views followed one orbit and zoom. | Pass. Launch explicit paths together. |
| Material slots | Inspect the selected shape in both panes | Picking a lattice shape showed matching nodes, shader flags, diffuse, normal and glow slots. | Pass. Use the inspector for diagnosis and verify resolved bytes separately. |
| Shared override | Preserve the A/B difference | Both roof lookups switched to the shared folder. The difference disappeared while two models remained open. | Fail for isolated comparison. Check overrides before launch and flag unverified sources. |
| Roads | Two rows of four at matched zoom | Eight DDS paths opened in pack order. All eight zoom indicators moved from 100% to 225% together. | Pass for preview. Supply season labels outside the viewer. |
| Winter exception | A through autumn, B in winter, A again in spring | Applying the snow-only export over A produced A/A/A/B/A in the sample. Regional road variants stood in for seasons. Real summer and winter foliage also displayed separately. | Pass for file selection. Runtime switching and lighting remain unverified. |
| Armor | Distinguish complete hide from incomplete iron | Both rendered. The log recorded a missing iron normal in B. No fallback source was established for that map. | Pass for diagnosis. Require a map inventory before export. |
| Skin sets | Keep both looks available and inspect seams | Standard and aged normals loaded on matching head, body and hand meshes in separate roots. Facial detail changed. | Separate previews passed. Joined neck and wrist seams and persistent NPC choices remain unverified. |
| Handoff | Transfer source, label and choice together | Both viewers accepted the same loose inputs. We had to map panes and project selections manually. No automatic round trip was verified. | Keep a path and provider manifest. Defer viewer integration. |

## TextureCompare decisions and output

| Check | Expected | Observed on Windows | Result and smallest fix |
|---|---|---|---|
| One alternative | Open A and B | Scanning succeeded, but window creation raised a missing `mod2_available` argument. Adding A again as a second control allowed comparison. | Fail in the source harness. Recheck the packaged two-column workflow before depending on it. |
| Scan | Include custom paths and collapse duplicates | The two-root scan returned 25 entries. It omitted a B-only roof and retained identical files. The control added a 26th entry. | Fail. Use the union of relative paths and compare hashes. |
| Save and reopen | Restore the snow selection and leave other entries undecided | The XML restored the current path and just one selection. Its diffuse and normal exported byte-for-byte from B. | Pass for a simple pair. |
| Same-name update | Flag a stale decision | After replacing B's snow diffuse with verified different A bytes, reopening kept B selected. Export silently copied the changed file with B's existing normal. | Fail. Store per-map hashes and require review of changed inputs. |
| Companion maps | Export the full intended set or block | Hide exported diffuse and normal. Iron exported only diffuse despite the absent normal and available mask. Window glow was omitted. A head diffuse did not bring its model-space normal, specular or skin map. | Fail. Track required and optional maps explicitly. Show omissions before writing. |
| Clear and rebuild | Remove the replacement | Toggling off the choice and exporting to a fresh directory produced zero files. Input hashes matched after restoring the deliberate edit. | Pass for clean rebuild. Disabling an enabled output in MO2 remains unverified. |

## Archive checks

| Check | Expected | Observed on Windows | Result and smallest fix |
|---|---|---|---|
| Selected SSE BSA | List names and stream one entry | Mutagen listed 52 entries. One DDS stream yielded 175,053 bytes identical to the first entry read independently by bethesda-structs. The absent path had no match. | Pass. Keep the index and request streams on demand. |
| Loose competitor | Resolve different bytes at the same path | With a single BSA configured, NIFDiff logged a local loose normal for one mesh and the archived normal for the other. The archive still matched its original. | Pass for this viewer setup. Active archives, plugin priority and game winners remain unverified. |
| Temporary space | Avoid full extraction | Mutagen streamed to a single disposable file. NIFDiff also resolved the BSA directly. TextureCompare used loose paths. | Pass. Materialize only requested files for path-based tools. |

**Keep exports loose.** A remaining loose competitor would still win over a packed selection under normal rules. Archive activation, rebuilds and rollback add work with no measured benefit here. Leave [packing](https://github.com/Gradyglenn41/Anima/issues/8) deferred.

## Reuse and maintenance

- [NIFDiff 1.4.176](https://github.com/floyd68/NIFDiff/releases/tag/v1.4.176) uses native Windows UI and D3D11. Its [resolver](https://github.com/floyd68/NIFDiff/blob/v1.4.176/core/ResourceResolver.cpp#L625-L666) explains the masking result. The [MIT license](https://github.com/floyd68/NIFDiff/blob/v1.4.176/LICENSE) and [third-party notices](https://github.com/floyd68/NIFDiff/blob/v1.4.176/THIRD_PARTY_NOTICES.md) cover different components, including NifSkope-derived code, FD2D, Floar, DirectXTex, spdlog, zlib and LZ4. A launcher avoids maintaining that native stack. Consider an upstream per-pane override option only if isolation proves burdensome.
- [TextureCompare 0.2.0](https://github.com/manfromanotherplace2137-ai/TextureCompare/tree/v0.2.0) has no explicit project license in the tag. Keep it standalone. Do not incorporate or redistribute its code without permission. Its [scanner](https://github.com/manfromanotherplace2137-ai/TextureCompare/blob/v0.2.0/src/texture_compare/core/scanner.py), [project store](https://github.com/manfromanotherplace2137-ai/TextureCompare/blob/v0.2.0/src/texture_compare/core/project_store.py) and [exporter](https://github.com/manfromanotherplace2137-ai/TextureCompare/blob/v0.2.0/src/texture_compare/core/exporter.py) explain the baseline filter, path-based choices and normal-only pairing. Maintaining Python, Qt and Pillow would still leave those gaps.
- [Mutagen.Bethesda.Core 0.55.0](https://www.nuget.org/packages/Mutagen.Bethesda.Core/0.55.0) worked with .NET 10. Its package declares GPL-3.0-only and pulls in compression, store discovery and framework dependencies. Review distribution compatibility before adopting it for archive work. [bethesda-structs 0.1.4](https://pypi.org/project/bethesda-structs/0.1.4/) declares MIT and uses Construct and LZ4. Its file parser loaded the small archive into memory for reference. Keep it test-only.

## Minimum next step

For [1A](https://github.com/Gradyglenn41/Anima/issues/3), try a Windows x64 C# .NET 10 command-line diagnostic with built-in file I/O and SHA-256. Accept an explicit game root or standalone base, verify one known virtual Data path, and report the visible bytes, unknown provider or profile and unresolved archive cases. Read the effective plugin list when available. A missing loose file alone cannot establish a new asset.

Verify relaunch, swapped loose priority and independent plugin-order changes in an authorized disposable MO2 setup. Compare with an independent reference and check for writes. Defer WPF, archive dependencies and project storage until their respective phases. Later, retain selections by source, relative path and hash, preview missing companions and rebuild a separate loose folder from verified originals.
