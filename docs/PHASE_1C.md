# Phase 1C · Visual texture comparison and selection

[Build and launch](../README.md#compare-visually) · [Viewer scope](https://github.com/Gradyglenn41/Anima/issues/5) · [1B comparison semantics](PHASE_1B.md)

The viewer runs on Windows x64 with .NET 10 and WPF. It reads an explicit standalone root or the loose files visible in a managed game's Data directory. The left pane stays pinned. Choosing a replacement changes only session state. The game provider stays unknown even when a file matches a known mod byte for byte. A loose miss leaves the baseline unresolved.

## What works

- **1C.1** shows one baseline and an alternative with linked fit, zoom and pan. Each preview hashes the buffer handed to the decoder. Hover over the hash to see the full SHA-256. Hover over the source name for its origin and exact archive member.
- **1C.2** accepts asset roots, explicitly mapped DDS files and direct or nested SSE BSAs. Point the viewer at the folder containing the textures directory. Each nested BSA has its own ID. A loose sibling does not erase a packed option. Equal hashes retain distinct choices. Page through two alternatives at a time or filter to one source.
- **1C.3** keeps explicit selections, deferrals, exclusions and locks in memory. Clear removes an unlocked decision. Restore reverses an exclusion for one path and source. A default applies to the exact folder, a top-level texture category or the whole provider. Inspect the list and protected count before accepting. Defaults can replace earlier unlocked defaults, but skip excluded entries, explicit choices, deferrals and locks. A pending default has no reviewed hash. Select its pane to approve the actual bytes.

The viewer reuses the CLI's path checks, candidate indexes and selective Mutagen reads in process. Adding candidates indexes only the additions. The navigation list is virtualized. The viewer loads the visible page on background work, serializes preview reads and discards results from superseded requests. It clears the previous images before loading. There is no persistent preview cache.

**Changes & unknowns** explicitly scans hashes over the selected provider or all candidates. It includes unresolved and unreadable comparisons. This optional scan may take time on large packs and can be canceled. Search narrows the resulting paths. Hiding identical or excluded alternatives affects each displayed page without removing providers from the index. Empty path filters show a no-match message. CLI `compare --only` with no matching candidate emits a diagnostic on stderr and preserves JSON and exit semantics. The viewer uses `--only` for initial navigation.

## Map checks and changes

Base, normal, model normal, specular, glow, mask, parallax, height and skin suffixes provide navigation hints. Use the source filter to inspect one provider's group. Each map requires a separate choice. The viewer never fills a gap from another provider. For a base, **Check** tests the candidate normal or model normal. For a suffix map, it tests the corresponding base.

| State | Meaning within this candidate |
| --- | --- |
| Unchecked | Only a name was indexed, or only one DDS was mapped and the rest of the pack is unknown |
| Missing | The indexed provider has no expected name |
| Ambiguous | Competing normal variants or colliding names prevent a unique lookup |
| Unreadable | A requested companion could not be read and hashed |
| Verified | The companion was read and hashed successfully. Decode and material suitability require their own review. |

The CLI's existing filename warnings remain advisory. Explicit viewer decisions retain the normalized path, provider origin and kind, exact member when packed, reviewed digest and baseline digest. IDs are local to the current index. Reopening a path reads fresh bytes. A changed digest or unavailable selection requires another look. Unlock a choice before replacing it. Use **Refresh** to rebuild indexes after additions, removals or archive changes. A size or timestamp change invalidates indexed BSA reads. There is no filesystem watcher. Keep inputs stable during reads. A filtered-out or removed provider may be outside the current view. Progress counts historical explicit reviews, including ones awaiting recheck.

## Decoder and supported scope

[Pfim 0.11.4](https://www.nuget.org/packages/Pfim/0.11.4) is a managed DDS decoder. The package identifies [this source revision](https://github.com/nickbabcock/Pfim/tree/0a00d8152ca4dc0e0a5821c6b8fd5261fca1e84d), targets .NET Standard 2.0 and declares no additional package dependencies. Its [MIT notice](../src/Anima.Viewer/Pfim-LICENSE.txt) is included in the viewer output and is compatible with GPL-3.0-only distribution. Pin the version and rerun color, error and real-file checks before upgrading. Retain the [distribution checks](../ROADMAP.md#distribution) for all dependencies.

| DDS encoding verified in the viewer | Examples |
| --- | --- |
| DXT1 / BC1 | Road, architecture, armor, model normal and packed normal |
| DXT5 / BC3 | Road, snow and armor |
| DX10 BC7_UNORM | Seasonal foliage |

The viewer displays the top-level RGB or grayscale image. It ignores alpha and does no shader, lighting or normal reconstruction. Other encodings are unverified. Unsupported decoder output, failed reads and invalid headers have no selectable preview. Limits include one 2D image, at most 8192 per side and 128 MiB of input per preview. Decoded images and mipmaps can use considerably more memory. This is for trusted local packs. Large library performance and malformed input coverage still need wider testing.

## Verification

- **Automated Windows checks.** The Release solution build and 55 tests passed. Coverage includes a synthetic BC1 color block, invalid and oversized previews, exact hash capture, duplicate providers, explicit misses, unreadable and ambiguous companions, single-file scope, changed bytes, member identity and protected defaults. The workflow builds the viewer in Release and MO2 configurations.
- **Standalone Windows trial.** A private WPF harness drove the real application controls and read the rendered pane labels. Disposable texture sets included controlled substitutions to make mismatches obvious. Three road candidates included duplicate and differing bytes. All 17 displayed digests across eight comparisons matched independent files or a separately extracted member. Direct and nested archive selections kept their own IDs and matched the same member. A missing loose baseline stayed unresolved. No game archive order was inferred.
- **Interaction.** Rapid row changes settled on the requested path. Hash filtering, empty search, mapped DDS, hiding and restoring alternatives, linked transforms, a locked normal, verified reads and missing maps were exercised. Replacing a disposable file under the same name flagged a locked choice. Refresh now forces a read even if WPF retains an equal row. A provider preview offered 39 of 40 paths, preserved the locked selection and marked its companion pending. The comparison pass preserved file hashes and timestamps. The harness supplied paths and drove controls programmatically. Physical shell drag gestures and broad hardware coverage remain unverified.
- **Isolated MO2.** On the tested MO2 2.5.2 setup Release exited before showing a window with `0xC0000005`. The separately published MO2 viewer opened and exited normally. The instrumented viewer under the same virtual filesystem displayed a virtual-only loose road and an external candidate with independently verified hashes. Physical Data lacked the test path. The viewer interval left the isolated game, candidate, mods, profiles and empty Overwrite unchanged. MO2 itself rewrote disposable profile metadata outside that interval. The live plugin list stayed unchanged. No game launch or system-wide protection changes were required. Prefer Release and retest after MO2 or USVFS updates.

## Handoff

[Issue #4](https://github.com/Gradyglenn41/Anima/issues/4) still needs independent game archive winner evidence. Keep NIFDiff separate. For [Phase 1D](https://github.com/Gradyglenn41/Anima/issues/6), start with a small versioned local project, stable provider references and revalidation of every approved map. Keep missing, changed and pending choices out of builds. Verify a previewed loose output in a clean directory, including clearing prior choices and rolling back with the previous output enabled. No persistence, output generation or packing is included here.
