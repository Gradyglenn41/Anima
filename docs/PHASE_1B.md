# Phase 1B · Windows texture comparison results

[Issue #4](https://github.com/Gradyglenn41/Anima/issues/4) · [Commands](../README.md) · [Acceptance checks](../ROADMAP.md#phase-1b)

**The loose comparison works through MO2.** A standalone baseline can also use an explicit list of archives. The game lookup reports possible archive matches but cannot certify which archive the game loads. The folder-only checkpoint is 3a991c1.

## 1B.1 · Loose sources

| Check | Observed on Windows |
|---|---|
| One alternative | An explicit DDS mapping compared only that file. Mixed case and slash direction matched the expected baseline path. |
| Multiple folders | A sample with 47 distinct DDS paths produced 73 identical, 15 different, four missing and two uncompared candidate cells. An independent Python pass verified sizes and SHA-256 values. |
| Custom paths | Candidate-only paths stayed in the output. Missing loose baselines were unresolved. |
| Isolation | Equal content kept separate IDs. A same-size edit under the original name changed just that source. A normal in another folder did not fill a gap. |
| Errors | A locked candidate returned a read error alongside a usable comparison. A candidate junction was rejected. Normalized collisions were ambiguous. |
| MO2 | Direct inspection of the test game could not see the loose target. Under MO2, the five-byte virtual winner matched the candidate. Reversing priority exposed the independently verified 14-byte alternative. |

### Example row

This synthetic comparison used the three bytes of the text “abc” on each side. The following excerpt omits machine-specific provider metadata. The warning concerns the candidate's companion map even though its color bytes match.

~~~json
{
  "path": "textures\\road.dds",
  "role": "base",
  "baseline": {
    "id": 0, "status": "visible", "size": 3,
    "sha256": "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD",
    "warning": null, "member": null, "shadowedBy": null
  },
  "candidates": [{
    "id": 1, "status": "identical", "size": 3,
    "sha256": "BA7816BF8F01CFEA414140DE5DAE2223B00361A396177A9CB410FF61F20015AD",
    "warning": "missing-normal", "member": null, "shadowedBy": null
  }],
  "possibleArchives": []
}
~~~

## 1B.2 · Archive evidence

**Plugin encoding.** [MO2's Creation plugin writer](https://github.com/ModOrganizer2/modorganizer-game_gamebryo/blob/master/src/creation/creationgameplugins.cpp) uses the system encoding. A disposable profile on a Windows-1252 host contained a single byte for an accented character. Anima preserved the name and enabled order during launch. Tests cover UTF-8 with and without a BOM, Windows-1252, malformed input and ambiguous decoding. Uncertain names do not participate in archive matching. The system code page cannot identify every file copied from another machine.

**Reader choice.** [Mutagen.Bethesda.Core 0.55.0](https://www.nuget.org/packages/Mutagen.Bethesda.Core/0.55.0) targets .NET 10 and exposed member streams in the [0B trial](PHASE_0B.md). Its package declares GPL-3.0-only. The restore resolved 30 packages including Core, compression libraries, GameFinder components and dependency injection. The [Sharp.BSA.BA2 alternative](https://www.nuget.org/packages/Sharp.BSA.BA2/1.17.0) also points to a [GPLv3 project](https://github.com/p1x/BSA_Browser/blob/master/LICENSE) with an older release history. Retaining the tested reader avoids another implementation and format-specific maintenance.

No project license was selected in this change. Before distributing a linked build, the owner should review [GPLv3](https://www.gnu.org/licenses/gpl-3.0.html) compatibility, corresponding source, notices and dependency terms. Replace the dependency if that distribution model is unsuitable.

| Check | Observed on Windows |
|---|---|
| Direct BSA | One selected DDS from a 52-entry archive matched the 175,053 bytes independently read with bethesda-structs. No full extraction. |
| Folder containing a BSA | The loose file and archive member remained individually identifiable. The member recorded which loose provider shadowed it. |
| Explicit baseline | Two real SSE archives contained different bytes at one path. Reversing the declared stack reversed the winner between 349,664 and 1,398,256 bytes. The digest matched the corresponding direct candidate in each order. A loose override won over both. |
| Controlled absence | A synthetic candidate path absent from the loose tree and both selected indexes remained unresolved. No global “new” claim was made. |
| Game evidence | Separate test archives were discovered from the supplied INI and an implicit content list. Both matching plugin archives appeared in both orders. A disabled plugin's competing archive was excluded. Reversing plugin order left the loose winner unchanged. |
| Safety | Synthetic member tests covered traversal, reserved names, duplicate keys and selective stream access. A broken archive did not suppress valid loose results. |

**Still open.** Game evidence checks the two resource archive lists in the supplied INI, core master names, Skyrim.ccc and unambiguous enabled plugins. It checks exact stem and “ - Textures” archive names without scanning Data. These are hints. Effective settings overlays, all implicit content, suffix variants and actual runtime precedence have not been independently verified. Before promoting any match to a winner, verify the complete applicable set and order against an independent reference. A standalone stack test cannot establish this.

## Scope and cost

MO2 2.5.2 and USVFS 0.5.6.1 ran the separate MO2 build through an isolated capture command. The normal Release build ran standalone. Across captured calls the monitored game, candidate, source, profile and Overwrite file inventories, timestamps and hashes matched. MO2 refreshed its own disposable profile files outside those intervals. The ordinary plugin list stayed unchanged. Overwrite was empty and the test instance and game copy were removed. No game launch was involved.

A warm standalone run over 47 paths took about 0.46 seconds including process startup. Selected archive comparisons took roughly 0.15–0.31 seconds each in a local repeat. These small trials do not predict whole-pack throughput. Full comparisons hash each visible requested entry and retain the report in memory. For [1C](https://github.com/Gradyglenn41/Anima/issues/5), keep the baseline first, retain source and member identity when grouping matches, and prioritize selected paths for preview. Surface gaps, read failures and unresolved results separately.
