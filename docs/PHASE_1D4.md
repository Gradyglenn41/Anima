# Phase 1D.4 · Review efficiency and navigation

[Issue #29](https://github.com/Gradyglenn41/Anima/issues/29) · [Previous trial](PHASE_1D3.md) · [Build safeguards](PHASE_1D2.md)

**Result.** The Windows replay approved 36 ready sets, left ten blocked and repeated no blocker automatically. The viewer kept the dialog open. It also brought the saved and new architecture providers into view together.

## Review effort

The replay used disposable copies of the same 19 city and 17 landscape selections plus five incomplete sets from each pack. The earlier pass used a game baseline. The new standalone pass used the same sample of loose baseline files and ten comparable missing-map blockers. The blocked identities and their distribution differ. We counted visible positions and actions with an unattended WPF host on a private Windows desktop. These are workflow counts, not human decision times.

| Measure | 1D.3 | 1D.4 |
| --- | ---: | ---: |
| Pages containing cards | 11 | 8 |
| Occupied card positions | 66 | 46 |
| Distinct cards | 46 | 46 |
| Blocker positions | 30 | 10 |
| Automatic repeats of blockers | 20 | 0 |
| Approved sets | 36 | 36 |
| Approval actions | 11 | 7 |
| Open dialog + approve or continue | 22 | 9 |

The older count follows from reopening for every approval. The new pass opened once, approved **5, 5, 6, 3, 6, 6, 5** sets and pressed Continue once on the last four blocked cards. Counts exclude preference setup, optional inspection, subsequent retry and closing the dialog. The pass took about 10.3 s from opening to the end state, including automation waits and two captures. Peak working set including export was 705 MiB.

- **Approve & Continue** accepts only displayed ready proposals after a fresh index and comparison. A changed file between display and approval stopped all three approvals in a separate test. The page needed another review. No action selects an unseen default.
- **Blocked** and **Deferred** retain pending decisions with a reason. Retry shown refreshes inputs and returns just those proposals for review. A separate pass deferred one card and approved four. Undo restored the four and redo accepted them again. A save and restart returned to the same next proposal. Retrying the deferred card showed just one proposal.
- The v1 additions are optional. A bookmark uses a set key and provider ID. Holds, newly added provider IDs and column order survive saving. A missing bookmark falls back to pending work. History remains session-local. Existing explicit choices, exceptions, exclusions and locks stay protected.

## Navigation

- The 14 original inputs indexed 1,379 sets. **Competing providers** found 113 before a full scan. Ranking by coverage alone initially put three unrelated providers on the opening road rows. Anchoring the order to the initial comparison fixed that case. The same mapping drives headers, Overview, Inspect and keys 1–4. It stays fixed while scrolling. Other rows can have gaps. Pins, provider filtering and paging are still available.
- With the road columns showing, adding seven matching architecture pairs and opening **New alternatives** showed Current, Noble and Skyrim 202X. The first saved selection stayed locked. The last row and a reopened project retained the same assignments. Changing a selected file in a disposable copy returned one locked row to **Changed sources** with its provider visible.
- Scanning 68 city sets with one provider took 3.05 s. **Baseline differences** showed 62 verified changes against Current. **Needs attention** showed six incomplete or unresolved sets. Zero identical sets remained in that sample. A difference requires a comparable changed map. Missing game winners stay unresolved. Coverage can be known before hashes, and an unscanned set is never presumed identical. Use Scan scope to refresh queue membership.
- The collection retained separate road, seasonal, mountain, foliage, armor and skin inputs. Road comparisons used Northern Roads. A separate terrain check included Cathedral, Tomato complex materials, TomatoRim and Vanaheimr. PBR subdirectories stayed separate. Vanaheimr was not treated as Vyrthlan. No Blended Roads assets or plugin participated.

## Timings and memory

Times run from viewer host start except for jumps, verification intervals and planning. The first run of each pair used a fresh process. Earlier trials had touched the disk data. The repeat used a new process immediately afterward. No system caches were flushed. The older cold observation used different disk conditions and is not a controlled speed comparison.

| Observation | First process | Warm repeat |
| --- | ---: | ---: |
| Default view, index 1,379 sets | 1.03 s | 0.90 s |
| Default view, first actual image | 1.38 s | 1.13 s |
| Road target, index / first image | 1.14 / 1.52 s | 0.71 / 0.90 s |
| Road target, visible grid populated | 3.16 s | 2.15 s |
| Competing queue, jump to middle / end / start | 0.22 / 0.22 / 1.06 s | 0.25 / 0.22 / 0.47 s |

The [1D.3 run](PHASE_1D3.md) recorded 1.01 s for indexing, 3.94 s to first image and 24.18 s to fill its grid. A preliminary 1D.4 launch with unrelated providers had no image at the 25 s observation limit. The default queue now prioritizes the initial comparison too. Jumps include about 0.2 s of settling. Empty columns can finish quickly.

**Large textures.** Three consecutive Inspect passes visited two 4K and four 8K architecture bases per pass, with duplicate collapse off. Selection to completed display took 0.61–0.93 s for 4K and 2.59–6.77 s for 8K, including a comparison with two 8K providers. Maximum gaps on a nominal 16 ms dispatcher timer were 98, 48 and 48 ms. End-of-pass working sets were 2,999, 3,040 and 2,994 MiB. Peak was 3,927 MiB, above the earlier 1,638 MiB city session.

A separate two-pass diagnostic peaked at 3,235 MiB. After leaving Inspect, three of 36 sampled full-resolution image references remained alive. After diagnostic collection and finalization outside the application, none remained, managed memory fell to 10 MiB and working set was still 1,903 MiB. The thumbnail count stayed at 11. One 8K 32-bit pixel buffer alone takes 256 MiB. These measurements show substantial residual process memory without establishing a managed image leak or identifying all native allocations. No forced collection, larger cache or new renderer was added. Profile native rendering and decode memory before extending high-resolution preview capacity.

## Verification and output

- Progress identifies the input being indexed, previous output file, source choice being revalidated and approved set being planned. Index counts describe inputs, not bytes. Hashing a single large file can take time between updates. Reopening the replay and planning its 36 approved sets with prior output took 0.71 s from opening the preview to the ready plan.
- The real zero-byte character DDS stayed undecided. Synthetic empty bases, normals and optional glow maps blocked all three proposals. Replacing the empty files and retrying restored review. A separate explicit normal override from a readable provider resolved its set. Regression tests cover saved choices and export rejection.
- The clean standalone build contained 36 bases and 36 normals, 234,892,300 bytes. Independent enumeration and SHA-256 checks matched all 72 paths to the manifest, saved choices and original provider bytes. The ten held proposals produced no files. A separate oversized glow map exceeded the 128 MiB preview limit by 128 bytes. Its set stayed approved and all three output hashes matched, totaling 134,349,184 bytes.
- An isolated portable MO2 profile opened a copy of the prior v1 project and owned 73-file build. The old All sets view reopened as All textures with the road search and normal exception. With output enabled, the view returned at 4.04 s, first image at 4.53 s and verification ran from 4.06 to 6.01 s. With output disabled afterward, the corresponding times were 3.14 s, 3.34 s and 3.15–4.44 s. Each pass revalidated 37 choices with zero unexpected changes. The older cold 38-choice run reached verification completion at 87.84 s. Cache state, project and workload differed.
- All 355 virtual winners matched expectations with output enabled, including 73 changed paths. After disabling output, all 355 matched their original hashes. The disposable manager normalized its own profile on launch. Snapshots around the viewer showed no changes to the lab inputs, profile or Overwrite. Overwrite was empty afterward. No game launch or live profile edits occurred.
- Release build and all 120 automated tests passed on Windows x64. Both Release and MO2 viewer configurations published successfully. The measurements used the viewer in a private instrumented host. A separate launch of the published MO2 executable opened and closed cleanly in the isolated profile with output disabled.

## Decision

The owner accepted the workflow and prioritized [1D.5 visual comparisons](https://github.com/Gradyglenn41/Anima/issues/31) with [memory profiling](https://github.com/Gradyglenn41/Anima/issues/32) before download import. Keep [effective archive priority](https://github.com/Gradyglenn41/Anima/issues/4) unresolved. JSON v1, loose output and existing preview and publication safeguards remain in place.

### Corrections after the trial

- Dialog undo and redo stop at the point the batch was opened. The main window retains earlier history.
- Approval after a manual page jump advances past the last displayed key. Skipped pending cards return after the end of the list.
- When retry changes the scope, the viewer retains holds, closes the stale dialog and prompts the reviewer to reopen it. A matching refresh returns only the requested cards for review.

Synthetic tests cover these cases. The measurements and screenshots above predate the corrections. Repeat the three interactions in the next Windows trial.
