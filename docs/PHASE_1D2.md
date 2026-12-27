# Phase 1D.2 · Approve and build

[Issue #6](https://github.com/Gradyglenn41/Anima/issues/6) now has a WPF review and build workflow. See [Approve and build](../README.md#approve-and-build) for the controls. This checkpoint produces a local loose mod. Installation, activation and release are separate owner decisions.

## A · Review pending choices

**Defaults** records a proposal for every eligible set in the chosen scope. Whole provider has the lowest priority, followed by category and then exact folder. A later proposal of equal specificity can revise an earlier one. An explicit pick, map exception, lock or deferral protects the decision. An exclusion protects against the excluded provider.

**Review batch** uses the sidebar scan scope across queues. The header counts affected, protected and skipped sets. Each page reads at most six proposals, shows the current base, proposed base and normal, and counts blocked cards. Only ready cards on that page can be approved together. Approval checks that each proposal is still current, preserves its reviewed membership and evidence as a selection, and creates one undo entry. Unseen pages stay pending. An older v1 project loaded successfully, acquired a project GUID on save and built without converting its review history. Earlier viewer versions with strict schema readers may reject the added field. Keep a backup before moving between versions.

## B · Verify the plan

Export preview works across the saved project. It rebuilds the provider index and reads only the relevant sets. It lists target paths, provider, role, original archive member where applicable, set dependencies, deliberate overrides and actions. Each loose path is shared by every material that references it. Anima cannot enumerate mesh consumers or guarantee that two paths represent interchangeable materials.

- A replacement needs a readable base and one compatible normal. Selection follows the linked provider unless an explicit exception supplies a map. A missing, ambiguous or incompatible normal blocks the set. The original provider warning remains visible even when the effective choice is complete.
- Recognized optional maps include glow, mask, specular and height. Approved members travel with the set. Optional baseline-only maps fall back to the current provider. A change to reviewed membership or bytes requires review again, including an optional member that was part of the approval.
- A pending preference or deferral authorizes no copies. Keeping current and matching an unmanaged baseline produce no redundant files. An exception alone needs a full set decision. A standalone baseline may lack an asset. In game mode a loose miss for a selected map leaves the set unresolved. A candidate BSA supplies bytes but cannot establish an active game archive winner. See [#4](https://github.com/Gradyglenn41/Anima/issues/4).
- A changed source, exact member, baseline or required hash blocks the affected set. Other verified sets remain available. Building the displayed subset deliberately omits the blocked files. If all replacements are blocked, the previous build stays in place. Clear the choices explicitly to rebuild empty.

## C · Build and replace

For a saved project `Roads.anima.json`, the viewer owns a sibling container `Roads.anima.json.build`. Only its child **Anima Output** contains game files. The adjacent private manifest records the project ID and location, baseline root, build ID, normalized relative paths, provider references, archive members and approved and baseline hashes. Never distribute the container, project or manifest.

1. Check project location and digest. Reject overlap with known game, source and deployment trees. Save As creates a separate project identity. An existing container needs a matching project, verified payload hashes and exactly the expected entries. A stray file, junction, missing manifest or edited payload stops replacement.
2. Reopen the project, reindex membership and compare a fresh plan to the displayed one. Read each file from the approved original provider, including individual SSE archive members. Stream the member or loose file in chunks, hashing the bytes written to staging and checking the approved digest and member identity. Create files exclusively under a unique sibling stage.
3. Read back the staged manifest and hash every output file. Repeat input verification before committing. A cancellation or failed copy discards the stage. Cancellation is cooperative between operations and between copy chunks. A blocking read or the final swap must finish.
4. Move the old container aside, move the verified stage into place and restore the old container if that move fails. Cleanup removes only listed files and empty directories. There is no in-place merge. A process or power failure between directory moves can leave a `.previous` sibling. Preserve it, inspect the contents and restore the complete container if needed before retrying. Save As lets you build separately. No forced power-loss test was performed.

On reopen, a verified prior manifest and matching visible path hashes can explain why current now equals an approved file. The viewer keeps the original provider reference and live preview separate. The build compares against the recorded prior baseline where that evidence agrees. This prevents losing approved replacements as duplicates. Matching bytes cannot prove the active profile, identify which mod supplied equal bytes or expose a hidden lower-priority change. Disable the test output and check the underlying baseline whenever there is doubt. Treat projects and manifests as trusted local data, with one writer per project.

## D · Windows results

Release built with no warnings. All 99 automated tests passed. Both Windows x64 viewer configurations published locally. Synthetic regressions cover preference precedence, scoped approval and undo, persistence, missing and incompatible normals, game misses, same-name changes, new optional membership, blocked and unrelated sets, interrupted copies, cancellation, output ownership and modified destinations. Existing CLI and project tests remain included.

The WPF trials used disposable files on a private desktop. The harness invoked viewer commands, supplied project paths and answered the two test game-location prompts. No physical input or game launch was used.

| Check | Observed result |
| --- | --- |
| #25 game safeguards | Declining preserved the live review. Accepting left the other game unresolved. Both installations rejected project writes. |
| #25 verification and navigation | A 5,000-set project restored row 199, a normal and its scroll position. Lock and unlock during verification of 250 picks retained valid reads. Navigation to another row survived completion. |
| Batch | Six of nine architecture sets were approved on one page. Three stayed protected. Undo, redo and a new process restored the expected state. |
| SSE archive | A selected base and normal were read selectively and built as two loose files totaling 350,106 bytes. The manifest retained exact member names. |
| Failure | A missing input during the second copy and cancellation after the first write both preserved the previous verified build. Foreign, edited and unexpected output entries were rejected. |

### Isolated MO2 cycle

The standard Release host still exited with 0xC0000005 under this isolated MO2 setup. The separate compatibility host opened the project. Instrumented runs used the same WPF viewer with the compatibility configuration. No system protection was changed.

1. Recorded six baseline hashes in virtual Data. Compared three road candidates including 2K and 4K textures. A missing normal stayed pending until intentionally supplied by another provider. Also chose an unrelated window set with a glow map.
2. Saved, exited, reopened and built. All four generated hashes matched the approved original provider bytes and the manifest. The road height fell back to current. The identical window normal needed no copy.
3. The test harness copied just the payload into the disposable profile and enabled it above the original winners. All six effective hashes matched predictions. Reopening recognized the prior build and retained the original providers and map exception. Preview still proposed all four original files.
4. Changed the original road base under the same filename while the old output was visible. The road was blocked, the two window replacements remained eligible and the previous manifest was unchanged. Cleared the road, autosaved and rebuilt. Both obsolete files disappeared.
5. Replaced the disposable mod with the new payload. The road reverted and both window replacements still won. Disabling the output restored all six original hashes. The physical test road remained absent from Data. Snapshots across viewer execution showed no edits to the game, inputs, profiles or Overwrite. MO2 rewrote its own disposable metadata between sessions. The monitored real plugin list stayed unchanged. The isolated lab was removed.

| Instrumented observation | Result |
| --- | ---: |
| Four-file mod | 30,802,516 bytes |
| Two-file rebuild | 2,840,160 bytes |
| Original project save | 0.11 s |
| Fresh process through confirmed restored approvals | 2.04 s |
| Four-file build and confirmation | 0.61 s |
| Two-file rebuild and confirmation | 0.44 s |

Timings are single local observations from the harness. Build intervals include a short wait for the visual confirmation. Reindexing and hashing are repeated for safety. The preview capture path has a 128 MiB per-file limit. These checks do not measure full-library export throughput.

## Review corrections

[Windows CI on the correction commit](https://github.com/Gradyglenn41/Anima/actions/runs/52047860322) passed 105 tests. The original 99-test trial and MO2 measurements above predate these changes.

- **Current and prior output.** If the selected current map or set matches the previous output, the viewer leaves its existing source intact. Disable the output and recheck the underlying files before choosing Current. Export blocks a previously saved Current exception that relies on the masked map.
- **Keep with an override.** Compare a saved kept set and its baseline against the same reconstructed baseline after reopening. Recheck the custom normal against its original provider. A real change to an uncovered map still requires review.
- **Refresh and add.** Recheck project identity, manifest and payload hashes on new indexes. An altered or foreign output cannot explain a change. A successful build replaces the viewer's evidence and Save As clears it.
- **Large files.** Export uses a pooled copy buffer with incremental SHA-256. The preview limit remains 128 MiB. Synthetic checks cover a companion 17 bytes over the limit, a selective archive member and cancellation.

## Remaining work

[Phase 1D.3](https://github.com/Gradyglenn41/Anima/issues/27) covers the corrected viewer in isolated MO2 and larger real collections. Measure the additional verification time on refresh and when adding packs. Native folder selection and forced interruption between directory moves remain unverified. Keep archive priority under #4 and [packing deferred](https://github.com/Gradyglenn41/Anima/issues/8). No database, persistent thumbnails, download archive import, deployment, packing or release was added.
