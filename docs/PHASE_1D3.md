# Phase 1D.3 · Large collection trial

[Owner review · #27](https://github.com/Gradyglenn41/Anima/issues/27) · Windows x64 · Based on the [corrected approval and build workflow](PHASE_1D2.md).

**Recommendation** · Fix repeated blocked cards before 1E. Eleven six-card pages approved 36 sets. Twenty positions were repeats of earlier blockers. The first build verified 75 files and the rebuild kept 73. Disabling the disposable output restored all 355 sampled winners.

## A · Representative collection

The main workload used **2,812 DDS entries, 2,510 distinct paths and 1,379 sets** across 14 independent candidates. Together the inputs occupied 9,077,030,752 bytes (8.45 GiB of file content). The separate loose baseline added 355 files (1,294,960,776 bytes), comprising 274 selected vanilla archive members and the 81 Northern Roads maps. This was a controlled baseline for measuring replacement and restoration. It does not reproduce a live load order.

| Candidate sample | DDS | Sets | MiB |
| --- | ---: | ---: | ---: |
| Northern Roads 1.3.1 | 81 | 46 | 563.7 |
| Nordic Northern Roads 2K, Terrain Helper 2.6 | 99 | 45 | 325.3 |
| Complex Parallax for Northern Roads 2K 1.02 | 10 | 9 | 53.3 |
| Northern Roads PBR | 159 | 85 | 508.5 |
| Seasonal Landscapes | 325 | 204 | 1,219.7 |
| Landscapes – Cathedral Concept 3.0.1 | 179 | 126 | 707.7 |
| Atlantean Landscape Complete 2K 1.7.5 | 297 | 129 | 1,345.1 |
| Vanaheimr Landscapes AIO PBR | 443 | 237 | 1,529.1 |
| Majestic Mountains | 25 | 18 | 216.8 |
| Enhanced Landscapes | 11 | 11 | 13.7 |
| Noble Skyrim full performance edition 5.5.0 | 1,077 | 569 | 1,869.4 |
| Myrkvior Trees SSE 1.5 | 62 | 47 | 145.3 |
| aMidianBorn Book of Silence SE 1.9.1, iron armor | 17 | 9 | 42.7 |
| Tempered Skins for Males, dressed 2.05 | 27 | 17 | 116.3 |

These are sample counts. Of the 2,812 entries, 2,811 had DDS headers. One character entry was already zero length in the source and was kept in the index count only. Header dimensions by longest edge were 1,366 at 1,024, 1,315 at 2,048, 66 at 4,096, two at 8,192 and 62 smaller. This counts headers, not successful decodes.

Names and variants came from installed package names, metadata where available and the terrain trial inventory. No verified Vyrthlan package was found in the permitted collections. Vanaheimr is a separate candidate. Seasonal foliage and ground alternatives retained their distinct names. Seasons remained off.

Paths were compared case-insensitively using their original relative names. Grouping the viewer's recognized companion suffixes yields **200 paths** and **113 set keys** supplied by more than one candidate. Independent SHA-256 comparison found at least two distinct versions at every shared path. One normal was byte-identical in two packs at a path with another differing version. No two complete candidate map dictionaries matched. No pair had matching base bytes and two different supplied normals, so that edge case used controlled data. Per-provider set counts therefore overlap. Large world LOD collections, unrelated installer options and generic road replacements were excluded from the sample.

### What actually overlaps Northern Roads

The reference was Skyrim-2 Phase 2N.24 Build D, including Northern Roads and its Fixes and Optimization mesh replacements. Blended Roads assets and plugin were excluded. No trial plugin was activated. A read-only scan of printable DDS references in 129 replacement meshes found 179 distinct paths. The Northern Roads plugin supplied 55, including terrain trail variants. Ten occurred in both, for 224 distinct references. Of the 81 supplied road maps, 57 appeared in meshes, 31 in the plugin and 80 in the union. This is positive reference evidence only. A string scan cannot prove reachability, material assignment, seasonal selection or an in-game winner.

| Candidate | Shared with 81 supplied maps | In reference union | Interpretation |
| --- | ---: | ---: | --- |
| Nordic | 78 | 80 | Two further paths target dependencies. The remaining 19 have no match in this scan. |
| Complex Parallax | 10 | 10 | Two mesh matches and ten plugin matches. Trail variants share dependencies. |
| Northern Roads PBR | 0 | 0 | These paths need matching material routing or mesh support. |
| Noble | 0 | 100 | Shared environmental dependencies can affect road objects and unrelated objects together. |

A matching dirt or stone map is a real replacement opportunity. A trail variant with a shared normal may look incomplete under filename grouping. Never rename a PBR map or seasonal sibling to force a match. Keep shader and mesh requirements visible when assessing compatibility.

### Separate variant and preparation trials

The main mix stayed fixed while two extra landscape downloads were prepared externally with 7-Zip. A second standalone session combined these with Cathedral, Atlantean and Vanaheimr (five providers, 533 sets). Inspect compared ordinary landscape alternatives at their matching target, then TomatoRim and Vanaheimr at their shared PBR target. The latter had no matching loose baseline and remained unresolved.

| External sample | Entries | Sets | Matching main paths | Bytes | Extraction elapsed |
| --- | ---: | ---: | ---: | ---: | ---: |
| Tomato's Complex Material Landscape AIO 2K Complete 4.0 | 371 | 163 | 230 | 2,002,712,584 | 25 min 38 s |
| TomatoRim PBR Landscapes 2K 1.6, default | 427 | 217 | 377 | 2,186,351,604 | 30 min 16 s |
| Skyrim 202X Architecture 10.0.1, selected city pairs added later | 14 | 7 | 14 | 486,716,424 | 4 min 19 s |

These times include waiting on a heavily contended disk and writing disposable copies. They measure unattended extraction, not hands-on review time. They exclude listing, option selection and locating the data root. The first two 7z packages required choosing a complete or default subtree. The third used a data wrapper in a RAR. No mutually exclusive options were combined. The complex-material sample shared 13 paths with Northern Roads. Of the 427 TomatoRim entries, 422 were in the PBR namespace. The 377 overlapping paths were also present in Vanaheimr. Packed material maps with unrecognized suffixes can appear as separate sets. These comparisons establish path overlap only. No import feature was built.

## B · Reviewing a large collection

### What was timed

A private WPF host drove the actual viewer controls and review commands. Elapsed times start inside the host before application initialization. They include UI waits and ordinary OS caching, and exclude operator thinking time and MO2 startup. This was a single Windows machine with substantial concurrent disk activity. Different runs had different cache states. These are observations, not benchmark targets or a controlled speedup claim.

| Standalone task | Observation |
| --- | --- |
| Index 14 folders | 1.01 s to 1,379 rows |
| First actual image | 3.94 s from start |
| Visible grid populated | 24.18 s from start, five realized rows, 11 cached thumbnails |
| Jump to middle, end, start | 1.19, 0.20, 0.20 s including UI settling. Empty columns also finish quickly. |
| Category → folder → search → provider | 322 architecture sets → 78 city sets → 14 wood matches → 14 with Noble. About 6 s together. |
| Ground dirt family | 19 keys including variants across namespaces. Scoped scan completed in about 15 s. |
| Original road provider against baseline | 44 keys checked, 28 complete identical sets. Incomplete sets stayed visible even with matching bytes. |
| Working set | 334 MiB at first grid, 1,394 MiB process peak including large mountain maps, 413 MiB at end with 47 thumbnails |

The road family is easy to find by provider or search but the generic category inference misses the road namespace. The overview can show several empty columns when switching folders. Paging and filtering providers is necessary even for a row with just one candidate. Inspect made the normal-map differences clear. The road baseline duplicate collapsed while two real variants stayed visible. Aspen variants appeared separately under the seasonal provider, with distinct spring, summer and autumn names. Standalone missing baselines remained unresolved.

### The bottleneck was seeing the same blocked cards again

In isolated MO2, the viewer indexed the same 1,379 sets in 0.98 s, showed the first image at 4.12 s and filled the visible grid at 16.73 s. A separate 355-path winner inventory ran before approval. Timings below exclude that audit.

I kept the road base with a Nordic normal and selected and locked one city set. One other city set was deferred and another excluded for Noble. Applying folder, category and then whole-provider defaults preserved the folder preference and all three protected city rows. A Cathedral category preference supplied the landscape mix. Proposals outside the review sample were deliberately left pending.

| First page reopened after each approval | Ready sets on successive pages | Approved | Blocked card appearances |
| --- | --- | ---: | ---: |
| City, 65 eligible of 68 | 5, 4, 4, 3, 1, 1, 1 | 19 | 23 |
| Landscape, 108 eligible | 6, 5, 5, 1 | 17 | 7 |

- **11 pages, 66 card positions, 36 approved sets.** Only 46 distinct cards appeared. Ten blocked sets took 30 positions, including 20 repeats. Missing companions or an unresolved baseline need a different decision. The user can manually page past blockers, but approval closes the dialog and reopening starts at the front.
- The measured interaction count is 22 batch actions (open and approve each time), four preference applications, three protection actions, three explicit picks (one whole city set, Keep and Use map) and one undo/redo pair. That is **34 operations**, excluding navigation, scope selection, saving and inspecting. The first page rolled back and reapplied together.
- Approval time was 93.5 s from first page request through the last approval, including loading, scope changes, capture and history checks. No human was timed. Allowing 5–10 seconds per distinct card suggests about 4–8 additional minutes for the 46 cards, before close inspection. With 604 pending proposals, even a perfect six-per-page pass needs at least 101 more pages. These are lower bounds on actions, not evidence that every proposal should be approved.
- The saved sample held 37 selected sets, one kept set with a map exception, one deferral and 604 pending defaults, plus one exclusion. This is a scoped mix, not a claim to have reviewed all 1,379 sets. The unattended choices test mechanics, not artistic preference.

## C · Verification

### Reload and previous output

The fresh project was 330,379 bytes. Saving took 1.27 s. With no generated output active, the saved view returned in 1.83 s and showed the first image at 2.32 s. Background verification of 38 approved choices was observed from 1.85 to 3.03 s. All 38 checked cleanly. The separate winner audit ran afterwards.

With the first payload enabled and a cold instrumented host, the saved view returned at 52.33 s, the visible rows filled at 63.55 s, and background verification ran from 52.57 to 87.84 s. The largest observed dispatcher sample gap during that pass was 56 ms. The two launches had different filesystem cache and disk queue conditions. Subtracting them would overstate the cost of the manifest alone.

Rechecking with previous output active preserved all 38 approved choices. Using Current on the exported road normal left the same decision object and provider intact and explained how to reach the underlying file. Refresh through post-verification UI settling took 33.14 s. Adding 14 matching city files from Skyrim 202X Architecture 10.0.1 took 1.66 s immediately afterwards. Both retained the manifest match with zero changed decisions. Warm data matters. These are total refresh and add times including ownership checks, not an isolated measure of hashing overhead.

The new provider raised the count to 15 with the same 1,379 keys. New alternatives showed exactly seven overlapping sets, including the locked selection and a deferral. The existing provider page initially showed three empty columns for those city rows. Filtering to the added provider revealed the actual comparison. There was no silent substitution.

After canceling one build and denying access to a chosen source after preview for another, the viewer reported cancellation and failure respectively. A snapshot of every filename and hash including the manifest matched the last good build after each attempt.

With the previous build still enabled, I updated one approved city base in the disposable candidate using the corresponding file from the competing pack. Only one set appeared in Changed sources. The plan blocked both maps in that set and offered 73 files. I cleared the choice and rebuilt. All other saved choices, the lock and exclusion survived. The kept road base and custom normal survived reopening, refresh, addition and rebuild.

### Large companion and archive reads

Separate synthetic stress case, excluded from the inventory above. Two candidates shared an identical base and had different normals. An 8,192 × 4,096 uncompressed companion was 134,217,856 bytes, 128 bytes above the 128 MiB decode cap. The original viewer exported all three approved maps correctly but inspecting the oversized companion marked the selection changed. A refused decode returned no hash, which the UI compared with the previously verified hash.

The fix streams a fresh hash for a known oversized preview, leaves the image unavailable and keeps the cap. It also reuses the staging loop for hash-only reads with a bounded pooled buffer up to 1 MiB. During heavy contention a test host advanced less than 1 MiB in 36 seconds with small reads. An independent 4 MiB sequential read warmed the oversized fixture in about 11 seconds. The original stress run included this intervention. The repeat used cached data. No device-independent throughput improvement can be inferred.

The repeat stayed selected after inspection and publication. Both builds matched all three original SHA-256 values and manifest entries (134,349,184 bytes). The repeat peaked at 186 MiB working set. The regression test checks refusal to capture the large image, fresh hash evidence, output bytes and an actual replacement at the same path.

A separate **real SSE BSA** trial indexed 46 sets, selected one base and normal and exported just two members (350,106 bytes). An independent BSA directory reader and decompressor verified both against the original members and manifest. This tests selective candidate reads and loose export. It gives no evidence of effective game archive order, which remains under [#4](https://github.com/Gradyglenn41/Anima/issues/4).

## D · Build and rollback

The test used a private portable MO2 instance, a disposable profile, synthetic plugin records for game detection and a separate loose baseline. A background desktop hosted the compatibility viewer. No game was launched. The lab verified the configured game root and sampled the actual virtual Data files. Only the loose payload was copied into a new disposable mod while MO2 was closed. Manifests and projects remained outside it.

The audit was independent of the build. For each output I checked the exact relative path, provider key, saved map or exception hash, original candidate bytes, generated bytes and manifest SHA-256. I compared the baseline hash with the captured underlying winner, checked for extra or missing files and separately read the effective files through MO2, including unchanged paths. The 355-path winner audits are excluded from the preview and build times.

| Run | Approved sets | Files | Bytes | Preview | Build | Payload rate |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| First | 38 | 75 | 240,528,880 | 63.70 s | 9.92 s | 23.1 MiB/s |
| After clearing one set | 37 | 73 | 238,431,432 | 0.89 s | 17.64 s | 12.9 MiB/s |

The first build copied 40 city maps, 34 landscape maps and one custom road normal. The rebuild dropped exactly the two cleared files. Every generated byte matched the approved evidence on both runs. The 73 retained paths and hashes were unchanged. Preview timings end when the build button was observed ready, including a 250 ms UI settling delay. Build time runs from activation through the success message and includes fresh checks and publication. Disk contention and cache state varied too much to interpret the second run as a slowdown caused by clearing one choice.

Peak viewer working sets were 691 MiB during approval, 321 MiB during initial publication, 1,638 MiB during the enabled-output session including large city previews and preservation tests, and 405 MiB during the clean rebuild. These are process peaks, not allocation budgets. Free space stayed above 1,700 GiB at sampled checkpoints. A clean build needs space for the new staged payload while retaining the old one.

### Independent results and checks

| Effective loose reads in isolated MO2 | Paths checked | Different from underlying | Unexpected |
| --- | ---: | ---: | ---: |
| Original and first reopen, output absent | 355 each | 0 | 0 |
| First output enabled | 355 | 75 | 0 |
| Rebuilt output enabled | 355 | 73 | 0 |
| Output disabled | 355 | 0 | 0 |

The two cleared paths reverted with the new payload active. The unrelated city choice survived, and the custom road normal stayed attached to its provider. Disabling the test mod restored the entire baseline. The disposable profile ended with output disabled and Overwrite empty. MO2 rewrote its own disposable profile files during startup. Snapshots around the instrumented viewer found no profile or input metadata changes during its execution, and the external plugin list check stayed unchanged. The separately published MO2 executable also opened and closed on the private desktop. Release was built and published separately.

Local checks passed for the staged diff, tracked paths, Markdown links, Windows Release build, all 105 automated tests and both viewer publish configurations. The oversized companion test was expanded in place. The automated tests use synthetic fixtures. Windows integration and manual archive preparation are separate from CI.

## Decision for owner review

**Address batch review before 1E.** Installed folders already exercised a realistic mix. The measured approval cost recurs each time a reviewer changes preferences. Download extraction was costly on this disk, but the tested packages also required intentional variant and data-root choices.

1. **Continue past blocked cards.** Keep the six visible cards and explicit approval. After approval, retain the scope and offer the next unseen page. Put blocked or skipped rows in a counted, reachable list with reasons. Never approve or discard them implicitly. Preserve one-page undo.
2. **Show the relevant providers first.** In New alternatives and Changed sources, bring the added or changed provider alongside Current and the saved choice. Keep locks, pending defaults and exceptions visible. Make it clear when another provider page contains the actual comparison.
3. **Explain the wait.** Show progress separately for indexing, manifest checks and source verification. Retain explicit rechecks. Measure peak memory during large-map navigation before considering any cache expansion.
4. **Then reassess [#7](https://github.com/Gradyglenn41/Anima/issues/7).** Begin with obvious single roots and explicit option selection. Keep installed or manually extracted variants as the fallback for ambiguous layouts. No need for a database, unrestricted approval, a new renderer, BSA packing or automatic deployment.

The evidence covers file identity and viewer behavior. It does not establish visual quality in game, effective archive priority, shader compatibility, or human review speed. The trial did not change the live game, its profiles or load order. The owner accepted the trial for [#27](https://github.com/Gradyglenn41/Anima/issues/27) and chose [1D.4 · #29](https://github.com/Gradyglenn41/Anima/issues/29) before download import.

### Follow-up from code review

The empty character file was counted only in the inventory. Review found that the hash of an empty companion could pass the previous selection checks. The correction flags zero-byte DDS files, blocks affected batches and saved sets, and rejects empty copies during staging. A verified per-map exception can repair the effective selection. Synthetic tests cover an empty base, normal and optional glow map through save, reopen, blocked export and repair. This correction followed the Windows trial. The measurements above describe the original run.
