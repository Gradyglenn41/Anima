# Phase 1D.5 · Flexible visual comparisons

[Comparison workflow #31](https://github.com/Gradyglenn41/Anima/issues/31) · [Preview cost #32](https://github.com/Gradyglenn41/Anima/issues/32) · [Previous trial](PHASE_1D4.md)

## A · Layout

Choose **2–6 total panes**, including Current. Four is the default. Overview stays a multi-row list. Inspect uses one row for two or three, a 2×2 grid for four and a 3×2 grid for five or six. A short page uses its actual pane count. Current remains first when unavailable. An explicit provider filter shows a pair. Pinning and paging remain independent of the six-card approval dialog.

Press F11 to enter fullscreen on the current display. Escape returns to the prior window state. The compact view makes room for images by hiding the sidebar and some chrome. Return to Overview outside fullscreen to access all project and review controls. The Windows trial caught an extra resize border when starting maximized. Removing the frame before re-maximizing corrected the fullscreen dimensions. Tests on the active display covered normal and maximized entry, window bounds, keyboard focus, selection and the Overview scroll position. Moving between displays with different scale factors remains unverified.

## B · Temporary shortlist

Use **Hide** in an Inspect pane to remove that alternative and enlarge the remaining comparisons. Open **Hidden** to restore one or all. No replacement fills a hidden slot. Hiding is scoped to one set and ends on leaving Inspect. It never writes a review decision or a project exclusion. A remaining alternative requires an explicit choice.

The same provider order drives headers, previews and keys 1–6. Pins follow provider references. When the layout cannot hold all pins, earlier pins stay fixed and the others lead the rotating slots. A pair can still page through alternatives. Optional pane count and extra pin fields extend JSON v1. The original first pin field remains valid. A restarted project restores the full comparison, including a locked choice and deliberate map exception.

## C · Preview path and measurements

**Before.** Each Inspect slot captured the original DDS and sent it to Pfim with its complete mip chain. WPF then copied full dimensions. Overview reduced a full bitmap after decoding. The earlier [1D.4 diagnostic](PHASE_1D4.md) found that sampled managed image references could disappear while process memory remained high.

**Now.** The viewer verifies the original bytes and extracts one suitable existing level for recognized block-compressed DDS files. A temporary single-level header describes that level to Pfim. The source, archive member and original SHA-256 remain authoritative. Supported layouts include DXT1/3/5 and recognized BC4/5 and DX10 BC formats, subject to decoder support. Unreadable input gets a warning. The preview capture ceiling remains 128 MiB.

- Each DDS uses its own aspect ratio. Fit uses the smaller of the width and height scale factors, applied to the texture’s long edge. The viewer estimates space before layout, then uses the arranged image surface, display DPI and linked zoom. It rounds demand up to a power of two. Two panes allow up to 4K at fit and 8K on zoom. Larger grids allow up to 2K and 4K respectively. Actual size depends on the asset. Linked pan and zoom persist through map changes. Inspect labels native, mip and scaled images.
- Resizing and zoom wait 180 ms for input to settle. Existing detail stays visible during refinement. A new request cancels obsolete work and discards stale results. An active synchronous Pfim decode must finish before the next decode can begin.
- One capture and decode runs at a time across Inspect, Overview and batch review. Reduced bitmaps own their pixels. Overview and batch request 256 px and retain at most 216 px per thumbnail. The existing 128-entry thumbnail limit is unchanged. No forced collection, decoder dependency, renderer or persistent cache was added.
- Retained image dimensions are bounded. Two 8K 32-bit surfaces alone can occupy 512 MiB, or six 4K surfaces 384 MiB. These figures exclude framework copies, the previous view during replacement and transient buffers. They are not process memory ceilings.

### Matched city replay

An unattended Windows WPF host opened the previous seven-alternative project. Each of three passes visited the same six architecture rows, including two 4K and four 8K bases. Duplicate collapse was off. Time to first image includes startup and project open. Navigation measures selection to completed linked previews, sampled about every 20 ms. Settled samples follow return to Overview and 3.5 s idle. The first process used unmodified merged code. Disk caches were not flushed. The repeat immediately followed the new implementation's first run.

| Measurement | Merged baseline | New viewer | Warm repeat |
| --- | ---: | ---: | ---: |
| First useful image | 1.83 s | 1.19 s | 1.04 s |
| Visible grid filled | 7.37 s | 1.61 s | 1.48 s |
| Median move, passes 1 / 2 / 3 | 3471 / 3314 / 3384 ms | 231 / 188 / 223 ms | 233 / 183 / 218 ms |
| Total load waits for 18 moves | 57.41 s | 3.78 s | 3.76 s |
| Peak working set | 3719 MiB | 657 MiB | 660 MiB |
| Settled working set | 2601 MiB | 411 MiB | 440 MiB |
| Settled private bytes | 2859 MiB | 415 MiB | 431 MiB |
| Managed heap estimate at rest | 443 MiB | 104 MiB | 114 MiB |
| GC committed at rest | 522 MiB | 152 MiB | 138 MiB |
| Cumulative managed allocation | 69013 MiB | 2852 MiB | 2852 MiB |

The [original 1D.4 run](PHASE_1D4.md) peaked at 3927 MiB. The fresh baseline reproduced the high cost. The new viewer ended the three passes at 548, 499 and 420 MiB. The gap between process private bytes and GC commitment fell from about 2337 to 263 MiB at rest. This is indirect evidence of lower non-GC commitment. It includes more than image allocations. It cannot attribute the old residual to a particular WPF, codec, graphics driver or allocator lifetime. No native allocation stack trace or VRAM measurement was available.

### Pane cost and limits

The real landscape test switched between two, four and six slots in one window. Each time includes about 200 ms of host settling. Working sets are samples after the switch, not independent per-layout maxima.

| Total panes | Before sizing, time / working set | After sizing, time / working set | Synthetic 8K mip chain, time / working set |
| --- | ---: | ---: | ---: |
| 2 | 437 ms / 272 MiB | 252 ms / 196 MiB | 219 ms / 413 MiB |
| 4 | 536 ms / 387 MiB | 223 ms / 204 MiB | 279 ms / 408 MiB |
| 6 | 1407 ms / 463 MiB | 288 ms / 198 MiB | 446 ms / 459 MiB |

Five generated 8K BC1 alternatives with an unresolved Current peaked at 466 MiB and settled at 466 MiB in Inspect. **Full decode fallback** was more expensive. A separate single-level synthetic 8K BC1 image required full decode before reduction to 1024 px. The run peaked at 1222 MiB and settled at 1002 MiB in Inspect. The pair switch took 439 ms including settling. The process had also decoded the fixture for Overview.

**Native detail.** A fullscreen pair showed a 2K mip of the real 8K architecture candidate at fit. Zooming 4× delivered its native 8192 px image in 3.77 s including debounce. That session peaked at 1583 MiB. A rapid sequence of 26 row changes at roughly 12 ms intervals ended on the requested path and provider. High zoom and files with no useful mips remain the expensive cases.

## D · Windows verification

- Used disposable [collection samples](PHASE_1D3.md) and a private desktop. The real six-pane landscape comparison used Current plus matching Atlantean, Cathedral, Noble, seasonal and Tomato complex material files. No paths were renamed to create conflicts. TomatoRim's separate PBR paths remained separate. Vanaheimr stayed distinct from Vyrthlan, which was not independently available in the sample.
- Exercised Northern Roads and compatible alternatives, excluding Blended Roads assets and plugin. Five visible images retained the same 2× zoom and pan transform through the normal switch. Browsed mountain, tree, foliage, armor and character sources. The real empty character entry remained unresolved. Synthetic checks covered missing, empty and oversized maps, equal bases with differing normals and the six-slot stress case.
- Tested all five layout counts, 3840×2160 fullscreen at 200% scale and a 1024×680 logical window. Routed WPF key events selected the displayed provider for each key 1–6 after two pins changed column order. Hiding four alternatives reduced six panes to two with the review snapshot unchanged. Individual restore, restore all, pin paging and a hidden locked choice passed. A 31-row scan retained multi-row Overview.
- Replayed the three merged batch corrections with 19 synthetic proposals. Undo and redo stopped at the dialog boundary. A manual jump to cards 7–12 continued to 13–18. Adding a set during retry closed the stale dialog with its hold intact. Reopening and retrying returned only the repaired card, then wrapped to skipped work. A transient message was overwritten by verification during the trial. A dedicated sidebar notice survived the repeat. Two comparison panes still allowed six approval cards.
- Reopened JSON v1 and independently checked the loose payload against saved choices, manifest paths, original hashes and exact members. Four landscape files totaled 9,088,324 bytes, with a Cathedral normal overriding the Tomato set. Two selectively read SSE BSA members totaled 350,106 bytes. Three files including a glow companion above the preview cap totaled 134,349,184 bytes. All nine files matched.
- On a disposable copy, unlocking and clearing the choice and rebuilding empty removed all four prior outputs. The standalone baseline still matched both original loose hashes and the two original absences.
- Release build, 142 tests and both Windows viewer publishes passed after owner review. Repository checks cover tracked paths and local documentation links.

## Owner review corrections

- **Overview.** Reserve every provider slot in heading order before the first asynchronous wait. On a six-column landscape row, pausing decode for 850 ms left two or three thumbnails visible. Every column center stayed fixed through completion. Key 2 chose the second column during the pause. WPF hit testing at the third button’s center and raising its Click event selected the third provider during the pause. Key 6 selected the last provider after completion. A separate native mouse-message trial on the private desktop did not activate the button. Physical mouse input remains unverified.
- **Feedback.** A wrapping notice shows failed choices independently of the normal footer. It also carries availability and verification warnings when the project strip is hidden. Changed bytes, a disappearing file, a missing column and a disconnected provider produced visible feedback. The compact WPF regression reopened two changed choices and checked that the warning returned to the project strip on resize.
- **Rectangular textures.** At 200% display scaling a four-pane image surface measured about 1870 × 631 physical pixels. Synthetic BC1 files with a 4096-pixel long edge gave the following results. All six reads matched the original SHA-256 values. The earlier navigation and memory measurements above predate this sizing correction.

| Original DDS | Fit | 2× zoom |
| --- | --- | --- |
| 4096 × 1024 | 2048 × 512 | 4096 × 1024 |
| 4096 × 4096 | 1024 × 1024 | 2048 × 2048 |
| 1024 × 4096 | 256 × 1024 | 512 × 2048 |

### Isolated MO2 verification

After the concurrent session ended, the published compatibility executable opened in the isolated lab. The instrumented host used a byte-identical compatibility viewer DLL to check virtual Data and selections. The lab used Northern Roads and excluded Blended Roads assets and plugin.

| Existing loose output | Matched original | Matched replacement | Unexpected |
| --- | ---: | ---: | ---: |
| Disabled before | 355 | 0 | 0 |
| Enabled | 282 | 73 | 0 |
| Disabled after | 355 | 0 | 0 |

The existing 73 files matched the private manifest. In a five-pane normal comparison with prior output enabled, both key 1 and the Current map action showed the instruction to disable output and refresh. The kept base and explicit normal exception stayed intact. After rollback, clearing the disposable choice and pressing the labeled key 3 selected Northern Roads with its own normal. Undo restored the saved exception.

The lab finished with output disabled and Overwrite empty. Snapshots around the instrumented viewer showed no changes to monitored inputs. MO2 refreshed its own disposable profile files at session boundaries. The monitored external plugin list stayed unchanged. The trial covered virtual loose winners only.

## Owner review

Review the delayed row, compact warnings, rectangular detail and native zoom cost. Leave [1E](https://github.com/Gradyglenn41/Anima/issues/7) deferred. Keep [game archive priority](https://github.com/Gradyglenn41/Anima/issues/4) unresolved and output loose. No import, packing, game launch, deployment or renderer work is part of this change.
